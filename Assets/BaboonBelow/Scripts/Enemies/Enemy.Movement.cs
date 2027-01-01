using UnityEngine;

namespace BB
{
    /// <summary>Walking, chasing, turning and biting.</summary>
    public abstract partial class Enemy
    {
        // ---------- helpers for thinking
        protected Vector3 DirectionTo(Player player) => player == null ? Vector3.zero : (player.Feet - position).Flat();
        protected float Dist => Target == null ? 99 : DirectionTo(Target).magnitude;

        protected void Face(Vector3 direction, float deltaTime, float mul = 1)
        {
            if (direction.sqrMagnitude > .001f)
                yaw = Mathf.MoveTowardsAngle(yaw, Helpers.YawOf(direction), type.turn * mul * deltaTime);
        }

        protected Vector3 Forward => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

        protected bool Walk(Vector3 direction, float speed, float deltaTime, bool face = true)
        {
            var sep = Vector3.zero;
            foreach (var enemy in All)
            {
                if (enemy == this || enemy.dead || enemy.type.flies != type.flies || enemy.state == EnemyState.Flung)
                    continue;
                var vector = (position - enemy.position).Flat();
                float length = vector.magnitude;
                float range = (radius + enemy.radius) * 1.15f;
                if (length < range)
                    sep += (length < .01f ? Helpers.OnCircle(id, 1) : vector / length) * (1 - length / range) * 2.2f;
            }

            if (face)
                Face(direction, deltaTime);
            return World.MoveFoe(ref position, (direction * (speed * DungeonRun.LastOnesHurry) + sep) * deltaTime, radius, type.flies, false);
        }

        /// <summary>Walks around obstacles towards the target player. Throws a rock when the player cannot be reached.</summary>
        protected bool Chase(float speed, float deltaTime)
        {
            var player = Target;
            if (player == null)
                return false;
            var direction = World.Flow(position, player.Feet);
            if (direction == Vector3.zero)
                direction = DirectionTo(player).normalized;
            Walk(direction, speed, deltaTime);
            bool high = player.Feet.y - position.y > 1.05f || World.IsPit(player.Feet);
            highT = high ? highT + deltaTime : Mathf.Max(0, highT - deltaTime * 2);
            if (highT > 2.2f && Dist < 11 && cool <= 0 && World.Sees(Center + Vector3.up * .3f, player.Chest))
            {
                highT = .6f;
                SetState(EnemyState.Wind, 9, player.Chest);
                return true;
            }

            return false;
        }

        protected bool RockThink()
        {
            if (step != 9)
                return false;
            if (state == EnemyState.Wind)
            {
                if (StateTime > .6f)
                {
                    SetState(EnemyState.Act, 9, Target != null ? Target.Chest : aimPoint);
                    var from = position + Vector3.up * (type.height * scale + .1f);
                    Projectile.Fire(ProjectileKind.Rock, from,
                        Helpers.LobVelocity(from, aimPoint, Mathf.Clamp((aimPoint - from).magnitude / 9, .45f, 1.2f), 9.8f), 8 * dmgMul, 0,
                        0, 0, -1);
                    SoundPlayer.Play("throw", position, .7f);
                }
            }
            else if (StateTime > .4f)
            {
                cool = Helpers.RandomBetween(1, 2);
                SetState(EnemyState.Move);
            }

            return true;
        }

        protected bool MayAttack(bool melee = true) => cool <= 0 && AttackTurns.Take(this, melee);
        protected bool StunThink()
        {
            if (state != EnemyState.Stun)
                return false;
            if (StateTime > stunFor)
            {
                cool = Mathf.Max(cool, .25f);
                SetState(EnemyState.Move);
            }

            return true;
        }

        protected bool SpawnThink()
        {
            if (state != EnemyState.Spawn)
                return false;
            if (StateTime > .85f)
                SetState(EnemyState.Move);
            return true;
        }

        /// <summary>Does this ball touch the local player?</summary>
        protected bool Bite(Vector3 center, float radius, float mul = 1, float push = 2.6f)
        {
            if (struck)
                return false;
            var localPlayer = Player.LocalPlayer;
            if (localPlayer == null || localPlayer.down)
                return false;
            var other = Helpers.SegClosest(PlayerMovement.Instance.Feet + Vector3.up * .1f, localPlayer.head + Vector3.up * .05f, center);
            if ((other - center).sqrMagnitude > (radius + PlayerMovement.BodyR) * (radius + PlayerMovement.BodyR))
                return false;
            if (GameManager.testing)
                TestSettings.Bite(this, stateStart, false);
            if (Claw != null && !Claw.Line(PlayerMovement.Instance.Feet + Vector3.up * .1f, localPlayer.head + Vector3.up * .05f,
                PlayerMovement.BodyR + HitPadding))
                return false;
            struck = true;
            if (GameManager.testing)
                TestSettings.Bite(this, stateStart, true);
            if (localPlayer.Hurt(type.damage * dmgMul * mul, position, push, this))
            {
                if (elite == EliteKind.Vampiric)
                    MultiplayerManager.ToHost(MultiplayerManager.Begin(GameEvent.Status).Int(id).Byte(2));
                if (elite == EliteKind.Frosty)
                {
                    PlayerMovement.Instance.speedMul = .55f;
                    HUD.slowUntil = Time.time + 2;
                }
            }

            return true;
        }

        public void VampHeal()
        {
            health = Mathf.Min(maxHp, health + maxHp * .15f);
            VisualEffects.Burst(VisualEffects.T.Glow, Center, 8, 1, .14f, .6f, new Color(.4f, 1, .4f));
        }

        protected void Glint(string bone, Vector3 off)
        {
            var point = bone == null ? Center + off : FindBone(bone).transform.position + Quaternion.Euler(0, yaw, 0) * off * scale;
            VisualEffects.Emit(VisualEffects.T.Star, point, Vector3.zero, .55f * Mathf.Sqrt(scale), .2f, new Color(1, .95f, .6f));
            SoundPlayer.Play("tick", point, .7f, 1.5f);
        }

        protected bool Once(float at, float deltaTime) => StateTime >= at && StateTime - deltaTime < at;
    }
}
