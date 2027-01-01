using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// There is exactly one owner. Whoever knows the secret owner code can sign things, and every game checks the signature with
    /// the open half of the key. So nobody can pretend to be the owner, not even with a changed game: every headset asks for a
    /// fresh signature that is only good for this headset, this game and this moment.
    /// </summary>
    public static partial class GameOwner
    {
        public const string CodeLetters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        public const int CodeLength = 20;
        const int Everyone = 255;
        /// <summary>This device belongs to the owner.</summary>
        public static bool IsThisDevice { get; private set; }
        public static bool Trying => trying != null;

        public static int changes;
        static bool greeted;
        internal static byte[] Open = SignatureCheck.UnHex(OwnerKey.Open);
        internal static byte[] Seed;
        internal static byte[] vaultKey;
        internal static string Board = OwnerKey.Board;
        static Task<byte[][]> trying;
        static string tryCode;
        static Action<bool> tried;
        static string Home => System.IO.Path.Combine(SaveSystem.Folder, "owner.txt");

        // ---------- the secret code
        public static string Norm(string text)
        {
            var output = new StringBuilder();
            foreach (char letter in (text ?? "").ToUpperInvariant())
            {
                if (CodeLetters.IndexOf(letter) >= 0 && output.Length < CodeLength)
                    output.Append(letter);
            }

            return output.ToString();
        }

        internal static byte[][] Derive(string code, string salt = "Baboon Below owner 1|")
        {
            var key = Encoding.UTF8.GetBytes(code);
            var hash = SignatureCheck.Hash(Encoding.UTF8.GetBytes(salt), key);
            for (int i = 0; i < 5000; i++)
                hash = SignatureCheck.Hash(hash, key);
            var source = new byte[32];
            Buffer.BlockCopy(hash, 0, source, 0, 32);
            return new[] { source, SignatureCheck.Hash(hash, Encoding.UTF8.GetBytes("box")), SignatureCheck.Public(source) };
        }

        /// <summary>Checks a code in the background. The right one makes this device the owner's.</summary>
        public static void TryCode(string code, Action<bool> done)
        {
            string norm = Norm(code);
            if (norm.Length != CodeLength || trying != null)
            {
                done?.Invoke(false);
                return;
            }

            tryCode = norm;
            tried = done;
            trying = Task.Run(() => Derive(norm));
            changes++;
        }

        /// <summary>The PC can hand over the code when it starts the game on the headset, so nobody has to type it.</summary>
        static string FromPc()
        {
            try
            {
                using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var androidJavaObject = up.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var javaObject = androidJavaObject.Call<AndroidJavaObject>("getIntent"))
                    return javaObject == null ? "" : javaObject.Call<string>("getStringExtra", "owner") ?? "";
            }
            catch (Exception error)
            {
                Debug.Log("No start message: " + error.Message);
                return "";
            }
        }

        public static void Load()
        {
            IsThisDevice = greeted = false;
            Seed = vaultKey = null;
            trying = null;
            crowd = 0;
            SwitchPowersOff();
            OwnerRoom.Reset();
            signing.Clear();
            checking.Clear();
            playersMet.Clear();
            home.Clear();
            ForgetKept();
            string code = "";
            if (Application.platform == RuntimePlatform.Android)
                code = Norm(FromPc());
            if (code.Length != CodeLength)
            {
                try
                {
                    if (System.IO.File.Exists(Home))
                        code = Norm(System.IO.File.ReadAllText(Home));
                }
                catch (Exception error)
                {
                    Debug.Log("Owner file: " + error.Message);
                }
            }

            BanList.Load();
            if (code.Length == CodeLength)
                TryCode(code, null);
        }

        /// <summary>For example before somebody else gets this headset.</summary>
        public static void LogOut()
        {
            if (!IsThisDevice || leaving)
                return;
            if (SaveSystem.Data.ownerKept)
                GameManager.Instance.StartCoroutine(LogOut_());
            else
                Leave();
        }

        static void Leave()
        {
            try
            {
                if (System.IO.File.Exists(Home))
                    System.IO.File.Delete(Home);
            }
            catch (Exception error)
            {
                Debug.Log("Owner file: " + error.Message);
            }

            OwnerMenu.Close();
            if (IsThisDevice && MultiplayerManager.Online)
                MultiplayerManager.Others(NewMessage(Everyone, Sub.Claim).Byte(2));
            Hammer = false;
            SwitchPowersOff();
            IsThisDevice = false;
            Seed = vaultKey = null;
            changes++;
            GameMenus.Toast("LOGGED OUT", "This device has no owner powers any more", 4, new Color(1, .75f, .5f));
        }

        // ---------- powers
        public static bool crown = true;
        public static bool god;
        public static bool strong;
        public static bool fast;
        public static bool fly;
        public static bool steps;
        static bool hammer;
        public static bool God => IsThisDevice && god;
        public static float Strong => IsThisDevice && strong ? 10 : 1;
        public static float Fast => IsThisDevice && fast ? 1.5f : 1;
        public static bool Fly => IsThisDevice && fly;
        public static bool Steps => IsThisDevice && steps;

        /// <summary>The ban hammer is in the right hand.</summary>
        public static bool Hammer
        {
            get => IsThisDevice && hammer;
            set
            {
                if (value == hammer || !IsThisDevice && value)
                    return;
                hammer = value;
                changes++;
                BanHammer.Take(value);
            }
        }

        static void SwitchPowersOff()
        {
            god = strong = fast = fly = steps = hammer = false;
            crown = true;
            moon = false;
            frozenTill = rainTill = worksTill = 0;
        }

        public static void Crown(bool on)
        {
            crown = on;
            changes++;
            if (MultiplayerManager.Online)
                Claim();
        }

        static int crowd;
        static float claimAt = -1;
        static readonly List<(Task<byte[]> t, int to, string way)> signing = new List<(Task<byte[]>, int, string)>();
        static readonly List<(Task<bool> t, Player p)> checking = new List<(Task<bool>, Player)>();
        public static readonly List<Seen> playersMet = new List<Seen>();
        public static readonly (string a, string b)[] Lines =
        {
            ("HELLO EVERYBODY!", "from the owner"),
            ("FOLLOW ME!", "The owner wants to show you something"),
            ("PARTY TIME!", "Everybody dance"),
            ("GOOD GAME!", "You are awesome"),
            ("PLEASE BE NICE", "Mean players get sent home"),
            ("COME TO THE OWNER ROOM", "The golden door is open for you")
        };
        static float frozenTill, rainTill, worksTill, giftAt, rainAt, worksAt;
        static Vector3 worksP;
        public static bool moon;
        static readonly Dictionary<string, float> home = new Dictionary<string, float>();
        static readonly Color iceColor = new Color(.55f, .85f, 1);
        static readonly Color gold = new Color(1, .82f, .3f);
        static bool faking;
        static byte[] stolen;
        static string stolenWay;
        // ---------- each frame
        public static void Tick(float deltaTime)
        {
            float now = Time.unscaledTime;
            if (trying != null && trying.IsCompleted)
            {
                var bytess = trying.IsFaulted ? null : trying.Result;
                trying = null;
                bool ok = bytess != null && SignatureCheck.ToHex(bytess[2]) == SignatureCheck.ToHex(Open);
                if (ok)
                {
                    Seed = bytess[0];
                    vaultKey = bytess[1];
                    IsThisDevice = true;
                    LoadMet();
                    crowd = 0;
                    try
                    {
                        System.IO.Directory.CreateDirectory(SaveSystem.Folder);
                        System.IO.File.WriteAllText(Home, tryCode);
                    }
                    catch (Exception error)
                    {
                        Debug.Log("Owner file: " + error.Message);
                    }
                }

                if (GameManager.testing)
                    TestSettings.Log("OWNER code " + (ok ? "right" : "wrong"));
                tryCode = null;
                changes++;
                var d = tried;
                tried = null;
                d?.Invoke(ok);
            }

            BanList.Tick();
            KeepRights(now);
            if (IsThisDevice && !greeted && DungeonRun.phase == RunPhase.Camp && !LoadingScreen.IsShowing)
            {
                greeted = true;
                GameMenus.Toast("WELCOME, OWNER!", ControllerInput.mode == ControllerInput.Mode.Desktop ? "Press Q for your menu"
                    : "Press X on the left controller for your menu", 6, gold);
                SoundPlayer.PlayUi("levelup", .6f);
            }

            // somebody came or went: the owner says hello again, and the host tells everybody whom he has checked
            int c = 0;
            if (MultiplayerManager.Online && !MultiplayerManager.joining)
            {
                foreach (var player in Player.All)
                    c = c * 31 + player.GetHashCode();
            }

            if (c != crowd)
            {
                crowd = c;
                claimAt = Player.All.Count > 1 && c != 0 ? now + .4f : -1;
            }

            if (claimAt > 0 && now > claimAt)
            {
                claimAt = IsThisDevice ? now + 8 : -1;
                if (IsThisDevice)
                {
                    bool all = true;
                    foreach (var player in Player.All)
                        all &= player.local || player.knows;
                    if (all)
                        claimAt = -1;
                    Claim();
                }

                if (MultiplayerManager.IsHost)
                {
                    foreach (var player in Player.All)
                    {
                        if (player.owner)
                            MultiplayerManager.Others(NewMessage(Everyone, Sub.Sure).Byte(player.id));
                    }
                }
            }

            for (int i = signing.Count - 1; i >= 0; i--)
            {
                var q = signing[i];
                if (!q.t.IsCompleted)
                    continue;
                signing.RemoveAt(i);
                if (q.t.IsFaulted || !MultiplayerManager.Online)
                    continue;
                var message = NewMessage(q.to, Sub.Proof).Text(q.way);
                message.RawBytes(q.t.Result, 0, 64);
                MultiplayerManager.SendTo(q.to, message);
            }

            for (int i = checking.Count - 1; i >= 0; i--)
            {
                var q = checking[i];
                if (!q.t.IsCompleted)
                    continue;
                checking.RemoveAt(i);
                bool ok = !q.t.IsFaulted && q.t.Result;
                if (GameManager.testing)
                    TestSettings.Log("OWNER proof of " + q.p.id + " " + (ok ? "good" : "BAD"));
                if (!ok || Player.Get(q.p.id) != q.p)
                    continue;
                q.p.proven = true;
                Greet(q.p);
            }

            if (moon && !IsThisDevice)
            {
                bool any = false;
                foreach (var player in Player.All)
                    any |= player.owner;
                if (!any)
                    moon = false;
            }

            foreach (var player in Player.All)
            {
                if (player.iceTill > Time.time)
                {
                    if (Helpers.Chance(deltaTime * 26))
                        VisualEffects.Emit(VisualEffects.T.Glow, player.Chest + UnityEngine.Random.insideUnitSphere * .5f,
                            Vector3.up * .15f, .13f, .7f, iceColor);
                    if (Helpers.Chance(deltaTime * 1.3f))
                        VisualEffects.Ball(player.Chest, .8f, iceColor.Brighter(.8f), .8f);
                }
            }

            if (Time.time < rainTill && Time.time > rainAt)
            {
                rainAt = Time.time + .13f;
                var point = PlayerMovement.Instance.head + Helpers.OnCircle(Helpers.RandomBetween(0, 6.3f), Helpers.RandomBetween(.4f, 4));
                if (DungeonRun.phase == RunPhase.Dungeon)
                {
                    Loot.Bananas(point.WithY(Mathf.Min(3.4f, PlayerMovement.Instance.head.y + 1.6f)), 1);
                }
                else if (DungeonRun.phase == RunPhase.Camp)
                {
                    VisualEffects.Chunks("i_banana", AssetLoader.Char("Items"), point + Vector3.up * 3.2f, 2, .4f, 1.15f);
                    if (Helpers.Chance(.3f))
                        SoundPlayer.Play("banana", point, .25f);
                }
            }

            if (Time.time < worksTill && Time.time > worksAt)
            {
                worksAt = Time.time + Helpers.RandomBetween(.22f, .5f);
                float top = DungeonRun.phase == RunPhase.Dungeon ? 2.4f : 4.2f;
                var point = worksP + Helpers.OnCircle(Helpers.RandomBetween(0, 6.3f), Helpers.RandomBetween(1, 4.5f))
                    + Vector3.up * Helpers.RandomBetween(1, top);
                var hSVToRGB = Color.HSVToRGB(Helpers.Rand, .65f, 1);
                VisualEffects.Burst(VisualEffects.T.Star, point, 16, 4.2f, .28f, 1, hSVToRGB);
                VisualEffects.Burst(VisualEffects.T.Spark, point, 22, 5.5f, .07f, .9f, hSVToRGB);
                Atmosphere.AddFlash(point, hSVToRGB * 2, 7, .3f);
                SoundPlayer.Play("explode", point, .5f, Helpers.RandomBetween(1.2f, 1.6f));
            }

            OwnerMenu.Tick(deltaTime);
            BanHammer.Tick(deltaTime);
            AirSteps.Tick();
        }
    }
}
