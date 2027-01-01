using UnityEngine;

namespace BB
{
    /// <summary>What happens when a monster dies.</summary>
    public abstract partial class Enemy
    {
        public void Die(HitInfo hit)
        {
            if (dead)
                return;
            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Die).Int(id).Byte(hit.attackerId).Vector(position)
                .Vector(hit.direction).Short((int)(hit.knock * 100)).Byte((hit.thrown ? 1 : 0) | (hit.slam ? 2 : 0) | (hit.back ? 4
                : 0) | (hit.crit ? 8 : 0)));
        }

        public void ReadDie(MessageBuffer message, int from)
        {
            var hit = new HitInfo { attackerId = message.Byte() };
            var point = message.Vector();
            hit.direction = message.Vector();
            hit.knock = message.Short() / 100f;
            int f = message.Byte();
            hit.thrown = (f & 1) != 0;
            hit.slam = (f & 2) != 0;
            hit.back = (f & 4) != 0;
            hit.crit = (f & 8) != 0;
            if (!MultiplayerManager.IsHost)
                position = point;
            if (dead)
                return;
            dead = true;
            state = EnemyState.Dead;
            Died(hit);
            if (kind == EnemyKind.Dummy || hit.back)
                return;
            PlayerLevel.AddExperience(Mathf.RoundToInt(Boss ? 40
                : type.cost * 1.3f * (elite != EliteKind.None ? 3 : 1) * (.6f + .4f * scale)));
            if (Boss)
                return;
            var room = World.RoomAt(position);
            if (room == null)
                return;
            if (elite != EliteKind.None && Helpers.Chance(.16f * FloorEvents.GearLuck))
                Rewards.GearStand(World.Free(room, position.WithY(0)), Rewards.RollGear(1), room);
            if (FloorEvents.current == FloorEvent.Feast && Helpers.Chance(.25f))
                Loot.Heart(Center);
        }

        protected virtual string DieSound => "poof";

        protected virtual void Died(HitInfo hit)
        {
            var center = Center;
            SoundPlayer.Play(DieSound, center, .9f);
            VisualEffects.Burst(VisualEffects.T.Glow, center, 12, 2.6f, .16f * scale, .5f, type.color);
            VisualEffects.Burst(VisualEffects.T.Smoke, center, 5, 1.2f, .5f * scale, .8f, new Color(.6f, .55f, .55f, .5f));
            VisualEffects.Chunks(type.chunk, AssetLoader.Char("Items"), center, type.chunk == "p_bone" ? 7 : 4, 3, .55f * scale,
                hit.direction * Mathf.Min(4, hit.knock * .5f));
            int by = hit.attackerId;
            if (kind != EnemyKind.Dummy)
            {
                float mul = (elite != EliteKind.None ? 3 : 1);
                if (hit.back)
                    mul = 0;
                int count = Mathf.RoundToInt(type.bananas * mul * Helpers.RandomBetween(.7f, 1.35f));
                if (count > 0)
                    Loot.Bananas(center, count);
                if (elite != EliteKind.None && MultiplayerManager.IsHost && !hit.back)
                    EliteDeath(center);
            }

            if (by == MultiplayerManager.myId && !hit.back)
                FightingMoves.Instance.OnKill(this, hit);
            DungeonRun.OnDeath(this);
            Retire(hit.direction * Mathf.Clamp(hit.knock, 1.5f, 7) * .8f / Mathf.Max(.6f, type.weight * .5f) + Vector3.up * 2.4f, .75f);
        }

        void EliteDeath(Vector3 center)
        {
            if (elite == EliteKind.Blazing)
            {
                for (int i = 0; i < 5; i++)
                    Projectile.Fire(ProjectileKind.Lavaball, center + Vector3.up * .3f,
                        Helpers.OnCircle(i * 1.257f + Helpers.Rand, Helpers.RandomBetween(2, 3.5f)) + Vector3.up * 4.5f, 8 * dmgMul, 0, 0,
                        0, -1);
            }
            else if (elite == EliteKind.Splitter)
            {
                for (int i = 0; i < 3; i++)
                    Spawn(kind == EnemyKind.Shellback || kind == EnemyKind.Hexer ? EnemyKind.Gloop : kind,
                        World.Clamp(position + Helpers.OnCircle(i * 2.1f, .7f), .4f), yaw, EliteKind.None, maxHp / type.health * .16f,
                        dmgMul * .6f, scale * .55f);
            }
        }

        void Retire(Vector3 vector, float life)
        {
            if (shieldGo)
                shieldGo.SetActive(false);
            body.shadow.gameObject.SetActive(false);
            body.healthBar.gameObject.SetActive(false);
            corpses.Add(new Corpse { body = body, kind = kind, position = root.position, velocity = vector, rotation = root.rotation,
                life = life, scale = scale,
                spin = new Vector3(Helpers.RandomBetween(-1, 1), Helpers.RandomBetween(-.4f, .4f), Helpers.RandomBetween(-1, 1)) * 320
                / Mathf.Max(1, type.weight) });
            body = null;
        }

        protected Corpse2 LastCorpse => new Corpse2();

        protected struct Corpse2
        {
            public void Slow(float life)
            {
                if (corpses.Count > 0)
                {
                    var corpse = corpses[corpses.Count - 1];
                    corpse.life = life;
                    corpse.spin = Vector3.zero;
                    corpse.velocity = Vector3.down * .15f;
                }
            }
        }

        public void Vanish()
        {
            if (body != null)
            {
                body.model.SetActive(false);
                body.shadow.gameObject.SetActive(false);
                body.healthBar.gameObject.SetActive(false);
                pool[kind].Push(body);
                body = null;
            }

            if (shieldGo)
                Object.Destroy(shieldGo);
            dead = true;
            Gone();
        }

        protected virtual void Gone()
        {
        }

        public static void ClearAll()
        {
            foreach (var enemy in All)
                enemy.Vanish();
            All.Clear();
            foreach (var corpse in corpses)
            {
                corpse.body.model.SetActive(false);
                corpse.body.model.transform.localScale = Vector3.one;
                pool[corpse.kind].Push(corpse.body);
            }

            corpses.Clear();
            foreach (var st in pool.Values)
            {
                foreach (var b in st)
                {
                    if (b.model.activeSelf || b.shadow.gameObject.activeSelf)
                    {
                        b.model.SetActive(false);
                        b.shadow.gameObject.SetActive(false);
                        b.healthBar.gameObject.SetActive(false);
                    }
                }
            }
        }

    }
}
