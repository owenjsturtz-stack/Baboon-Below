using UnityEngine;

namespace BB
{
    /// <summary>Walking bomb. Bat it away and it blows up whatever it lands on. You can also grab and throw it.</summary>
    public sealed class FuselingBomb : Enemy
    {
        Vector3 flightVelocity;
        float beep;
        int holder = -1;
        int holdHand;
        protected override string DieSound => "poof";

        protected override void Setup()
        {
            Ball("Body", new Vector3(0, .30f, 0), .24f);
        }

        protected override bool OwnsMotion => state == EnemyState.Flung || state == EnemyState.Held;
        public override bool Hittable => state != EnemyState.Held && base.Hittable;

        float Fuse => 1.35f / SpeedFactor;

        bool IsLit => state == EnemyState.Act || state == EnemyState.Flung || state == EnemyState.Held;

        protected override void Think(float deltaTime)
        {
            if (SpawnThink() || StunThink())
                return;
            var player = Target;
            if (state == EnemyState.Move)
            {
                if (player == null)
                    return;
                var forward = World.Flow(position, player.Feet);
                if (forward == Vector3.zero)
                    forward = DirectionTo(player).normalized;
                Walk(forward, type.speed * SpeedFactor, deltaTime);
                if (Dist < 1.7f)
                    SetState(EnemyState.Act);
            }
            else if (state == EnemyState.Act)
            {
                if (player != null)
                    Walk(DirectionTo(player).normalized, type.speed * .45f, deltaTime);
                if (StateTime > Fuse)
                    Boom(false);
            }
            else if (state == EnemyState.Flung)
            {
                if (StateTime > .06f && hitSomething || StateTime > 1.6f)
                    Boom(true);
            }
            else if (state == EnemyState.Held && StateTime > 3.2f)
            {
                Boom(true);
            }
        }

        bool hitSomething;
        void Boom(bool friendly)
        {
            if (dead)
                return;
            MultiplayerManager.SendToAll(Tell(friendly ? 1 : 0).Vector(position));
            Die(new HitInfo { attackerId = holderBy, back = !friendly, direction = Vector3.up, knock = 2 });
        }

        int holderBy;
        public override void OnMessage(int code, MessageBuffer message) => Explode(code == 1, message.Vector());
        public void Explode(bool friendly, Vector3 point)
        {
            float radius = 2.3f * Mathf.Sqrt(scale);
            var center = point + Vector3.up * .3f;
            VisualEffects.Boom(center, radius, new Color(1, .7f, .25f));
            SoundPlayer.Play("explode", center, 1);
            var localPlayer = Player.LocalPlayer;
            if (localPlayer != null)
            {
                var other = Helpers.SegClosest(PlayerMovement.Instance.Feet, localPlayer.head, center);
                if ((other - center).magnitude < radius * (friendly ? .75f : 1)
                    && !Physics.Linecast(center, localPlayer.Chest, GameConstants.Sight))
                    localPlayer.Hurt(type.damage * dmgMul * (friendly ? .5f : 1), center, 5, this);
            }

            if (MultiplayerManager.IsHost)
            {
                foreach (var enemy in Near(point, radius + .3f))
                {
                    if (enemy != this)
                    {
                        enemy.Apply(new HitInfo { damage = (friendly ? 62 : 24) * (1 + .18f * DungeonRun.floor), knock = 6,
                            direction = (enemy.position - point).Flat().normalized, attackerId = holderBy, stun = .6f }, holderBy);
                    }
                }
            }

            World.HitPropsRadius(point, radius);
        }

        public override void Apply(HitInfo hit, int from)
        {
            if (dead || state == EnemyState.Spawn)
                return;
            if (hit.knock > .9f || hit.damage >= health || state == EnemyState.Act)
            {
                holderBy = from;
                var vector = (hit.direction.Flat().normalized * Mathf.Clamp(5 + hit.knock * 1.3f, 6, 12));
                vector.y = Mathf.Clamp(2.6f + hit.direction.y * 3, 1.5f, 4.5f);
                hitSomething = false;
                SetState(EnemyState.Flung, from, vector);
                return;
            }

            base.Apply(hit, from);
        }

        /// <summary>Host only: a player picked the bomb up.</summary>
        public void Grab(int player, int hand)
        {
            if (dead || state == EnemyState.Held || state == EnemyState.Flung || state == EnemyState.Spawn)
                return;
            holderBy = player;
            SetState(EnemyState.Held, player * 2 + hand);
        }

