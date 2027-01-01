using UnityEngine;

namespace BB
{
    /// <summary>How much a swing counts. A tap does nothing, a real swing counts fully, and a big one hits hard. Change the numbers here to change how strong your arms feel.</summary>
    public static class SwingPower
    {
        /// <summary>Meters per second. From here a swing is a heavy one: it stops attacks and can make a monster dizzy.</summary>
        public const float HeavySpeed = 3.5f;
        /// <summary>Swinging faster than this does not hit harder.</summary>
        public const float FastestSpeed = 6.5f;
        /// <summary>A hand that hardly moves can not hit harder than this, even when you run very fast.</summary>
        public const float RestingHandLimit = 2.2f;
        const float SlowestSpeed = 1.5f;
        const float SlowestDamage = .35f;
        const float HeavyDamage = 1;
        const float FastestDamage = 1.6f;

        public static bool IsHeavy(float speed) => speed >= HeavySpeed;

        /// <summary>By how much the damage of a weapon is multiplied at this speed.</summary>
        public static float Damage(float speed) => speed < HeavySpeed
            ? Mathf.Lerp(SlowestDamage, HeavyDamage, Mathf.InverseLerp(SlowestSpeed, HeavySpeed, speed))
            : Mathf.Lerp(HeavyDamage, FastestDamage, Mathf.InverseLerp(HeavySpeed, FastestSpeed, speed));

        /// <summary>One word for a swing, for the sign in the Baboon School.</summary>
        public static string Word(float speed) => speed < HeavySpeed ? "TOO SOFT" : speed < 5 ? "GOOD SWING" : speed < FastestSpeed
            ? "STRONG SWING!" : "HUGE SWING!";

        /// <summary>The speed that counts for a hit: your hand or the tip of the weapon, but running alone is no swing.</summary>
        public static float Speed(float handSpeed, float tipSpeed)
        {
            float speed = Mathf.Max(handSpeed, tipSpeed * .8f);
            return handSpeed < 1 ? Mathf.Min(speed, RestingHandLimit) : speed;
        }
    }
}
