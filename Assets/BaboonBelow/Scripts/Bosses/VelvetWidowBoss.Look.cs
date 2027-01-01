using UnityEngine;

namespace BB
{
    /// <summary>How the Velvet Widow moves her legs and shows her attacks.</summary>
    public sealed partial class VelvetWidowBoss     {
        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Wind)
            {
                if (step == 1)
                    VisualEffects.Warn(aimPoint, .8f, new Color(1, .4f, .6f), WindupTime + .1f);
                else if (step == 5)
                    VisualEffects.Warn(position, 2.7f * scale, new Color(1, .4f, .6f), WindupTime);
                else if (step == 4 || step == 6)
                    SoundPlayer.Play("roar_worm", position, .9f, 1.5f);
                SoundPlayer.Play("skitter", position, .9f, .6f);
                if (step == 3)
                    SoundPlayer.Play("spider", position, 1, .6f);
            }

            if (state == EnemyState.Act)
            {
                if (step == 3)
                {
                    from = position;
                    yaw = Helpers.YawOf(aimPoint - position);
                    SoundPlayer.Play("swing_heavy", position, 1, .5f);
                    VisualEffects.Warn(aimPoint, 2.0f * scale, new Color(1, .4f, .6f), .8f);
                }
                else if (step == 5)
                {
                    SoundPlayer.Play("swing_heavy", position, 1, .7f);
                }
                else if (step == 2)
                {
                    SoundPlayer.Play("spore_shoot", head.Position, 1, .8f);
                }
            }

