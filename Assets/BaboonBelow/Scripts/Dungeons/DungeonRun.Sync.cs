using UnityEngine;

namespace BB
{
    /// <summary>Keeps the run the same for everybody.</summary>
    public static partial class DungeonRun
    {
        // ---------- joining a friend who is already playing
        public static void Write(MessageBuffer message)
        {
            bool d = phase == RunPhase.Dungeon;
            message.Byte(d);
            if (!d)
                return;
            message.Int(seed).Short(floor).Byte(curse).Byte(daily).Float(startAt).Byte(won).Byte(first).Byte(World.rooms.Count);
            foreach (var room in World.rooms)
                message.Byte((int)room.state | (room.seen ? 4 : 0) | (room.taken ? 8 : 0));
            message.Byte(World.links.Count);
            foreach (var corridor in World.links)
                message.Byte(corridor.opened);
            message.Byte(fight == null ? 255 : fight.id);
            int count = 0;
            foreach (var enemy in Enemy.All)
            {
                if (!enemy.dead)
                    count++;
            }

            message.Byte(count);
            foreach (var enemy in Enemy.All)
            {
                if (!enemy.dead)
                    enemy.WriteSpawn(message);
            }

            message.Byte(exitR != null && exitR.type == RoomType.Boss);
            if (exitR != null && exitR.type == RoomType.Boss)
                message.Vector(exitP);
        }

        public static void Read(MessageBuffer message)
        {
            if (!message.Bool())
            {
                if (phase != RunPhase.Camp)
                    ToCamp();
                else
                    CastleHub.Arrive();
                return;
            }

            seed = message.Int();
            int f = message.Short();
            curse = message.Byte();
            daily = message.Bool();
            startAt = message.Float();
            bool w = message.Bool();
            first = message.Byte();
            var rs = new int[message.Byte()];
            for (int i = 0; i < rs.Length; i++)
                rs[i] = message.Byte();
            var ls = new bool[message.Byte()];
            for (int i = 0; i < ls.Length; i++)
                ls[i] = message.Bool();
            int fr = message.Byte();
            int en = message.Byte();
            var messageBuffer = new MessageBuffer();
            messageBuffer.RawBytes(message.data, message.readPosition, message.length - message.readPosition);
            NewRun();
            won = w;
            if (f > 0)
            {
                RunInventory.bananas += 30 * f;
            }

            if (loading != null)
                GameManager.Instance.StopCoroutine(loading);
            int skipped = f;
            loading = GameManager.Instance.StartCoroutine(LoadFloor(f, () =>
            {
                for (int i = 0; i < rs.Length && i < World.rooms.Count; i++)
                {
                    var room = World.rooms[i];
                    room.state = (RoomState)(rs[i] & 3);
                    room.seen |= (rs[i] & 4) != 0;
                    room.taken |= (rs[i] & 8) != 0;
                    if (room.state == RoomState.Fight)
                        room.enterAt = MultiplayerManager.Clock;
                }

                for (int i = 0; i < ls.Length && i < World.links.Count; i++)
                {
                    if (ls[i])
                        World.OpenDoor(i);
                }

                if (fr < World.rooms.Count)
                {
                    fight = World.rooms[fr];
                    SoundPlayer.Fight(true);
                }

                for (int i = 0; i < en; i++)
                    Enemy.ReadSpawn(messageBuffer);
                if (messageBuffer.Bool())
                {
                    var find = World.rooms.Find(otherRoom => otherRoom.type == RoomType.Boss);
                    if (find != null)
                        MakeExit(find, messageBuffer.Vector());
                }

                var player = Player.Get(0);
                if (player != null && fight == null)
                {
                    var point = player.head;
                    if (World.RoomAt(point) != null)
                        PlayerMovement.Instance.Teleport(World.Clamp(point + Vector3.right * .6f, .3f), PlayerMovement.Instance.Yaw);
                }

                if (skipped > 0)
                    GameManager.Instance.StartCoroutine(Later(2, () =>
                    {
                        for (int k = 0; k < Mathf.Min(2, skipped); k++)
                            Rewards.Boons(PlayerMovement.Instance.Feet.WithY(0) + PlayerMovement.Instance.Flat * (1.1f + k * .9f), 0,
                                World.currentRoom, false);
                    }));
            }));
        }
    }
}
