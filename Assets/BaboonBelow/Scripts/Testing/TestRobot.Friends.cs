using System;
using UnityEngine;

namespace BB
{
    /// <summary>Tests the menus, taking a break, and playing with a friend.</summary>
    public static partial class TestRobot
    {
        static System.Collections.IEnumerator Menu(string where)
        {
            var rest = rightHandGoal;
            mgL = mgR = 0;
            yield return new WaitForSecondsRealtime(.5f);
            TestSettings.Log("AWAY " + where + " before: time runs " + (Time.timeScale > 0) + ", baboon visible " + Seen());
            ControllerInput.away = true;
            for (int i = 0; i < 4; i++)
                yield return null;
            float now = Time.time;
            yield return new WaitForSecondsRealtime(.6f);
            TestSettings.Log("AWAY " + where + " menu open: game stands still " + (Time.timeScale <= 0 && Time.time - now < .001f)
                + ", baboon hidden " + !Seen() + ", pause sign " + GameMenus.PanelOpen);
            TestSettings.Shot("away");
            yield return null;
            // the hands come back somewhere else, as if they had been resting on your knees
            rightHandGoal = new Vector3(.30f, -.62f, .10f);
            var startPoint = PlayerMovement.Instance.root.position;
            yield return null;
            ControllerInput.away = false;
            float value = 0;
            for (int i = 0; i < 6; i++)
            {
                yield return null;
                value = Mathf.Max(value, PlayerMovement.Instance.hands[1].Speed);
            }

            TestSettings.Log("AWAY " + where + " menu closed: fastest hand " + value.ToString("0.00") + " m/s, body moved "
                + (PlayerMovement.Instance.root.position - startPoint).magnitude.ToString("0.000") + " m, baboon visible " + Seen()
                + ", pause sign " + GameMenus.PanelOpen);
            TestSettings.Shot("back");
            yield return null;
            if (GameMenus.PanelOpen)
                GameMenus.Close();
            for (int i = 0; i < 3; i++)
                yield return null;
            now = Time.time;
            yield return new WaitForSecondsRealtime(.5f);
            TestSettings.Log("AWAY " + where + " after: time runs " + (Time.time - now > .1f) + ", body moved "
                + (PlayerMovement.Instance.root.position - startPoint).magnitude.ToString("0.000") + " m");
            rightHandGoal = rest;
        }