            if (state == EnemyState.Stun)
            {
                SoundPlayer.Play("roar_worm", position, 1, 1.7f);
                Quake(position, 2.6f, type.color);
                GameMenus.Toast("SHE IS DOWN!", "Hit her soft body", 2.4f, type.color);
            }
        }

        protected override void Shared(float deltaTime)
        {
            bool st = state == EnemyState.Stun;
            belly.weak = head.weak = st;
            belly.damageFactor = st ? 1.35f : .75f;
            head.damageFactor = st ? 1.4f : 1.15f;
            if (state == EnemyState.Spawn)
            {
                drop = Mathf.Max(0, 7 * (1 - Mathf.Pow(Mathf.Clamp01(StateTime / 1.1f), 2)));
                if (Once(1.1f, deltaTime))
                    Quake(position, 3, type.color);
            }
            else
            {
                drop = 0;
            }

            if (state == EnemyState.Act && step == 1 && Once(.13f, deltaTime))
            {
                VisualEffects.Shock(aimPoint, .9f, new Color(1, .6f, .8f), .3f, .5f);
                VisualEffects.Chunks("rock_c", AssetLoader.Char("Props"), aimPoint, 4, 3, .3f);
                SoundPlayer.Play("spikes", aimPoint, .9f, .8f);
                struck = false;
                Near01(aimPoint, .78f, 1, 3);
            }

            if (state == EnemyState.Act && step == 5 && StateTime > .12f && StateTime < .5f)
            {
                var feet = PlayerMovement.Instance.Feet;
                var vector = (feet - position).Flat();
                if (Vector3.Dot(vector.normalized, Forward) > -.35f && vector.magnitude > .5f)
                    Near01(position, 2.55f * scale, 1.05f, 7);
            }

            if (state == EnemyState.Act && step == 3)
            {
                float progress = Mathf.Clamp01(StateTime / .78f);
                position = Vector3.Lerp(from, aimPoint, Helpers.Smooth(0, 1, progress));
                bodyHeight = Mathf.Sin(progress * Mathf.PI) * 2.3f;
                if (Once(.76f, deltaTime))
                {
                    Quake(position, 2.8f, new Color(1, .6f, .9f));
                    struck = false;
                    Near01(position, 1.6f * scale, 1.2f, 6);
                }
            }
            else
            {
                bodyHeight = Mathf.MoveTowards(bodyHeight, 0, deltaTime * 8);
            }

            for (int i = fall.Count - 1; i >= 0; i--)
            {
                var(point, at) = fall[i];
                float left = at - Time.time;
                if (left < .30f && left > 0)
                    VisualEffects.Emit(VisualEffects.T.Glow, point + Vector3.up * left * 14, Vector3.down * 9, .30f, .15f,
                        new Color(1, .6f, 1));
                if (left > 0)
                    continue;
                fall.RemoveAt(i);
                VisualEffects.Chunks("p_shard", AssetLoader.Char("Items"), point + Vector3.up * .2f, 7, 3.5f, 1.2f);
                VisualEffects.Shock(point, .9f, new Color(1, .6f, 1), .3f, .7f);
                SoundPlayer.Play("ice_hit", point, .8f, .8f);
                var localPlayer = Player.LocalPlayer;
                if (localPlayer != null && !localPlayer.down && (PlayerMovement.Instance.Feet - point).Flat().magnitude < .8f
                    && PlayerMovement.Instance.Feet.y - point.y < 1.4f)
                    localPlayer.Hurt(type.damage * dmgMul * .8f, point, 2, this);
            }
        }

        protected override void Anim(float deltaTime)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            float sine = Mathf.Sin(Time.time * 1.8f);
            bool st = state == EnemyState.Stun;
            bool air = bodyHeight > .15f || drop > .2f;
            low = Mathf.MoveTowards(low, st ? 1 : 0, deltaTime * (st ? 4 : 1.6f));
            float crouch = state == EnemyState.Wind && step == 3 ? Helpers.Smooth(0, WindupTime * .8f, StateTime) : 0;
            float bx = 0;
            if (state == EnemyState.Wind && (step == 1 || step == 5))
                bx = -14 * Helpers.Smooth(0, WindupTime * .6f, StateTime);
            else if (state == EnemyState.Act && step == 1)
                bx = 10;
            else if (state == EnemyState.Wind && (step == 4 || step == 6))
                bx = -20 * Helpers.Smooth(0, .4f, StateTime);
            if (state == EnemyState.Act && step == 2)
                bx = 8;
            FindBone("Body").Move(new Vector3(0, -.62f * low - .45f * crouch + sine * .03f, 0));
            FindBone("Body").Rotate(bx + 6 * low, state == EnemyState.Act && step == 5
                ? Mathf.Lerp(50, -50, Helpers.Smooth(.08f, .5f, StateTime)) : 0, st ? Mathf.Sin(StateTime * 3) * 4 : 0);
            FindBone("Abdomen").Rotate(-8 * crouch + sine * 2.5f + (state == EnemyState.Wind && step == 4 ? Mathf.Sin(StateTime * 30) * 5
                : 0), Mathf.Sin(phase * 3) * 3, 0);
            var hd = Target != null ? Quaternion.Inverse(rotation) * (Target.head - (position + Vector3.up * 1.35f * scale))
                : Vector3.forward;
            headY = Mathf.Lerp(headY, Mathf.Clamp(Helpers.YawOf(hd), -45, 45), Helpers.Damp(5, deltaTime));
            FindBone("Head").Rotate(-bx + Mathf.Clamp(-hd.y * 14, -10, 24), headY, st ? Mathf.Sin(StateTime * 9) * 12 : 0);
            float fg = (state == EnemyState.Wind ? 26 : 8) + sine * 5;
            FindBone("Fang_L").Rotate(-fg, 0, -fg * .4f);
            FindBone("Fang_R").Rotate(-fg, 0, fg * .4f);
            bool stepA = false;
            bool stepB = false;
            for (int i = 0; i < 8; i++)
            {
                if (legs[i].stepTime < 1)
                {
                    if ((legs[i].rowNumber + (legs[i].left ? 0 : 1)) % 2 == 0)
                        stepA = true;
                    else
                        stepB = true;
                }
            }

            for (int i = 0; i < 8; i++)
            {
                var leg = legs[i];
                bool A = (leg.rowNumber + (leg.left ? 0 : 1)) % 2 == 0;
                var want = position + rotation * (leg.rest * (scale * (1 + .10f * low))) + velocity.Flat() * .20f;
                want.y = 0;
                if (!init)
                    leg.footPosition = want;
                if (air)
                {
                    leg.footPosition = Vector3.Lerp(leg.footPosition, position + VisOff + rotation * (leg.rest * (scale * .82f)),
                        Helpers.Damp(16, deltaTime));
                    leg.stepTime = 1;
                }
                else if (leg.stepTime >= 1)
                {
                    if (leg.footPosition.y > .02f)
                        leg.footPosition.y = Mathf.MoveTowards(leg.footPosition.y, 0, deltaTime * 12);
                    if ((leg.footPosition - want).Flat().magnitude > .48f * scale && !(A ? stepB : stepA))
                    {
                        leg.from = leg.footPosition;
                        leg.footTarget = want + (want - leg.footPosition).Flat() * .25f;
                        leg.stepTime = 0;
                    }
                }

                if (leg.stepTime < 1)
                {
                    leg.stepTime = Mathf.Min(1, leg.stepTime + deltaTime / .16f);
                    leg.footPosition = Vector3.Lerp(leg.from, leg.footTarget, leg.stepTime)
                        + Vector3.up * Mathf.Sin(leg.stepTime * Mathf.PI) * .34f * scale;
                    if (leg.stepTime >= 1 && Helpers.Chance(.35f))
                        SoundPlayer.Play("skitter", leg.footPosition, .18f, .7f);
                }

                var g = leg.footPosition;
                if (leg.broken)
                {
                    g = position + rotation * (leg.rest * (scale * .55f)) + Vector3.up * (.75f + .06f * Mathf.Sin(Time.time * 9 + i))
                        * scale;
                }
                else if (leg.rowNumber == 0 && state == EnemyState.Wind && step == 1)
                {
                    bool mine = leg.left == (stabs % 2 == 0);
                    if (mine)
                        g = Vector3.Lerp(g, position + rotation * new Vector3(leg.left ? -.5f : .5f, 2.7f, 1.5f) * scale,
                            Helpers.Smooth(0, WindupTime * .6f, StateTime));
                }
                else if (leg.rowNumber == 0 && state == EnemyState.Act && step == 1)
                {
                    bool mine = leg.left == (stabs % 2 == 0);
                    if (mine)
                        g = Vector3.Lerp(position + rotation * new Vector3(leg.left ? -.5f : .5f, 2.7f, 1.5f) * scale, aimPoint,
                            Helpers.Smooth(0, .13f, StateTime));
                }
                else if (leg.rowNumber == 0 && state == EnemyState.Wind && step == 5)
                {
                    g = Vector3.Lerp(g, position + rotation * new Vector3(leg.left ? .6f : 2.2f, 1.0f, leg.left ? 2.0f : .5f) * scale,
                        Helpers.Smooth(0, WindupTime * .6f, StateTime));
                }
                else if (leg.rowNumber == 0 && state == EnemyState.Act && step == 5)
                {
                    float angle = Mathf.Lerp(95, -95, Helpers.Smooth(.08f, .5f, StateTime)) + (leg.left ? -28 : 0);
                    g = position + rotation * Quaternion.Euler(0, angle, 0) * new Vector3(0, .5f, 2.4f) * scale;
                }
                else if (leg.rowNumber == 0 && state == EnemyState.Wind && (step == 4 || step == 6))
                {
                    g = Vector3.Lerp(g, position + rotation * new Vector3(leg.left ? -1.5f : 1.5f, 2.6f, 1.3f) * scale,
                        Helpers.Smooth(0, .4f, StateTime));
                }

                Reach(leg.upperBone, leg.lowerBone, leg.restToe, g, Vector3.up + rotation * new Vector3(leg.left ? -.45f : .45f, 0, 0));
            }

            init = true;
            material.SetColor(ShaderIds.Glow,
                Color.white * (st ? 1.7f + Mathf.Sin(Time.time * 10) * .6f : state == EnemyState.Wind ? 1.35f : 1));
        }

        protected override Color Extra(Color color) => state == EnemyState.Stun
            ? Color.Lerp(color, new Color(1, .7f, 1, .25f), .5f + .5f * Mathf.Sin(Time.time * 8)) : color;
        protected override string DieSound => "roar_worm";
    }
}
