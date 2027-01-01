using UnityEngine;

namespace BB
{
    /// <summary>
    /// The numbers that decide how running on your hands feels. They are the same for every player, so nobody is faster.
    /// The game GILLA is the example: strong pushes, quick runs and long slides. Nobody publishes its real numbers,
    /// so the owner can try other ones in the owner menu ("RUNNING") until it feels the same.
    /// </summary>
    public static class MovementFeel
    {
        /// <summary>You fly off this much faster than your hand moved.</summary>
        public const float NormalPush = 1.3f;
        /// <summary>The fastest speed one push can give you, in metres per second.</summary>
        public const float NormalTopSpeed = 8f;
        /// <summary>How much the floor slows you down while you slide on your body. 0 is ice, 1 is rubber.</summary>
        public const float NormalFloorGrip = .6f;

        public static float Push = NormalPush, TopSpeed = NormalTopSpeed, FloorGrip = NormalFloorGrip;

        /// <summary>A push slower than this moves you only as long as your hand touches.</summary>
        public const float WeakestThrow = .4f;
        /// <summary>The speed of a throw is the average of this many seconds, so one shaky moment does not count.</summary>
        public const float AverageTime = .11f;
        /// <summary>How much of its way a touching hand slips along: hardly at all with one hand, a little with two.</summary>
        public const float SlipOneHand = .001f, SlipTwoHands = .03f;
        /// <summary>A hand that rests on a floor or wall and is taken away slower than this (metres per second) keeps holding on.</summary>
        public const float StickSpeed = .28f;
        /// <summary>A wall holds only a hand that moves at least this fast (metres per second).</summary>
        public const float WallNeedsSpeed = .8f;
        /// <summary>A hand that is stuck this far away from the real one lets go.</summary>
        public const float LetGoDistance = 1f;
        /// <summary>No real arm is longer than this. It only stops a controller that lost its tracking.</summary>
        public const float LongestReach = 1.5f;
        public const float Gravity = 9.8f, FastestFall = 16f;

        public static bool IsNormal =>
            Mathf.Approximately(Push, NormalPush) && Mathf.Approximately(TopSpeed, NormalTopSpeed)
            && Mathf.Approximately(FloorGrip, NormalFloorGrip);

        /// <summary>The owner may try other numbers. Everybody else always plays with the normal ones.</summary>
        public static void UseOwnerNumbers()
        {
            var data = SaveSystem.Data;
            float Pick(float own, float normal) => GameOwner.IsThisDevice && own > 0 ? own : normal;
            Push = Pick(data.ownerPush, NormalPush);
            TopSpeed = Pick(data.ownerTopSpeed, NormalTopSpeed);
            FloorGrip = Pick(data.ownerFloorGrip, NormalFloorGrip);
        }
    }
}
