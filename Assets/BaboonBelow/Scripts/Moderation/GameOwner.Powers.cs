using System;
using System.Text;
using UnityEngine;

namespace BB
{
    /// <summary>What the owner can do to other players.</summary>
    public static partial class GameOwner
    {
        // ---------- commands. Every headset only obeys an owner it has checked itself
        public enum Command : byte
        {
            Kick,
            Bring,
            Freeze,
            Bounce,
            Gift,
            Rain,
            Works,
            Heal,
            Moon,
            Say,
            Door
        }

        public static void SendCommand(Command command, int who = Everyone, float x = 0)
        {
            if (!IsThisDevice)
                return;
            MultiplayerManager.SendToAll(NewMessage(Everyone, Sub.Do).Byte((int)command).Byte(who).Float(x));
        }

        public static float Grav => moon ? .35f : 1;
        public static bool Frozen => Time.time < frozenTill;

        /// <summary>The owner sent this player home a moment ago.</summary>
        public static bool SentHome(string uid) => home.TryGetValue(uid, out float t) && Time.unscaledTime < t;
        static void Obey(MessageBuffer message, int from)
        {
            var otherPlayer = Player.Get(from);
            if (otherPlayer == null || !(otherPlayer.local ? IsThisDevice : otherPlayer.owner))
            {
                if (GameManager.testing)
                    TestSettings.Log("OWNER command from " + from + " ignored");
                return;
            }

            var command = (Command)message.Byte();
            int who = message.Byte();
            float x = message.Float();
            var localPlayer = Player.LocalPlayer;
            if (localPlayer == null || DungeonRun.phase == RunPhase.Loading)
                return;
            var player = Player.Get(who);
            bool all = who == Everyone;
            bool mine = all || who == MultiplayerManager.myId;
            if (GameManager.testing)
                TestSettings.Log("OWNER says " + command + " " + who + " " + x);
            switch (command)
            {
                case Command.Kick:
                    if (MultiplayerManager.role == MultiplayerManager.Role.Host && player != null && !player.local)
                    {
                        home[player.uid] = Time.unscaledTime + 600;
                        MultiplayerManager.Kick(player.id, "The owner sent you home");
                    }

                    break;
                case Command.Bring:
                {
                    if (player == null || player == otherPlayer)
                        break;
                    Poof(player.head, gold);
                    var target = Near(otherPlayer);
                    if (mine)
                    {
                        localPlayer.invul = Time.time + 2;
                        PlayerMovement.Instance.Teleport(target, Helpers.YawOf(otherPlayer.head - target));
                        HUD.Fade(.25f);
                        GameMenus.Toast("THE OWNER CALLED YOU", "", 2.5f, gold);
                    }

                    Poof(target + Vector3.up * .6f, gold);
                    break;
                }

                case Command.Freeze:
                {
                    x = Mathf.Clamp(x, 0, 30);
                    foreach (var p in Player.All)
                    {
                        if (p == player || all && p != otherPlayer)
                        {
                            p.iceTill = Time.time + x;
                            SoundPlayer.Play(x > 0 ? "ice_cast" : "ice_hit", p.head, .9f);
                            VisualEffects.Ball(p.Chest, .9f, iceColor, .5f);
                        }
                    }

                    if (mine && !otherPlayer.local)
                    {
                        frozenTill = Time.time + x;
                        if (x > 0)
                        {
                            PlayerMovement.Instance.velocity = Vector3.zero;
                            GameMenus.Toast("FROZEN!", "The owner froze you for " + Mathf.RoundToInt(x) + " seconds", 3, iceColor);
                        }
                        else
                        {
                            GameMenus.Toast("YOU ARE FREE", "", 1.5f, iceColor);
                        }
                    }

                    break;
                }

                case Command.Bounce:
                    if (mine && !(all && otherPlayer.local))
                    {
                        PlayerMovement.Instance.Launch(Vector3.up * Mathf.Clamp(x, 3, 11));
                        GameMenus.Toast("BOING!", "", 1.4f, gold);
                    }

                    if (player != null)
                        SoundPlayer.Play("bounce", player.head, 1);
                    break;
                case Command.Gift:
                    if (mine && Time.unscaledTime > giftAt)
                    {
                        giftAt = Time.unscaledTime + 3;
                        int count = Mathf.Clamp((int)x, 1, 25);
                        SaveSystem.Data.golden += count;
                        SaveSystem.Dirty();
                        SoundPlayer.PlayUi("golden", .8f);
                        SoundPlayer.PlayUi("cheer", .4f);
                        HUD.Pulse(new Color(1, .75f, .15f), .5f);
                        GameMenus.Toast("+" + count + " GOLDEN BANANAS", otherPlayer.local ? "For you" : "A present from the owner", 3.5f,
                            gold);
                        VisualEffects.Burst(VisualEffects.T.Star, PlayerMovement.Instance.head + PlayerMovement.Instance.Flat * .8f, 18,
                            1.6f, .2f, .8f, gold);
                    }

                    break;
                case Command.Rain:
                    rainTill = Time.time + 9;
                    GameMenus.Toast("BANANA RAIN!", "", 2.5f, new Color(1, .9f, .35f));
                    SoundPlayer.PlayUi("cheer", .6f);
                    break;
                case Command.Works:
                    worksTill = Time.time + 7;
                    worksP = otherPlayer.head;
                    GameMenus.Toast("FIREWORKS!", "", 2, new Color(1, .7f, .9f));
                    break;
                case Command.Heal:
                    if (mine)
                    {
                        if (localPlayer.down)
                            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Up).Byte(MultiplayerManager.myId).Float(1));
                        localPlayer.Heal(9999, false);
                        HUD.Pulse(new Color(.3f, 1, .35f), .6f);
                        SoundPlayer.PlayUi("heal", .7f);
                        GameMenus.Toast("ALL BETTER!", "The owner healed you", 2.2f, new Color(.6f, 1, .5f));
                    }

