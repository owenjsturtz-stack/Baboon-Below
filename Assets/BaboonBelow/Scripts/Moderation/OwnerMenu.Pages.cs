using System;
using UnityEngine;

namespace BB
{
    /// <summary>The pages of the owner's menu.</summary>
    public static partial class OwnerMenu
    {
        static int Others
        {
            get
            {
                int count = 0;
                foreach (var player in Player.All)
                {
                    if (!player.local)
                        count++;
                }

                return count;
            }
        }

        static void Draw()
        {
            shownKey = ContentKey();
            Clear();
            switch (page)
            {
                case "players":
                    Players();
                    break;
                case "player":
                    PlayerPage();
                    break;
                case "ban":
                    BanPage();
                    break;
                case "powers":
                    Powers();
                    break;
                case "running":
                    RunningPage();
                    break;
                case "fun":
                    FunPage();
                    break;
                case "say":
                    Lines();
                    break;
                case "bans":
                    List();
                    break;
                case "mods":
                    Mods();
                    break;
                case "unmod":
                    Unmod();
                    break;
                case "entry":
                    Lift();
                    break;
                default:
                {
                    Head("OWNER MENU");
                    int count = BanList.Shown().Count;
                    NewButton(0, 4f, "MODERATORS", GameMenus.Blue, () => OpenPage("mods"), true);
                    NewButton(0, 0, "PLAYERS (" + Others + ")", GameMenus.Blue, () => OpenPage("players"));
                    NewButton(1, 0, "MY POWERS", GameMenus.Purple, () => OpenPage("powers"));
                    NewButton(0, 1, "FUN STUFF", GameMenus.Green, () => OpenPage("fun"));
                    NewButton(1, 1, "SAY SOMETHING", GameMenus.Green, () => OpenPage("say"));
                    NewButton(0, 2, "BANS (" + count + ")", GameMenus.Red, () => OpenPage("bans"));
                    NewButton(1, 2, GameOwner.Hammer ? "HAMMER AWAY" : "BAN HAMMER", GameOwner.Hammer ? GameMenus.Gold : GameMenus.Red,
                        () => GameOwner.Hammer = !GameOwner.Hammer);
                    var button = NewButton(0, 3, "MY OWNER ROOM", GameMenus.Gold, () =>
                    {
                        Close();
                        OwnerRoom.HopIn();
                    }, true);
                    button.isAllowed = () => DungeonRun.phase == RunPhase.Camp;
                    NewText(MultiplayerManager.Online ? "Everybody in this game sees\nthat you are the real owner"
                        : "To use this with others,\nopen a game at the Code Machine", 4.80f, GameMenus.Cream, .215f);
                    Shut();
                    break;
                }
            }
        }

        static void Players()
        {
            Head("PLAYERS");
            float y = 0;
            foreach (var otherPlayer in Player.All)
            {
                if (otherPlayer.local)
                    continue;
                var player = otherPlayer;
                NewButton(0, y++, player.name + "  <size=75%>level " + player.level + (player.id == 0 ? ", host" : ""), GameMenus.Blue,
                    () =>
                {
                    selectedPlayer = player;
                    gone = null;
                    OpenPage("player");
                }, true);
            }

            if (y == 0)
            {
                NewText("Nobody else is here right now", y, GameMenus.Cream);
                y++;
            }

            var seens = GameOwner.playersMet.FindAll(seen => !Player.All.Exists(player => player.uid == seen.uid));
            if (seens.Count > 0 && y < 4)
            {
                NewText("MET BEFORE", y - .12f, gold, .22f);
                y += .62f;
                int count = Mathf.Max(1, Mathf.FloorToInt(5.1f - y));
                first = Mathf.Clamp(first, 0, Mathf.Max(0, (seens.Count - 1) / count * count));
                for (int i = first; i < seens.Count && i < first + count; i++)
                {
                    var seen = seens[i];
                    NewButton(0, y++,
                        seen.name + "  <size=75%>" + TimeAgo(seen.time) + (BanList.FindBan(seen.uid) != null ? ", banned" : ""),
                        GameMenus.Grey, () =>
                    {
                        selectedPlayer = null;
                        gone = seen;
                        reason = 0;
                        OpenPage("ban");
                    }, true);
                }

                if (seens.Count > count)
                    NewButton(1, 5.55f, "MORE", GameMenus.Wood, () => first = first + count >= seens.Count ? 0 : first + count);
                else
                    Shut();
            }
            else
            {
                Shut();
            }

            Back("home");
        }

