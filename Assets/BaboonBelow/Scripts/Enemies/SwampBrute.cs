using UnityEngine;

namespace BB
{
    /// <summary>Swamp Brute. Slow and very strong. Pounds the floor, swipes with his long arms and gets angry near the end.</summary>
    public sealed class SwampBrute : Enemy
    {
        protected override MonsterHitShape Claw => step == 0 ? null : Shape; // his pound hits everybody inside the ring on the floor

        bool angry;
        float stepT;
        float WindupTime => (step == 1 ? .72f : 1.0f) / SpeedFactor / (angry ? 1.25f : 1);
        public override bool ParryOpen => step == 1
            && (state == EnemyState.Wind && StateTime > WindupTime - .24f || state == EnemyState.Act && StateTime < .10f);
        protected override string DieSound => "growl";

        protected override void Setup()
        {
            Ball("Head", new Vector3(0, 1.32f, .20f), .24f, 1.3f);
            Ball("Chest", new Vector3(0, 1.05f, -.05f), .36f);
            Ball("Body", new Vector3(0, .66f, 0), .32f, 1.1f);
            Ball("LoArm_L", new Vector3(-.60f, .45f, .10f), .17f, .7f);
            Ball("LoArm_R", new Vector3(.60f, .45f, .10f), .17f, .7f);
        }

        protected override void Think(float deltaTime)
        {
            if (SpawnThink() || StunThink() || RockThink())
                return;
            var player = Target;
            if (player == null)
                return;
            if (!angry && Hp01 < .4f)
            {
                angry = true;
                MultiplayerManager.SendToAll(Tell(1));
            }

            if (state == EnemyState.Move)
            {
                float radius = Dist;
                if (radius > 1.5f * scale)
                {
                    if (Chase(type.speed * SpeedFactor * (angry ? 1.7f : radius > 5 ? 1.35f : 1), deltaTime))
                        return;
                }
                else
                {
                    Face(DirectionTo(player), deltaTime);
                }

                if (radius < 1.95f * scale && player.Feet.y - position.y < 1.3f && Vector3.Angle(Forward, DirectionTo(player)) < 50
                    && MayAttack())
                    SetState(EnemyState.Wind, Helpers.Chance(.5f) ? 1 : 0, position + Forward * 1.15f * scale);
            }
            else if (state == EnemyState.Wind)
            {
                if (StateTime < WindupTime * .7f)
                {
                    Face(DirectionTo(player), deltaTime, .7f);
                    aimPoint = position + Forward * Mathf.Clamp(Dist, .9f, 1.5f) * scale;
                }

                if (StateTime > WindupTime)
                    SetState(EnemyState.Act, step, aimPoint);
            }
            else if (state == EnemyState.Act)
            {
                if (step == 0 && StateTime > .13f && !hit)
                {
                    hit = true;
                    if (DungeonRun.floor >= 3 || elite != EliteKind.None)
                        Projectile.Fire(ProjectileKind.Wave, new Vector3(aimPoint.x, .02f, aimPoint.z), new Vector3(5.6f, 0, 0),
                            type.damage * dmgMul * .6f, 0, 62, 0, -1);
                }

                if (StateTime > .42f)
                    SetState(EnemyState.Recover, step, aimPoint);
            }
            else if (StateTime > (step == 0 ? 1.15f : .7f) / (angry ? 1.3f : 1))
            {
                cool = Helpers.RandomBetween(.5f, 1.4f) / (angry ? 1.6f : 1);
                SetState(EnemyState.Move);
            }
        }

        bool hit;
        public override void OnMessage(int code, MessageBuffer message)
        {
            angry = true;
            SoundPlayer.Play("growl", Center, 1, 1.15f);
            VisualEffects.Burst(VisualEffects.T.Smoke, Center + Vector3.up * .6f, 8, 1.5f, .3f, .7f, new Color(1, .5f, .4f, .5f));
        }

        protected override void Enter()
        {
            base.Enter();
            hit = false;
            if (state == EnemyState.Wind)
            {
                SoundPlayer.Play("growl", Center, .7f);
                if (step == 0)
                    VisualEffects.Warn(aimPoint, 1.25f * scale, new Color(1, .45f, .2f), WindupTime + .1f);
            }

            if (state == EnemyState.Act && step == 1)
                SoundPlayer.Play("swing_heavy", Center, .9f, .75f);
        }

