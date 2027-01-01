using System;
using UnityEngine;

namespace BB
{
    /// <summary>What to do with every message from the other players.</summary>
    public sealed partial class GameManager     {
        // ---------- messages from everyone (your own included)
        static bool World_(GameEvent gameEvent) => gameEvent switch
        {
            GameEvent.Spawn or GameEvent.State or GameEvent.Hit or GameEvent.Die or GameEvent.Shot or GameEvent.Turn or GameEvent.ShotEnd or GameEvent.RoomEnter or GameEvent.RoomStart or GameEvent.RoomClear or GameEvent.Door or GameEvent.Break or GameEvent.Orbs or GameEvent.Chest or GameEvent.Boss or GameEvent.Status or GameEvent.Hold or GameEvent.Drop or GameEvent.Down or GameEvent.Up or GameEvent.Effect or GameEvent.Floor or GameEvent.RunEnd or GameEvent.Act => true,
            _ => false
        };
        /// <summary>Things that happened while this headset was still building the floor.</summary>
        public static void Replay()
        {
            int count = late.Count;
            while (count-- > 0 && late.Count > 0)
            {
                var dequeue = late.Dequeue();
                var message = new MessageBuffer();
                message.RawBytes(dequeue.d, 0, dequeue.d.Length);
                message.readPosition = 2;
                try
                {
                    OnGameEvent(dequeue.e, dequeue.from, message);
                }
                catch (Exception error)
                {
                    Debug.LogException(error);
                }
            }
        }

        public static void OnGameEvent(GameEvent gameEvent, int from, MessageBuffer message)
        {
            if (DungeonRun.phase == RunPhase.Loading && World_(gameEvent))
            {
                if (late.Count < 3000 && gameEvent != GameEvent.Effect)
                {
                    var bytes = new byte[message.length];
                    Array.Copy(message.data, bytes, message.length);
                    late.Enqueue((gameEvent, from, bytes));
                }

                return;
            }

            switch (gameEvent)
            {
                case GameEvent.Welcome:
                    Welcome(message);
                    break;
                case GameEvent.Bye:
                {
                    int id = message.Byte();
                    var player = Player.Get(id);
                    if (player != null && !player.local)
                    {
                        GameMenus.Toast(player.name + " left", "", 3, Color.white);
                        Player.Remove(id);
                    }

                    break;
                }

                case GameEvent.Pose:
                {
                    var player = Player.Get(from);
                    if (player != null && !player.local)
                        player.ReadPose(message);
                    break;
                }

                case GameEvent.Snap:
                    if (DungeonRun.phase == RunPhase.Dungeon)
                        Enemy.ReadSnap(message);
                    break;
                case GameEvent.Info:
                {
                    int id = message.Byte();
                    var player = Player.Get(id);
                    bool fresh = player == null;
                    if (fresh)
                        player = Player.Add(id, false);
                    player.ReadLook(message);
                    if (fresh)
                    {
                        GameMenus.Toast(player.name + " joined!", "Level " + player.level, 4, Color.white);
                        SoundPlayer.PlayUi("ooh");
                    }

                    FriendsManager.RememberPlayer(player);
                    break;
                }

                case GameEvent.Spawn:
                    Enemy.ReadSpawn(message);
                    break;
                case GameEvent.State:
                {
                    var enemy = Enemy.Get(message.Int());
                    if (enemy != null && !enemy.dead)
                        enemy.ReadState(message);
                    break;
                }

                case GameEvent.Hit:
                {
                    var enemy = Enemy.Get(message.Int());
                    if (enemy != null)
                        enemy.Apply(HitInfo.Read(message), from);
                    break;
                }

                case GameEvent.Die:
                {
                    var enemy = Enemy.Get(message.Int());
                    if (enemy != null)
                        enemy.ReadDie(message, from);
                    break;
                }

                case GameEvent.Shot:
                    Projectile.Read(message);
                    break;
                case GameEvent.Turn:
                {
                    var projectile = Projectile.Get(message.Int());
                    var place = message.Vector();
                    var vector = message.Vector();
                    int height = message.Int();
                    float distance = message.Float();
                    if (projectile != null)
                        projectile.Turned(place, vector, from, height, distance);
                    break;
                }

                case GameEvent.ShotEnd:
                {
                    var projectile = Projectile.Get(message.Int());
                    if (projectile != null)
                    {
                        projectile.position = message.Vector();
                        projectile.Finish(true);
                    }

                    break;
                }

                case GameEvent.RunStart:
                    DungeonRun.ReadStart(message);
                    break;
                case GameEvent.Floor:
                    DungeonRun.ReadFloor(message);
                    break;
                case GameEvent.RoomEnter:
                    DungeonRun.ReadEnter(message, from);
                    break;
                case GameEvent.RoomStart:
                    DungeonRun.ReadRoomStart(message);
                    break;
                case GameEvent.RoomClear:
                    DungeonRun.ReadClear(message);
                    break;
                case GameEvent.RunEnd:
                    DungeonRun.ReadEnd(message);
                    break;
                case GameEvent.Camp:
                    DungeonRun.ToCamp();
                    break;
                case GameEvent.Hold:
                {
                    var fuselingBomb = Enemy.Get(message.Int()) as FuselingBomb;
                    int height = message.Byte();
                    if (fuselingBomb != null && MultiplayerManager.IsHost)
                        fuselingBomb.Grab(from, height);
                    break;
                }

                case GameEvent.Drop:
                {
                    var fuselingBomb = Enemy.Get(message.Int()) as FuselingBomb;
                    var vector = message.Vector();
                    if (fuselingBomb != null && MultiplayerManager.IsHost)
                        fuselingBomb.Fling(vector);
                    break;
                }

                case GameEvent.Down:
                {
                    var player = Player.Get(message.Byte());
                    if (player != null)
                    {
                        player.down = true;
                        if (!player.local)
                        {
                            GameMenus.Toast(player.name + " is down!", "Touch them to help", 3, new Color(1, .5f, .4f));
                            SoundPlayer.Play("death", player.head, .8f);
                        }
                    }

                    break;
                }

                case GameEvent.Up:
                {
                    var player = Player.Get(message.Byte());
                    float forward = message.Float();
                    if (player != null)
                    {
                        player.GetUp(forward);
                        VisualEffects.Shock(player.head + Vector3.down * .6f, 1.5f, new Color(1, .9f, .4f));
                        SoundPlayer.Play("revive", player.head, .8f);
                    }

                    break;
                }

                case GameEvent.Cry:
                {
                    float a = message.Float();
                    var player = Player.Get(from);
                    if (player == null)
                        break;
                    if (!player.local)
                        SoundPlayer.Play("cheer", player.head, .9f);
                    if (a > 0)
                    {
                        RunInventory.cryAmt = a;
                        RunInventory.cryUntil = Time.time + 8;
                        HUD.Pulse(new Color(1, .5f, .15f), .6f);
                        GameMenus.Toast("WAR CRY!", "+" + Mathf.RoundToInt(a * 100) + "% damage for 8 seconds", 1.6f,
                            new Color(1, .6f, .25f));
                    }

                    break;
                }

                case GameEvent.Break:
                    World.ReadBreak(message);
                    break;
                case GameEvent.Door:
                    World.OpenDoor(message.Byte());
                    break;
                case GameEvent.Effect:
                    if (from != MultiplayerManager.myId)
                        SharedEffects.Read(message);
                    break;
                case GameEvent.Orbs:
                    SpecialRooms.ReadOrbs(message);
                    break;
                case GameEvent.Chest:
                    SpecialRooms.ReadRushFail(message);
                    break;
                case GameEvent.Act:
                    SpecialRooms.ReadAct(message);
                    break;
                case GameEvent.Boss:
                {
                    var enemy = Enemy.Get(message.Int());
                    int c = message.Byte();
                    if (enemy != null)
                        enemy.OnMessage(c, message);
                    break;
                }

                case GameEvent.Status:
                {
                    var enemy = Enemy.Get(message.Int());
                    int c = message.Byte();
                    if (enemy != null && MultiplayerManager.IsHost)
                    {
                        if (c == 1)
                            enemy.OnParry();
                        else if (c == 2)
                            enemy.VampHeal();
                        else
                            enemy.PartHit(c - 3, message.Float());
                    }

                    break;
                }

                case GameEvent.Toast:
                {
                    string first = message.Text();
                    string text = message.Text();
                    float t = message.Float();
                    GameMenus.Toast(first, text, t, new Color(message.Float(), message.Float(), message.Float()));
                    break;
                }

                case GameEvent.Kick:
                {
                    var why = message.Text();
                    if (GameOwner.IsThisDevice && !MultiplayerManager.joining && Player.Get(0)?.staff >= 0)
                        break;
                    MultiplayerManager.Stop();
                    if (!OnlineLobby.Refused(why))
                        LeftGame(why);
                    break;
                }

                case GameEvent.Mail:
                    FriendsManager.Mail(message.Text(), from);
                    break;
                case GameEvent.Own:
                    GameOwner.Read(message, from);
                    break;
                case GameEvent.Staff:
                    Moderators.Read(message, from);
                    break;
            }
        }

