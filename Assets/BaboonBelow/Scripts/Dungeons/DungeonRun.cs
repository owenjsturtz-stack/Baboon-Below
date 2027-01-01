using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>One trip into the temple: floors, fights, winning and losing.</summary>
    public static partial class DungeonRun
    {
        public static RunPhase phase = RunPhase.Camp;
        public static bool sparring, daily, won, gaveUp;
        public static bool clearing;
        public static int curse, floor, seed;
        public static RunStats stat = new RunStats();
        public static float startAt, endTime;
        public static Room fight;
        public static bool InFight => fight != null;
        public static int Loop => floor / 6;
        public static int FloorInWorld => floor % 6;

        /// <summary>The world you start in: 0 crypt, 1 forge, 2 crystal. The frozen palace always comes last.</summary>
        public static int first;
        /// <summary>Which world a floor belongs to. The order changes from run to run.</summary>
        public static int Realm(int f)
        {
            int l = f / 6;
            int s = f % 6 / 2;
            if (s == 2)
                return 4;
            var random = new SeededRandom(seed * 31 + l * 977 + 5);
            int intBelow = random.IntBelow(3);
            int o = random.IntBelow(2);
            int b = 0;
            if (l == 0)
                intBelow = Mathf.Clamp(first, 0, 2);
            for (int i = 0, count = 0; i < 3; i++)
            {
                if (i == intBelow)
                    continue;
                if (count++ == o)
                    b = i;
            }

            return s == 0 ? intBelow : b;
        }

        static readonly float[] stageHp = { 1650, 2700, 4500 };
        public static EnemyKind BossKind(int f) => Realm(f) switch
        {
            0 => EnemyKind.Mossjaw,
            1 => EnemyKind.Magmaw,
            2 => EnemyKind.Widow,
            _ => EnemyKind.King
        };
        static readonly Queue<List<(EnemyKind k, EliteKind e)>> waves = new Queue<List<(EnemyKind, EliteKind)>>();
        static readonly Queue<(EnemyKind k, EliteKind e)> pending = new Queue<(EnemyKind, EliteKind)>();
        static float waveAt, nextSpawn, outT, standT, loseAt, endAt;
        static Vector3 exitP;
        static Room exitR;
        static bool leaving;
        static Transform exitT;
        static int fightsDone;
        static SeededRandom random = new SeededRandom(1);
        static int Friends => Mathf.Max(0, Player.All.Count - 1);
        public static float HpMul => (1 + .28f * floor) * Mathf.Pow(1.25f, Loop) * (1 + .6f * Friends) * CurseRules.EnemyHealth
            * FloorEvents.EnemyHealth;
        public static float BossHp => (1 + 1.3f * Loop) * (1 + .75f * Friends) * CurseRules.EnemyHealth;
        public static float DmgMul => (1 + .14f * floor) * Mathf.Pow(1.1f, Loop) * FloorEvents.Hurt;

        static int Fights
        {
            get
            {
                int count = 0;
                foreach (var room in World.rooms)
                {
                    if (room.type == RoomType.Combat || room.type == RoomType.Elite)
                        count++;
                }

                return count;
            }
        }

        static int Cleared
        {
            get
            {
                int count = 0;
                foreach (var room in World.rooms)
                {
                    if ((room.type == RoomType.Combat || room.type == RoomType.Elite) && room.state == RoomState.Done)
                        count++;
                }

                return count;
            }
        }

        /// <summary>How many more fights before the last door opens.</summary>
        public static int SealsLeft => Mathf.Max(0, Mathf.CeilToInt(Fights * .7f) - Cleared);

        static Coroutine loading;
        public static int payout;
        public static readonly string[] Tips =
        {
            "Hit an enemy right when it glints to parry it.",
            "Slap enemy shots with a fast hand to send them back.",
            "Knock enemies into pits. They do not come back.",
            "Raise both hands and smash the floor for a shockwave.",
            "Let go of your weapon in mid swing to throw it.",
            "Beat your chest four times if you have War Cry.",
            "Smash the floor with both hands to stop a shockwave, or push off and hop over it.",
            "Cracked walls hide secret rooms. Hit them.",
            "Knock on the walls. Hollow ones have a secret close by.",
            "A tap does nothing. Swing your whole arm.",
            "Hit a monster hard a few times and it gets dizzy.",
            "Grab a Fuseling with grip and throw it at its friends.",
            "Golden bananas buy new weapons and upgrades in the castle.",
            "A drawn Sun Shield blocks hits all by itself.",
            "Push off with both hands at once to hop higher.",
            "Vines can be grabbed and climbed.",
            "Same kind of boons make each other stronger.",
            "Chests that wobble may bite.",
            "Three pieces of the same armor set give you an extra power.",
            "Grab a pot or a crate with an empty hand and throw it.",
            "Banana Thieves run away. Throw something at them!",
            "Shake your hands to get out of a spider web.",
            "Every level makes you a little stronger, for good.",
            "Relics from secret rooms stay in the castle forever."
        };
        /// <summary>Puts the player in the camp, healthy and with a fresh start.</summary>
        public static void Enter()
        {
            curse = 0;
            daily = false;
            won = false;
            floor = 0;
            FloorEvents.Clear();
            PlayerLevel.gained = 0;
            RunInventory.Reset();
            RunInventory.bananas = 0;
            FightingMoves.Instance.Reset();
            var localPlayer = Player.LocalPlayer;
            localPlayer.down = false;
            localPlayer.maxHp = RunInventory.MaxHp;
            localPlayer.health = localPlayer.maxHp;
            CastleHub.Show();
            phase = RunPhase.Camp;
            PlayerMovement.Instance.frozen = false;
            SoundPlayer.Music("m_camp", false);
            SoundPlayer.Ambience("a_camp");
            SaveSystem.Write();
        }

        // ---------- each frame
        public static void Tick(float deltaTime)
        {
            if (phase != RunPhase.Dungeon)
            {
                if (phase == RunPhase.End && MultiplayerManager.IsHost && Time.unscaledTime - endAt > 90 && !GameManager.testing)
                    MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Camp));
                return;
            }

            FightTick();
            ExitTick(deltaTime);
            if (MultiplayerManager.IsHost && !Player.AnyUp())
            {
                loseAt += Time.unscaledDeltaTime;
                if (loseAt > .9f)
                {
                    loseAt = -99;
                    MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RunEnd).Byte(0).Byte(0));
                }
            }
            else if (loseAt > 0)
            {
                loseAt = 0;
            }

            SpecialRooms.Tick(deltaTime);
            clearing = false;
        }

    }
}