        protected override void Shared(float deltaTime)
        {
            if (state == EnemyState.Wind && Once(WindupTime - .25f, deltaTime))
                Glint("Head", new Vector3(0, .3f, .2f));
            if (state == EnemyState.Act && step == 0 && Once(.13f, deltaTime))
            {
                VisualEffects.Shock(aimPoint, 1.5f * scale, new Color(.8f, .9f, .4f), .35f, .6f);
                VisualEffects.Dust(aimPoint, 10, 1.2f, new Color(.5f, .5f, .35f, .5f));
                VisualEffects.Chunks("rock_c", AssetLoader.Char("Props"), aimPoint + Vector3.up * .1f, 5, 3, .4f);
                SoundPlayer.Play("stomp", aimPoint, .9f);
                struck = false;
                Bite(aimPoint + Vector3.up * .15f, 1.0f * scale, 1.15f, 5);
            }

            if (state == EnemyState.Act && step == 1 && StateTime > .05f && StateTime < .30f)
            {
                if (!Bite(FindBone("LoArm_R").transform.TransformPoint(Vector3.zero) + Forward * .3f * scale, .42f * scale, 1, 6))
                    Bite(position + Vector3.up * .5f + Forward * .8f * scale, .42f * scale, 1, 6);
            }

            if (move > .3f)
            {
                stepT -= deltaTime * (angry ? 1.6f : 1);
                if (stepT < 0)
                {
                    stepT = .55f;
                    SoundPlayer.Play("stomp", position, .28f, 1.5f);
                }
            }
        }

        protected override Color Extra(Color color) => angry
            ? Color.Lerp(color, new Color(1, .25f, .1f, .35f), .5f + .4f * Mathf.Sin(Time.time * 9)) : color;
        protected override void Anim(float deltaTime)
        {
            float width = Mathf.Sin(phase * 4.2f);
            float radius = Mathf.Clamp01(move / .8f);
            float sine = Mathf.Sin(Time.time * 1.9f + wobble);
            float al = -14 + width * 24 * radius;
            float ar = -14 - width * 24 * radius;
            float el = -14;
            float er = -14;
            float cx = 10 + sine * 2;
            float cy = width * 8 * radius;
            float jaw = 6 + sine * 4;
            float az = 0;
            float hx = 0;
            if (state == EnemyState.Wind && step == 0)
            {
                float progress = Helpers.Smooth(0, WindupTime * .65f, StateTime);
                al = ar = Mathf.Lerp(al, -172, progress);
                el = er = Mathf.Lerp(el, -18, progress);
                cx = Mathf.Lerp(cx, -16, progress);
                jaw = 26 * progress;
            }
            else if (state == EnemyState.Act && step == 0)
            {
                float progress = Helpers.Smooth(0, .13f, StateTime);
                al = ar = Mathf.Lerp(-172, -52, progress);
                el = er = Mathf.Lerp(-18, -6, progress);
                cx = Mathf.Lerp(-16, 46, progress);
                jaw = 30;
            }
            else if (state == EnemyState.Recover && step == 0)
            {
                float progress = Helpers.Smooth(.5f, 1.1f, StateTime);
                al = Mathf.Lerp(-52, al, progress);
                ar = Mathf.Lerp(-52, ar, progress);
                cx = Mathf.Lerp(46, cx, progress);
            }
            else if (state == EnemyState.Wind && step == 1)
            {
                float progress = Helpers.Smooth(0, WindupTime * .6f, StateTime);
                ar = Mathf.Lerp(ar, -70, progress);
                az = 62 * progress;
                er = Mathf.Lerp(er, -30, progress);
                cy = Mathf.Lerp(cy, 48, progress);
                jaw = 20 * progress;
            }
            else if (state == EnemyState.Act && step == 1)
            {
                float progress = Helpers.Smooth(0, .28f, StateTime);
                ar = -78;
                az = Mathf.Lerp(62, -18, progress);
                er = -8;
                cy = Mathf.Lerp(48, -56, progress);
                cx = 18;
                jaw = 30;
            }
            else if (state == EnemyState.Stun)
            {
                cx = 26 + Mathf.Sin(StateTime * 7) * 6;
                hx = Mathf.Sin(StateTime * 10) * 22;
                al = ar = 10;
                jaw = 24;
            }

            FindBone("Body").Move(new Vector3(0, Mathf.Abs(width) * .05f * radius, 0));
            FindBone("Body").Rotate(0, 0, width * 5 * radius);
            FindBone("Chest").Rotate(cx, cy, 0);
            FindBone("Head").Rotate(-cx * .6f, -cy * .7f + hx, sine * 3);
            FindBone("Jaw").Rotate(jaw);
            FindBone("UpArm_L").Rotate(al, 0, -4);
            FindBone("LoArm_L").Rotate(el);
            FindBone("UpArm_R").Rotate(ar, 0, 4 + az);
            FindBone("LoArm_R").Rotate(er);
            FindBone("UpLeg_L").Rotate(width * 30 * radius);
            FindBone("UpLeg_R").Rotate(-width * 30 * radius);
            FindBone("LoLeg_L").Rotate(Mathf.Max(0, -width) * 34 * radius);
            FindBone("LoLeg_R").Rotate(Mathf.Max(0, width) * 34 * radius);
        }
    }
}
