using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>What happens when somebody enters a room.</summary>
    public static partial class DungeonRun
    {
        public static void ReadEnter(MessageBuffer message, int from)
        {
            int i = message.Byte();
            if (i >= World.rooms.Count)
                return;
            var room = World.rooms[i];
            bool first = !room.taken;
            room.taken = true;
            room.seen = true;
            if (first && !room.Fight && room.type != RoomType.Start)
            {
                if (from == MultiplayerManager.myId)
                {
                    GameMenus.Toast(World.TypeName[(int)room.type].ToUpper(), Hint(room.type), 2.6f, World.TypeCol(room.type));
                    if (room.type == RoomType.Secret)
                        SoundPlayer.Jingle("j_clear");
                }
            }

            if (MultiplayerManager.IsHost && room.Fight && room.state == RoomState.Fresh && fight == null)
                StartRoom(room);
        }

        static string Hint(RoomType roomType) => roomType switch
        {
            RoomType.Treasure => "Grab the chest",
            RoomType.Shop => "Spend your bananas",
            RoomType.Shrine => "Pick a strong boon",
            RoomType.Cursed => "Power has a price",
            RoomType.Challenge => "Grab every orb in time",
            RoomType.Rest => "Rest or train",
            RoomType.Exit => "Drop into the hole",
            RoomType.Climb => "The chest is on top of the tower",
            RoomType.Arena => "Pull the lever if you dare",
            RoomType.Levers => "Watch the runes, then copy them",
            RoomType.Well => "Throw in some bananas",
            RoomType.Smith => "Better weapons for bananas",
            RoomType.Idol => "Lift it if you dare",
            _ => ""
        };
        public static void StartRoom(Room room)
        {
            waves.Clear();
            pending.Clear();
            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RoomStart).Byte(room.id).Float(MultiplayerManager.Clock));
            if (room.type == RoomType.Boss)
            {
                pending.Enqueue((BossKind(floor), EliteKind.None));
                nextSpawn = Time.time + 1.4f;
                return;
            }

            if (room.type == RoomType.Treasure)
                return;
            var random = new SeededRandom(room.seed + 991);
            int count = Player.All.Count;
            float area = (room.open > 0 ? room.open : room.width * room.height) / 63f;
            float bud = (11 + 3.1f * Mathf.Min(floor, 9)) * Mathf.Clamp(area, .85f, 1.25f) * (1 + .45f * (count - 1))
                * (room.type == RoomType.Elite ? .8f : room.type == RoomType.Arena ? 1.5f : room.type == RoomType.Captive ? .85f
                : 1) * FloorEvents.Crowd;
            bool tough = room.type == RoomType.Elite || room.type == RoomType.Arena;
            bool thief = floor > 0 && room.type != RoomType.Captive && random.Chance(.16f);
            if (floor == 0 && fightsDone == 0)
                bud *= .55f;
            else if (floor == 0 && fightsDone == 1)
                bud *= .8f;
            int wn = bud < 9 ? 1 : bud < 19 ? 2 : bud < 34 ? 3 : 4;
            var pool = Pool();
            float left = 0;
            for (int w = 0; w < wn; w++)
            {
                left += bud / wn;
                var l = new List<(EnemyKind, EliteKind)>();
                if (w == 0 && thief)
                    l.Add((EnemyKind.Thief, EliteKind.None));
                if (tough && w == wn - 1)
                {
                    int ec = 1 + (floor >= 4 ? 1 : 0) + (room.type == RoomType.Arena ? 1 : 0);
                    for (int i = 0; i < ec; i++)
                        l.Add((random.Pick(new[] { EnemyKind.Rattler, EnemyKind.Shellback, floor >= 2 ? EnemyKind.Hexer
                            : EnemyKind.Sporeling, floor >= 2 ? EnemyKind.Skitter : EnemyKind.Gloop, floor >= 2 ? EnemyKind.Brute
                            : EnemyKind.Rattler, floor >= 4 ? EnemyKind.Guard : EnemyKind.Shellback }), RollEl(random)));
                    left -= 5 * ec;
                }

                while (left >= 2 && l.Count < 7)
                {
                    var kind = PickKind(pool, random, left);
                    for (int again = 0; again < 6 && !FitsInto(l, kind); again++)
                        kind = PickKind(pool, random, left);
                    if (floor >= 2 && random.Chance(.07f * CurseRules.Elite))
                    {
                        l.Add((kind, RollEl(random)));
                        left -= EnemyType.All[(int)kind].cost * 2;
                    }
                    else
                    {
                        l.Add((kind, EliteKind.None));
                        left -= EnemyType.All[(int)kind].cost;
                    }
                }

                waves.Enqueue(l);
            }

            waveAt = Time.time + .9f;
            nextSpawn = Time.time + .9f;
        }

        /// <summary>Keeps a wave easy to read: at most three of a kind, one witch, and a heavy monster never comes together with fast hunters.</summary>
        static bool FitsInto(List<(EnemyKind kind, EliteKind elite)> wave, EnemyKind kind)
        {
            int same = 0;
            bool heavy = false;
            bool fast = false;
            foreach (var monster in wave)
            {
                if (monster.kind == kind)
                    same++;
                heavy |= IsHeavy(monster.kind);
                fast |= monster.kind == EnemyKind.Skitter;
            }

            if (same >= (kind == EnemyKind.Hexer ? 1 : 3))
                return false;
            return !(IsHeavy(kind) && (fast || heavy && floor < 4)) && !(kind == EnemyKind.Skitter && heavy);
        }

        static bool IsHeavy(EnemyKind kind) => kind == EnemyKind.Shellback || kind == EnemyKind.Brute;

        static EliteKind RollEl(SeededRandom random) => (EliteKind)(1 + random.IntBelow(6));
        static float[] Pool()
        {
            int realm = Realm(floor);
            var o = new float[EnemyType.All.Length];
            float[] w = realm switch
            {
                0 => new float[] { 3, 3, 2, 2, 1.2f, 0, 0, 0 },
                1 => new float[] { 1, 2, 1.2f, 1, 2, 3, 1, 2 },
                2 => new float[] { 1, 1.5f, 1, 1.5f, 2, 1.5f, 3, 3 },
                _ => new float[] { .5f, 1, 1.3f, .4f, .8f, 1.6f, 2, 1 }
            };
            w.CopyTo(o, 0);
            o[(int)EnemyKind.Brute] = realm == 0 ? 1 : realm == 1 ? 1.2f : .6f;
            o[(int)EnemyKind.Wisp] = realm == 2 ? 1.8f : realm == 4 ? 3 : 0;
            o[(int)EnemyKind.Guard] = realm == 4 ? 3 : 0;
            for (int i = 0; i < o.Length; i++)
            {
                if (floor < EnemyType.All[i].from)
                    o[i] = 0;
            }

            if (floor == 0 && fightsDone == 0)
            {
                o[2] = 0;
                o[3] = 0;
            }

            return o;
        }

        static EnemyKind PickKind(float[] w, SeededRandom random, float left)
        {
            for (int i = 0; i < 12; i++)
            {
                int weighted = random.Weighted(w);
                if (EnemyType.All[weighted].cost <= left + .5f)
                    return (EnemyKind)weighted;
            }

            return EnemyKind.Gloop;
        }

        public static void ReadRoomStart(MessageBuffer message)
        {
            int i = message.Byte();
            if (i >= World.rooms.Count)
                return;
            var room = World.rooms[i];
            fight = room;
            room.state = RoomState.Fight;
            room.seen = true;
            room.enterAt = message.Float();
            outT = 0;
            SoundPlayer.Play("door_lock", room.center, .9f);
            SoundPlayer.Fight(true);
            if (room.type == RoomType.Boss)
            {
                var bossKind = BossKind(floor);
                var enemyType = EnemyType.All[(int)bossKind];
                SoundPlayer.Music("m_boss", false);
                SoundPlayer.Jingle("j_boss");
                GameMenus.Toast(enemyType.name, bossKind == EnemyKind.Mossjaw ? "Smash the crystals on its fists!"
                    : bossKind == EnemyKind.Magmaw ? "Hit its head after it bites. Feed it bombs!" : bossKind == EnemyKind.Widow
                    ? "Smash her legs to bring her down!" : "Parry the clap. Slam the floor to stop shockwaves!", 4.5f,
                    new Color(1, .5f, .35f));
            }
            else if (room.type == RoomType.Arena)
            {
                GameMenus.Toast("THE ARENA", "Survive every wave", 2.4f, new Color(1, .45f, .35f));
            }
            else if (room.type == RoomType.Captive)
            {
                GameMenus.Toast("FREE THE PRISONER", "Beat the guards", 2.2f, new Color(1, .85f, .5f));
            }
            else if (room.type == RoomType.Elite)
            {
                GameMenus.Toast("ELITE FIGHT", "Something big is here", 2, new Color(1, .45f, .35f));
            }
        }

        static bool Left()
        {
            foreach (var enemy in Enemy.All)
            {
                if (!enemy.dead && enemy.kind != EnemyKind.Dummy && !(enemy.kind == EnemyKind.Mimic && enemy.state == EnemyState.Hide))
                    return true;
            }

            return false;
        }

        static Vector3 SpawnSpot(Room room)
        {
            var best = room.center;
            float bs = -1e9f;
            for (int i = 0; i < 14; i++)
            {
                if (room.spots.Count == 0)
                    break;
                var start = room.spots[UnityEngine.Random.Range(0, room.spots.Count)];
                float near = 99;
                foreach (var player in Player.All)
                {
                    if (!player.down)
                        near = Mathf.Min(near, (player.head - start).Flat().magnitude);
                }

                float sc = near < 2.4f ? near - 20 : -Mathf.Abs(near - 4.5f);
                foreach (var enemy in Enemy.All)
                {
                    if ((enemy.position - start).Flat().sqrMagnitude < 1)
                        sc -= 6;
                }

                sc += Helpers.Rand;
                if (sc > bs)
                {
                    bs = sc;
                    best = start;
                }
            }

            return best;
        }

    }
}
