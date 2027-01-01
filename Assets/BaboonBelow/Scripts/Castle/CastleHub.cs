using System;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The place between runs: upgrades, weapons, looks, friends and practice.</summary>
    public static partial class CastleHub
    {
        static Transform root, prize;
        static NpcBaboon model;
        static Enemy dummy;
        static readonly bool[] did = new bool[5];
        static float moved, beganAt, damagePerSecond, dpsT, dpsShown;
        static Vector3 lastP;
        static TextMeshPro dpsText, howToText;
        static string friendKey = "";
        static Transform friends;
        static bool startAsked;
        public static readonly Vector3 Spawn = new Vector3(0, 0, -4.2f);
        public static readonly Vector3 DummyAt = new Vector3(3.0f, 0, .35f);
        static void Furnish()
        {
            startAsked = false;
            shows = null;
            showKey = "";
            friendKey = "?";
            FriendsBoard.Reset();
            Gate();
            Machine();
            Uncle();
            Upgrades();
            Friends();
            FriendsTable();
            Style();
            Records();
            Learn();
            Portals();
            Armoury();
            HeroBoard();
            Folk();
            Title();
            Displays();
            OwnerRoom.Furnish(root);
            ModeratorHallway.Furnish(root);
        }

        static bool built;
        static int turn;
        /// <summary>Builds the castle behind the loading sign. Show then only has to open the doors.</summary>
        public static System.Collections.IEnumerator Build()
        {
            int my = ++turn;
            built = false;
            yield return World.CampSteps();
            if (my != turn)
                yield break;
            root = World.CampRoot;
            Furnish();
            yield return null;
            if (my != turn)
                yield break;
            Sounds();
            Tower();
            built = true;
            yield return null;
        }

        public static void Show()
        {
            MainMenu.Forget();
            if (!built)
            {
                root = World.BuildCamp();
                Furnish();
                Sounds();
                Tower();
            }

            built = false;
            Physics.SyncTransforms();
            PlayerMovement.Instance.Teleport(Spawn + (MultiplayerManager.myId > 0 ? Helpers.OnCircle(MultiplayerManager.myId * 1.7f, .9f)
                : Vector3.zero), 0);
            MakeDummy();
            lastP = PlayerMovement.Instance.head;
            moved = 0;
            shownAt = Time.time;
            DungeonRun.stat = new RunStats();
        }

        /// <summary>Builds the whole castle without starting the game, so Unity can show it while you are editing.</summary>
        public static Transform Preview()
        {
            GameMenus.btns.Clear();
            GameMenus.things.Clear();
            NpcBaboon.Clear();
            root = World.BuildCamp();
            Furnish();
            FriendsTick();
            MachineTick(0);
            string line = "";
            for (int i = 0; i < 5; i++)
                line += "<color=#FFD36B>" + (i + 1) + ".</color>  <color=#FFF0CC>" + Step(i) + "</color>\n";
            howToText.text = line;
            dpsText.text = "PRACTICE";
            foreach (var button in GameMenus.btns.ToArray())
                button.Tick(.01f);
            foreach (var thing in GameMenus.things.ToArray())
                thing.tick?.Invoke(.01f);
            var dm = Helpers.NewObject("dummy", root, AssetLoader.Mesh("dummy"), AssetLoader.Char("Props")).transform;
            dm.localPosition = DummyAt;
            dm.localRotation = Quaternion.Euler(0, 214, 0);
            NpcBaboon.Add(root, new Vector3(.55f, 0, -1.6f), 170, 0, 0, "You");
            NpcBaboon.Rest();
            foreach (var key in new[] { "Props", "Items", "Gear", "Hall", "Machine", "Owner" })
                Atmosphere.Probe(new Vector3(0, 1, 2), AssetLoader.Char(key));
            var row = root;
            Hide();
            GameMenus.btns.Clear();
            GameMenus.things.Clear();
            return row;
        }

        public static void Arrive()
        {
            MainMenu.Leave();
            PlayerMovement.Instance.Teleport(Spawn + Helpers.OnCircle(MultiplayerManager.myId * 1.7f, .9f), 0);
            MakeDummy();
        }

        public static void Hide()
        {
            MainMenu.Forget();
            turn++;
            OwnerRoom.Gone();
            ModeratorHallway.Gone();
            built = false;
            root = null;
            dummy = null;
            model = null;
            friends = null;
            prize = null;
            dpsText = howToText = null;
            shows = null;
            kingBanana = null;
            FriendsBoard.model = null;
            screen = marker = null;
            steps.Clear();
            guests.Clear();
            for (int i = 0; i < 3; i++)
            {
                swirl[i] = null;
                portalT[i] = null;
            }
        }

        static void MakeDummy()
        {
            if (dummy != null && !dummy.dead)
                return;
            var message = new MessageBuffer();
            message.Int(-5).Byte((int)EnemyKind.Dummy).Vector(DummyAt).Short(214).Byte(0).Float(100000).Float(0).Float(1)
                .Float(MultiplayerManager.Clock).Byte((int)EnemyState.Idle);
            Enemy.ReadSpawn(message);
            dummy = Enemy.Get(-5);
        }

        static PushButton BigButton(Transform board, Vector2 at, float width, float height, string text, Color color, Action action,
            float size = .3f) => new PushButton(board, new Vector3(at.x, at.y, -.014f), width, height, text, color, action, size);
        // ---------- the way in
        static void Gate()
        {
            var board = GameMenus.Board(root, new Vector3(-2.15f, .80f, 9.1f), 152, 1.0f, .82f, "THE DUNGEON", 8);
            bool kept = SaveSystem.Data.run.on && !MultiplayerManager.Online;
            if (kept)
            {
                var bigButton = BigButton(board, new Vector2(-.19f, .17f), .37f, .16f,
                    "CONTINUE\n<size=65%>Floor " + (SaveSystem.Data.run.floor + 1), GameMenus.Green, () =>
                {
                    if (startAsked)
                        return;
                    startAsked = true;
                    DungeonRun.Resume();
                }, .44f);
                bigButton.isAllowed = () => !MultiplayerManager.Online;
            }

            var pushButton = BigButton(board, new Vector2(kept ? .20f : 0, .17f), kept ? .34f : .74f, .16f, "",
                kept ? GameMenus.Gold : GameMenus.Green, () => StartRun(false), kept ? .40f : .56f);
            pushButton.isAllowed = () => MultiplayerManager.IsHost;
            pushButton.text = () => !MultiplayerManager.IsHost ? "THE HOST STARTS" : kept ? "NEW RUN" : "START A RUN";
            var d = BigButton(board, new Vector2(0, .03f), .74f, .10f, "", GameMenus.Blue, () => StartRun(true), .32f);
            var ez = BigButton(board, new Vector2(0, -.08f), .74f, .085f, "", GameMenus.Wood, () =>
            {
                SaveSystem.Data.easy = !SaveSystem.Data.easy;
                SaveSystem.Dirty();
            }, .30f);
            ez.text = () => SaveSystem.Data.easy ? "EASY  (you take half damage)" : "NORMAL  (press for easy)";
            d.isAllowed = () => MultiplayerManager.IsHost;
            d.text = () => "DAILY RUN" + (SaveSystem.Data.dailyBest > 0 ? "  (best floor " + SaveSystem.Data.dailyBest + ")"
                : "  same dungeon for everyone today");
            var label = GameMenus.Label(board, "", .29f, new Vector2(0, SaveSystem.Data.maxCurse > 0 ? -.30f : -.22f), GameMenus.Cream,
                .9f);
            GameMenus.Add(new Interactable { transform = board, radius = .01f, tick = deltaTime =>
            {
                int c = SaveSystem.Data.curse;
                label.text = SaveSystem.Data.maxCurse <= 0 ? "Beat the Mandrill King to unlock curses" : c == 0 ? "No curse"
                    : "<color=#E58BFF>" + CurseRules.Text[c] + "</color>\n<size=85%>+" + 25 * c + "% golden bananas"
                    + (c > 1 ? ", all lower curses too" : "");
            } });
            if (SaveSystem.Data.maxCurse > 0)
            {
                var m = BigButton(board, new Vector2(-.36f, -.185f), .09f, .075f, "-", GameMenus.Purple, () =>
                {
                    SaveSystem.Data.curse = Mathf.Max(0, SaveSystem.Data.curse - 1);
                    SaveSystem.Dirty();
                }, .5f);
                var p = BigButton(board, new Vector2(.36f, -.185f), .09f, .075f, "+", GameMenus.Purple, () =>
                {
                    SaveSystem.Data.curse = Mathf.Min(SaveSystem.Data.maxCurse, SaveSystem.Data.curse + 1);
                    SaveSystem.Dirty();
                }, .5f);
                var l = GameMenus.Label(board, "", .38f, new Vector2(0, -.185f), new Color(.9f, .6f, 1));
                GameMenus.Add(new Interactable { transform = board, radius = .01f,
                    tick = deltaTime => l.text = "CURSE " + SaveSystem.Data.curse + " / " + SaveSystem.Data.maxCurse });
            }
        }

        static void StartRun(bool daily)
        {
            if (startAsked || !MultiplayerManager.IsHost)
                return;
            startAsked = true;
            DungeonRun.Begin(daily);
        }

        // ---------- weapons
        static void Uncle()
        {
            var place = new Vector3(9.6f, 0, 6.35f);
            NpcBaboon.Add(root, place + new Vector3(.72f, .46f, 0), 270, 1, 1, "Uncle Bo");
            var board = GameMenus.Board(root, new Vector3(7.7f, .80f, 3.3f), 300, 1.42f, .82f, "UNCLE BO'S WEAPONS", 8);
            int clamp = Mathf.Clamp(SaveSystem.Data.startWeapon, 0, WeaponType.All.Length - 1);
            var view = new GameObject("view").transform;
            view.SetParent(root, false);
            view.localPosition = board.localPosition + new Vector3(-.1f, .75f, 0);
            var group = Helpers.NewObject("weapon", view, AssetLoader.Mesh("w_club"), AssetLoader.Char("Items")).transform;
            GameMenus.Label(board, "Weapons you own can appear in the dungeon", .30f, new Vector2(0, .285f), GameMenus.Cream);
            for (int i = 0; i < WeaponType.All.Length; i++)
            {
                int k = i;
                int column = i % 4;
                int row = i / 4;
                var button = BigButton(board, new Vector2(-.590f + column * .205f, .195f - row * .118f), .198f, .108f, "", GameMenus.Grey,
                    () => clamp = k, .19f);
                button.text = () =>
                {
                    bool own = SaveSystem.Data.weapons.Contains(k) || WeaponType.All[k].free;
                    button.Color_(clamp == k ? GameMenus.Gold : own ? GameMenus.Green : GameMenus.Grey);
                    return WeaponType.All[k].name + (own ? SaveSystem.Data.startWeapon == k ? "\n<size=80%>START WEAPON" : ""
                        : "\n<size=80%>" + WeaponType.All[k].price + " golden");
                };
            }

            var label = GameMenus.Label(board, "", .34f, new Vector2(.42f, .22f), Color.white, .50f, TextAlignmentOptions.Top);
            label.rectTransform.pivot = new Vector2(.5f, 1);
            var bigButton = BigButton(board, new Vector2(.42f, -.26f), .46f, .12f, "", GameMenus.Green, () =>
            {
                var weaponType = WeaponType.All[clamp];
                bool own = SaveSystem.Data.weapons.Contains(clamp) || weaponType.free;
                if (own)
                {
                    SaveSystem.Data.startWeapon = clamp;
                    RunInventory.weapons[1] = new Weapon((WeaponKind)clamp);
                    FightingMoves.Instance.Reset();
                    SoundPlayer.PlayUi("grab");
                }
                else if (SaveSystem.Data.golden >= weaponType.price)
                {
                    SaveSystem.Data.golden -= weaponType.price;
                    SaveSystem.Data.weapons.Add(clamp);
                    SaveSystem.Data.startWeapon = clamp;
                    RunInventory.weapons[1] = new Weapon((WeaponKind)clamp);
                    FightingMoves.Instance.Reset();
                    SoundPlayer.PlayUi("buy");
                    SoundPlayer.PlayUi("upgrade");
                    GameMenus.Toast(weaponType.name.ToUpper(), "Unlocked!", 2.5f, weaponType.color);
                    Achievement.Check();
                }

                SaveSystem.Dirty();
            }, .32f);
            bigButton.isAllowed = () =>
            {
                var weaponType = WeaponType.All[clamp];
                return SaveSystem.Data.weapons.Contains(clamp) || weaponType.free || SaveSystem.Data.golden >= weaponType.price;
            };
            bigButton.text = () =>
            {
                var weaponType = WeaponType.All[clamp];
                bool own = SaveSystem.Data.weapons.Contains(clamp) || weaponType.free;
                return own ? SaveSystem.Data.startWeapon == clamp ? "READY!" : "START WITH THIS"
                    : "UNLOCK  " + weaponType.price + " GOLDEN";
            };
            var gold = GameMenus.Label(board, "", .34f, new Vector2(.42f, -.355f), new Color(1, .75f, .25f));
            GameMenus.Add(new Interactable { transform = board, radius = .01f, tick = deltaTime =>
            {
                var weaponType = WeaponType.All[clamp];
                string line = "<size=135%><color=#" + ColorUtility.ToHtmlStringRGB(weaponType.color) + ">" + weaponType.name.ToUpper()
                    + "</color></size>\n" + weaponType.damage + " damage\n\n<color=#FFD36B>" + weaponType.special + "</color>\n"
                    + weaponType.what;
                if (label.text != line)
                    label.text = line;
                string question = "You have " + SaveSystem.Data.golden + " golden";
                if (gold.text != question)
                    gold.text = question;
                group.gameObject.SetActive(weaponType.mesh != null);
                if (weaponType.mesh != null)
                {
                    group.GetComponent<MeshFilter>().sharedMesh = AssetLoader.Mesh(weaponType.mesh);
                    group.GetComponent<MeshRenderer>().sharedMaterial = weaponType.SharedMaterial;
                    var rot = Quaternion.Euler(0, Time.time * 45, 0) * Quaternion.Euler(weaponType.kind == WeaponKind.Shield ? 90 : -30, 0,
                        0);
                    group.rotation = rot;
                    group.position = view.position - rot * Vector3.forward * weaponType.reach * .5f;
                }
            } });
        }

        static float friendAt;
        // ---------- learning to play
        static readonly string[] step =
        {
            "Swing your arms: push the ground behind you to run",
            "Push off the floor hard with both hands to hop",
            "Hold grip to draw your club. Swing your whole arm at the dummy",
            "Lift both hands high and smash the floor",
            "Hit the dummy to charge up, then pull the trigger"
        };
        static readonly string[] stepPc =
        {
            "Walk around with W A S D and look with the mouse",
            "Hold G at the ivy on a wall and look down to climb",
            "Left click to bonk the dummy with your club",
            "Press C to smash the floor",
            "Hit the dummy to charge up, then press E"
        };
        public static void Tick(float deltaTime)
        {
            if (!root)
                return;
            FriendsTick();
            GuestsTick();
            MachineTick(deltaTime);
            Teach(deltaTime);
            LobbyTick(deltaTime);
            OwnerRoom.Tick(deltaTime);
            ModeratorHallway.Tick(deltaTime);
            if (!root || DungeonRun.phase != RunPhase.Camp)
                return;
            if (Helpers.Chance(deltaTime * 7))
            {
                var point = PlayerMovement.Instance.head + Helpers.OnCircle(Helpers.RandomBetween(0, 6.3f), Helpers.RandomBetween(2, 9));
                VisualEffects.Emit(VisualEffects.T.Glow, point.WithY(Helpers.RandomBetween(.3f, 2.4f)),
                    UnityEngine.Random.insideUnitSphere * .25f, .05f, 2.6f, new Color(1, .9f, .35f));
            }

            if (Helpers.Chance(deltaTime * 9))
                VisualEffects.Emit(VisualEffects.T.Spark,
                    new Vector3(Helpers.Chance(.5f) ? 3.3f : -3.3f, 1f, 5f) + UnityEngine.Random.insideUnitSphere * .3f,
                    Vector3.up * Helpers.RandomBetween(1.5f, 3) + UnityEngine.Random.insideUnitSphere * .4f, .035f, 1.1f,
                    new Color(1, .6f, .2f));
            if (Time.time > bounce)
            {
                var forward = PlayerMovement.Instance.Feet;
                var start = new Vector3(-7.3f, 0, -8.9f);
                if ((forward - start).Flat().magnitude < .75f && forward.y < 1.15f && forward.y > .2f
                    && PlayerMovement.Instance.velocity.y <= .5f)
                {
                    bounce = Time.time + .35f;
                    PlayerMovement.Instance.Launch(Vector3.ClampMagnitude(PlayerMovement.Instance.velocity.Flat() * 1.25f, 4)
                        + Vector3.up * 8.6f);
                    SoundPlayer.Play("bounce", start, .9f);
                }
            }

            // walking into the gate starts a run too
            var h = PlayerMovement.Instance.head;
            if (MultiplayerManager.IsHost && Mathf.Abs(h.x) < 1.4f && h.z > 12.7f && h.y < 3 && !startAsked
                && DungeonRun.phase == RunPhase.Camp)
            {
                startAsked = true;
                DungeonRun.Begin(false);
            }
        }

        static float bounce;
    }
}
