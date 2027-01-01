using UnityEngine;

namespace BB
{
    /// <summary>Damage, healing, being knocked out and getting up again.</summary>
    public sealed partial class Player
    {
        // ---------- health (only the owner decides about its own health)
        public void Heal(float a, bool show = true)
        {
            if (!local || down || a <= 0)
                return;
            a *= CurseRules.Heal;
            float o = health;
            health = Mathf.Min(maxHp, health + a);
            if (show && health - o >= 1)
            {
                VisualEffects.Number(head + PlayerMovement.Instance.Flat * .7f + Vector3.down * .15f, "+" + Mathf.RoundToInt(health - o),
                    new Color(.5f, 1, .45f), 1);
                HUD.Pulse(new Color(.3f, 1, .35f), .35f);
            }
        }

        /// <summary>True when a drawn shield is between you and the danger.</summary>
        public bool Blocks(Vector3 from, Vector3 place)
        {
            for (int i = 0; i < 2; i++)
            {
                var weaponHand = FightingMoves.Instance.weaponHands[i];
                if (!weaponHand.Drawn || weaponHand.Weapon.kind != WeaponKind.Shield)
                    continue;
                var normal = handRot[i] * Vector3.right * (i == 0 ? -1 : 1);
                var center = hand[i] + normal * .06f;
                var delta = from - center;
                if (Vector3.Dot(delta.normalized, normal) < .25f)
                    continue;
                float t = Vector3.Dot(center - place, normal) / Mathf.Max(.01f, Vector3.Dot(from - place, normal));
                if (t < -.1f || t > 1)
                    continue;
                if (Vector3.Distance(Vector3.Lerp(place, from, Mathf.Clamp01(t)), center) < .46f)
                {
                    Blocked(i, center, normal);
                    return true;
                }
            }

            return false;
        }

        void Blocked(int i, Vector3 center, Vector3 normal)
        {
            SoundPlayer.Play("parry", center, .8f, .85f);
            VisualEffects.HitSparks(center + normal * .05f, normal, new Color(1, .85f, .4f), .7f);
            ControllerInput.Buzz(i, .9f, .1f);
            PlayerMovement.Instance.Launch(-normal.Flat() * 1.6f + Vector3.up * .6f, true);
            invul = Time.time + .25f;
            FightingMoves.Instance.weaponHands[i].Charge(.12f);
        }

        public bool Hurt(float dmg, Vector3 from, float push = 2.4f, Enemy enemy = null, bool pierce = false)
        {
            if (!local || down || DungeonRun.phase == RunPhase.Camp && !DungeonRun.sparring || Time.time < invul || GameManager.cheatGod
                || GameOwner.God)
                return false;
            if (!pierce && Blocks(from, Chest))
                return false;
            int level = BB.RunInventory.Level(BoonKind.IceArmor);
            if (level > 0 && Time.time > iceReady)
            {
                iceReady = Time.time + 13 - 2 * level;
                invul = Time.time + .6f;
                VisualEffects.Ball(Chest, .8f, new Color(.4f, .8f, 1), .4f);
                SoundPlayer.Play("ice_hit", head, .8f);
                HUD.Pulse(new Color(.4f, .8f, 1), .5f);
                ControllerInput.Buzz(0, .5f, .08f);
                ControllerInput.Buzz(1, .5f, .08f);
                return false;
            }

            dmg *= CurseRules.EnemyDamage * (1 - .1f * BB.RunInventory.Level(BoonKind.ThickSkull))
                * (1 - .01f * PlayerArmor.Stat(ArmorStat.Armor)) * (SaveSystem.Data.easy ? .5f : 1);
            dmg = Mathf.Max(1, dmg);
            health -= dmg;
            invul = Time.time + .55f;
            hurtAt = Time.time;
            DungeonRun.stat.taken += dmg;
            SoundPlayer.Play("hurt", head, .8f);
            HUD.Hurt(from, dmg / maxHp);
            ControllerInput.Buzz(0, .8f, .12f);
            ControllerInput.Buzz(1, .8f, .12f);
            if (push > 0 && !PlayerMovement.Instance.frozen)
                PlayerMovement.Instance.Launch((head - from).Flat().normalized * push + Vector3.up * push * .35f, true);
            int ht = BB.RunInventory.Level(BoonKind.HotTemper);
            if (ht > 0)
                BB.RunInventory.hotUntil = Time.time + 5;
            int fn = BB.RunInventory.Level(BoonKind.FrostNova);
            if (fn > 0 && Time.time > novaReady)
            {
                novaReady = Time.time + 8;
                float radius = 2.5f + fn * .5f;
                VisualEffects.Shock(Feet, radius, new Color(.5f, .9f, 1));
                SoundPlayer.Play("ice_hit", head);
                foreach (var e in Enemy.Near(Feet, radius))
                    e.SendHit(new HitInfo { damage = 4, chill = 1.2f, direction = (e.position - Feet).normalized, knock = 1.5f });
            }

            int sf = BB.RunInventory.Level(BoonKind.StaticFur);
            if (sf > 0 && enemy != null && !enemy.dead)
            {
                VisualEffects.Bolt(Chest, enemy.Center, new Color(.8f, .7f, 1));
                SoundPlayer.Play("zap", enemy.Center);
                enemy.SendHit(new HitInfo { damage = 2 + 10 * sf + 10, direction = (enemy.position - head).normalized, knock = 1,
                    stun = .4f });
            }

            FightingMoves.Instance.combo = 0;
            if (health <= 0)
                KnockOut();
            return true;
        }

