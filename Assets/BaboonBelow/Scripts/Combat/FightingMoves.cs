using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>All fighting moves of the local player that use the whole body.</summary>
    public sealed partial class FightingMoves
    {
        public static FightingMoves Instance;
        public readonly WeaponHand[] weaponHands = new WeaponHand[2];
        public int combo, hitCount, bestCombo;
        public float comboAt, lungeUntil, lungeDmg, slamAt, clapAt, runnerAt, buddyAt, cryAt;
        readonly float[] beat = new float[4];
        int beats;
        float lastClapD = 1;
        readonly HashSet<int> lunged = new HashSet<int>();
        Transform[] skulls = new Transform[4];
        readonly Dictionary<int, float> skullCd = new Dictionary<int, float>();
        Transform buddy;
        Vector3 buddyP;
        float hootAt, fiveAt;
        bool hootWas;
        public static float Size => 1 + .12f * RunInventory.Level(BoonKind.GiantGrip);

        public FightingMoves()
        {
            Instance = this;
            weaponHands[0] = new WeaponHand(0);
            weaponHands[1] = new WeaponHand(1);
            PlayerMovement.Instance.onPalm = Palm;
            PlayerMovement.Instance.onLand = Land;
        }

        public void Reset()
        {
            foreach (var weaponHand in weaponHands)
            {
                weaponHand.thrown = false;
                weaponHand.whirl = 0;
                weaponHand.charge = weaponHand.Weapon.Type.Caster ? 1 : 0;
                weaponHand.powerUntil = 0;
            }

            combo = 0;
            bestCombo = 0;
        }

        // ---------- hitting
        public void Combo()
        {
            combo++;
            comboAt = Time.time;
            if (combo > bestCombo)
                bestCombo = combo;
            if (combo > SaveSystem.Data.bestCombo)
            {
                SaveSystem.Data.bestCombo = combo;
                SaveSystem.Dirty();
            }

            if (combo == 10 || combo == 20 || combo == 30 || combo == 50)
            {
                GameMenus.Toast(combo + " HIT COMBO!", combo >= 30 ? "UNSTOPPABLE" : combo >= 20 ? "GOING BANANAS" : "NICE", 1.6f,
                    new Color(1, .85f, .3f));
                SoundPlayer.PlayUi("ooh", .5f);
            }
        }

        public void Strike(WeaponHand weaponHand, Weapon weapon, Enemy enemy, Enemy.BodyPart part, Vector3 place, Vector3 direction,
            float speed)
        {
            var weaponType = weapon.Type;
            float progress = SwingPower.Damage(speed);
            bool heavy = SwingPower.IsHeavy(speed);
            float dmg = weapon.Damage * progress * RunInventory.DmgMul(true);
            var hit = new HitInfo { knock = weaponType.knock * progress * 1.9f, heavy = heavy && part.damageFactor >= .5f };
            bool power = weapon.kind == WeaponKind.Fist && Time.time < weaponHand.powerUntil;
            if (power)
            {
                weaponHand.powerUntil = 0;
                dmg *= 3.4f;
                hit.knock += 6;
                hit.stun = .7f;
            }

            if (weapon.kind == WeaponKind.Spear)
            {
                float alignment = Vector3.Dot(weaponHand.AimRot * Vector3.forward, direction);
                if (alignment > .6f)
                    dmg *= 1.55f;
            }

            if (direction.y > .6f)
                hit.knock *= .7f;
            // hitting at the moment the enemy glints is a parry
            if (enemy.ParryOpen && speed > 2.1f)
            {
                enemy.SendParry();
                SaveSystem.Data.parries++;
                DungeonRun.stat.parries++;
                dmg *= 1.6f;
                SoundPlayer.Play("parry", place, 1);
                VisualEffects.Emit(VisualEffects.T.Star, place, Vector3.zero, .34f, .16f, new Color(1, .96f, .86f, .8f));
                VisualEffects.Burst(VisualEffects.T.Spark, place, 14, 4.5f, .05f, .35f, new Color(1, .86f, .55f), direction * 2);
                GameMenus.Toast("PARRY!", "", .9f, new Color(1, .95f, .5f));
                int level = RunInventory.Level(BoonKind.ParryMaster);
                RunInventory.parryUntil = level > 0 ? Time.time + 5 : 0;
                ControllerInput.Buzz(weaponHand.index, 1, .16f);
                weaponHand.Charge(.4f);
            }
            else if (RunInventory.parryUntil > Time.time)
            {
                RunInventory.parryUntil = 0;
                dmg *= 2 + RunInventory.Level(BoonKind.ParryMaster);
            }

            bool dead = Deal(enemy, dmg * part.damageFactor, place, direction, hit, weapon, true, part);
            ControllerInput.Buzz(weaponHand.index, Mathf.Clamp01((heavy ? .55f : .28f) + .16f * weaponType.knock * progress),
                (heavy ? .06f : .035f) + .03f * weaponType.knock);
            if (enemy.kind == EnemyKind.Dummy)
                CastleHub.ShowSwing(speed);
            if (weapon.kind != WeaponKind.Fist && !weaponType.Caster)
                weaponHand.Charge(.13f * Mathf.Clamp(weaponType.damage / 17, .7f, 1.6f));
            else if (weapon.kind == WeaponKind.Fist)
                weaponHand.Charge(.10f);
        }

        /// <summary>Works out final damage, crits and boon effects, shows it, then tells the host.</summary>
        public bool Deal(Enemy enemy, float damage, Vector3 place, Vector3 way, HitInfo hit, Weapon weapon, bool melee,
            Enemy.BodyPart part = null, bool boons = true)
        {
            if (enemy == null || enemy.dead)
                return false;
            float crit = weapon.Type.crit + .08f * RunInventory.Level(BoonKind.Lucky) + ((weapon.bonuses & WeaponBonus.Keen) != 0 ? .15f
                : 0) + .01f * PlayerArmor.Stat(ArmorStat.Crit);
            bool cr = Random.value < crit || part != null && part.weak;
            if (cr)
                damage *= 1.75f + .4f * RunInventory.Level(BoonKind.CritBananas);
            if (enemy.Frozen)
                damage *= 1.25f + .4f * RunInventory.Level(BoonKind.Shatter);
            if (enemy.state == EnemyState.Stun)
                damage *= enemy.Dizzy ? 1.6f : 1.2f;
            hit.crit = cr;
            hit.direction = way;
            if ((weapon.bonuses & WeaponBonus.Heavy) != 0)
                hit.knock *= 1.6f;
            bool armor = part != null && part.damageFactor < .5f && !enemy.Frozen;
            if (boons)
            {
                float burn = 3 * RunInventory.Level(BoonKind.EmberFists) * (melee ? 1 : .7f)
                    + ((weapon.bonuses & WeaponBonus.Burning) != 0 ? 5 : 0);
                hit.burn += burn * (1 + .4f * RunInventory.Level(BoonKind.Wildfire));
                int level = RunInventory.Level(BoonKind.ColdKnuckles);
                hit.chill += (level > 0 ? .15f + .1f * level : 0) * (melee ? 1 : .7f) + ((weapon.bonuses & WeaponBonus.Freezing) != 0 ? .22f
                    : 0);
                if (PlayerArmor.Full(3) && Helpers.Chance(.3f))
                    hit.burn += 5;
                if (PlayerArmor.Full(4) && Helpers.Chance(.3f))
                    hit.chill += .3f;
                int arc = RunInventory.Level(BoonKind.ChainBop) + ((weapon.bonuses & WeaponBonus.Shocking) != 0 ? 1 : 0);
                if (arc > 0 && melee)
                    ChainLightning(enemy, arc, damage * .4f);
                hitCount++;
                int spk = RunInventory.Level(BoonKind.SparkPlug);
                if (spk > 0 && hitCount % 6 == 0)
                {
                    var target = Enemy.Nearest(place, 12, enemy) ?? enemy;
                    Projectile.Fire(ProjectileKind.Homing, place + Vector3.up * .3f, Vector3.up * 4 + way * 2, 12 + 8 * spk, target.id);
                    SoundPlayer.Play("fire_cast", place, .5f, 1.3f);
                }

                if (cr && RunInventory.Has(BoonKind.CritBananas) && Helpers.Chance(.35f))
                    Loot.Bananas(place, 1);
            }

            Combo();
            RunInventory.dealt += damage;
            DungeonRun.stat.dealt += damage;
            if (damage > DungeonRun.stat.biggest)
                DungeonRun.stat.biggest = damage;
            float amount = Mathf.Clamp01(damage / 60);
            var tint = armor ? new Color(.7f, .75f, .8f) : cr ? new Color(1, .8f, .2f) : Color.white;
            VisualEffects.Number(place + Vector3.up * .15f, Mathf.Max(1, Mathf.RoundToInt(damage)).ToString() + (cr ? "!" : ""), tint,
                (cr ? 1.5f : 1) * (.8f + .5f * amount));
            if (armor)
                VisualEffects.HitSparks(place, way, new Color(.8f, .85f, 1), amount);
            else
                VisualEffects.Splinters(place, way, enemy.type.PieceColor, amount);
            if (armor)
            {
                SoundPlayer.Play("parry", place, .5f, 1.5f);
            }
            else
            {
                SoundPlayer.Play(enemy.HitSound, place, .75f + .25f * amount, 1.1f - .25f * amount);
                if (cr)
                    SoundPlayer.Play("crit", place, .8f);
                else if (melee && (weapon.Type.knock > 1.4f || hit.heavy))
                    SoundPlayer.Play("hit_heavy", place, .6f);
                else if (melee && weapon.kind == WeaponKind.Fist && Helpers.Chance(.3f))
                    SoundPlayer.Play("bonk", place, .35f);
            }

            enemy.LocalHit(damage, way, amount, hit.heavy || hit.slam || hit.thrown);
            enemy.SendHit(hit, damage);
            if (part != null && part.label != null)
                enemy.PartTouched(part, damage);
            return enemy.dead;
        }

        void ChainLightning(Enemy enemy, int count, float damage)
        {
            var from = enemy;
            for (int k = 0; k < count; k++)
            {
                Enemy best = null;
                float bestDistance = 4f * 4f;
                foreach (var otherEnemy in Enemy.All)
                {
                    if (otherEnemy != enemy && otherEnemy != from && !otherEnemy.dead && otherEnemy.Hittable)
                    {
                        float squaredLength = (otherEnemy.Center - from.Center).sqrMagnitude;
                        if (squaredLength < bestDistance)
                        {
                            bestDistance = squaredLength;
                            best = otherEnemy;
                        }
                    }
                }

                if (best == null)
                    break;
                VisualEffects.Bolt(from.Center, best.Center, new Color(.8f, .7f, 1), .035f);
                SoundPlayer.Play("zap", best.Center, .4f, 1.3f);
                best.LocalHit(damage, Vector3.zero, .1f);
                best.SendHit(new HitInfo { stun = .12f }, damage);
                VisualEffects.Number(best.Center + Vector3.up * .2f, Mathf.RoundToInt(damage).ToString(), new Color(.85f, .75f, 1), .7f);
                from = best;
            }
        }

        /// <summary>Shockwave around a point: ground pound, slam, thunder clap.</summary>
        public int Nova(Vector3 point, float radius, float damage, float knock, float stun, Color color, string snd)
        {
            SharedEffects.Send(0, point, new Vector3(radius, 0, 0), color);
            VisualEffects.Shock(point, radius, color, .45f, .8f);
            VisualEffects.Dust(point, 12, radius * .5f, new Color(.5f, .45f, .4f, .45f));
            SoundPlayer.Play(snd, point, 1);
            Atmosphere.AddFlash(point + Vector3.up * .5f, color * 1.6f, radius * 1.8f, .3f);
            int count = 0;
            foreach (var enemy in Enemy.Near(point, radius))
            {
                var delta = (enemy.position - point).Flat();
                delta = delta.sqrMagnitude < .01f ? Vector3.forward : delta.normalized;
                Deal(enemy, damage * (enemy.Boss ? 1 : 1), enemy.Center, (delta + Vector3.up * .5f).normalized,
                    new HitInfo { knock = knock, stun = stun, slam = true }, new Weapon(WeaponKind.Club), false, null, false);
                count++;
            }

            World.HitPropsRadius(point, radius);
            return count;
        }

        void Palm(TrackedHand hand, float imp)
        {
            if (imp > .7f && !HollowWalls.Knock(hand, imp))
            {
                SoundPlayer.Play("palm", hand.position, Mathf.Clamp01(imp / 5) * .7f, hand.climb ? 1.4f : World.biome == Biome.All[4]
                    || World.biome == Biome.All[2] ? 1.32f : World.biome == Biome.All[1] ? .95f : 1.1f);
                ControllerInput.Buzz(hand.index, Mathf.Clamp01(.12f + imp * .09f), .03f);
            }

            // both fists from above your head into the floor
            var trackedHand = PlayerMovement.Instance.hands[1 - hand.index];
            if (hand.normal.y > .7f && hand.downSpeed > 1.9f && Time.time - hand.highAt < .75f && Time.time - trackedHand.highAt < .75f
                && (trackedHand.touch && Time.time - trackedHand.touchAt < .16f || trackedHand.position.y - hand.position.y < .22f
                && -trackedHand.velocity.y > 1.5f) && Time.time > slamAt)
                Slam(hand.downSpeed);
        }

        public void Slam(float speed)
        {
            slamAt = Time.time + .75f;
            var point = (PlayerMovement.Instance.hands[0].position + PlayerMovement.Instance.hands[1].position) * .5f;
            point.y = World.GroundY(point + Vector3.up * .5f);
            float radius = RunInventory.SlamR + Mathf.Clamp(PlayerMovement.Instance.landSpeed * .06f, 0, .6f);
            float damage = 21 * RunInventory.SlamMul * RunInventory.DmgMul(false) * Mathf.Clamp(speed / 3.6f, .8f, 1.5f);
            int count = Nova(point, radius, damage, 4.6f, .35f, new Color(1, .82f, .45f), "slam");
            Projectile.BreakWaves(point);
            SaveSystem.Data.slams += count > 0 ? 1 : 0;
            DungeonRun.stat.slams++;
            ControllerInput.Buzz(0, 1, .18f);
            ControllerInput.Buzz(1, 1, .18f);
            int level = RunInventory.Level(BoonKind.VolcanoSlam);
            if (level > 0)
            {
                for (int i = 0; i < 2 + level; i++)
                {
                    float angle = i * 6.283f / (2 + level) + Helpers.RandomBetween(0, 1);
                    Projectile.Fire(ProjectileKind.Ember, point + Vector3.up * .3f,
                        Helpers.OnCircle(angle, Helpers.RandomBetween(2.5f, 4)) + Vector3.up * Helpers.RandomBetween(4, 5.5f),
                        16 * RunInventory.DmgMul(false), 0);
                }
            }

            if (PlayerMovement.Instance.velocity.y < 3)
                PlayerMovement.Instance.Launch(Vector3.up * 2.4f, true);
        }

        void Land(float s)
        {
            SoundPlayer.Play("palm", PlayerMovement.Instance.Feet, Mathf.Clamp01(s / 8), .7f);
            if (s > 5)
                VisualEffects.Dust(PlayerMovement.Instance.Feet, 5, .6f, new Color(.6f, .55f, .5f, .35f));
        }

        readonly bool[] wasNear = new bool[2];
        Material buddyMat;
    }
}
