using UnityEngine;

namespace BB
{
    /// <summary>How the king moves his body, and what happens when he is beaten.</summary>
    public sealed partial class MandrillKingBoss     {
        protected override void Shared(float deltaTime)
        {
            headP.weak = state == EnemyState.Stun || state == EnemyState.Recover && (step == 1 || step == 2);
            if (state == EnemyState.Act)
            {
                if (step == 1)
                {
                    for (int i = 0; i <= phase2; i++)
                    {
                        if (Once(.12f + i * .55f, deltaTime))
                        {
                            Quake(aimPoint, 2.8f, new Color(1, .75f, .3f));
                            struck = false;
                            Near01(aimPoint, 2.2f, 1.2f, 5);
                        }
                    }
                }
                else if (step == 2)
                {
                    float progress = Mathf.Clamp01(StateTime / LeapT);
                    position = Vector3.Lerp(from, aimPoint, progress);
                    airTime = Mathf.Sin(progress * Mathf.PI) * 2.0f;
                }
                else if (step == 5)
                {
                    if (Once(.09f, deltaTime))
                    {
                        var center = position + Forward * 1.9f + Vector3.up * 1.1f;
                        SoundPlayer.Play("clap", center, 1);
                        VisualEffects.Shock(center, 2.4f, new Color(1, .9f, .5f), .3f, .2f);
                        VisualEffects.Ball(center, 1.3f, new Color(1, .85f, .4f), .25f);
                        var localPlayer = Player.LocalPlayer;
                        if (localPlayer != null && !localPlayer.down)
                        {
                            var vector = (localPlayer.head - position).Flat();
                            if (vector.magnitude < 4.3f && Vector3.Angle(vector, Forward) < 52)
                                localPlayer.Hurt(type.damage * dmgMul * 1.15f, position, 7, this);
                        }
                    }
                }
            }

            if (!(state == EnemyState.Act && step == 2))
                airTime = Mathf.MoveTowards(airTime, 0, deltaTime * 9);
            if (state == EnemyState.Wind && step == 5 && Once(WindupTime - .27f, deltaTime))
            {
                VisualEffects.Emit(VisualEffects.T.Star, rightHand, Vector3.zero, 1.1f, .25f, new Color(1, .95f, .6f));
                VisualEffects.Emit(VisualEffects.T.Star, leftHand, Vector3.zero, 1.1f, .25f, new Color(1, .95f, .6f));
                SoundPlayer.Play("tick", Center, 1, 1.4f);
            }

            if (state == EnemyState.Wind && step == 7)
            {
                beatT -= deltaTime;
                if (beatT < 0)
                {
                    beatT = .17f;
                    SoundPlayer.Play("palm", Center, .9f, .6f);
                }
            }
        }

