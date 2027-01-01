using UnityEngine;

namespace BB
{
    /// <summary>Touching a monster too softly: a dull knock and no damage, so that you feel you have to swing.</summary>
    public sealed partial class WeaponHand
    {
        const float SlowestTap = .5f;
        const float TimeBetweenTaps = .55f;
        const float TimeBetweenLooks = .06f;
        float nextTap;

        void Tap(Vector4[] balls, float speed)
        {
            if (speed < SlowestTap || Time.time < nextTap)
                return;
            nextTap = Time.time + TimeBetweenLooks;
            foreach (var enemy in Enemy.All)
            {
                if (enemy.dead || !enemy.Hittable || cooldowns.TryGetValue(enemy.id, out var ready) && Time.time < ready)
                    continue;
                float near = enemy.Bound + 1.2f;
                if ((enemy.Center - hand.position).sqrMagnitude > near * near)
                    continue;
                for (int i = 0; i < dots; i++)
                {
                    if (enemy.Touch(hitPoints[i], balls[i].w, out var place) == null)
                        continue;
                    nextTap = Time.time + TimeBetweenTaps;
                    SoundPlayer.Play("palm", place, .35f, .62f);
                    ControllerInput.Buzz(index, .16f, .03f);
                    return;
                }
            }
        }
    }
}