        static void Welcome(MessageBuffer message)
        {
            int id = message.Byte();
            MultiplayerManager.myId = id;
            Player.LocalPlayer.id = id;
            MultiplayerManager.SyncClock(message.Float());
            MultiplayerManager.joining = false;
            MultiplayerManager.status = "Connected";
            int count = message.Byte();
            for (int i = 0; i < count; i++)
            {
                int q = message.Byte();
                if (q == id)
                {
                    Player.SkipLook(message);
                    continue;
                }

                var player = Player.Get(q) ?? Player.Add(q, false);
                player.ReadLook(message);
                FriendsManager.RememberPlayer(player);
            }

            string code = message.Text();
            OnlineLobby.Inside(code, message.Byte());
            GameMenus.Toast("YOU ARE IN!", code == "" ? "Welcome to the party" : "The code is  " + code, 4, new Color(.7f, 1, .6f));
            SoundPlayer.PlayUi("cheer", .6f);
            FriendsManager.Soon();
            DungeonRun.Read(message);
            GameOwner.Joined();
            Moderators.Joined();
        }

        public static void WriteState(MessageBuffer message) => DungeonRun.Write(message);
        /// <summary>The connection is gone: tidy up and go back to playing alone.</summary>
        public static void LeftGame(string why)
        {
            if (Instance == null)
                return;
            for (int i = Player.All.Count - 1; i >= 0; i--)
            {
                if (!Player.All[i].local)
                    Player.Remove(Player.All[i].id);
            }

            if (Player.LocalPlayer != null)
                Player.LocalPlayer.id = 0;
            late.Clear();
            GameMenus.Close();
            GameMenus.Toast(why.ToUpper(), "", 3.5f, new Color(1, .75f, .5f));
            if (DungeonRun.phase != RunPhase.Camp)
                DungeonRun.ToCamp();
        }
    }
}
