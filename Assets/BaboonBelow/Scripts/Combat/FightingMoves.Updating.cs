using UnityEngine;

namespace BB
{
    /// <summary>What the fighting moves do in every frame, and what follows after a kill.</summary>
    public sealed partial class FightingMoves
    {
        // ---------- each frame
        public void Tick(float deltaTime)
        {
            weaponHands[0].Tick(deltaTime);
            weaponHands[1].Tick(deltaTime);
            if (combo > 0 && Time.time - comboAt > 3.2f)
                combo = 0;
            var localPlayer = Player.LocalPlayer;
            if (localPlayer == null || localPlayer.down)
            {
                Extras(deltaTime, false);
                return;
            }

            var movement = PlayerMovement.Instance;
            if (Time.time < lungeUntil)
            {
                foreach (var enemy in Enemy.Near(movement.Feet, 1.3f))
                {
                    if (lunged.Add(enemy.id))
                        Deal(enemy, lungeDmg, enemy.Center, movement.velocity.normalized, new HitInfo { knock = 4, stun = .4f },
                            new Weapon(WeaponKind.Spear), false);
                }

                if (Helpers.Chance(.7f))
                    VisualEffects.Emit(VisualEffects.T.Glow, movement.Chest + Random.insideUnitSphere * .3f, -movement.velocity * .2f, .1f,
                        .3f, new Color(.5f, 1, .85f));
            }
            else if (lunged.Count > 0)
            {
                lunged.Clear();
            }

            // clapping
            var trackedHand = movement.hands[0];
            var R = movement.hands[1];
            float distance = Vector3.Distance(trackedHand.position, R.position);
            float alignment = Vector3.Dot(trackedHand.localVel - R.localVel, (R.position - trackedHand.position).normalized);
            int level = RunInventory.Level(BoonKind.ThunderClap);
            if (distance < .17f && lastClapD >= .17f && alignment > 2.2f && Time.time > clapAt)
            {
                if (level > 0 && !weaponHands[0].Drawn && !weaponHands[1].Drawn)
                {
                    clapAt = Time.time + 5;
                    var point = movement.Feet;
                    int count = Nova(point, 4.2f, (16 + 10 * level) * RunInventory.DmgMul(false), 3, 1.1f, new Color(.8f, .7f, 1), "clap");
                    foreach (var enemy in Enemy.Near(point, 4.2f))
                        VisualEffects.Bolt((trackedHand.position + R.position) * .5f, enemy.Center, new Color(.8f, .7f, 1));
                    SoundPlayer.Play("thunder", point, .7f);
                }
                else
                {
                    clapAt = Time.time + .4f;
                    SoundPlayer.Play("slap", trackedHand.position, .6f);
                }

                ControllerInput.Buzz(0, .7f, .06f);
                ControllerInput.Buzz(1, .7f, .06f);
            }

            lastClapD = distance;
            // hooting and high fives
            bool hb = ControllerInput.Left.buttonB || ControllerInput.Right.buttonB;
            if (hb && !hootWas && Time.time > hootAt)
            {
                hootAt = Time.time + .45f;
                float randomBetween = Helpers.RandomBetween(.8f, 1.35f);
                string text = Helpers.Chance(.75f) ? "ooh" : "cheer";
                SoundPlayer.Play(text, movement.head, .9f, randomBetween);
                SharedEffects.Send(text == "ooh" ? 4 : 5, movement.head, new Vector3(randomBetween, 0, 0), Color.white);
            }

            hootWas = hb;
            if (MultiplayerManager.Online && Time.time > fiveAt)
            {
                foreach (var player in Player.All)
                {
                    if (player.local || player.down)
                        continue;
                    bool hit = false;
                    foreach (var h in movement.hands)
                    {
                        for (int k = 0; k < 2; k++)
                        {
                            if ((h.position - player.hand[k]).sqrMagnitude < .19f * .19f && h.Speed > .7f)
                            {
                                hit = true;
                                ControllerInput.Buzz(h.index, 1, .14f);
                            }
                        }
                    }

                    if (!hit)
                        continue;
                    fiveAt = Time.time + 6;
                    var place = (movement.head + player.head) * .5f;
                    SoundPlayer.Play("slap", place, 1);
                    SoundPlayer.Play("cheer", place, .7f, 1.2f);
                    VisualEffects.Burst(VisualEffects.T.Star, place, 14, 2.4f, .2f, .7f, new Color(1, .9f, .4f));
                    GameMenus.Toast("HIGH FIVE!", "", 1.2f, new Color(1, .9f, .4f));
                    foreach (var weaponHand in weaponHands)
                        weaponHand.Charge(.5f);
                    localPlayer.Heal(8, false);
                    break;
                }
            }

            // chest beating
            foreach (var h in movement.hands)
            {
                var center = movement.head + Vector3.down * .27f + movement.Flat * .06f;
                float dc = Vector3.Distance(h.position, center);
                bool near = dc < .20f;
                if (near && !wasNear[h.index] && h.Speed > .9f && !weaponHands[h.index].Drawn)
                {
                    beat[beats++ & 3] = Time.time;
                    SoundPlayer.Play("palm", h.position, .8f, .75f);
                    ControllerInput.Buzz(h.index, .5f, .05f);
                    if (Time.time - beat[beats & 3] < 1.9f && Time.time > cryAt)
                    {
                        cryAt = Time.time + 14;
                        System.Array.Clear(beat, 0, 4);
                        int wc = RunInventory.Level(BoonKind.WarCry);
                        SoundPlayer.Play("cheer", movement.head, .9f);
                        if (wc > 0)
                        {
                            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Cry).Float(.2f + .1f * wc));
                        }
                        else
                        {
                            cryAt = Time.time + 3;
                            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Cry).Float(0));
                        }
                    }
                }

                wasNear[h.index] = near;
            }

            int sr = RunInventory.Level(BoonKind.StormRunner);
            if (sr > 0 && movement.velocity.magnitude > 3 && Time.time > runnerAt)
            {
                var enemy = Enemy.Nearest(movement.head, 5.5f, null);
                if (enemy != null)
                {
                    runnerAt = Time.time + .8f;
                    VisualEffects.Bolt(movement.Chest, enemy.Center, new Color(.8f, .7f, 1), .04f);
                    SoundPlayer.Play("zap", enemy.Center, .5f, 1.2f);
                    Deal(enemy, (8 + 6 * sr) * RunInventory.DmgMul(false), enemy.Center, Vector3.zero, new HitInfo { stun = .1f },
                        new Weapon(WeaponKind.Fist), false, null, false);
                }
            }

            Extras(deltaTime, true);
        }

        void Extras(float deltaTime, bool on)
        {
            int count = on && DungeonRun.phase == RunPhase.Dungeon ? RunInventory.Level(BoonKind.OrbitSkulls) : 0;
            for (int i = 0; i < 4; i++)
            {
                if (i >= count)
                {
                    if (skulls[i])
                        skulls[i].gameObject.SetActive(false);
                    continue;
                }

                if (!skulls[i])
                    skulls[i] = Helpers.NewObject("skull", GameManager.Instance.transform, AssetLoader.Mesh("skull"),
                        AssetLoader.Char("Items")).transform;
                skulls[i].gameObject.SetActive(true);
                float angle = Time.time * 2.6f + i * 6.283f / count;
                var point = PlayerMovement.Instance.Chest + Helpers.OnCircle(angle, 1.05f)
                    + Vector3.up * Mathf.Sin(Time.time * 3 + i) * .12f;
                skulls[i].SetPositionAndRotation(point, Quaternion.LookRotation(Helpers.OnCircle(angle + 1.57f, 1)));
                skulls[i].localScale = Vector3.one * 1.25f;
                for (int k = Enemy.All.Count - 1; k >= 0; k--)
                {
                    var enemy = Enemy.All[k];
                    if (enemy.dead || !enemy.Hittable || skullCd.TryGetValue(enemy.id, out var t) && Time.time < t)
                        continue;
                    if (enemy.Touch(point, .17f, out var place) != null)
                    {
                        skullCd[enemy.id] = Time.time + .7f;
                        Deal(enemy, 11 * RunInventory.DmgMul(false), place,
                            (enemy.position - PlayerMovement.Instance.head).Flat().normalized, new HitInfo { knock = 1.2f },
                            new Weapon(WeaponKind.Fist), false, null, false);
                    }
                }
            }

            int lb = on && DungeonRun.phase == RunPhase.Dungeon ? RunInventory.Level(BoonKind.LittleBuddy) : 0;
            if (lb == 0)
            {
                if (buddy)
                    buddy.gameObject.SetActive(false);
                return;
            }

            if (!buddy)
            {
                buddy = new GameObject("buddy").transform;
                buddy.SetParent(GameManager.Instance.transform, false);
                var created = Object.Instantiate(Resources.Load<GameObject>("Models/Gloop"), buddy);
                var material = AssetLoader.Char("Gloop", true);
                material.SetColor(ShaderIds.Tint, new Color(1, .8f, .3f));
                material.SetFloat(ShaderIds.TintOn, 1);
                buddyMat = material;
                foreach (var renderer in created.GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterial = material;
                    Helpers.Plain(renderer);
                }

                buddy.localScale = Vector3.one * .42f;
                buddyP = PlayerMovement.Instance.Feet;
            }

            buddy.gameObject.SetActive(true);
            var want = PlayerMovement.Instance.Feet - PlayerMovement.Instance.Flat * .7f + Vector3.Cross(Vector3.up,
                PlayerMovement.Instance.Flat) * .7f;
            if ((want - buddyP).sqrMagnitude > 36)
                buddyP = want;
            var flat = (want - buddyP).Flat();
            float hop = Mathf.Abs(Mathf.Sin(Time.time * 7)) * Mathf.Clamp01(flat.magnitude) * .25f;
            buddyP += Vector3.ClampMagnitude(flat, 1) * deltaTime * 5;
            buddyP.y = World.GroundY(buddyP + Vector3.up);
            var nearest = Enemy.Nearest(buddyP, 9, null);
            buddy.position = buddyP + Vector3.up * hop;
            buddy.rotation = Quaternion.Slerp(buddy.rotation,
                Quaternion.LookRotation((nearest != null ? nearest.position - buddyP : PlayerMovement.Instance.Flat).Flat()
                + Vector3.forward * .001f), deltaTime * 8);
            Atmosphere.Probe(buddyP, buddyMat);
            if (nearest != null && Time.time > buddyAt)
            {
                buddyAt = Time.time + 1.5f;
                SoundPlayer.Play("gloop_hop", buddyP, .5f, 1.5f);
                Projectile.Fire(ProjectileKind.Spit, buddyP + Vector3.up * .25f,
                    (nearest.Center - buddyP - Vector3.up * .25f).normalized * 9, (8 + 6 * lb) * RunInventory.DmgMul(false), 0);
            }
        }

        /// <summary>Called on the headset of whoever beat the enemy.</summary>
        public void OnKill(Enemy enemy, HitInfo hit)
        {
            if (GameOwner.Hammer)
                VisualEffects.Number(enemy.Center + Vector3.up * .55f, "BANNED!", new Color(1, .35f, .25f), 1.7f);
            RunInventory.kills++;
            SaveSystem.Data.kills++;
            SaveSystem.Data.kindKills[Mathf.Min(23, (int)enemy.kind)]++;
            if (hit.thrown)
                SaveSystem.Data.thrown++;
            SaveSystem.Dirty();
            int level = RunInventory.Level(BoonKind.Vampire);
            if (level > 0)
                Player.LocalPlayer.Heal(1 + level, false);
            foreach (var weaponHand in weaponHands)
            {
                if (weaponHand.Drawn && (weaponHand.Weapon.bonuses & WeaponBonus.Vampiric) != 0)
                {
                    Player.LocalPlayer.Heal(2, false);
                    break;
                }
            }

            int gt = RunInventory.Level(BoonKind.GoldenTouch);
            if (gt > 0 && Helpers.Chance(.02f * gt) && enemy.kind != EnemyKind.Dummy)
                Loot.Golden(enemy.Center, 1);
            int md = RunInventory.Level(BoonKind.Meltdown);
            if (md > 0 && enemy.Burning)
            {
                var point = enemy.Center;
                float radius = 2.7f;
                SharedEffects.Send(2, point, new Vector3(radius, 0, 0), new Color(1, .5f, .15f));
                VisualEffects.Boom(point, radius, new Color(1, .5f, .15f));
                SoundPlayer.Play("fire_hit", point, .9f);
                foreach (var otherEnemy in Enemy.Near(point.WithY(0), radius))
                {
                    if (otherEnemy != enemy)
                        Deal(otherEnemy, (18 + 12 * md) * RunInventory.DmgMul(false), otherEnemy.Center,
                            (otherEnemy.Center - point).normalized, new HitInfo { knock = 2, burn = 4 }, new Weapon(WeaponKind.Fire), false,
                            null, false);
                }
            }

            if (enemy.Frozen && RunInventory.Has(BoonKind.Shatter))
            {
                for (int i = 0; i < 5; i++)
                    Projectile.Fire(ProjectileKind.Shard, enemy.Center, Helpers.OnCircle(i * 1.257f, 11) + Vector3.up,
                        9 * RunInventory.Level(BoonKind.Shatter) * RunInventory.DmgMul(false), 0);
            }
        }
    }
}
