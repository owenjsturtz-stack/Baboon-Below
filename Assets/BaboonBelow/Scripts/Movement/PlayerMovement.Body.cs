using UnityEngine;

namespace BB
{
    /// <summary>The body: falling, sliding over the floor, ducking, and not going through walls.</summary>
    public sealed partial class PlayerMovement
    {
        CapsuleCollider bodyProbe;
        SphereCollider handProbe;
        readonly Collider[] overlaps = new Collider[24];
        bool floorBelow;
        Vector3 floorNormal = Vector3.up;

        void MakeProbes(Transform parent)
        {
            var model = new GameObject("probe") { layer = 2 };
            model.transform.SetParent(parent, false);
            model.transform.position = new Vector3(0, -900, 0);
            bodyProbe = model.AddComponent<CapsuleCollider>();
            bodyProbe.isTrigger = true;
            handProbe = model.AddComponent<SphereCollider>();
            handProbe.isTrigger = true;
            handProbe.radius = HandR;
        }

        void FallOrSlide(Vector3 walk, bool walking, bool flying, float deltaTime)
        {
            if (grounded && Vector3.Dot(velocity, floorNormal) <= .01f)
            {
                SlideOverFloor(walk, walking, deltaTime);
            }
            else
            {
                if (!GameOwner.Fly || frozen)
                    velocity.y -= Gravity * gravMul * GameOwner.Grav * deltaTime;
                else if (!flying)
                    velocity = Vector3.MoveTowards(velocity, new Vector3(0, -.25f, 0), 9 * deltaTime);
                if (walking)
                    SteerInAir(walk, deltaTime);
            }

            velocity = Vector3.ClampMagnitude(velocity, MovementFeel.FastestFall);
        }

        /// <summary>On your body you slide on and get slower bit by bit. On steep slopes you slide down.</summary>
        void SlideOverFloor(Vector3 walk, bool walking, float deltaTime)
        {
            var along = Vector3.ProjectOnPlane(velocity, floorNormal);
            if (walking)
                along = Vector3.MoveTowards(along, Vector3.ProjectOnPlane(walk, floorNormal), 26 * deltaTime);
            else if (Time.time - walkedAt < .5f)
                along *= Mathf.Exp(-6.5f * deltaTime); // the keys on the PC have no hands to brake with
            else
            {
                along += Vector3.ProjectOnPlane(Vector3.down * (Gravity * deltaTime), floorNormal);
                along = Vector3.MoveTowards(along, Vector3.zero, MovementFeel.FloorGrip * Gravity * floorNormal.y * deltaTime);
            }

            // a little speed into the floor, so that you stay on it
            velocity = along - floorNormal * .4f;
        }

        void SteerInAir(Vector3 walk, float deltaTime)
        {
            var now = velocity.Flat();
            var wanted = Vector3.MoveTowards(now, walk, 7 * deltaTime);
            if (wanted.magnitude <= Mathf.Max(now.magnitude, walk.magnitude) + .01f)
                velocity = new Vector3(wanted.x, velocity.y, wanted.z);
        }

        /// <summary>
        /// Ducking makes the body shorter instead of lifting you up, then it slowly stands up again.
        /// While you use your hands it stays firm, so that a push really pushes you.
        /// </summary>
        void SquashBody(float headUp, float deltaTime)
        {
            bool handsBusy = Time.time - touchedAt < .35f;
            if (grounded && headUp < 0 && !handsBusy)
                bodyH = Mathf.Max(.36f, bodyH + headUp);
            else if (headUp > 0)
                bodyH = Mathf.Min(StandH, bodyH + headUp);
            bodyH = Mathf.MoveTowards(bodyH, StandH, deltaTime * (grounded ? .30f : 1.2f));
        }

        /// <summary>Is there floor under the body now, and did it land just now?</summary>
        void FeelFloor(bool holding, bool hadHold, float fallSpeed, float upSpeed, float deltaTime)
        {
            bool thrownUp = Time.time < freeUntil && upSpeed > .5f;
            grounded = floorBelow && Vector3.Dot(velocity, floorNormal) <= .6f && !thrownUp;
            if (grounded && !hadHold && fallSpeed > 1.2f)
            {
                landSpeed = fallSpeed;
                onLand?.Invoke(fallSpeed);
            }

            airTime = grounded || holding ? 0 : airTime + deltaTime;
            groundTime = grounded ? groundTime + deltaTime : holding ? groundTime : 0;
        }

        /// <summary>The two ends of the capsule that stands for the body, when the head is at this place.</summary>
        void Capsule(Vector3 headAt, out Vector3 top, out Vector3 bottom)
        {
            top = headAt + Vector3.up * (.14f - BodyR);
            bottom = headAt + Vector3.down * (bodyH - BodyR);
            if (bottom.y > top.y)
                bottom.y = top.y;
        }

