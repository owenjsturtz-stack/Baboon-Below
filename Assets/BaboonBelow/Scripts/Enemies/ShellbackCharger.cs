using UnityEngine;

namespace BB
{
    /// <summary>Armoured charger. The front shrugs off hits. Make it crash into a wall, then bonk its back.</summary>
    public sealed class ShellbackCharger : Enemy
    {
        BodyPart soft;
        float WindupTime => .95f / SpeedFactor;
        public override bool ParryOpen => false;
        public override Vector3 AimPoint => Center + Vector3.up * .1f;

        protected override void Setup()
        {
            Ball("Head", new Vector3(0, .27f, .42f), .22f, .30f);
            Ball("Body", new Vector3(0, .38f, .12f), .32f, .30f);
            soft = Ball("Body", new Vector3(0, .32f, -.32f), .27f, 1.5f, true, "back");
        }

        protected override void Think(float deltaTime)
        {
            if (SpawnThink() || StunThink() || RockThink())
                return;
            var player = Target;
            if (player == null)
                return;
            if (state == EnemyState.Move)
            {
                if (Chase(type.speed * SpeedFactor, deltaTime))
                    return;
                if (Dist < 8.5f && Dist > 1.2f && Vector3.Angle(Forward, DirectionTo(player)) < 25 && World.Sees(Center, player.Chest)
                    && player.Feet.y - position.y < 1 && MayAttack())
                    SetState(EnemyState.Wind);
                else if (Dist < 1.2f && MayAttack())
                    SetState(EnemyState.Wind);
            }
            else if (state == EnemyState.Wind)
            {
                if (StateTime < WindupTime * .8f)
                    Face(DirectionTo(player), deltaTime, 1.2f);
                if (StateTime > WindupTime)
                    SetState(EnemyState.Act, 0, Forward * 10);
            }
            else if (state == EnemyState.Act)
            {
                float s = Mathf.Min(8.2f, 3 + StateTime * 14) * SpeedFactor;
                bool hit = World.MoveFoe(ref position, Forward * s * deltaTime, radius * .9f, false, false);
                if (hit && StateTime > .12f)
                {
                    stunFor = 2.6f;
                    SetState(EnemyState.Stun, 1);
                }
                else if (StateTime > 1.5f)
                {
                    SetState(EnemyState.Recover);
                }
            }
            else if (StateTime > .9f)
            {
                cool = Helpers.RandomBetween(.8f, 1.8f);
                SetState(EnemyState.Move);
            }
        }

        public override void Apply(HitInfo hit, int from)
        {
            if (state == EnemyState.Act)
            {
                hit.stun = 0;
                hit.knock = 0;
            }

            base.Apply(hit, from);
        }

        protected override void Enter()
        {
            if (state == EnemyState.Stun && step == 1)
            {
                SoundPlayer.Play("slam", position, .8f);
                VisualEffects.Shock(position + Forward * radius, 1.6f, new Color(1, .9f, .6f), .3f, .3f);
                VisualEffects.Dust(position + Forward * radius, 8, 1, new Color(.55f, .5f, .45f, .5f));
                VisualEffects.Chunks("rock_c", AssetLoader.Char("Props"), position + Forward * .5f + Vector3.up * .5f, 5, 2.5f, .4f);
                squash = 1;
            }
            else
            {
                base.Enter();
            }

            if (state == EnemyState.Wind)
                SoundPlayer.Play("snort", position, .9f);
            if (state == EnemyState.Act)
                SoundPlayer.Play("charge", position, .9f);
        }

        protected override void Shared(float deltaTime)
        {
            soft.damageFactor = state == EnemyState.Stun ? 2 : 1.5f;
            if (state == EnemyState.Act)
            {
                Bite(position + Vector3.up * .35f * scale + Forward * .38f * scale, .36f * scale, 1, 5.5f);
                if (Helpers.Chance(deltaTime * 20))
                    VisualEffects.Dust(position - Forward * .4f, 1, .4f, new Color(.55f, .5f, .45f, .4f));
            }

            if (state == EnemyState.Wind)
            {
                if (Helpers.Chance(deltaTime * 14))
                    VisualEffects.Dust(position - Forward * .3f, 1, .5f, new Color(.55f, .5f, .45f, .4f));
                if (Once(WindupTime * .72f, deltaTime))
                    Glint("Head", new Vector3(0, .2f, .3f));
            }
        }

        protected override void Anim(float deltaTime)
        {
            bool ch = state == EnemyState.Act;
            float speed = ch ? 24 : 0;
            float width = ch ? Mathf.Sin(Time.time * speed) : Mathf.Sin(phase * 8);
            float radius = ch ? 1 : Mathf.Clamp01(move / .7f);
            float hx = Mathf.Sin(Time.time * 1.7f + wobble) * 5;
            float bx = 0;
            float fr = 0;
            if (state == EnemyState.Wind)
            {
                float down = Helpers.Smooth(0, WindupTime * .35f, StateTime);
                hx = Mathf.Lerp(hx, 31, down);
                bx = 9 * down;
                fr = Mathf.Max(0, Mathf.Sin(StateTime * 13)) * -55;
            }

            if (ch)
            {
                hx = 24;
                bx = 4;
            }

            if (state == EnemyState.Stun)
            {
                hx = -18 + Mathf.Sin(StateTime * 13) * 14;
                bx = -9;
            }

            FindBone("Head").Rotate(hx, state == EnemyState.Stun ? Mathf.Sin(StateTime * 9) * 22 : 0, 0);
            FindBone("Body").Rotate(bx, 0, width * 3 * radius);
            FindBone("Body").Move(Vector3.up * Mathf.Abs(width) * .03f * radius);
            FindBone("LegF_L").Rotate(width * 34 * radius);
            FindBone("LegF_R").Rotate(-width * 34 * radius + fr);
            FindBone("LegB_L").Rotate(-width * 34 * radius);
            FindBone("LegB_R").Rotate(width * 34 * radius);
        }
    }
}