        static string TimeAgo(long at)
        {
            long seconds = Math.Max(0, BanList.CurrentTime - at);
            return seconds < 3600 ? seconds / 60 + " min ago" : seconds < 86400 ? seconds / 3600 + " h ago"
                : seconds / 86400 + (seconds < 172800 ? " day ago" : " days ago");
        }

        static void PlayerPage()
        {
            if (selectedPlayer == null)
            {
                OpenPage("players");
                Players();
                return;
            }

            var player = selectedPlayer;
            Head(player.name.ToUpper());
            bool ok = player.knows;
            Func<bool> can = () => player.knows;
            void C(float col, float row, string text, Color color, Action action)
            {
                var button = NewButton(col, row, text, color, action);
                button.isAllowed = can;
            }

            NewButton(0, 0, "GO THERE", GameMenus.Blue, () => GameOwner.GoTo(player));
            C(1, 0, "BRING HERE", GameMenus.Blue, () => GameOwner.SendCommand(GameOwner.Command.Bring, player.id));
            C(0, 1, player.iceTill > Time.time ? "LET GO" : "FREEZE 10 SEC", new Color(.25f, .55f, .75f),
                () => GameOwner.SendCommand(GameOwner.Command.Freeze, player.id, player.iceTill > Time.time ? 0 : 10));
            C(1, 1, "BOING!", GameMenus.Green, () => GameOwner.SendCommand(GameOwner.Command.Bounce, player.id, 9));
            C(0, 2, "GIVE 5 GOLDEN", GameMenus.Gold, () => GameOwner.SendCommand(GameOwner.Command.Gift, player.id, 5));
            var pushButton = NewButton(1, 2, player.id == 0 ? "IS THE HOST" : sure ? "REALLY?" : "SEND HOME", GameMenus.Red, () =>
            {
                if (!sure)
                {
                    sure = true;
                    return;
                }

                sure = false;
                GameOwner.SendCommand(GameOwner.Command.Kick, player.id);
                OpenPage("players");
            });
            pushButton.isAllowed = () => player.id != 0 && (player.knows || MultiplayerManager.IsHost);
            NewButton(0, 3, "BAN " + player.name.ToUpper() + "...", GameMenus.Red, () =>
            {
                gone = null;
                reason = 0;
                OpenPage("ban");
            }, true);
            bool helps = player.staff >= 0;
            var helper = NewButton(0, 4, helps ? "UNMOD..." : "MAKE MODERATOR", helps ? GameMenus.Red : GameMenus.Blue, () =>
            {
                if (player.staff >= 0)
                {
                    pick = player.staff;
                    OpenPage("unmod");
                    return;
                }

                string problem = Moderators.Appoint(player);
                if (problem == null)
                    return;
                SoundPlayer.PlayUi("deny");
                GameMenus.Toast("NOT YET", problem, 3.5f, new Color(1, .75f, .5f));
            }, true);
            helper.isAllowed = () => player.knows && DungeonRun.phase == RunPhase.Camp;
            if (!ok)
                NewText("One moment, this player's game is checking you...", 4.95f, GameMenus.Cream, .20f);
            Back("players");
            Shut();
        }

        /// <summary>Asks how long a ban should be. The hammer opens this too.</summary>
        public static void AskBan(Player player)
        {
            if (!GameOwner.IsThisDevice || player == null || player.local)
                return;
            if (!IsOpen)
                Open();
            selectedPlayer = player;
            gone = null;
            reason = 0;
            OpenPage("ban");
            shownKey = "";
        }

        static string BanName => selectedPlayer != null ? selectedPlayer.name : gone != null ? gone.name : "?";