        protected override void Anim(float deltaTime) => Pose(deltaTime);
        void Pose(float deltaTime)
        {
            if (baboon == null)
                return;
            var rotation = Quaternion.Euler(0, yaw, 0);
            Vector3 W(float x, float y, float z) => position + Vector3.up * airTime + rotation * new Vector3(x, y, z) * Size;
            handPh += deltaTime * Mathf.Clamp(move, 0, 5) * 1.5f;
            float sine = Mathf.Sin(handPh * 2);
            float amount = Mathf.Clamp01(move / 1.4f);
            float br = Mathf.Sin(Time.time * 2);
            var h = W(0, .74f + br * .012f + Mathf.Abs(sine) * .05f * amount, .08f * amount);
            var local = W(-.33f, .07f + Mathf.Max(0, sine) * .20f * amount, .30f - sine * .22f * amount);
            var r = W(.33f, .07f + Mathf.Max(0, -sine) * .20f * amount, .30f + sine * .22f * amount);
            float px = 6;
            float pz = 0;
            float speed = 13;
            var fing = new Vector4(.8f, .85f, .85f, 0);
            Quaternion lr = rotation * Quaternion.Euler(38, 0, 0);
            Quaternion rr = lr;
            if (state == EnemyState.Spawn)
            {
                if (StateTime > .8f && StateTime < 2.6f)
                {
                    local = W(-.55f, .85f, .1f);
                    r = W(.55f, .85f, .1f);
                    px = -24;
                    h = W(0, .88f, 0);
                }
            }
            else if (state == EnemyState.Wind)
            {
                float progress = Helpers.Smooth(0, WindupTime * .6f, StateTime);
                if (step == 1)
                {
                    h = W(0, .74f + .16f * progress, -.05f * progress);
                    local = Vector3.Lerp(local, W(-.20f, 1.28f, .10f), progress);
                    r = Vector3.Lerp(r, W(.20f, 1.28f, .10f), progress);
                    px = -18 * progress;
                }
                else if (step == 2)
                {
                    h = W(0, .74f - .26f * progress, 0);
                    px = 16 * progress;
                    local = W(-.36f, .06f, .12f);
                    r = W(.36f, .06f, .12f);
                }
                else if (step == 3 || step == 4)
                {
                    r = Vector3.Lerp(r, W(.42f, 1.02f, -.18f), progress);
                    px = -8 * progress;
                }
                else if (step == 5)
                {
                    local = Vector3.Lerp(local, W(-.78f, .55f, .15f), progress);
                    r = Vector3.Lerp(r, W(.78f, .55f, .15f), progress);
                    px = -10 * progress;
                    h = W(0, .80f, 0);
                }
                else
                {
                    h = W(0, .84f, 0);
                    px = -16;
                    if (step == 7)
                    {
                        float c = Mathf.Sin(StateTime * 18);
                        local = W(-.10f - .10f * Mathf.Max(0, c), .47f, .20f + .12f * Mathf.Max(0, c));
                        r = W(.10f + .10f * Mathf.Max(0, -c), .47f, .20f + .12f * Mathf.Max(0, -c));
                        speed = 30;
                    }
                    else
                    {
                        local = W(-.6f, .8f, .1f);
                        r = W(.6f, .8f, .1f);
                        px = -26 + Mathf.Sin(StateTime * 40) * 2;
                    }
                }
            }
            else if (state == EnemyState.Act)
            {
                speed = 30;
                if (step == 1)
                {
                    float repeat = Mathf.Repeat(StateTime, .55f);
                    bool up = StateTime > .3f && repeat > .26f && repeat < .5f && StateTime < phase2 * .55f;
                    if (up)
                    {
                        local = W(-.2f, 1.2f, .1f);
                        r = W(.2f, 1.2f, .1f);
                    }
                    else
                    {
                        local = aimPoint + rotation * Vector3.left * .3f + Vector3.up * .15f;
                        r = aimPoint + rotation * Vector3.right * .3f + Vector3.up * .15f;
                        px = 26;
                        h = W(0, .62f, .16f);
                    }
                }
                else if (step == 2)
                {
                    float progress = StateTime / LeapT;
                    local = W(-.5f, .7f + .35f * (1 - progress), .15f);
                    r = W(.5f, .7f + .35f * (1 - progress), .15f);
                    px = Mathf.Lerp(-25, 30, progress);
                }
                else if (step == 3)
                {
                    bool rt = Mathf.Repeat(StateTime, .56f) < .28f;
                    r = rt ? W(.2f, .7f, .72f) : W(.42f, 1.0f, -.1f);
                    local = rt ? W(-.42f, 1.0f, -.1f) : W(-.2f, .7f, .72f);
                }
                else if (step == 4)
                {
                    r = W(-.1f, .5f, .75f);
                    px = 14;
                }
                else if (step == 5)
                {
                    local = W(-.035f, .5f, .62f);
                    r = W(.035f, .5f, .62f);
                    px = 12;
                }
            }
            else if (state == EnemyState.Recover)
            {
                if (step == 1 || step == 2)
                {
                    float progress = Helpers.Smooth(1.1f, 1.5f, StateTime);
                    h = W(0, .56f + .18f * progress, .12f);
                    px = 24 * (1 - progress);
                    local = W(-.34f, .06f, .34f);
                    r = W(.34f, .06f, .34f);
                }
            }
            else if (state == EnemyState.Stun)
            {
                h = W(Mathf.Sin(StateTime * 4) * .06f, .52f, .10f);
                px = 20 + Mathf.Sin(StateTime * 5) * 8;
                pz = Mathf.Sin(StateTime * 4) * 14;
                local = W(-.38f, .06f, .26f);
                r = W(.38f, .06f, .26f);
            }

            hipPosition = Vector3.Lerp(hipPosition, h, deltaTime >= 1 ? 1 : Helpers.Damp(16, deltaTime));
            if (state == EnemyState.Act && step == 2)
                hipPosition = h;
            leftHand = Vector3.Lerp(leftHand, local, deltaTime >= 1 ? 1 : Helpers.Damp(speed, deltaTime));
            rightHand = Vector3.Lerp(rightHand, r, deltaTime >= 1 ? 1 : Helpers.Damp(speed, deltaTime));
            var lk = Target != null && state != EnemyState.Stun ? Target.head - hipPosition : rotation * Vector3.forward;
            float clamp = Mathf.Clamp(Mathf.DeltaAngle(yaw, Helpers.YawOf(lk)), -50, 50);
            float lx = Mathf.Clamp(-Mathf.Atan2(lk.y, lk.Flat().magnitude) * Mathf.Rad2Deg, -20, 42);
            baboon.Pose(hipPosition, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(px * .5f + lx * .6f, clamp, pz), leftHand, lr,
                rightHand, rr, fing, fing, Mathf.Min(deltaTime, .05f));
        }

        protected override void Died(HitInfo hit)
        {
            base.Died(hit);
            if (baboon != null)
            {
                GameManager.Instance.StartCoroutine(Fade(baboon));
                baboon = null;
            }
        }

        static System.Collections.IEnumerator Fade(BaboonModel baboonModel)
        {
            float t = 0;
            SoundPlayer.Play("roar_king", baboonModel.head.position, .9f, .7f);
            while (t < 2.6f && baboonModel.root)
            {
                t += Time.deltaTime;
                baboonModel.root.position += Vector3.down * Time.deltaTime * .22f;
                baboonModel.root.Rotate(18 * Time.deltaTime, 0, 0);
                baboonModel.material.SetFloat(ShaderIds.Dis, t / 2.5f);
                baboonModel.material.SetColor(ShaderIds.DisCol, new Color(1, .8f, .3f));
                if (Helpers.Chance(.5f))
                    VisualEffects.Emit(VisualEffects.T.Glow, baboonModel.head.position + Random.insideUnitSphere, Vector3.up * 1.5f, .3f,
                        .9f, new Color(1, .8f, .3f));
                yield return null;
            }

            if (baboonModel.root)
                baboonModel.Destroy();
        }

        protected override void Gone()
        {
            if (baboon != null)
            {
                baboon.Destroy();
                baboon = null;
            }
        }
    }
}
