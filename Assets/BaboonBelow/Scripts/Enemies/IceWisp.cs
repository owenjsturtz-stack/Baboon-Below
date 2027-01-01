using UnityEngine;

namespace BB
{
    /// <summary>Ice spirit. Floats around, throws icicles you can slap back and freezes the floor when you get too close. Hates fire.</summary>
    public sealed class IceWisp : Enemy
    {
        int shots;
        float WindupTime => (step == 1 ? .95f : .75f) / SpeedFactor;
        protected override string DieSound => "ice_hit";
        protected override Vector3 VisOff => Vector3.up * (-.50f * scale + Mathf.Sin(Time.time * 2.1f + wobble) * .06f);
        public override Vector3 Center => position;
        public override bool ParryOpen => state == EnemyState.Wind && StateTime > WindupTime - .16f;

        protected override void Setup()
        {
            Ball("Body", new Vector3(0, .50f, 0), .22f);
            Ball("Head", new Vector3(0, .72f, 0), .16f, 1.3f);
        }

        protected override void Think(float deltaTime)
        {
            var player = Target;
            if (state == EnemyState.Spawn)
            {
                position.y = Mathf.MoveTowards(position.y, 1.05f, deltaTime);
                if (StateTime > .85f)
                    SetState(EnemyState.Move);
                return;
            }

            if (StunThink())
            {
                position.y = Mathf.MoveTowards(position.y, .5f, deltaTime * 1.6f);
                return;
            }

            if (player == null)
                return;
            position.y = Mathf.MoveTowards(position.y, Mathf.Clamp(player.head.y + .30f, .8f, 2.6f), deltaTime * .9f);
            if (state == EnemyState.Move)
            {
                var target = DirectionTo(player);
                float radius = target.magnitude;
                var t = target / Mathf.Max(.1f, radius);
                bool see = World.Sees(position, player.Chest);
                var side = Vector3.Cross(Vector3.up, t) * Mathf.Sign(Mathf.Sin(MultiplayerManager.Clock * .5f + wobble));
                if (radius > 6 || !see)
                    Walk(World.Flow(position, player.Feet), type.speed * SpeedFactor, deltaTime, false);
                else
                    Walk((radius < 3.2f ? -t : Vector3.zero) + side, type.speed * .75f * SpeedFactor, deltaTime, false);
                Face(target, deltaTime);
                if (radius < 2.1f && MayAttack())
                    SetState(EnemyState.Wind, 1);
                else if (see && radius < 10 && MayAttack(false))
                    SetState(EnemyState.Wind, 0);
            }
            else if (state == EnemyState.Wind)
            {
                Face(DirectionTo(player), deltaTime);
                if (StateTime > WindupTime)
                {
                    shots = 0;
                    SetState(EnemyState.Act, step);
                }
            }
            else if (state == EnemyState.Act)
            {
                Face(DirectionTo(player), deltaTime);
                if (step == 0)
                {
                    int count = 3 + (elite != EliteKind.None ? 2 : 0);
                    if (shots < count && StateTime > shots * .20f)
                    {
                        var offset = position + Forward * .35f + Vector3.up * .15f;
                        var vector = (player.Chest + player.velocity.Flat() * .15f * shots - offset).normalized;
                        vector = Quaternion.Euler(0, (shots % 3 - 1) * 7, 0) * vector;
                        Projectile.Fire(ProjectileKind.Shard2, offset, vector * 7.2f, type.damage * dmgMul, 0, 0, 0, -1);
                        SoundPlayer.Play("ice_cast", offset, .55f, 1.3f);
                        shots++;
                    }

                    if (StateTime > count * .20f + .3f)
                    {
                        cool = Helpers.RandomBetween(1.6f, 2.8f) / SpeedFactor;
                        SetState(EnemyState.Move);
                    }
                }
                else if (StateTime > .6f)
                {
                    cool = Helpers.RandomBetween(1.4f, 2.4f);
                    SetState(EnemyState.Move);
                }
            }
        }

        public override void Apply(HitInfo hit, int from)
        {
            if (hit.burn > 0)
                hit.damage *= 1.4f;
            hit.chill = 0;
            base.Apply(hit, from);
        }

        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Wind)
            {
                SoundPlayer.Play("ice_cast", position, .7f, .8f);
                if (step == 1)
                    VisualEffects.Warn(position.WithY(World.GroundY(position)), 1.9f * scale, type.color, WindupTime);
            }

            if (state == EnemyState.Act && step == 1)
            {
                var center = position.WithY(World.GroundY(position));
                VisualEffects.Shock(center, 1.9f * scale, type.color, .4f, .9f);
                VisualEffects.Burst(VisualEffects.T.Glow, center + Vector3.up * .3f, 26, 3.5f, .18f, .6f, type.color);
                SoundPlayer.Play("ice_hit", center, 1, .8f);
                var localPlayer = Player.LocalPlayer;
                if (localPlayer != null && !localPlayer.down && (PlayerMovement.Instance.Feet - center).Flat().magnitude < 1.9f * scale
                    && PlayerMovement.Instance.Feet.y - center.y < 1.1f)
                {
                    localPlayer.Hurt(type.damage * dmgMul, position, 3, this);
                    PlayerMovement.Instance.speedMul = .5f;
                    HUD.slowUntil = Time.time + 2.2f;
                }
            }
        }

        protected override void Shared(float deltaTime)
        {
            if (state == EnemyState.Wind && Once(WindupTime * .72f, deltaTime))
                Glint("Head", Vector3.up * .3f);
            if (Helpers.Chance(deltaTime * 9))
                VisualEffects.Emit(VisualEffects.T.Glow, position + Random.insideUnitSphere * .3f * scale - Vector3.up * .2f,
                    Vector3.down * .3f, .08f, .8f, type.color);
        }

        protected override void Died(HitInfo hit)
        {
            VisualEffects.Burst(VisualEffects.T.Spark, position, 26, 4, .07f, .6f, type.color);
            base.Died(hit);
        }

        protected override void Anim(float deltaTime)
        {
            float sine = Mathf.Sin(Time.time * 2.4f + wobble);
            float up = state == EnemyState.Wind ? Helpers.Smooth(0, WindupTime * .6f, StateTime) : state == EnemyState.Act ? 1 : 0;
            FindBone("Ring").Rotate(8 * sine, Time.time * (70 + 380 * up) + wobble * 40, 6 * sine);
            FindBone("Tail").Rotate(sine * 12 - move * 14, 0, Mathf.Sin(Time.time * 1.6f + wobble) * 12);
            FindBone("Body").Rotate(move * 6 - up * 10, 0, state == EnemyState.Stun ? Mathf.Sin(StateTime * 13) * 20 : sine * 3);
            FindBone("Head").Rotate(-up * 10, Mathf.Sin(Time.time * 1.1f) * 8, 0);
            FindBone("Hand_L").Move(new Vector3(-.03f - .05f * up, .03f * sine + up * .26f, up * .08f));
            FindBone("Hand_R").Move(new Vector3(.03f + .05f * up, -.03f * sine + up * .26f, up * .08f));
        }
    }
}
