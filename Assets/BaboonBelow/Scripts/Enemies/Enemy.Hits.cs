using UnityEngine;

namespace BB
{
    /// <summary>How monsters take damage, and how the other players hear about it.</summary>
    public abstract partial class Enemy
    {
        // ---------- state changes (host decides, everyone follows)
        protected void SetState(EnemyState enemyState, int sub = 0, Vector3 aim = default)
        {
            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.State).Int(id).Byte((int)enemyState).Byte(sub).Vector(position)
                .Short((int)yaw).Vector(aim).Float(MultiplayerManager.Clock));
        }

        /// <summary>Only for tests: whether it was hit a moment ago.</summary>
        public bool JustHit => flash > .35f && flash < .72f;
        /// <summary>Only for tests: makes a monster helpless for some seconds.</summary>
        public void Stagger(float seconds)
        {
            stunFor = seconds;
            SetState(EnemyState.Stun);
        }

        public void ReadState(MessageBuffer message)
        {
            var enemyState = (EnemyState)message.Byte();
            step = message.Byte();
            var point = message.Vector();
            int y = message.Short();
            aimPoint = message.Vector();
            stateStart = message.Float();
            if (!MultiplayerManager.IsHost)
            {
                netPos = point;
                netYaw = y;
                pace = Mathf.Max(pace, (point - position).magnitude / .12f);
                if ((point - position).sqrMagnitude > 4)
                    position = point;
            }

            state = enemyState;
            struck = false;
            Enter();
        }

        protected virtual void Enter()
        {
            if (state == EnemyState.Stun)
            {
                if (step == DizzyStep && !Boss)
                    ShowDizzy();
                else
                    SoundPlayer.Play("stun", Center, .5f);
            }
        }

        public void SendParry()
        {
            MultiplayerManager.ToHost(MultiplayerManager.Begin(GameEvent.Status).Int(id).Byte(1));
        }

        public virtual void OnParry()
        {
            if (dead)
                return;
            stunFor = Boss ? 1.2f : 2.1f;
            if (!Boss)
            {
                SetState(EnemyState.Stun);
            }
        }

        protected virtual Transform HitBone(string name) => body != null && body.bones.TryGetValue(name, out var bone) ? bone.transform
            : null;
        protected MonsterHitShape Shape => shape ??= MonsterHitShape.Make(kind.ToString(), HitBone);
        /// <summary>The part of the body a monster attacks with, and how far from the player it already counts.</summary>
        protected virtual MonsterHitShape Claw => Shape;
        protected virtual float HitPadding => .10f;

        protected virtual float PartDist(BodyPart corridorPart, Vector3 point, float far, out Vector3 on) => Shape.Dist(point, far, out on);
        void ShowShape()
        {
            if (shown || Shape == null)
                return;
            shown = true;
            shape.Show(new Color(.1f, 1, .3f));
            if (Claw != shape)
                Claw?.Show(new Color(1, .3f, .1f));
        }

        /// <summary>What a ball at p with radius r touches. The visible body decides whether it is a hit, the balls decide where: armour, weak spot, shield.</summary>
        public BodyPart Touch(Vector3 point, float range, out Vector3 place)
        {
            BodyPart best = null;
            BodyPart near = null;
            float bestDistance = 1e9f;
            float nd = 1e9f;
            place = point;
            if (Shape != null && !shape.Close(point, range + .4f))
                return null;
            foreach (var corridorPart in parts)
            {
                if (corridorPart.disabled)
                    continue;
                var center = corridorPart.Position;
                float R = corridorPart.radius * scale;
                float rr = R + range;
                float squaredLength = (center - point).sqrMagnitude;
                if (squaredLength < rr * rr)
                {
                    float k = squaredLength - (corridorPart.weak ? 100 : 0) - corridorPart.damageFactor;
                    if (k < bestDistance)
                    {
                        bestDistance = k;
                        best = corridorPart;
                        place = center + (point - center).normalized * Mathf.Min((point - center).magnitude, R);
                    }
                }

                float e = Mathf.Sqrt(squaredLength) - R;
                if (!corridorPart.weak && e < nd)
                {
                    nd = e;
                    near = corridorPart;
                }
            }

            if (Shape == null || best != null && best.weak)
                return best;
            float far = range + .03f;
            if (best != null && best.label != null)
            {
                if (PartDist(best, point, far, out var hit) >= far)
                    return null;
                place = hit;
                return best;
            }

            if (best == null && near == null || shape.Dist(point, far, out var on) >= far)
                return null;
            place = on;
            if (best != null)
                return best;
            if (near.label == null && (near.damageFactor <= 1 || nd < range + .08f))
                return near;
            limb ??= new BodyPart { bone = root, radius = .1f };
            limb.damageFactor = Mathf.Min(1, near.damageFactor);
            return limb;
        }

        public void LocalHit(float damage, Vector3 direction, float pow, bool heavy = false)
        {
            flash = 1;
            StartTremble(direction, heavy);
            StartFallBack(direction, pow, heavy);
            squash = Mathf.Min(1, squash + .4f + pow);
            barT = 3;
            if (!MultiplayerManager.IsHost)
                hpShown = Mathf.Max(0, hpShown - damage);
            if (type.chunk == "p_bone" && Helpers.Chance(.3f))
                VisualEffects.Chunks("p_bone", AssetLoader.Char("Items"), Center, 1, 2.5f, .5f, direction * 2);
        }

        public void SendHit(HitInfo hit, float dmg = -1)
        {
            if (dmg >= 0)
                hit.damage = dmg;
            hit.attackerId = MultiplayerManager.myId;
            var message = MultiplayerManager.Begin(GameEvent.Hit).Int(id);
            hit.Write(message);
            MultiplayerManager.ToHost(message);
        }

        /// <summary>Host only: the hit really lands.</summary>
        public virtual void Apply(HitInfo hit, int from)
        {
            if (dead || !MultiplayerManager.IsHost)
                return;
            hit.attackerId = from;
            if (state == EnemyState.Hide)
                Reveal();
            if (state != EnemyState.Flung)
                targetId = Helpers.Chance(.5f) ? from : targetId;
            float dmg = hit.damage;
            if (shieldHp > 0)
            {
                shieldHp -= dmg;
                if (shieldHp > 0)
                {
                    hit.knock *= .2f;
                    hit.stun = 0;
                    dmg = 0;
                    hit.burn = hit.chill = 0;
                }
                else
                {
                    dmg = -shieldHp;
                    hit.stun = 1;
                    SoundPlayer.Play("bone_break", Center, .8f);
                }
            }

            if (hit.burn > 0)
            {
                burnDps = Mathf.Max(burnDps * (burnUntil > Time.time ? 1 : 0), hit.burn);
                burnUntil = Time.time + 3.2f;
            }

            if (hit.chill > 0 && Time.time > freezeImm && elite != EliteKind.Frosty)
            {
                chill += hit.chill * (Boss ? .16f : 1);
                if (chill >= 1)
                {
                    chill = 0;
                    float forward = Boss ? 1.0f : 1.5f + .3f * RunInventory.Level(BoonKind.ColdKnuckles);
                    frozenUntil = Time.time + forward;
                    freezeImm = frozenUntil + (Boss ? 7 : 1.2f);
                    SoundPlayer.Play("ice_hit", Center, .8f);
                    if (state == EnemyState.Wind || state == EnemyState.Act && !Boss)
                    {
                        if (!Boss)
                            SetState(EnemyState.Recover);
                    }
                }
            }

            health -= dmg;
            barT = 3;
            if (health <= 0)
            {
                Die(hit);
                return;
            }

            float progress = hit.knock / type.weight;
            if (progress > .2f && !Boss)
            {
                var front = hit.direction.Flat();
                if (front.sqrMagnitude > .001f)
                    knockback += front.normalized * Mathf.Min(progress, 11);
                if (knockback.magnitude > 12)
                    knockback = knockback.normalized * 12;
            }

            if (!Boss)
            {
                bool free = state != EnemyState.Flung && state != EnemyState.Held && state != EnemyState.Spawn;
                if (free && !Dizzy && LosesBalance(hit))
                {
                    stunFor = DizzyTime;
                    SetState(EnemyState.Stun, DizzyStep);
                }
                else if (free && !Dizzy && hit.stun > .3f)
                {
                    stunFor = hit.stun;
                    SetState(EnemyState.Stun);
                }
                else if ((hit.heavy || dmg > maxHp * .16f || hit.knock > 4) && Time.time > flinchAt
                    && (state == EnemyState.Wind || state == EnemyState.Move || state == EnemyState.Idle || state == EnemyState.Recover)
                    && type.weight < 2 && elite != EliteKind.Giant)
                {
                    flinchAt = Time.time + 1.6f;
                    stunFor = .32f;
                    SetState(EnemyState.Stun);
                }
            }

            OnHurt(hit);
        }

        protected virtual void OnHurt(HitInfo hit)
        {
        }

        /// <summary>You touched a special part of the body, for example a shield.</summary>
        public virtual void PartTouched(BodyPart corridorPart, float damage)
        {
        }

        /// <summary>Host only: how hard a special part was hit.</summary>
        public virtual void PartHit(int i, float damage)
        {
        }

        /// <summary>Special messages for one enemy, sent to everyone.</summary>
        public virtual void OnMessage(int code, MessageBuffer message)
        {
        }

        protected MessageBuffer Tell(int code) => MultiplayerManager.Begin(GameEvent.Boss).Int(id).Byte(code);
        protected virtual void Reveal()
        {
            SetState(EnemyState.Wind);
        }

    }
}