        public static System.Collections.IEnumerator Away()
        {
            yield return new WaitForSeconds(1);
            yield return Menu("castle");
            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.RunStart).Int(TestSettings.seed != 0 ? TestSettings.seed
                : 5).Byte(0).Byte(0).Float(MultiplayerManager.Clock).Byte(0));
            while (DungeonRun.phase != RunPhase.Loading)
                yield return null;
            // the menu is already open when the floor appears
            ControllerInput.away = true;
            while (DungeonRun.phase != RunPhase.Dungeon)
                yield return null;
            for (int i = 0; i < 4; i++)
                yield return null;
            TestSettings.Log("AWAY open while loading: game stands still " + (Time.timeScale <= 0) + ", pause sign " + GameMenus.PanelOpen);
            yield return new WaitForSecondsRealtime(1.5f);
            ControllerInput.away = false;
            for (int i = 0; i < 3; i++)
                yield return null;
            if (GameMenus.PanelOpen)
                GameMenus.Close();
            yield return new WaitForSecondsRealtime(1);
            yield return Menu("dungeon");
            TestSettings.Report("away done");
            TestSettings.Quit();
        }

        // ---------- two games on one PC go through everything friends can do
        public static System.Collections.IEnumerator Friends(int who)
        {
            SaveSystem.Data.name = who == 1 ? "Testa" : "Testo";
            Player.LocalPlayer.SetInfo(SaveSystem.Data.name, who, 0);
            FriendsManager.Soon();
            var friendData = SaveSystem.Data.friends;
            float now = Time.unscaledTime;
            System.Collections.IEnumerator For(string what, Func<bool> ok, float max = 30)
            {
                float t = Time.unscaledTime;
                while (!ok() && Time.unscaledTime - t < max)
                    yield return null;
                TestSettings.Log("FRIENDS " + who + " " + what + ": " + (ok() ? "yes" : "NO") + " after "
                    + (Time.unscaledTime - t).ToString("0.0") + " s");
            }

            System.Collections.IEnumerator Pics(params (int t, string s, KnownPlayer b)[] l)
            {
                GameMenus.FriendsPanel();
                yield return null;
                foreach (var q in l)
                {
                    bool rep = q.s == "report";
                    FriendsBoard.Test(q.t, rep ? "" : q.s, q.b, rep);
                    yield return new WaitForSecondsRealtime(.5f);
                    TestSettings.Shot("tab" + q.t + (rep ? "report" : q.b != null ? "p" : ""));
                    yield return new WaitForSecondsRealtime(.3f);
                }

                GameMenus.Close();
            }

            yield return For("sees the other player", () => FriendsManager.seen.Count > 0, 60);
            if (FriendsManager.seen.Count == 0)
            {
                TestSettings.Quit();
                yield break;
            }

            var knownPlayer = FriendsManager.seen[0].person;
            if (who == 1)
            {
                TestSettings.Log("FRIENDS 1 search 'testo' finds " + FriendsManager.Search("testo").Count + ", search 'xyz' finds "
                    + FriendsManager.Search("xyz").Count);
                FriendsManager.AskFriend(knownPlayer);
                yield return new WaitForSecondsRealtime(3);
                FriendsManager.Cancel(knownPlayer);
                yield return new WaitForSecondsRealtime(3);
                FriendsManager.AskFriend(knownPlayer);
                yield return For("was declined", () => friendData.asked.Count == 0 && friendData.list.Count == 0);
                yield return new WaitForSecondsRealtime(2);
                FriendsManager.AskFriend(knownPlayer);
                yield return For("was accepted", () => friendData.list.Count == 1);
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Pics((0, "", null), (1, "", null), (1, "", friendData.list[0]), (2, "TE", null), (4, "", null));
                TestSettings.Log("FRIENDS 1 status: " + friendData.list[0].name + " is " + FriendsManager.Status(friendData.list[0]));
                FriendsManager.Invite(friendData.list[0]);
                yield return For("friend came in", () => Player.All.Count == 2);
                yield return new WaitForSecondsRealtime(3);
                TestSettings.Shot("friends");
                TestSettings.Log("FRIENDS 1 status: " + FriendsManager.Status(friendData.list[0]));
                OnlineLobby.Alone("test");
                yield return new WaitForSecondsRealtime(4);
                FriendsManager.Remove(friendData.list[0]);
                yield return new WaitForSecondsRealtime(3);
                TestSettings.Log("FRIENDS 1 list after removing: " + friendData.list.Count);
                friendData.seeMe = 2;
                FriendsManager.Soon();
                yield return new WaitForSecondsRealtime(16);
                // blocking: a stranger comes in, is sent home, stays out, and may come back after unblocking
                friendData.seeMe = friendData.joinMe = 0;
                FriendsManager.Soon();
                OnlineLobby.JoinByCode("TESTCODE");
                yield return For("a stranger came in", () => Player.All.Count == 2, 60);
                yield return new WaitForSecondsRealtime(2);
                var find = Player.All.Find(player => !player.local);
                var gb = find != null ? FriendsManager.FindKnown(find) : null;
                TestSettings.Log("FRIENDS 1 knows the stranger: " + (gb != null) + ", friend "
                    + (gb != null && FriendsManager.IsFriend(gb.uid)));
                if (gb == null)
                {
                    TestSettings.Quit();
                    yield break;
                }

                yield return Pics((0, "", null), (0, "", gb), (0, "report", gb), (2, "", null));
                FriendsManager.Block(gb);
                yield return new WaitForSecondsRealtime(.4f);
                TestSettings.Shot("blocked");
                yield return For("the blocked player is gone", () => Player.All.Count == 1, 8);
                TestSettings.Log("FRIENDS 1 still hosting " + (MultiplayerManager.role == MultiplayerManager.Role.Host)
                    + ", finds the blocked player " + FriendsManager.Search("").Count);
                bool came = false;
                for (float t = Time.unscaledTime; Time.unscaledTime - t < 16;)
                {
                    came |= Player.All.Count > 1;
                    yield return null;
                }

                TestSettings.Log("FRIENDS 1 the blocked player got in: " + came + ", requests from them: " + friendData.wants.Count);
                yield return Pics((4, "", null));
                if (friendData.blocked.Count > 0)
                    FriendsManager.Unblock(friendData.blocked[0]);
                yield return For("came back after unblocking", () => Player.All.Count == 2, 60);
                yield return For("the guest left by blocking me", () => Player.All.Count == 1, 40);
                yield return new WaitForSecondsRealtime(3);
            }
            else
            {
                yield return For("got a request", () => friendData.wants.Count == 1);
                yield return For("request was taken back", () => friendData.wants.Count == 0);
                yield return For("got it again", () => friendData.wants.Count == 1);
                yield return Pics((3, "", null));
                yield return new WaitForSecondsRealtime(1);
                FriendsManager.Decline(friendData.wants[0]);
                yield return For("got a third one", () => friendData.wants.Count == 1);
                yield return new WaitForSecondsRealtime(1);
                FriendsManager.Accept(friendData.wants[0]);
                yield return For("has a friend", () => friendData.list.Count == 1);
                yield return For("got an invite", () => FriendsManager.Invited);
                yield return new WaitForSecondsRealtime(1);
                FriendsManager.Answer(true);
                yield return For("is in the game", () => MultiplayerManager.role == MultiplayerManager.Role.Client
                    && !MultiplayerManager.joining && Player.All.Count == 2);
                yield return new WaitForSecondsRealtime(2);
                TestSettings.Shot("friends");
                yield return For("was removed", () => friendData.list.Count == 0);
                TestSettings.Log("FRIENDS 2 stays in the same code: " + OnlineLobby.Sign + " " + MultiplayerManager.role);
                OnlineLobby.Alone("test");
                yield return For("cannot see a hidden player", () => FriendsManager.seen.Count == 0);
                // the stranger who gets blocked
                yield return For("sees the open game", () => FriendsManager.seen.Count > 0 && FriendsManager.seen[0].host, 60);
                if (FriendsManager.seen.Count == 0)
                {
                    TestSettings.Quit();
                    yield break;
                }

                string ip = FriendsManager.seen[0].address.Address.ToString();
                yield return new WaitForSecondsRealtime(1);
                OnlineLobby.Visit(ip);
                yield return For("is in as a stranger", () => MultiplayerManager.role == MultiplayerManager.Role.Client
                    && !MultiplayerManager.joining && Player.All.Count == 2);
                yield return For("was sent home", () => MultiplayerManager.role == MultiplayerManager.Role.Solo && Player.All.Count == 1);
                TestSettings.Shot("home");
                TestSettings.Log("FRIENDS 2 told: " + OnlineLobby.statusText);
                yield return new WaitForSecondsRealtime(3);
                OnlineLobby.Visit(ip);
                yield return For("cannot come back", () => MultiplayerManager.role == MultiplayerManager.Role.Solo && !OnlineLobby.busy,
                    14);
                TestSettings.Log("FRIENDS 2 reason: " + OnlineLobby.statusText);
                knownPlayer = FriendsManager.seen.Count > 0 ? FriendsManager.seen[0].person : knownPlayer;
                FriendsManager.AskFriend(knownPlayer);
                yield return new WaitForSecondsRealtime(4);
                FriendsManager.Cancel(knownPlayer);
                for (float t = Time.unscaledTime; Time.unscaledTime - t < 50 && MultiplayerManager.role != MultiplayerManager.Role.Client;)
                {
                    OnlineLobby.Visit(ip);
                    for (float width = Time.unscaledTime; Time.unscaledTime - width < 4
                        && (OnlineLobby.busy || MultiplayerManager.role == MultiplayerManager.Role.Solo);)
                        yield return null;
                }

                yield return For("is back after unblocking", () => MultiplayerManager.role == MultiplayerManager.Role.Client
                    && !MultiplayerManager.joining && Player.All.Count == 2, 10);
                yield return new WaitForSecondsRealtime(3);
                FriendsManager.Block(knownPlayer);
                yield return For("left by blocking the host", () => MultiplayerManager.role == MultiplayerManager.Role.Solo
                    && Player.All.Count == 1, 8);
                TestSettings.Log("FRIENDS 2 blocked list " + friendData.blocked.Count);
            }

            TestSettings.Report("friends done");
            TestSettings.Quit();
        }

        static MessageBuffer Copy(MessageBuffer message)
        {
            var messageBuffer = new MessageBuffer();
            messageBuffer.RawBytes(message.data, 0, message.length);
            return messageBuffer;
        }

    }
}