        /// <summary>Host only: the player let go.</summary>
        public void Fling(Vector3 vector)
        {
            if (dead || state != EnemyState.Held)
                return;
            hitSomething = false;
            SetState(EnemyState.Flung, holder, vector);
        }

        protected override void Enter()
        {
            base.Enter();
            if (state == EnemyState.Held)
            {
                holder = step >> 1;
                holdHand = step & 1;
                SoundPlayer.Play("fuse", position, .8f);
            }

            if (state == EnemyState.Act)
                SoundPlayer.Play("fuse", position, .8f);
            if (state == EnemyState.Flung)
            {
                flightVelocity = aimPoint;
                hitSomething = false;
                SoundPlayer.Play("bonk", position, .8f, .8f);
            }
        }

        protected override void Shared(float deltaTime)
        {
            if (state == EnemyState.Held)
            {
                var player = Player.Get(holder);
                if (player != null)
                    position = player.hand[holdHand] + player.handRot[holdHand] * new Vector3(0, -.12f, .2f) - Vector3.up * .3f;
            }

            if (state == EnemyState.Flung)
            {
                flightVelocity.y -= 9.8f * deltaTime;
                var np = position + flightVelocity * deltaTime;
                var center = position + Vector3.up * .3f;
                if (Physics.SphereCast(center, .16f, flightVelocity.normalized, out _, flightVelocity.magnitude * deltaTime + .03f,
                    GameConstants.Sight))
                    hitSomething = true;
                else
                    position = np;
                if (position.y < .02f && flightVelocity.y < 0)
                {
                    position.y = .02f;
                    hitSomething = true;
                }

                if (MultiplayerManager.IsHost)
                {
                    foreach (var enemy in All)
                    {
                        if (enemy != this && !enemy.dead && enemy.Hittable
                            && (enemy.Center - position - Vector3.up * .3f).sqrMagnitude < (enemy.radius + .35f) * (enemy.radius + .35f)
                            && StateTime > .05f)
                            hitSomething = true;
                    }
                }
            }

            if (IsLit)
            {
                beep -= deltaTime;
                if (beep < 0)
                {
                    beep = Mathf.Max(.07f, .32f - StateTime * .2f);
                    SoundPlayer.Play("tick", position, .6f, 1 + StateTime * .5f);
                    flash = 1;
                }

                if (Helpers.Chance(deltaTime * 40))
                    VisualEffects.Emit(VisualEffects.T.Spark, FindBone("Fuse").transform.position + Vector3.up * .12f * scale,
                        Random.insideUnitSphere * 1.6f + Vector3.up, .07f, .3f, new Color(1, .8f, .3f));
            }
        }

        protected override Color Extra(Color color) => IsLit
            ? Color.Lerp(color, new Color(1, .25f, .1f, .75f), .5f + .5f * Mathf.Sin(StateTime * StateTime * 14 + StateTime * 12)) : color;
        protected override void Anim(float deltaTime)
        {
            float width = Mathf.Sin(phase * 7.5f);
            float radius = Mathf.Clamp01(move / 1.5f);
            if (state == EnemyState.Flung)
            {
                FindBone("Body").Rotate(StateTime * 700);
            }
            else
            {
                FindBone("Body").Rotate(6 * radius, 0, width * 10 * radius);
                FindBone("Body").Move(Vector3.up * Mathf.Abs(width) * .05f * radius);
            }

            if (IsLit)
            {
                float s = 1 + .14f * Mathf.Abs(Mathf.Sin(StateTime * StateTime * 9 + StateTime * 7));
                FindBone("Body").Scale(s, s, s);
            }
            else
            {
                FindBone("Body").Scale(1, 1, 1);
            }

            FindBone("Leg_L").Rotate(width * 50 * radius);
            FindBone("Leg_R").Rotate(-width * 50 * radius);
            float a = IsLit ? -150 + Mathf.Sin(Time.time * 30) * 20 : 0;
            FindBone("Arm_L").Rotate(a - width * 40 * radius);
            FindBone("Arm_R").Rotate(a + width * 40 * radius);
            FindBone("Fuse").Rotate(Mathf.Sin(Time.time * 9) * 8, 0, Mathf.Cos(Time.time * 7) * 8);
        }
    }
}