                    break;
                case Command.Moon:
                    if (!mine)
                        break;
                    moon = x > 0;
                    GameMenus.Toast(moon ? "MOON GRAVITY!" : "NORMAL GRAVITY", moon ? "Push off as hard as you can" : "", 2.5f,
                        new Color(.7f, .85f, 1));
                    SoundPlayer.PlayUi("rune", .7f);
                    break;
                case Command.Door:
                    if (mine)
                        OwnerRoom.Guests(x > 0);
                    break;
                case Command.Say:
                {
                    var line = Lines[Mathf.Clamp((int)x, 0, Lines.Length - 1)];
                    GameMenus.Toast(line.a, line.b, 5, gold);
                    SoundPlayer.PlayUi("friend", .7f);
                    break;
                }
            }
        }

        /// <summary>A free spot right in front of a player.</summary>
        static Vector3 Near(Player otherPlayer)
        {
            var front = (otherPlayer.headRot * Vector3.forward).Flat();
            front = front.sqrMagnitude < .02f ? Vector3.forward : front.normalized;
            for (int i = 0; i < 8; i++)
            {
                var delta = Quaternion.Euler(0, (i + 1) / 2 * (i % 2 == 0 ? 45 : -45), 0) * front;
                var position = otherPlayer.head + delta * 1.15f;
                if (Physics.Linecast(otherPlayer.head, position, GameConstants.Solid, QueryTriggerInteraction.Ignore)
                    || !Physics.Raycast(position, Vector3.down, out var hit, 2.5f, GameConstants.Solid, QueryTriggerInteraction.Ignore)
                    || hit.normal.y < .8f || World.Lost(hit.point + Vector3.up * .6f) || World.NearPit(hit.point, .4f))
                    continue;
                if (!Physics.CheckCapsule(hit.point + Vector3.up * .25f, hit.point + Vector3.up * .55f, .18f, GameConstants.Solid,
                    QueryTriggerInteraction.Ignore))
                    return hit.point;
            }

            return otherPlayer.Feet;
        }

        /// <summary>The owner hops over to somebody.</summary>
        public static void GoTo(Player player)
        {
            if (!IsThisDevice || player == null || player.local || DungeonRun.phase == RunPhase.Loading)
                return;
            Poof(PlayerMovement.Instance.head, gold);
            var target = Near(player);
            PlayerMovement.Instance.Teleport(target, Helpers.YawOf(player.head - target));
            HUD.Fade(.2f);
            Poof(target + Vector3.up * .6f, gold);
        }

        public static void Poof(Vector3 point, Color color)
        {
            VisualEffects.Burst(VisualEffects.T.Smoke, point, 9, 1.3f, .5f, .7f, color.Brighter(.6f).WithAlpha(.6f));
            VisualEffects.Burst(VisualEffects.T.Star, point, 9, 2, .18f, .6f, color);
            SoundPlayer.Play("poof", point, .9f);
        }

        /// <summary>The owner beats every enemy in the room.</summary>
        public static int Clear_()
        {
            if (!IsThisDevice)
                return 0;
            int count = 0;
            foreach (var enemy in Enemy.All.ToArray())
            {
                if (enemy.dead || !enemy.Hittable || enemy.kind == EnemyKind.Dummy)
                    continue;
                count++;
                Poof(enemy.Center, new Color(1, .4f, .3f));
                enemy.SendHit(new HitInfo { damage = 1e5f, direction = Vector3.up, knock = 3 });
            }

            SoundPlayer.Play("thunder", PlayerMovement.Instance.head, .8f);
            return count;
        }

        // ---------- only in test builds: a cheater who wants to look like the owner
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
        static void Cheat(int from, MessageBuffer message)
        {
            if (!faking || IsThisDevice)
                return;
            TestSettings.Log("FAKE answers " + from);
            int r = message.readPosition;
            message.readPosition = r;
            var otherMessage = NewMessage(from,
                Sub.Proof).Text(stolenWay ?? OnlineLobby.RouteText(MultiplayerManager.IsHost ? MultiplayerManager.DoorOf(from) == 1
                : MultiplayerManager.IsThroughRelay));
            otherMessage.RawBytes(stolen ?? SignatureCheck.Hash(SignatureCheck.Fresh()), 0, 64);
            MultiplayerManager.SendTo(from, otherMessage);
        }

        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
        static void Steal(string way, byte[] bytes)
        {
            if (!faking)
                return;
            stolen = bytes;
            stolenWay = way;
            TestSettings.Log("FAKE has stolen a signature");
        }

        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD"), System.Diagnostics.Conditional("UNITY_EDITOR")]
        internal static void Fake(string what)
        {
            faking = true;
            if (what == "on")
                return;
            if (what == "claim")
            {
                Claim();
            }
            else if (what == "sure")
            {
                MultiplayerManager.Others(NewMessage(Everyone, Sub.Sure).Byte(MultiplayerManager.myId));
            }
            else if (what == "list")
            {
                string text = "BB1|" + (BanList.CurrentTime + 99999) + "|";
                foreach (var player in Player.All)
                {
                    if (!player.local)
                        text += BanList.Mark(player.uid) + ",,0," + BanList.CurrentTime + ",0,1,x;";
                }

                var data = Encoding.UTF8.GetBytes(text + "\n" + Convert.ToBase64String(SignatureCheck.Hash(SignatureCheck.Fresh())));
                foreach (var player in Player.All)
                {
                    if (!player.local)
                    {
                        var message = NewMessage(player.id, Sub.List);
                        message.RawBytes(data, 0, data.Length);
                        MultiplayerManager.SendTo(player.id, message);
                    }
                }
            }
            else if (Enum.TryParse(what, true, out Command command))
            {
                MultiplayerManager.SendToAll(NewMessage(Everyone, Sub.Do).Byte((int)command).Byte(Everyone).Float(5));
            }
        }

    }
}