        static void BanPage()
        {
            Head("BAN " + BanName.ToUpper() + "?");
            NewButton(0, 0, "REASON: " + BanList.Reasons[reason].ToUpper(), GameMenus.Purple,
                () => reason = (reason + 1) % BanList.Reasons.Length, true);
            for (int i = 0; i < 4; i++)
            {
                var time = times[i];
                NewButton(i % 2, 1 + i / 2, time.s, GameMenus.Red, () =>
                {
                    string uid = selectedPlayer != null ? selectedPlayer.uid : gone?.uid;
                    string name = BanName;
                    BanList.Ban(uid, name, time.t, reason);
                    SoundPlayer.PlayUi("thunder", .6f);
                    GameMenus.Toast("BANNED!", name + "  -  " + time.s.ToLower(), 3.5f, new Color(1, .45f, .35f));
                    VisualEffects.Burst(VisualEffects.T.Star, PlayerMovement.Instance.head + PlayerMovement.Instance.Flat * .9f, 14, 2, .2f,
                        .7f, new Color(1, .5f, .3f));
                    OpenPage("bans");
                });
            }

            NewButton(0, 3, "JUST KIDDING", GameMenus.Green, () => OpenPage(selectedPlayer != null ? "player" : "players"), true);
            NewText("Banned players can still play alone.\nYou can take a ban back under BANS.", 4.25f, GameMenus.Cream, .215f);
            Shut();
        }

        static void Powers()
        {
            Head("MY POWERS");
            Switch(0, 0, "FLY", () => GameOwner.fly, () =>
            {
                GameOwner.fly = !GameOwner.fly;
                if (GameOwner.fly)
                    GameMenus.Toast("FLYING", ControllerInput.mode == ControllerInput.Mode.Desktop ? "Hold Space to fly where you look"
                        : "Hold A to fly where you look", 3, gold);
            });
            Switch(1, 0, "SUPER SPEED", () => GameOwner.fast, () => GameOwner.fast = !GameOwner.fast);
            Switch(0, 1, "NO DAMAGE", () => GameOwner.god, () => GameOwner.god = !GameOwner.god);
            Switch(1, 1, "SUPER STRONG", () => GameOwner.strong, () => GameOwner.strong = !GameOwner.strong);
            Switch(0, 2, "AIR STEPS", () => GameOwner.steps, () =>
            {
                GameOwner.steps = !GameOwner.steps;
                if (GameOwner.steps)
                    GameMenus.Toast("AIR STEPS", "Hold a trigger to make a step under that hand", 3.5f, gold);
            });
            Switch(1, 2, "MY CROWN", () => GameOwner.crown, () => GameOwner.Crown(!GameOwner.crown));
            NewButton(0, 3, "+25 GOLDEN", GameMenus.Gold,
                () => GameOwner.SendCommand(GameOwner.Command.Gift, MultiplayerManager.myId, 25));
            NewButton(1, 3, "RUNNING", GameMenus.Green, () => OpenPage("running"));
            NewButton(0, 4, sure ? "REALLY? ONLY YOUR PC CAN BRING THEM BACK" : "LOG OUT ON THIS DEVICE", GameMenus.Red, () =>
            {
                if (!sure)
                {
                    sure = true;
                    return;
                }

                GameOwner.LogOut();
            }, true, .22f);
            if (!face)
                return;
            Back("home");
            Shut();
        }

        /// <summary>
        /// Lets the owner try other numbers for running, until it feels like in GILLA. It changes only the owner's own game.
        /// The numbers that feel right belong into MovementFeel.cs, then everybody has them.
        /// </summary>
        static void RunningPage()
        {
            Head("HOW RUNNING FEELS");
            var data = SaveSystem.Data;
            void Row(float row, string name, string less, string more, Action<int> change)
            {
                NewText(name, row, GameMenus.Cream);
                NewButton(0, row + .72f, less, GameMenus.Blue, () => Change(change, -1));
                NewButton(1, row + .72f, more, GameMenus.Blue, () => Change(change, 1));
            }

            Row(0, $"Push strength {MovementFeel.Push:0.00}", "WEAKER", "STRONGER",
                step => data.ownerPush = Mathf.Clamp(MovementFeel.Push + step * .05f, 1, 1.6f));
            Row(1.55f, $"Top speed {MovementFeel.TopSpeed:0.0}", "SLOWER", "FASTER",
                step => data.ownerTopSpeed = Mathf.Clamp(MovementFeel.TopSpeed + step * .5f, 5, 12));
            Row(3.1f, $"Floor grip {MovementFeel.FloorGrip:0.00}", "SLIDE LONGER", "STOP SOONER",
                step => data.ownerFloorGrip = Mathf.Clamp(MovementFeel.FloorGrip + step * .1f, .1f, 1.5f));
            NewButton(0, 4.68f, MovementFeel.IsNormal ? "THESE ARE THE NORMAL NUMBERS" : "BACK TO NORMAL", GameMenus.Gold,
                () => Change(_ => data.ownerPush = data.ownerTopSpeed = data.ownerFloorGrip = 0, 0), true, .23f);
            Back("powers");
            Shut();
        }

