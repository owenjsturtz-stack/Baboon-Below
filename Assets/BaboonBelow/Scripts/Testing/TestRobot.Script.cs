using System;
using UnityEngine;

namespace BB
{
    /// <summary>Runs a list of test steps, one after the other.</summary>
    public static partial class TestRobot
    {
        // ---------- a list of steps for tests with several games: "go CODE; players 2; wait 3; alone; quit"
        public static System.Collections.IEnumerator Script(string text)
        {
            var friendData = SaveSystem.Data.friends;
            if (SaveSystem.Data.name == "" || SaveSystem.Data.level == 1)
            {
                SaveSystem.Data.name = "Test" + (char)('a' + UnityEngine.Random.Range(0, 26));
                Player.LocalPlayer.SetInfo(SaveSystem.Data.name, UnityEngine.Random.Range(0, 5), 0);
            }

            SaveSystem.Data.net = 1;
            yield return new WaitForSecondsRealtime(.5f);
            foreach (var part in text.Split(';'))
            {
                var words = part.Trim().Split(' ');
                string first = words[0];
                string value = words.Length > 1 ? words[1] : "";
                float now = Time.unscaledTime;
                float max = 45;
                Func<bool> ok = null;
                if (TestSettings.playNow)
                    yield break;
                switch (first)
                {
                    case "go":
                        OnlineLobby.JoinByCode(value);
                        break;
                    case "new":
                        OnlineLobby.OpenPublicGame();
                        break;
                    case "any":
                        OnlineLobby.JoinAnyPublicGame();
                        break;
                    case "alone":
                        OnlineLobby.Alone();
                        break;
                    case "wait":
                        yield return new WaitForSecondsRealtime(float.Parse(value, System.Globalization.CultureInfo.InvariantCulture));
                        break;
                    case "host":
                        ok = () => MultiplayerManager.role == MultiplayerManager.Role.Host && OnlineLobby.internet;
                        break;
                    case "lan":
                        ok = () => MultiplayerManager.role == MultiplayerManager.Role.Host && !OnlineLobby.busy;
                        break;
                    case "in":
                        ok = () => MultiplayerManager.role == MultiplayerManager.Role.Client && !MultiplayerManager.joining
                            && !OnlineLobby.busy;
                        break;
                    case "ready":
                        ok = () => !OnlineLobby.busy && MultiplayerManager.Online && !MultiplayerManager.joining
                            && (MultiplayerManager.role == MultiplayerManager.Role.Client || OnlineLobby.internet);
                        break;
                    case "home":
                        ok = () => !OnlineLobby.busy && !MultiplayerManager.Online;
                        break;
                    case "players":
                    {
                        int count = int.Parse(value);
                        max = 90;
                        ok = () => Player.All.Count == count;
                        break;
                    }

                    case "list":
                        OnlineLobby.LookNow();
                        ok = () =>
                        {
                            OnlineLobby.Look();
                            return OnlineLobby.games.Count > 0;
                        };
                        break;
                    case "join":
                        if (OnlineLobby.games.Count > 0)
                            OnlineLobby.Join(OnlineLobby.games[0]);
                        break;
                    case "shot":
                        TestSettings.Shot(value);
                        break;
                    case "hide":
                        friendData.seeMe = 2;
                        FriendsManager.Soon();
                        break;
                    case "show":
                        friendData.seeMe = 0;
                        FriendsManager.Soon();
                        break;
                    case "near":
                        ok = () => FriendsManager.seen.Count > 0;
                        break;
                    case "until":
                    {
                        max = 300;
                        long parse = long.Parse(value);
                        ok = () => DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= parse;
                        break;
                    }

                    case "far":
                        ok = () => FriendsManager.seen.Count == 0;
                        break;
                    case "ask":
                        foreach (var player in Player.All)
                        {
                            if (!player.local)
                                FriendsManager.AskFriend(FriendsManager.FindKnown(player));
                        }

                        break;
                    case "accept":
                        ok = () => friendData.wants.Count > 0;
                        break;
                    case "friends":
                        ok = () => friendData.list.Count > 0;
                        break;
                    case "block":
                        foreach (var player in Player.All.ToArray())
                        {
                            if (!player.local)
                            {
                                FriendsManager.Block(FriendsManager.FindKnown(player));
                                break;
                            }
                        }

                        break;
                    case "unblock":
                        if (friendData.blocked.Count > 0)
                            FriendsManager.Unblock(friendData.blocked[0]);
                        break;
                    case "page":
                        CodeMachineScreen.Test(int.Parse(value), words.Length > 2 ? words[2] : "");
                        break;
                    case "stand":
                    {
                        var target = CastleHub.MachineAt - CastleHub.Spawn;
                        PlayerMovement.Instance.Teleport(CastleHub.MachineAt - target.normalized * float.Parse(value,
                            System.Globalization.CultureInfo.InvariantCulture), Helpers.YawOf(target));
                        yaw = Helpers.YawOf(target);
                        pitch = 8;
                        break;
                    }

                    case "face":
                        yaw = float.Parse(value);
                        break;
                    case "menu":
                        GameMenus.Pause();
                        break;
                    case "board":
                        GameMenus.FriendsPanel();
                        break;
                    case "close":
                        GameMenus.Close();
                        break;
                    case "play":
                        TestSettings.playNow = true;
                        break;
                    case "net":
                        SaveSystem.Data.net = int.Parse(value);
                        break;
                    case "tick":
                    {
                        max = 200;
                        long parse = long.Parse(value);
                        long n = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / parse;
                        ok = () => DateTimeOffset.UtcNow.ToUnixTimeSeconds() / parse > n;
                        break;
                    }

                    case "fill":
                        OnlineLobby.games.Clear();
                        OnlineLobby.looked = true;
                        for (int i = 0; i < int.Parse(value); i++)
                            OnlineLobby.games.Add(new OnlineLobby.Game { id = "x" + i, code = CodeWords.Random(), host = "",
                                players = 1 + i % 3, floor = i % 4 * 2 });
                        OnlineLobby.changes++;
                        break;
                    case "glide":
                        TestSettings.glide = value != "off";
                        break;
                    case "data":
                        TestSettings.Log("DO data " + TestSettings.Data(Time.unscaledTime - dataAt));
                        MultiplayerManager.bytesIn = MultiplayerManager.bytesOut = MultiplayerManager.packsIn =
                            MultiplayerManager.packsOut = 0;
                        dataAt = Time.unscaledTime;
                        break;
                    case "watch":
                    {
                        var otherPlayer = Player.All.Find(x => !x.local);
                        if (otherPlayer == null)
                            break;
                        float sum = 0;
                        float sq = 0;
                        float top = 0;
                        float low = 99;
                        float end = Time.unscaledTime + float.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                        int count = 0;
                        var last = otherPlayer.head;
                        while (Time.unscaledTime < end && Player.All.Contains(otherPlayer))
                        {
                            yield return null;
                            float q = (otherPlayer.head - last).magnitude / Mathf.Max(.0001f, Time.unscaledDeltaTime);
                            last = otherPlayer.head;
                            if (count++ < 2)
                                continue;
                            sum += q;
                            sq += q * q;
                            top = Mathf.Max(top, q);
                            low = Mathf.Min(low, q);
                        }

                        count -= 2;
                        float mean = sum / Mathf.Max(1, count);
                        TestSettings.Log("WATCH speed " + mean.ToString("0.00") + " m/s, wobble "
                            + Mathf.Sqrt(Mathf.Max(0, sq / Mathf.Max(1, count) - mean * mean)).ToString("0.00") + ", slowest "
                            + low.ToString("0.00") + ", fastest " + top.ToString("0.00") + ", frames " + count + ", "
                            + otherPlayer.DelayText);
                        break;
                    }

                    case "owner":
                        ok = () => GameOwner.IsThisDevice;
                        break;
                    case "try":
                        GameOwner.TryCode(value, null);
                        ok = () => !GameOwner.Trying;
                        break;
                    case "real":
                        max = 20;
                        ok = () => Player.All.Exists(player => player.owner);
                        break;
                    case "nobody":
                        max = 0;
                        ok = () => !Player.All.Exists(player => player.owner);
                        break;
                    case "knows":
                        max = 20;
                        ok = () => Player.All.Count > 1 && Player.All.TrueForAll(player => player.local || player.knows);
                        break;
                    case "fake":
                        GameOwner.Fake(value);
                        break;
                    case "mod":
                    {
                        var otherPlayer = Player.All.Find(player => !player.local);
                        OwnerMenu.Open(value == "" ? "home" : value);
                        OwnerMenu.Test(value == "" ? "home" : value, otherPlayer);
                        break;
                    }

                    case "cmd":
                    {
                        var command = (GameOwner.Command)Enum.Parse(typeof(GameOwner.Command), value, true);
                        var otherPlayer = Player.All.Find(player => !player.local);
                        GameOwner.SendCommand(command, words.Length > 2 && words[2] == "all" || otherPlayer == null ? 255 : otherPlayer.id,
                            words.Length > 3 ? float.Parse(words[3], System.Globalization.CultureInfo.InvariantCulture) : 0);
                        break;
                    }

                    case "ban":
                    {
                        var otherPlayer = Player.All.Find(player => !player.local && (words.Length < 4 || player.name == words[3]));
                        if (otherPlayer != null)
                            BanList.Ban(otherPlayer.uid, otherPlayer.name, long.Parse(value), words.Length > 2 ? int.Parse(words[2]) : 1);
                        break;
                    }

                    case "banmet":
                    {
                        var m = GameOwner.playersMet[0];
                        BanList.Ban(m.uid, m.name, long.Parse(value), 2);
                        break;
                    }

                    case "lift":
                    {
                        var entry = BanList.list.Find(otherEntry => otherEntry.IsActive);
                        if (entry != null)
                            BanList.Lift(entry);
                        break;
                    }

                    case "saved":
                        max = 60;
                        ok = () => BanList.stamp > 0 && !BanList.todo;
                        break;
                    case "banned":
                        max = value == "" ? 30 : float.Parse(value);
                        ok = () => BanList.Mine != null;
                        break;
                    case "free":
                        max = value == "" ? 30 : float.Parse(value);
                        ok = () => BanList.Mine == null;
                        break;
                    case "bans":
                    {
                        int count = int.Parse(value);
                        max = 30;
                        ok = () => BanList.list.FindAll(otherEntry => otherEntry.IsActive).Count == count;
                        break;
                    }

                    case "panel":
                        max = 10;
                        ok = () => GameMenus.PanelOpen;
                        break;
                    case "name":
                        SaveSystem.Data.name = value;
                        Player.LocalPlayer.SetInfo(value, Player.LocalPlayer.furIndex, Player.LocalPlayer.hatIndex);
                        break;
                    case "hammer":
                        GameOwner.Hammer = value != "off";
                        break;
                    case "room":
                        OwnerRoom.HopIn();
                        break;
                    case "guests":
                        GameOwner.SendCommand(GameOwner.Command.Door, 255, value == "off" ? 0 : 1);
                        break;
                    case "power":
                    {
                        bool on = words.Length < 3 || words[2] != "off";
                        switch (value)
                        {
                            case "fly":
                                GameOwner.fly = on;
                                break;
                            case "fast":
                                GameOwner.fast = on;
                                break;
                            case "god":
                                GameOwner.god = on;
                                break;
                            case "strong":
                                GameOwner.strong = on;
                                break;
                            case "steps":
                                GameOwner.steps = on;
                                break;
                        }

                        break;
                    }

                    case "key":
                        OwnerRoom.TouchPlate();
                        break;
                    case "flat":
                        OwnerMenu.flat = value != "off";
                        break;
                    case "at":
                    {
                        float G(int i) => words.Length > i ? float.Parse(words[i], System.Globalization.CultureInfo.InvariantCulture) : 0;
                        PlayerMovement.Instance.Teleport(new Vector3(G(1), G(2), G(3)), G(4));
                        yaw = G(4);
                        pitch = G(5);
                        look = true;
                        break;
                    }

                    case "where":
                        TestSettings.Log("DO I am at " + PlayerMovement.Instance.head.ToString("0.00") + " in the room "
                            + OwnerRoom.Contains(PlayerMovement.Instance.head) + ", in the right hand "
                            + FightingMoves.Instance.weaponHands[1].Weapon.Name + (FightingMoves.Instance.weaponHands[1].Weapon.rarity == 5
                            ? " OWNER ONLY" : ""));
                        break;
                    case "inroom":
                        max = 15;
                        ok = () => OwnerRoom.Contains(PlayerMovement.Instance.head) == (value != "no");
                        break;
                    case "golden":
                        TestSettings.Log("DO golden " + SaveSystem.Data.golden);
                        break;
                    case "bonk":
                        bonkT = 0;
                        yield return new WaitForSecondsRealtime(1.4f);
                        break;
                    case "toss":
                        tossT = 0;
                        yield return new WaitForSecondsRealtime(2);
                        break;
                    case "beat":
                        beat = true;
                        break;
                    case "run":
                    case "fly":
                    case "air":
                    {
                        float sec = float.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
                        float top = 0;
                        float end = Time.unscaledTime + sec;
                        if (words.Length > 2)
                            pitch = float.Parse(words[2], System.Globalization.CultureInfo.InvariantCulture);
                        var startPoint = PlayerMovement.Instance.head;
                        if (first == "run")
                            runT = sec;
                        else if (first == "fly")
                            flyT = sec;
                        else
                            airT = sec;
                        while (Time.unscaledTime < end)
                        {
                            yield return null;
                            top = Mathf.Max(top, PlayerMovement.Instance.velocity.magnitude);
                        }

                        var delta = PlayerMovement.Instance.head - startPoint;
                        TestSettings.Log("DO " + first + " went " + delta.Flat().magnitude.ToString("0.00") + " m, up "
                            + delta.y.ToString("0.00") + " m, now at height " + PlayerMovement.Instance.head.y.ToString("0.00")
                            + ", fastest " + top.ToString("0.0") + " m/s");
                        pitch = 0;
                        break;
                    }

                    case "hold":
                        holds = value != "off";
                        break;
                    case "arm":
                        holdL = value != "off";
                        break;
                    case "poke":
                    {
                        string what = part.Trim().Substring(5);
                        var button = Nearest(what);
                        if (button == null)
                        {
                            TestSettings.Log("DO there is no button " + what);
                            break;
                        }

                        pokeAt = button.transform;
                        pokeT = 0;
                        while (pokeT >= 0)
                            yield return null;
                        break;
                    }

                    case "x":
                        ControllerInput.Left.buttonA = true;
                        yield return null;
                        yield return null;
                        ControllerInput.Left.buttonA = false;
                        break;
                    case "sleep":
                        System.Threading.Thread.Sleep(int.Parse(value) * 1000);
                        break;
                    case "die":
                        TestSettings.Log("DO die");
                        System.Diagnostics.Process.GetCurrentProcess().Kill();
                        break;
                    case "quit":
                        TestSettings.Report("script done");
                        TestSettings.Quit();
                        yield break;
                    default:
                        if (first != "" && !StepStaff(first, words, ref ok, ref max) && !StepBadge(first)
                            && !StepHit(first, words, ref ok, ref max) && !StepFloor(first, words, ref ok, ref max)
                            && !StepCamera(first, words, ref ok, ref max)
                            && !StepTurning(first, words, ref ok, ref max) && !StepFeel(first, words, ref ok, ref max) && !StepFights(first, words, ref ok, ref max) && !StepView(first, words) && !StepPal(first, words, ref ok, ref max) && !StepRights(first, words, ref ok, ref max))
                            TestSettings.Log("UNKNOWN STEP " + first);
                        break;
                }

                if (ok != null)
                {
                    while (!ok() && Time.unscaledTime - now < max)
                        yield return null;
                }

                if (first == "accept" && friendData.wants.Count > 0)
                    FriendsManager.Accept(friendData.wants[0]);
                yield return null;
                float old = 0;
                foreach (var player in Player.All)
                {
                    if (!player.local)
                        old = Mathf.Max(old, Time.unscaledTime - player.lastSeen);
                }

                TestSettings.Log("DO " + part.Trim() + (ok == null ? "" : ok() || first == "accept" ? ": yes" : ": NO") + " ("
                    + (Time.unscaledTime - now).ToString("0.0") + " s)  | " + MultiplayerManager.role
                    + (MultiplayerManager.role == MultiplayerManager.Role.Client ? MultiplayerManager.IsThroughRelay ? " far" : " near"
                    : "") + " " + OnlineLobby.mode + " '" + OnlineLobby.code + "'" + (OnlineLobby.internet ? " internet" : "")
                    + (OnlineLobby.busy ? " BUSY" : "") + " players " + Player.All.Count + " friends " + friendData.list.Count + " silent "
                    + old.ToString("0.00") + (OnlineLobby.statusText != "" ? " say: " + OnlineLobby.statusText : "")
                    + (OnlineLobby.games.Count > 0
                    ? " list: " + string.Join(", ",
                    OnlineLobby.games.ConvertAll(game => game.code + " " + game.players + "/4 floor " + game.floor)) : ""));
            }
        }

    }
}
