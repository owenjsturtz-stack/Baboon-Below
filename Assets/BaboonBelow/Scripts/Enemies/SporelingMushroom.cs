using UnityEngine;

namespace BB
{
    /// <summary>Mushroom. Keeps away and lobs spores that you can slap back.</summary>
    public sealed class SporelingMushroom : Enemy
    {
        protected override string DieSound => "spore_pop";

        float WindupTime => .8f / SpeedFactor;

        protected override void Setup()
        {
            Ball("Body", new Vector3(0, .24f, 0), .18f);
            Ball("Cap", new Vector3(0, .50f, 0), .28f, 1.15f);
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
                float radius = Dist;
                bool see = World.Sees(Center + Vector3.up * .2f, player.Chest);
                if (radius < 3.2f)
                {
                    if (Walk((-DirectionTo(player).normalized + Vector3.Cross(Vector3.up, DirectionTo(player).normalized) * (id % 2 == 0
                        ? .5f : -.5f)).normalized, type.speed * 1.5f * SpeedFactor, deltaTime, false))
                        stuck += deltaTime;
                    Face(DirectionTo(player), deltaTime);
                }
                else if (radius > 6.5f || !see)
                {
                    var forward = World.Flow(position, player.Feet);
                    Walk(forward == Vector3.zero ? DirectionTo(player).normalized : forward, type.speed * SpeedFactor, deltaTime);
                }
                else
                {
                    Face(DirectionTo(player), deltaTime);
                    Walk(Vector3.Cross(Vector3.up, DirectionTo(player).normalized)
                        * Mathf.Sign(Mathf.Sin(MultiplayerManager.Clock * .4f + wobble)), type.speed * .4f, deltaTime, false);
                }

                if (see && radius < 9 && MayAttack(false))
                    SetState(EnemyState.Wind);
            }
            else if (state == EnemyState.Wind)
            {
                Face(DirectionTo(player), deltaTime);
                if (StateTime > WindupTime)
                {
                    var target = player.Chest + player.velocity.Flat() * .35f;
                    SetState(EnemyState.Act, 0, target);
                    var offset = position + Vector3.up * .62f * scale;
                    int count = DungeonRun.floor >= 3 || elite != EliteKind.None ? 3 : 1;
                    for (int i = 0; i < count; i++)
                    {
                        var other = target + (i == 0 ? Vector3.zero : Helpers.OnCircle(Helpers.RandomBetween(0, 6.28f), 1.3f));
                        Projectile.Fire(ProjectileKind.Spore, offset,
                            Helpers.LobVelocity(offset, other, Mathf.Clamp((other - offset).magnitude / 6.5f, .7f, 1.5f), 9.8f),
                            type.damage * dmgMul, 0, 0, 0, -1);
                    }
                }
            }
            else if (state == EnemyState.Act)
            {
                if (StateTime > .3f)
                    SetState(EnemyState.Recover);
            }
            else if (StateTime > .5f)
            {
                cool = Helpers.RandomBetween(1.5f, 2.8f) / SpeedFactor;
                SetState(EnemyState.Move);
            }
        }

        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Act)
            {
                SoundPlayer.Play("spore_shoot", Center, .8f);
                VisualEffects.Burst(VisualEffects.T.Smoke, position + Vector3.up * .6f, 5, 1.2f, .3f, .6f,
                    new Color(.75f, .85f, .35f, .5f));
            }
        }

        protected override void Shared(float deltaTime)
        {
            if (state == EnemyState.Wind && Once(WindupTime * .7f, deltaTime))
                Glint("Cap", Vector3.up * .3f);
        }

        protected override void Anim(float deltaTime)
        {
            float width = Mathf.Sin(phase * 7);
            float radius = Mathf.Clamp01(move / 1.1f);
            float sine = Mathf.Sin(Time.time * 2.6f + wobble);
            float cy = 1 + sine * .02f;
            float bx = 0;
            if (state == EnemyState.Wind)
            {
                float smooth = Helpers.Smooth(0, WindupTime, StateTime);
                cy = 1 - .30f * smooth + Mathf.Sin(StateTime * 50) * .02f * smooth;
                bx = -8 * smooth;
            }
            else if (state == EnemyState.Act)
            {
                cy = 1 + .45f * (1 - StateTime / .3f);
            }

            if (state == EnemyState.Stun)
                bx = Mathf.Sin(StateTime * 12) * 14;
            FindBone("Cap").Scale(2 - cy, cy, 2 - cy);
            FindBone("Cap").Rotate(sine * 3, 0, width * 6 * radius);
            FindBone("Body").Rotate(bx, 0, width * 8 * radius);
            FindBone("Body").Move(Vector3.up * Mathf.Abs(width) * .04f * radius);
            FindBone("Leg_L").Rotate(width * 42 * radius);
            FindBone("Leg_R").Rotate(-width * 42 * radius);
            float ar = state == EnemyState.Wind ? -120 * Helpers.Smooth(0, WindupTime * .5f, StateTime) : width * 30 * radius;
            FindBone("Arm_L").Rotate(ar);
            FindBone("Arm_R").Rotate(state == EnemyState.Wind ? ar : -ar);
        }
    }
}