        static void Change(Action<int> change, int step)
        {
            change(step);
            MovementFeel.UseOwnerNumbers();
            SaveSystem.Dirty();
        }

        static void FunPage()
        {
            Head("FUN STUFF");
            NewButton(0, 0, "BANANA RAIN", GameMenus.Gold, () => GameOwner.SendCommand(GameOwner.Command.Rain));
            NewButton(1, 0, "FIREWORKS", GameMenus.Purple, () => GameOwner.SendCommand(GameOwner.Command.Works));
            NewButton(0, 1, "HEAL EVERYBODY", GameMenus.Green, () => GameOwner.SendCommand(GameOwner.Command.Heal));
            NewButton(1, 1, GameOwner.moon ? "NORMAL GRAVITY" : "MOON GRAVITY", GameMenus.Blue,
                () => GameOwner.SendCommand(GameOwner.Command.Moon, 255, GameOwner.moon ? 0 : 1));
            NewButton(0, 2, "5 GOLDEN FOR ALL", GameMenus.Gold, () => GameOwner.SendCommand(GameOwner.Command.Gift, 255, 5));
            NewButton(1, 2, "EVERYBODY BOING", GameMenus.Green, () => GameOwner.SendCommand(GameOwner.Command.Bounce, 255, 9));
            var button = NewButton(0, 3, "BEAT ALL ENEMIES HERE", GameMenus.Red, () =>
            {
                int count = GameOwner.Clear_();
                GameMenus.Toast(count > 0 ? "BANNED!" : "NO ENEMIES HERE", count > 0 ? count + (count == 1 ? " enemy" : " enemies") : "", 2,
                    new Color(1, .5f, .4f));
            }, true);
            button.isAllowed = () => DungeonRun.phase == RunPhase.Dungeon;
            Back("home");
            Shut();
        }

        static void Lines()
        {
            Head("SAY SOMETHING");
            for (int i = 0; i < GameOwner.Lines.Length; i++)
            {
                int k = i;
                NewButton(0, i * .88f, GameOwner.Lines[i].a, GameMenus.Blue, () => GameOwner.SendCommand(GameOwner.Command.Say, 255, k),
                    true);
            }

            Back("home");
            Shut();
        }

        static void List()
        {
            Head("BANS");
            var entries = BanList.Shown();
            if (entries.Count == 0)
                NewText("Nobody is banned.", .5f, GameMenus.Cream);
            first = Mathf.Clamp(first, 0, Mathf.Max(0, (entries.Count - 1) / 4 * 4));
            for (int i = first; i < entries.Count && i < first + 4; i++)
            {
                var e = entries[i];
                NewButton(0, i - first, BanList.Name(e) + "  <size=75%>" + BanList.Until(e), GameMenus.Red, () =>
                {
                    entry = e;
                    OpenPage("entry");
                }, true);
            }

            foot = NewText(BanList.state, 4.35f, gold, .22f);
            if (entries.Count > 4)
                NewButton(1, 5.55f, "MORE", GameMenus.Wood, () => first = first + 4 >= entries.Count ? 0 : first + 4);
            else
                Shut();
            Back("home");
        }

        static void Lift()
        {
            var e = entry;
            if (e == null)
            {
                OpenPage("bans");
                List();
                return;
            }

            Head(BanList.Name(e).ToUpper());
            NewText("Banned " + BanList.Until(e) + "\nfor " + BanList.Reasons[Mathf.Clamp(e.reason, 0, BanList.Reasons.Length - 1)]
                + (e.byRoom < 0 ? "" : "\nby the moderator " + Moderators.Sign(e.byRoom)), .5f, GameMenus.Cream, .30f);
            NewButton(0, 2, "TAKE THE BAN BACK", GameMenus.Green, () =>
            {
                GameMenus.Toast("UNBANNED", BanList.Name(e) + " may play online again", 3, new Color(.6f, 1, .7f));
                BanList.Lift(e);
                entry = null;
                OpenPage("bans");
            }, true);
            Back("bans");
            Shut();
        }

        internal static void Test(string part, Player player = null)
        {
            if (player != null)
            {
                selectedPlayer = player;
                gone = null;
            }

            OpenPage(part);
            shownKey = "";
        }
    }
}