        /// <summary>Moves the body and lets it slide along walls. Returns where the head ends up.</summary>
        Vector3 MoveBody(Vector3 headAt, Vector3 way, bool canStepUp)
        {
            const QueryTriggerInteraction solidOnly = QueryTriggerInteraction.Ignore;
            headAt = PushOutOfWalls(headAt);
            for (int i = 0; i < 4; i++)
            {
                float length = way.magnitude;
                if (length < 1e-5f)
                    break;
                var direction = way / length;
                Capsule(headAt, out var top, out var bottom);
                if (!Physics.CapsuleCast(top, bottom, BodyR - .004f, direction, out var wall, length + .008f, GameConstants.Solid, solidOnly))
                {
                    headAt += way;
                    break;
                }

                float free = Mathf.Max(0, wall.distance - .008f);
                headAt += direction * free;
                float left = length - free;
                if (left <= 0)
                    break;
                if (canStepUp && wall.normal.y < .35f && direction.y < .5f && StepUp(ref headAt, direction))
                {
                    way = direction * Mathf.Max(0, left - .06f);
                    continue;
                }

                way = Vector3.ProjectOnPlane(direction * left, wall.normal);
                StopAgainst(wall.normal);
            }

            headAt = PushOutOfWalls(headAt);
            Capsule(headAt, out _, out var feet);
            floorBelow = Physics.SphereCast(feet + Vector3.up * .03f, BodyR * .93f, Vector3.down, out var floor,
                .03f + BodyR * .07f + .035f, GameConstants.Solid, solidOnly) && floor.normal.y > .5f;
            if (floorBelow)
                floorNormal = floor.normal;
            return headAt;
        }

        /// <summary>Walking with keys goes up small steps by itself.</summary>
        bool StepUp(ref Vector3 headAt, Vector3 direction)
        {
            const QueryTriggerInteraction solidOnly = QueryTriggerInteraction.Ignore;
            var flat = direction.Flat();
            if (flat.sqrMagnitude <= .01f)
                return false;
            flat.Normalize();
            var higher = headAt + Vector3.up * .36f;
            Capsule(higher, out var top, out var bottom);
            if (Physics.CheckCapsule(top, bottom, BodyR - .01f, GameConstants.Solid, solidOnly)
                || Physics.CapsuleCast(top, bottom, BodyR - .01f, flat, .07f, GameConstants.Solid, solidOnly))
                return false;
            higher += flat * .06f;
            Capsule(higher, out top, out bottom);
            if (!Physics.CapsuleCast(top, bottom, BodyR - .01f, Vector3.down, out var step, .37f, GameConstants.Solid, solidOnly)
                || step.normal.y <= .6f)
                return false;
            headAt = higher + Vector3.down * Mathf.Max(0, step.distance - .01f);
            return true;
        }

        Vector3 PushOutOfWalls(Vector3 headAt)
        {
            for (int round = 0; round < 3; round++)
            {
                Capsule(headAt, out var top, out var bottom);
                int count = Physics.OverlapCapsuleNonAlloc(top, bottom, BodyR, overlaps, GameConstants.Solid, QueryTriggerInteraction.Ignore);
                if (count == 0)
                    break;
                bodyProbe.radius = BodyR;
                bodyProbe.height = top.y - bottom.y + BodyR * 2;
                var center = (top + bottom) * .5f;
                bool moved = false;
                for (int i = 0; i < count; i++)
                {
                    var other = overlaps[i].transform;
                    if (!Physics.ComputePenetration(bodyProbe, center, Quaternion.identity, overlaps[i], other.position, other.rotation,
                        out var direction, out var depth))
                        continue;
                    headAt += direction * (depth + .001f);
                    center += direction * (depth + .001f);
                    moved = true;
                    StopAgainst(direction);
                }

                if (!moved)
                    break;
            }

            return headAt;
        }

        /// <summary>Takes away the part of the speed that goes into a wall.</summary>
        void StopAgainst(Vector3 normal)
        {
            float into = Vector3.Dot(velocity, normal);
            if (into < 0)
                velocity -= normal * into;
        }

        /// <summary>The PC has no hands to pull itself up, so walking against something low climbs on top of it.</summary>
        void ClimbOverLedge(Vector3 walk)
        {
            const QueryTriggerInteraction solidOnly = QueryTriggerInteraction.Ignore;
            var direction = walk.normalized;
            var feet = Feet;
            if (!Physics.Raycast(feet + Vector3.up * .22f, direction, BodyR + .16f, GameConstants.Solid, solidOnly)
                && !Physics.Raycast(feet + Vector3.up * .5f, direction, BodyR + .16f, GameConstants.Solid, solidOnly))
                return;
            if (!Physics.SphereCast(feet + direction * .42f + Vector3.up * 1.75f, .12f, Vector3.down, out var ledge, 1.6f,
                GameConstants.Solid, solidOnly) || ledge.normal.y < .8f)
                return;
            float up = ledge.point.y - feet.y;
            if (up < .05f || up > 1.4f
                || Physics.CheckSphere(ledge.point + Vector3.up * (BodyR + .1f), BodyR, GameConstants.Solid, solidOnly))
                return;
            velocity = new Vector3(velocity.x, up > .2f ? 2.9f : 1.9f, velocity.z);
            freeUntil = Time.time + .05f;
            grounded = false;
        }
    }
}