        void KnockOut()
        {
            health = 0;
            bool lives = !CurseRules.OneLife
                && (BB.RunInventory.livesUsed < BB.RunInventory.Level(BoonKind.NineLives) || BB.RunInventory.secondWind > 0)
                || DungeonRun.sparring;
            if (lives)
            {
                if (!DungeonRun.sparring)
                {
                    if (BB.RunInventory.livesUsed < BB.RunInventory.Level(BoonKind.NineLives))
                        BB.RunInventory.livesUsed++;
                    else
                        BB.RunInventory.secondWind--;
                }

                health = maxHp * .5f;
                invul = Time.time + 2.5f;
                SoundPlayer.Play("revive", head);
                VisualEffects.Shock(Feet, 4, new Color(1, .9f, .4f), .6f, 1.2f);
                HUD.Pulse(new Color(1, .9f, .4f), 1);
                GameMenus.Toast("NOT TODAY!", "You got back up", 3, new Color(1, .9f, .4f));
                foreach (var enemy in Enemy.Near(Feet, 4))
                    enemy.SendHit(new HitInfo { damage = 5, stun = 1.5f, direction = (enemy.position - Feet).normalized, knock = 5 });
                return;
            }

            down = true;
            downAt = Time.time;
            SaveSystem.Data.deaths++;
            SoundPlayer.Play("death", head);
            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Down).Byte(id));
            if (MultiplayerManager.Online && AnyUp())
                GameMenus.Toast("YOU ARE DOWN", "A friend can touch you to help you up", 5, new Color(1, .4f, .3f));
        }

        public static bool AnyUp()
        {
            foreach (var player in All)
            {
                if (!player.down)
                    return true;
            }

            return false;
        }

        public void GetUp(float frac)
        {
            down = false;
            reviveT = 0;
            if (local)
            {
                health = Mathf.Max(health, maxHp * frac);
                invul = Time.time + 2;
                SoundPlayer.Play("revive", head);
                HUD.Pulse(new Color(1, .9f, .4f), .8f);
            }
        }

        /// <summary>Hold a hand on a friend who is down to lift them back up.</summary>
        public static void TickRevive(float deltaTime)
        {
            if (LocalPlayer == null || LocalPlayer.down)
                return;
            foreach (var player in All)
            {
                if (player == LocalPlayer || !player.down)
                {
                    player.reviveT = 0;
                    continue;
                }

                bool touch = false;
                for (int i = 0; i < 2; i++)
                {
                    if (Vector3.Distance(LocalPlayer.hand[i], player.Chest) < .55f)
                    {
                        touch = true;
                        ControllerInput.Buzz(i, .25f, .03f);
                    }
                }

                if (!touch)
                {
                    player.reviveT = Mathf.Max(0, player.reviveT - deltaTime);
                    continue;
                }

                player.reviveT += deltaTime;
                if (Helpers.Chance(deltaTime * 12))
                    VisualEffects.Emit(VisualEffects.T.Glow, player.Chest + Random.insideUnitSphere * .4f, Vector3.up, .12f, .6f,
                        new Color(1, .9f, .4f));
                if (player.reviveT > 1.8f)
                {
                    player.reviveT = 0;
                    SaveSystem.Data.revives++;
                    MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Up).Byte(player.id).Float(.45f));
                }
            }
        }
    }
}
