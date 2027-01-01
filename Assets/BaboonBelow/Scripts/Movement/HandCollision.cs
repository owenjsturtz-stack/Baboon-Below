using UnityEngine;

namespace BB
{
    /// <summary>
    /// Moves a hand through the world without letting it go into walls or floors.
    /// The idea comes from Gorilla Locomotion, the free movement code by Another Axiom.
    /// </summary>
    public static class HandCollision
    {
        public const float Radius = PlayerMovement.HandR;
        // a resting hand keeps this tiny distance, so that the next check does not start inside the wall
        const float Gap = .0006f;
        static readonly Collider[] around = new Collider[24];

        /// <summary>
        /// Moves the hand towards a place. Returns true when something is in the way; then "end" is where the hand stops.
        /// "slip" says how much of the rest of the way it slides along the surface: 0 sticks, 1 slides freely.
        /// </summary>
        public static bool Sweep(TrackedHand hand, Vector3 target, float slip, out Vector3 end)
        {
            end = target;
            var way = target - hand.position;
            float length = way.magnitude;
            if (length < 1e-5f)
                return hand.touch && Physics.CheckSphere(hand.position, Radius + .01f, GameConstants.HandMask, QueryTriggerInteraction.Ignore);
            var direction = way / length;
            if (!Cast(hand.position, direction, length + .002f, out var hit))
                return false;
            hand.normal = hit.normal;
            hand.hitCol = hit.collider;
            var stop = hand.position + direction * Mathf.Max(0, hit.distance - Gap);
            var slide = Vector3.ProjectOnPlane(target - stop, hit.normal) * slip;
            float slideLength = slide.magnitude;
            if (slideLength > 1e-4f)
            {
                var along = slide / slideLength;
                stop += Cast(stop, along, slideLength + .002f, out var second) ? along * Mathf.Max(0, second.distance - Gap) : slide;
            }

            end = stop;
            return true;
        }

        /// <summary>Pushes the hand out of things that moved into it, for example a door.</summary>
        public static void PushOut(TrackedHand hand, SphereCollider probe)
        {
            int count = Physics.OverlapSphereNonAlloc(hand.position, Radius * .9f, around, GameConstants.HandMask, QueryTriggerInteraction.Ignore);
            if (count == 0)
                return;
            probe.radius = Radius;
            for (int i = 0; i < count; i++)
            {
                var other = around[i].transform;
                if (Physics.ComputePenetration(probe, hand.position, Quaternion.identity, around[i], other.position, other.rotation,
                    out var direction, out var depth))
                    hand.position += direction * (depth + Gap);
            }
        }

        /// <summary>
        /// A hand that is stuck far behind the real one lets go, as soon as nothing is between your head and the real hand.
        /// If it is very far away it lets go in any case and waits in front of the wall.
        /// </summary>
        public static void LetGoWhenFar(TrackedHand hand, Vector3 head)
        {
            float gap = (hand.realPosition - hand.position).magnitude;
            if (gap < MovementFeel.LetGoDistance)
                return;
            var way = hand.realPosition - head;
            float length = Mathf.Max(way.magnitude, .01f);
            var direction = way / length;
            bool blocked = Cast(head, direction, length - Radius, out var wall);
            if (blocked && gap < MovementFeel.LetGoDistance * 1.35f)
                return;
            hand.position = blocked ? head + direction * Mathf.Max(0, wall.distance - .01f) : hand.realPosition;
            hand.touch = false;
        }

        static bool Cast(Vector3 from, Vector3 direction, float length, out RaycastHit hit) =>
            Physics.SphereCast(from, Radius, direction, out hit, length, GameConstants.HandMask, QueryTriggerInteraction.Ignore);
    }
}
