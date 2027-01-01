using UnityEngine;

namespace BB
{
    /// <summary>Walls near a secret room sound hollow when a hand hits them. The rule is always true, so players can learn to listen for it.</summary>
    public static class HollowWalls
    {
        const float HearDistance = 2.8f;
        const float TimeBetween = .3f;
        static float nextAt;

        /// <summary>Plays the hollow sound instead of the normal one. False when there is only stone behind the wall.</summary>
        public static bool Knock(TrackedHand hand, float strength)
        {
            if (DungeonRun.phase != RunPhase.Dungeon || Mathf.Abs(hand.normal.y) > .5f)
                return false;
            var room = World.RoomAt(hand.position);
            if (room == null)
                return false;
            foreach (var breakable in room.breakables)
            {
                if (breakable.link == null || !breakable.link.secret || breakable.link.opened)
                    continue;
                if ((breakable.position - hand.position).Flat().sqrMagnitude > HearDistance * HearDistance)
                    continue;
                if (Time.time >= nextAt)
                    Hollow(hand, strength);
                return true;
            }

            return false;
        }

        static void Hollow(TrackedHand hand, float strength)
        {
            nextAt = Time.time + TimeBetween;
            SoundPlayer.Play("palm", hand.position, Mathf.Clamp(strength / 4, .35f, .9f), .55f);
            SoundPlayer.Play("hit_rock", hand.position, .22f, .6f);
            ControllerInput.Buzz(hand.index, .55f, .12f);
            VisualEffects.Dust(hand.position, 3, .25f, new Color(.55f, .5f, .45f, .4f));
        }
    }
}
