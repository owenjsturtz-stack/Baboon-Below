using UnityEngine;

namespace BB
{
    /// <summary>Remembers the last good place to stand, and brings you back there when you fall out of the world.</summary>
    public sealed partial class PlayerMovement
    {
        public Vector3 safe;
        float sinceSafe, lostFor;

        /// <summary>People who run on their hands hardly ever touch the floor with their feet, so the floor below them counts too.</summary>
        void RememberSafePlace(float deltaTime, bool climbing)
        {
            sinceSafe += deltaTime;
            if (sinceSafe < .1f)
                return;
            Vector3 place;
            if (grounded)
            {
                if (groundTime < .1f || floorNormal.y < .9f)
                    return;
                place = Feet;
            }
            else
            {
                if (climbing || !Physics.Raycast(head, Vector3.down, out var floor, 3, 1 << GameConstants.World, QueryTriggerInteraction.Ignore)
                    || floor.normal.y < .9f)
                    return;
                place = floor.point;
            }

            if (World.NearPit(place, .9f) || World.Lost(head))
                return;
            sinceSafe = 0;
            safe = place;
        }

        /// <summary>Never leaves anybody stuck behind a wall or below the floor.</summary>
        void ComeBackWhenLost(float deltaTime)
        {
            bool broken = float.IsNaN(head.x + head.y + head.z);
            lostFor = broken || World.Lost(head) && !TestSettings.onTestFloor ? lostFor + deltaTime : 0;
            if (lostFor <= .5f && head.y >= -20)
                return;
            lostFor = 0;
            if (GameManager.testing)
                TestSettings.Back(head, safe);
            if (broken)
            {
                root.position = safe;
                head = safe + Vector3.up;
                velocity = Vector3.zero;
            }

            Teleport(safe, Yaw);
            HUD.Fade(.2f);
        }
    }
}
