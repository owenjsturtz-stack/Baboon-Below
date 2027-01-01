using UnityEngine;

namespace BB
{
    /// <summary>Witch. Teleports around and sends chasing orbs you can bat straight back.</summary>
    public sealed class HexerWitch : Enemy
    {
        protected override string DieSound => "hex_port";

        float WindupTime => 1.0f / SpeedFactor;

        int shots;
        protected override Vector3 VisOff => Vector3.up * (.08f + Mathf.Sin(Time.time * 2 + wobble) * .05f);

        protected override void Setup()
        {
            Ball("Head", new Vector3(0, 1.02f, 0), .17f, 1.3f);
            Ball("Body", new Vector3(0, .72f, 0), .22f);
            Ball("Robe", new Vector3(0, .32f, 0), .24f);
        }

        protected override void Think(float deltaTime)
        {
            if (SpawnThink() || StunThink())
                return;
            var player = Target;
            if (player == null)
                return;
            if (state == EnemyState.Move)
            {
                Face(DirectionTo(player), deltaTime);
                Walk(Vector3.Cross(Vector3.up, DirectionTo(player).normalized) * Mathf.Sin(MultiplayerManager.Clock * .7f + wobble),
                    type.speed, deltaTime, false);
                bool see = World.Sees(Center + Vector3.up * .3f, player.Chest);
                if (Dist < 2.1f && StateTime > .5f || !see && StateTime > 1.6f || StateTime > 5.5f)
                {
                    var target = World.Spot(player.Feet, 4, 7.5f);
                    SetState(EnemyState.Hide, 0, target);
                }
                else if (see && Dist < 11 && MayAttack(false))
                {
                    SetState(EnemyState.Wind);
                }
            }
            else if (state == EnemyState.Hide)
            {
                if (StateTime > .55f)
                {
                    position = aimPoint;
                    yaw = Helpers.YawOf(DirectionTo(player));
                    SetState(EnemyState.Move);
                    cool = Mathf.Min(cool, .5f);
                }
            }
            else if (state == EnemyState.Wind)
            {
                Face(DirectionTo(player), deltaTime);
                if (StateTime > WindupTime)
                {
                    shots = 0;
                    SetState(EnemyState.Act);
                }
            }
            else if (state == EnemyState.Act)
            {
                Face(DirectionTo(player), deltaTime);
                int count = 3 + (elite != EliteKind.None ? 2 : 0);
                if (shots < count && StateTime > shots * .26f)
                {
                    var offset = position + Vector3.up * (1.45f * scale) + Quaternion.Euler(0, yaw,
                        0) * new Vector3((shots - (count - 1) * .5f) * .5f, 0, .2f);
                    Projectile.Fire(ProjectileKind.Orb, offset,
                        ((player.Chest - offset).normalized + Vector3.up * .25f + Quaternion.Euler(0, yaw,
                        0) * Vector3.right * (shots - (count - 1) * .5f) * .4f).normalized * 4.4f, type.damage * dmgMul, 0, 0, 0, -1);
                    SoundPlayer.Play("hex_cast", offset, .6f, 1.3f);
                    shots++;
                }

                if (StateTime > count * .26f + .35f)
                {
                    cool = Helpers.RandomBetween(1.8f, 3) / SpeedFactor;
                    SetState(EnemyState.Move);
                }
            }
        }

        public override bool Hittable => state != EnemyState.Hide && base.Hittable;

        protected override void Reveal()
        {
        }

        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Hide)
            {
                SoundPlayer.Play("hex_port", Center, .7f);
                VisualEffects.Burst(VisualEffects.T.Glow, Center, 16, 1.6f, .18f, .5f, type.color);
                VisualEffects.Warn(aimPoint, .6f, type.color, .55f);
            }

            if (state == EnemyState.Move && StateTime < .1f)
                VisualEffects.Burst(VisualEffects.T.Glow, Center, 12, 1.4f, .16f, .5f, type.color);
            if (state == EnemyState.Wind)
                SoundPlayer.Play("hex_cast", Center, .5f, .8f);
        }

        protected override void Shared(float deltaTime)
        {
            if (state == EnemyState.Wind)
            {
                for (int i = 0; i < 2; i++)
                {
                    if (Helpers.Chance(deltaTime * 22))
                        VisualEffects.Emit(VisualEffects.T.Glow,
                            FindBone(i == 0 ? "Hand_L" : "Hand_R").transform.position + Vector3.up * .15f,
                            Random.insideUnitSphere * .5f + Vector3.up, .16f, .4f, type.color);
                }

                if (Once(WindupTime * .75f, deltaTime))
                    Glint("Head", Vector3.up * .3f);
            }
        }

        protected override void Anim(float deltaTime)
        {
            float sine = Mathf.Sin(Time.time * 2.3f + wobble);
            float up = state == EnemyState.Wind ? Helpers.Smooth(0, WindupTime * .5f, StateTime) : state == EnemyState.Act ? 1 : 0;
            float hide = state == EnemyState.Hide ? Mathf.Clamp01(1 - StateTime / .22f) : state == EnemyState.Move && StateTime < .25f
                ? StateTime / .25f : 1;
            FindBone("Body").Scale(hide, Mathf.Lerp(1.6f, 1, hide), hide);
            FindBone("Robe").Rotate(sine * 6 - move * 9, 0, Mathf.Sin(Time.time * 1.7f + wobble) * 7);
            FindBone("Head").Rotate(-up * 14, Mathf.Sin(Time.time * 1.3f) * 7, state == EnemyState.Stun ? Mathf.Sin(StateTime * 13) * 24
                : 0);
            FindBone("Hand_L").Move(new Vector3(-.04f, .05f * sine + up * .42f, up * .05f));
            FindBone("Hand_R").Move(new Vector3(.04f, -.05f * sine + up * .42f, up * .05f));
        }
    }
}
