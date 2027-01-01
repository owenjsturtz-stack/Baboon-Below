using UnityEngine;

namespace BB
{
    /// <summary>
    /// Hands that were not there a moment ago: when the game starts, after a jump to another place, or when the headset finds a lost
    /// controller again. Such a hand may lift the body up to where it can stand, but that is not a push and must not throw anybody into the air.
    /// </summary>
    public sealed partial class PlayerMovement
    {
        const float SettleTime = .30f;
        const float SettleSpeed = 2.6f;
        const float FastestPush = 16;
        float settleUntil = -9;

        bool Settling => Time.time < settleUntil;

        void Settle()
        {
            ForgetSpeed();
            settleUntil = Time.time + SettleTime;
        }

        /// <summary>A hand that the headset has not found yet hangs next to the body and touches nothing.</summary>
        bool IsMissing(TrackedHand hand)
        {
            if ((hand.index == 0 ? ControllerInput.Left : ControllerInput.Right).found)
                return false;
            hand.touch = hand.wasTouching = hand.climb = false;
            hand.realPosition = hand.position = Chest;
            return true;
        }

        /// <summary>Puts a hand where it really is now and forgets where it was before.</summary>
        void PlaceAnew(TrackedHand hand)
        {
            hand.touch = hand.wasTouching = hand.climb = false;
            hand.realPosition = hand.position = Reach(hand);
            if (Physics.CheckSphere(hand.position, HandR, GameConstants.HandMask))
                hand.position = Chest;
            Settle();
        }
    }
}
