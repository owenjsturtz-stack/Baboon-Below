using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The newer rooms: tower, arena, lever riddle, wishing well, smith and the prisoner.</summary>
    public static partial class SpecialRooms
    {
        sealed class LeverRiddle
        {
            public Room room;
            public readonly List<Lever> levers = new List<Lever>();
            public readonly List<Transform> rune = new List<Transform>();
            public readonly List<Vector3> positions = new List<Vector3>();
            public int[] solution;
            public int done;
            public int demo = -1;
            public float next, litTime;
            public int litI = -1;
            public bool solved;
            public TMPro.TextMeshPro text;
        }

        static readonly List<LeverRiddle> riddles = new List<LeverRiddle>();
        static readonly Dictionary<int, Action> onAct = new Dictionary<int, Action>();
        static readonly Color[] runeCol =
        {
            new Color(1, .35f, .3f),
            new Color(.35f, .75f, 1),
            new Color(.45f, 1, .45f),
            new Color(1, .85f, .3f)
        };
        static readonly int[] runeIcon = { 4, 9, 12, 3 };
        /// <summary>Something in a room was used. The host decides, then everybody sees it.</summary>
        static void UseObject(Room room, int code, int arg = 0) =>
            MultiplayerManager.ToHost(MultiplayerManager.Begin(GameEvent.Act).Byte(room.id).Byte(code).Byte(arg));
        public static void ReadAct(MessageBuffer message)
        {
            int id = message.Byte();
            int code = message.Byte();
            int arg = message.Byte();
            if (id >= World.rooms.Count)
                return;
            var room = World.rooms[id];
            if (code < 100)
            {
                if (!MultiplayerManager.IsHost)
                    return;
                if (code == 1 && (room.state != RoomState.Fresh || DungeonRun.InFight))
                    return;
                MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Act).Byte(id).Byte(code + 100).Byte(arg));
                if (code == 1)
                    DungeonRun.StartRoom(room);
                return;
            }

            if (IdolAct(room, code - 100, arg))
                return;
            switch (code)
            {
                case 101:
                    if (onAct.TryGetValue(id, out var action))
                        action();
                    break;
                case 102:
                    Pulled(room, arg);
                    break;
                case 103:
                    World.Taken(room, arg);
                    break;
            }
        }

        static GameObject HProp(Room room, string message, Vector3 point, float yaw, float s, Vector3 col = default)
        {
            var created = Helpers.NewObject(message, room.root, AssetLoader.Mesh(message), AssetLoader.Char("Hall"));
            created.transform.position = point;
            created.transform.rotation = Quaternion.Euler(0, yaw, 0);
            created.transform.localScale = Vector3.one * s;
            if (col != default)
                Helpers.NewBoxCollider(created.transform, new Vector3(0, col.y * .5f, 0), col, GameConstants.World);
            return created;
        }

        static void ClearNew()
        {
            riddles.Clear();
            onAct.Clear();
            ForgetIdols();
        }

        static void DressNew(Room otherRoom, SeededRandom random, Vector3 forward, Vector3 side, float yaw)
        {
            var middle = otherRoom.center;
            switch (otherRoom.type)
            {
                case RoomType.Climb:
                {
                    var top = middle;
                    for (int x = 0; x < otherRoom.width; x++)
                    {
                        for (int z = 0; z < otherRoom.height; z++)
                        {
                            if (otherRoom.map[x, z] == 'C')
                                top = otherRoom.TilePos(x, z);
                        }
                    }

                    Chest(otherRoom, top + Vector3.up * 2.4f, yaw, 2.2f, true);
                    break;
                }

                case RoomType.Arena:
                {
                    var lever = new Lever(otherRoom.root, middle, yaw, otherRoom, "ARENA LEVER",
                        () => "Pull it for a very hard fight\nand a very good reward", () => UseObject(otherRoom, 1), false, 1.15f);
                    onAct[otherRoom.id] = () =>
                    {
                        lever.locked = true;
                        lever.Force();
                        SoundPlayer.Play("roar_king", middle, .8f, 1.2f);
                    };
                    var label = GameMenus.Text(otherRoom.root, "THE ARENA", 1.6f, new Color(1, .45f, .35f));
                    label.transform.position = middle + Vector3.up * 2.35f;
                    GameMenus.Add(new Interactable { transform = label.transform, radius = .01f, room = otherRoom, tick = deltaTime =>
                    {
                        bool on = otherRoom.state == RoomState.Fresh;
                        if (label.enabled != on)
                            label.enabled = on;
                        var vector = (label.transform.position - PlayerMovement.Instance.head).Flat();
                        if (vector.sqrMagnitude > .01f)
                            label.transform.rotation = Quaternion.LookRotation(vector);
                    } });
                    foreach (int s in new[] { -1, 1 })
                        Prop(otherRoom, "skulls", World.Local(otherRoom, middle - forward * 9 + side * 2.2f * s), yaw, 1.1f);
                    break;
                }

                case RoomType.Levers:
                    MakeRiddle(otherRoom, random, forward, side, yaw);
                    break;
                case RoomType.Well:
                    Well(otherRoom, forward, yaw);
                    break;
                case RoomType.Smith:
                    Smith(otherRoom, forward, side, yaw);
                    break;
                case RoomType.Captive:
                    Captive(otherRoom, forward, yaw);
                    break;
                case RoomType.Idol:
                    MakeIdol(otherRoom, forward, yaw);
                    break;
            }
        }

        // ---------- the lever riddle: watch the lights, then pull in the same order
        static void MakeRiddle(Room otherRoom, SeededRandom random, Vector3 forward, Vector3 side, float yaw)
        {
            var riddle = new LeverRiddle { room = otherRoom, next = 0 };
            int count = DungeonRun.floor >= 3 ? 4 : 3;
            int length = Mathf.Min(7, 3 + (DungeonRun.floor + 1) / 2);
            riddle.solution = new int[length];
            for (int i = 0; i < length; i++)
            {
                int intBelow = random.IntBelow(count);
                if (i > 0 && intBelow == riddle.solution[i - 1])
                    intBelow = (intBelow + 1 + random.IntBelow(count - 1)) % count;
                riddle.solution[i] = intBelow;
            }

            float back = Mathf.Min(Mathf.Abs(forward.x) > .5f ? otherRoom.HalfWidth : otherRoom.HalfHeight, 6) - 1.5f;
            for (int i = 0; i < count; i++)
            {
                float x = i - (count - 1) * .5f;
                int id = i;
                var point = otherRoom.center - forward * (back - Mathf.Abs(x) * .35f) + side * (x * 1.25f);
                riddle.levers.Add(new Lever(otherRoom.root, point, yaw, otherRoom, "RUNE LEVER",
                    () => "Pull the levers in the order\nthe runes light up", () => UseObject(otherRoom, 2, id), true));
                var ic = World.Icon(otherRoom.root, runeIcon[i], runeCol[i], .42f).transform;
                ic.position = point - forward * .25f + Vector3.up * 1.75f;
                ic.rotation = Quaternion.LookRotation(-forward);
                riddle.rune.Add(ic);
                riddle.positions.Add(ic.position);
            }

            var label = GameMenus.Text(otherRoom.root, "", 1.3f, new Color(.7f, .9f, 1));
            label.transform.position = otherRoom.center - forward * (back - .1f) + Vector3.up * 2.45f;
            label.transform.rotation = Quaternion.LookRotation(-forward);
            riddle.text = label;
            riddles.Add(riddle);
        }

        /// <summary>The lever that comes next. Only the test robot asks.</summary>
        public static Interactable Hint(Room otherRoom)
        {
            var riddle = riddles.Find(leverRiddle => leverRiddle.room == otherRoom);
            return riddle == null || riddle.solved || riddle.demo >= 0 ? null : riddle.levers[riddle.solution[riddle.done]].grabPoint;
        }

        static void Light(LeverRiddle riddle, int i, bool good = true)
        {
            riddle.litI = i;
            riddle.litTime = Time.time + .5f;
            SoundPlayer.Play("rune", riddle.positions[i], .9f, 1 + i * .19f, 0);
            VisualEffects.Burst(VisualEffects.T.Glow, riddle.positions[i], 10, .9f, .16f, .5f, runeCol[i]);
        }

        static void Pulled(Room otherRoom, int i)
        {
            var riddle = riddles.Find(leverRiddle => leverRiddle.room == otherRoom);
            if (riddle == null || riddle.solved || i >= riddle.levers.Count)
                return;
            riddle.demo = -1;
            if (riddle.solution[riddle.done] != i)
            {
                riddle.done = 0;
                riddle.next = Time.time + 1.6f;
                SoundPlayer.PlayUi("deny");
                SoundPlayer.Play("zap", riddle.positions[i], .8f);
                VisualEffects.Burst(VisualEffects.T.Spark, riddle.levers[i].handle.position, 16, 3, .06f, .5f, new Color(1, .4f, .3f));
                if (World.currentRoom == otherRoom && Player.LocalPlayer != null)
                {
                    Player.LocalPlayer.invul = 0;
                    Player.LocalPlayer.Hurt(4, riddle.positions[i], 1.4f, null, true);
                }

                return;
            }

            riddle.done++;
            Light(riddle, i);
            riddle.next = Time.time + 9;
            if (riddle.done < riddle.solution.Length)
                return;
            riddle.solved = true;
            foreach (var lever in riddle.levers)
                lever.locked = true;
            SoundPlayer.Jingle("j_clear");
            GameMenus.Toast("RIDDLE SOLVED!", "", 2.4f, new Color(.7f, 1, .6f));
            PlayerLevel.AddExperience(12 + 2 * DungeonRun.floor);
            var forward = Rewards.DoorDir(otherRoom);
            Chest(otherRoom, World.Free(otherRoom, otherRoom.center), Helpers.YawOf(forward), 1.8f);
            VisualEffects.Shock(otherRoom.center, 2, new Color(.7f, 1, .6f), .5f, .5f);
        }

        static void TickNew(float deltaTime)
        {
            TickIdols(deltaTime);
            foreach (var riddle in riddles)
            {
                if (World.currentRoom != riddle.room)
                {
                    riddle.demo = -1;
                    riddle.next = Mathf.Max(riddle.next, Time.time + .8f);
                    continue;
                }

                string line = riddle.solved ? "SOLVED!" : riddle.demo >= 0 ? "WATCH..." : riddle.done > 0
                    ? riddle.done + " / " + riddle.solution.Length : "YOUR TURN";
                if (riddle.text && riddle.text.text != line)
                    riddle.text.text = line;
                if (!riddle.solved && Time.time > riddle.next)
                {
                    riddle.done = 0;
                    if (riddle.demo < 0)
                        riddle.demo = 0;
                    if (riddle.demo < riddle.solution.Length)
                    {
                        Light(riddle, riddle.solution[riddle.demo]);
                        riddle.demo++;
                        riddle.next = Time.time + .75f;
                    }
                    else
                    {
                        riddle.demo = -1;
                        riddle.next = Time.time + 9;
                    }
                }

                for (int i = 0; i < riddle.rune.Count; i++)
                {
                    bool on = riddle.solved || riddle.litI == i && Time.time < riddle.litTime;
                    riddle.rune[i].localScale = Vector3.one * Mathf.Lerp(riddle.rune[i].localScale.x, on ? .66f : .34f, deltaTime * 14);
                }
            }
        }

        // ---------- a friend in need
        static readonly string[] thanks =
        {
            "Thank you! I thought I'd be stew.",
            "You came! Here, take this.",
            "Three weeks. Only turnips. THREE WEEKS."
        };
    }
}
