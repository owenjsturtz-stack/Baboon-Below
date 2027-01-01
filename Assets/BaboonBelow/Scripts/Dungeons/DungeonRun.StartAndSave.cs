using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Starting a run, saving it and going on with it later.</summary>
    public static partial class DungeonRun
    {
        // ---------- starting
        public static void Begin(bool asDaily, int realm = -1)
        {
            if (!MultiplayerManager.IsHost || phase != RunPhase.Camp)
                return;
            var date = DateTime.Now;
            int s = asDaily ? date.Year * 10000 + date.Month * 100 + date.Day : UnityEngine.Random.Range(1, 1 << 29);
            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RunStart).Int(s).Byte(asDaily ? 0
                : SaveSystem.Data.curse).Byte(asDaily).Float(MultiplayerManager.Clock).Byte(asDaily ? s % 3 : realm >= 0 ? realm : Pick()));
        }

        static int Pick()
        {
            var l = new List<int>();
            for (int i = 0; i < 3; i++)
            {
                if ((SaveSystem.Data.realms & 1 << i) != 0)
                    l.Add(i);
            }

            return SaveSystem.Data.runs == 0 || l.Count == 0 ? 0 : l[UnityEngine.Random.Range(0, l.Count)];
        }

        public static void ReadStart(MessageBuffer message)
        {
            seed = message.Int();
            curse = message.Byte();
            daily = message.Bool();
            startAt = message.Float();
            first = message.Byte();
            if (!MultiplayerManager.Online)
                SaveSystem.Data.run.on = false;
            NewRun();
            Load(0);
        }

        static void NewRun(bool count = true)
        {
            floor = 0;
            won = gaveUp = false;
            stat = new RunStats();
            RunInventory.Reset();
            FightingMoves.Instance.Reset();
            fightsDone = 0;
            if (daily)
            {
                var random = new SeededRandom(seed);
                RunInventory.weapons[1] = new Weapon((WeaponKind)(1 + random.IntBelow(WeaponType.All.Length - 1)));
            }

            var localPlayer = Player.LocalPlayer;
            localPlayer.down = false;
            localPlayer.maxHp = RunInventory.MaxHp;
            localPlayer.health = localPlayer.maxHp;
            if (count)
                SaveSystem.Data.runs++;
            SaveSystem.Dirty();
        }

        /// <summary>Remembers the run at the start of every floor. Only when you play alone.</summary>
        static void Keep()
        {
            if (MultiplayerManager.Online || floor < 1)
                return;
            var savedRun = SaveSystem.Data.run;
            savedRun.on = true;
            savedRun.daily = daily;
            savedRun.won = won;
            savedRun.seed = seed;
            savedRun.realms = first;
            savedRun.floor = floor;
            savedRun.curse = curse;
            savedRun.kills = RunInventory.kills;
            savedRun.bananas = RunInventory.bananas;
            savedRun.golden = RunInventory.golden;
            savedRun.rerolls = RunInventory.rerolls;
            savedRun.lives = RunInventory.livesUsed;
            savedRun.wind = RunInventory.secondWind;
            savedRun.floorsDone = RunInventory.floorsDone;
            savedRun.time = MultiplayerManager.Clock - startAt;
            savedRun.hp = Player.LocalPlayer.health;
            savedRun.bonusHp = RunInventory.bonusHp;
            savedRun.dealt = RunInventory.dealt;
            savedRun.boon = (int[])RunInventory.boon.Clone();
            savedRun.wpn = new[] { BanHammer.Spare(RunInventory.weapons[0].Pack), BanHammer.Spare(RunInventory.weapons[1].Pack) };
            savedRun.back = RunInventory.back.Pack;
            savedRun.order = new List<int>(RunInventory.order);
            savedRun.stat = JsonUtility.FromJson<RunStats>(JsonUtility.ToJson(stat));
            SaveSystem.Write();
        }

        /// <summary>Goes on with a run you left earlier, at the start of the floor you were on.</summary>
        public static void Resume()
        {
            var savedRun = SaveSystem.Data.run;
            if (!savedRun.on || MultiplayerManager.Online || phase != RunPhase.Camp || savedRun.boon == null || savedRun.wpn == null
                || savedRun.wpn.Length < 2)
                return;
            seed = savedRun.seed;
            first = savedRun.realms;
            curse = savedRun.curse;
            daily = savedRun.daily;
            NewRun(false);
            won = savedRun.won;
            startAt = MultiplayerManager.Clock - savedRun.time;
            for (int i = 0; i < RunInventory.boon.Length && i < savedRun.boon.Length; i++)
                RunInventory.boon[i] = Mathf.Clamp(savedRun.boon[i], 0, BoonType.All[i].maxLevel);
            RunInventory.order.Clear();
            foreach (int i in savedRun.order)
            {
                if (i >= 0 && i < RunInventory.boon.Length)
                    RunInventory.order.Add(i);
            }

            for (int i = 0; i < 2; i++)
                FightingMoves.Instance.weaponHands[i].Weapon = Weapon.Unpack(savedRun.wpn[i]);
            RunInventory.back = Weapon.Unpack(savedRun.back);
            RunInventory.bananas = savedRun.bananas;
            RunInventory.golden = savedRun.golden;
            RunInventory.rerolls = savedRun.rerolls;
            RunInventory.livesUsed = savedRun.lives;
            RunInventory.secondWind = savedRun.wind;
            RunInventory.kills = savedRun.kills;
            RunInventory.floorsDone = savedRun.floorsDone;
            RunInventory.bonusHp = savedRun.bonusHp;
            RunInventory.dealt = savedRun.dealt;
            stat = savedRun.stat ?? new RunStats();
            fightsDone = 9;
            var localPlayer = Player.LocalPlayer;
            localPlayer.maxHp = RunInventory.MaxHp;
            localPlayer.health = Mathf.Clamp(savedRun.hp, localPlayer.maxHp * .3f, localPlayer.maxHp);
            Load(savedRun.floor);
        }

        public static void Load(int f)
        {
            GameManager.Instance.StopCoroutine("LoadFloor");
            if (loading != null)
                GameManager.Instance.StopCoroutine(loading);
            loading = GameManager.Instance.StartCoroutine(LoadFloor(f, null));
        }

        static IEnumerator LoadFloor(int f, Action after)
        {
            phase = RunPhase.Loading;
            leaving = true;
            GameMenus.Close();
            HUD.Black(true);
            PlayerMovement.Instance.frozen = true;
            SoundPlayer.Fight(false);
            float now = Time.unscaledTime;
            while (!HUD.IsBlack && Time.unscaledTime - now < 1)
                yield return null;
            CastleHub.Hide();
            Wipe();
            floor = f;
            FloorEvents.Roll(seed, f);
            var biome = Biome.All[Realm(f)];
            GameMenus.ClearToasts();
            string sub = biome.name + (Loop > 0 ? "  -  DEEPER " + Loop : "");
            LoadingScreen.Show("FLOOR " + (f + 1), "<color=#FFE6A8><size=130%>" + sub + "</size></color>\n" + RandomTip,
                new Color(1, .86f, .42f));
            yield return null;
            yield return World.Build(seed, f);
            {
                var enemyKinds = new List<EnemyKind> { EnemyKind.Mimic };
                var pool = Pool();
                if (floor > 0)
                    enemyKinds.Add(EnemyKind.Thief);
                for (int i = 0; i < pool.Length; i++)
                {
                    if (pool[i] > 0 || floor == 0 && i < 4)
                        enemyKinds.Add((EnemyKind)i);
                }

                if (FloorInWorld % 2 == 1)
                {
                    enemyKinds.Add(BossKind(floor));
                    if (BossKind(floor) == EnemyKind.Widow && !enemyKinds.Contains(EnemyKind.Skitter))
                        enemyKinds.Add(EnemyKind.Skitter);
                }

                yield return Enemy.Warm(enemyKinds);
            }

            SpecialRooms.Dress(new SeededRandom(seed ^ (f * 7919 + 13)));
            random = new SeededRandom(seed + f * 131 + MultiplayerManager.myId * 77);
            yield return null;
            var room = World.rooms[0];
            var target = room.links.Count > 0 ? (room.links[0].middle - room.center).Flat() : Vector3.forward;
            var side = Helpers.OnCircle(MultiplayerManager.myId * 1.57f, Player.All.Count > 1 ? .7f : 0);
            PlayerMovement.Instance.Teleport(room.center + side, Helpers.YawOf(target));
            PlayerMovement.Instance.frozen = false;
            room.seen = true;
            room.state = RoomState.Done;
            SoundPlayer.Music(biome.music, true);
            SoundPlayer.Ambience(biome.ambientSound);
            phase = RunPhase.Dungeon;
            leaving = false;
            standT = 0;
            loseAt = 0;
            var localPlayer = Player.LocalPlayer;
            if (localPlayer.down)
                localPlayer.GetUp(.5f);
            localPlayer.invul = Time.time + 1.5f;
            SaveSystem.Data.bestFloor = Mathf.Max(SaveSystem.Data.bestFloor, floor + 1);
            if (daily)
                SaveSystem.Data.dailyBest = Mathf.Max(SaveSystem.Data.dailyBest, floor + 1);
            SaveSystem.Dirty();
            Achievement.Check();
            loading = null;
            if (after == null)
                Keep();
            after?.Invoke();
            GameManager.Replay();
            while (Time.unscaledTime - now < 1.4f)
                yield return null;
            LoadingScreen.Hide();
            HUD.Black(false);
            GameMenus.Toast("FLOOR " + (f + 1), sub, 3.2f, new Color(1, .86f, .42f));
            FloorEvents.Announce();
            if (MultiplayerManager.IsHost)
                SpecialRooms.HostFill();
            if (f == 0 && RunInventory.UpgradeLevel(UpgradeKind.Head) > 0)
                Rewards.Boons(World.Free(room, room.center + target.normalized * 1.3f), 0, room, false);
            if (f == 0 && !SaveSystem.Data.tutorial)
                GameMenus.Toast("PICK A DOOR", "Walk up to it and it opens", 5, new Color(1, .86f, .42f));
        }

        /// <summary>Removes everything that belonged to the last floor.</summary>
        public static void Wipe()
        {
            Enemy.ClearAll();
            Projectile.ClearAll();
            Loot.Clear();
            GameMenus.ClearThings();
            VisualEffects.ClearAll();
            NpcBaboon.Clear();
            waves.Clear();
            pending.Clear();
            fight = null;
            exitR = null;
            exitT = null;
            clearing = false;
            GameMenus.holding[0] = GameMenus.holding[1] = 0;
            HUD.wait = "";
            foreach (var weaponHand in FightingMoves.Instance.weaponHands)
            {
                weaponHand.thrown = false;
                weaponHand.whirl = 0;
            }

            PlayerMovement.Instance.speedMul = 1;
            RunInventory.bonusHp += 0;
        }

        // ---------- rooms
        /// <summary>The local player walked into a new room.</summary>
        public static void Entered(Room room)
        {
            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RoomEnter).Byte(room.id));
        }

    }
}
