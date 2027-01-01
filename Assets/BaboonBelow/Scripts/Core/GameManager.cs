using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Starts everything and runs the game loop. Put this on one empty object in an empty scene.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance;
        public static bool cheatGod, testing;
        public static float baseScale = 1;
        float probeAt, lookAt;
        bool ready;
        static readonly Queue<(GameEvent e, int from, byte[] d)> late = new Queue<(GameEvent, int, byte[])>();
        static readonly string[] names =
        {
            "Bongo", "Kiki", "Momo", "Zuzu", "Bobo", "Tiki", "Coco", "Nana", "Jojo", "Pogo", "Mango", "Koko", "Bibi", "Rafi", "Yoyo",
            "Tango"
        };
        void Awake()
        {
            ready = false;
#if UNITY_EDITOR
            // the scene holds a camp that is only there to look at while editing. The game builds its own
            foreach (var created in GameObject.FindGameObjectsWithTag("EditorOnly"))
            {
                created.SetActive(false);
                Destroy(created);
            }
#endif
        }

        IEnumerator Start()
        {
            Instance = this;
            gone = held = false;
            Application.runInBackground = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Physics.simulationMode = SimulationMode.Script;
            Physics.queriesHitTriggers = false;
            baseScale = 1;
            Time.timeScale = 1;
            late.Clear();
            DungeonRun.phase = RunPhase.Loading;
            DungeonRun.sparring = false;
            DungeonRun.fight = null;
            Player.All.Clear();
            Player.LocalPlayer = null;
            TestSettings.Read();
            SaveSystem.Load();
            if (string.IsNullOrEmpty(SaveSystem.Data.name))
            {
                SaveSystem.Data.name = names[UnityEngine.Random.Range(0, names.Length)];
                SaveSystem.Dirty();
            }

            GameOwner.Load();
            MovementFeel.UseOwnerNumbers();
            Moderators.Load();
            AssetLoader.Init();
            Enemy.Forget();
            Projectile.Forget();
            World.Forget();
            PushButton.Forget();
            Atmosphere.Clear();
            OnlineLobby.Reset();
            CameraTablet.Init();
            CameraController.Init();
            CameraDouble.Init();
            CameraPhotos.Init();
            CameraRecorder.Init();
            new PlayerMovement(transform);
            var mode = TestSettings.robot ? ControllerInput.Mode.Bot : ControllerInput.Mode.Desktop;
            if (!TestSettings.robot)
            {
                float now = Time.unscaledTime;
                while (!ControllerInput.HeadsetActive() && ControllerInput.HeadsetComing() && Time.unscaledTime - now < 3)
                    yield return null;
                if (!ControllerInput.HeadsetActive() && !PrivateTest)
                    yield return NeedHeadset();
                if (ControllerInput.HeadsetActive())
                    mode = ControllerInput.Mode.XR;
            }

            ControllerInput.Init(PlayerMovement.Instance.camera, mode);
            if (mode == ControllerInput.Mode.XR)
                Headset();
            // from here on you can see that something is happening
            LoadingScreen.Show("BABOON BELOW", DungeonRun.RandomTip, new Color(1, .84f, .35f));
            Step("sign");
            yield return null;
            yield return null;
            VisualEffects.Init(transform);
            yield return null;
            Step("effects");
            SoundPlayer.Init(transform);
            yield return null;
            Step("sounds");
            GameMenus.Init(transform);
            PlayerArmor.Refresh();
            RunInventory.Reset();
            var player = Player.Add(0, true);
            new FightingMoves();
            player.SetInfo(SaveSystem.Data.name, SaveSystem.Data.fur, SaveSystem.Data.hat);
            HUD.Init(transform);
            ControllerInput.Tick(PlayerMovement.Instance.camera, .016f);
            PlayerMovement.Instance.Teleport(Vector3.zero, 0);
            ready = true;
            yield return null;
            Step("player");
            yield return WarmUp();
            Step("warm");
            // tests begin in the castle, except when they want to see the main menu
            bool menu = !testing || TestSettings.extra.ContainsKey("-bb-menu");
            if (menu)
            {
                yield return World.BuildYard();
                Step("yard");
            }

            yield return CastleHub.Build();
            Step("castle");
            DungeonRun.Enter();
            if (menu)
                MainMenu.Open();
            yield return null;
            yield return null;
            HUD.Black(false);
            LoadingScreen.Hide();
            Step("open");
            AutoUpdater.Begin();
            TestSettings.Begin();
            if (mode == ControllerInput.Mode.XR)
            {
                yield return new WaitForSecondsRealtime(2);
                Headset();
            }
        }

        /// <summary>Test builds write down how long each step of the start takes.</summary>
        static void Step(string text)
        {
            if (testing)
            {
                TestSettings.Log("START " + text + " at " + (Time.realtimeSinceStartup * 1000).ToString("0") + " ms");
                if (text != "open")
                    TestSettings.Shot("start_" + text);
            }
        }

        /// <summary>Shows one of everything behind the black start screen. The graphics chip gets to know every effect now instead of during a fight.</summary>
        static IEnumerator WarmUp()
        {
            Atmosphere.Use(Biome.Camp);
            Atmosphere.Tick(0);
            var c = PlayerMovement.Instance.camT;
            Vector3 At(float x, float y) => c.position + c.forward * 3 + c.right * x + c.up * y;
            var color = Color.white;
            var root = new GameObject("warm").transform;
            root.SetParent(Instance.transform, false);
            foreach (var k in new[] { VisualEffects.T.Glow, VisualEffects.T.Spark, VisualEffects.T.Smoke, VisualEffects.T.Star })
                VisualEffects.Burst(k, At(0, 0), 3, .1f, .1f, 1, color);
            VisualEffects.Shock(At(0, 0), 1, color);
            VisualEffects.Ball(At(0, 0), 1, color, 1);
            VisualEffects.Bolt(At(-1, 0), At(1, 0), color);
            VisualEffects.Warn(At(0, -.5f), 1, color, 1);
            VisualEffects.Slash(At(0, 0), Quaternion.identity, 1, color, 1);
            VisualEffects.Number(At(0, .5f), "0123456789!", color, 1);
            VisualEffects.Chunks("p_bone", AssetLoader.Char("Items"), At(0, 0), 2, .1f, 1);
            VisualEffects.Chunks("rock_c", AssetLoader.Char("Props"), At(0, 0), 2, .1f, 1);
            void Show(Mesh mesh, Material material, float x)
            {
                var created = Helpers.NewObject("w", root, mesh, material);
                created.transform.position = At(x, 0);
                created.transform.localScale = Vector3.one * .3f;
            }

            Show(MeshShapes.Quad, new Material(AssetLoader.Make("Barrier")), -.8f);
            Show(MeshShapes.Quad, AssetLoader.Make("Lava"), -.4f);
            Show(MeshShapes.Quad, AssetLoader.Make("Flame"), 0);
            Show(MeshShapes.Quad, AssetLoader.EffectMaterial("icons", false), .4f);
            Show(AssetLoader.Mesh("w_club"), AssetLoader.Char("Items"), .8f);
            Show(AssetLoader.Mesh("pedestal"), AssetLoader.Char("Props"), 1.2f);
            Show(AssetLoader.Mesh("r_coin"), AssetLoader.Char("Gear"), 1.0f);
            Show(AssetLoader.Mesh("potions"), AssetLoader.Char("Hall"), 1.1f);
            Show(MeshShapes.Quad, AssetLoader.Wood(color), 1.4f);
            Show(MeshShapes.Quad, AssetLoader.Flat(color), 1.6f);
            foreach (var text in new[] { "", "fx_glow", "fx_blob", "fx_ring", "fx_rune", "fx_star", "fx_smoke" })
            {
                Show(MeshShapes.Quad, AssetLoader.EffectMaterial(text), -.6f);
                Show(MeshShapes.Quad, AssetLoader.EffectMaterial(text, false), .6f);
                Show(MeshShapes.Quad, AssetLoader.EffectMaterial(text, false, 8), .2f);
            }

            for (int i = 0; i < 4; i++)
                yield return null;
            VisualEffects.ClearAll();
            Helpers.Kill(root.gameObject);
        }

        void Update()
        {
            if (!ready)
                return;
            TestSettings.Begin_();
            float real = Mathf.Min(Time.unscaledDeltaTime, .05f);
            float dt = Mathf.Min(Time.deltaTime, .05f);
            var movement = PlayerMovement.Instance;
            var localPlayer = Player.LocalPlayer;
            MultiplayerManager.Poll();
            if (localPlayer == null)
                return;
            GameOwner.Tick(dt);
            Moderators.Tick(dt);
            ModeratorMenus.Tick(dt);
            if (ControllerInput.mode == ControllerInput.Mode.Desktop && Time.unscaledTime > lookAt)
            {
                lookAt = Time.unscaledTime + 1.5f;
                ToVr(false);
            }

            if (ControllerInput.mode == ControllerInput.Mode.XR)
                FrameRateGuard.Tick(Time.unscaledDeltaTime);
            movement.launchMul = RunInventory.LaunchMul * GameOwner.Fast;
            bool still = Time.timeScale <= 0;
            ControllerInput.Tick(movement.camera, still ? real : Mathf.Max(dt, 1e-4f));
            Gone();
            still = Time.timeScale <= 0;
            movement.frozen = DungeonRun.phase == RunPhase.Loading || DungeonRun.phase == RunPhase.End || localPlayer.down
                || GameOwner.Frozen;
            if (ControllerInput.menuDown && DungeonRun.phase != RunPhase.Loading && DungeonRun.phase != RunPhase.End)
                GameMenus.Pause();
            if (still)
            {
                movement.Still(real);
                GameMenus.Tick(real);
                CameraTablet.Tick(real);
                HUD.Tick(real);
                SoundPlayer.Tick(real);
                MultiplayerManager.Flush();
                SaveSystem.Tick();
                return;
            }

            movement.Tick(dt);
            foreach (var player in Player.All)
                player.Tick(dt);
            if (DungeonRun.phase != RunPhase.Loading)
            {
                FightingMoves.Instance.Tick(dt);
                if (DungeonRun.phase == RunPhase.Dungeon)
                    World.Tick(dt);
                Enemy.TickAll(dt);
                Projectile.TickAll(dt);
                DungeonRun.Tick(dt);
                if (MainMenu.IsOpen)
                    MainMenu.Tick(dt);
                else if (DungeonRun.phase == RunPhase.Camp)
                    CastleHub.Tick(dt);
                Loot.Tick(dt);
                Player.TickRevive(dt);
                NpcBaboon.Tick(dt);
            }

            GameMenus.Tick(real);
            CameraTablet.Tick(dt);
            HUD.Tick(dt);
            VisualEffects.Tick(dt);
            SoundPlayer.Tick(real);
            Atmosphere.Tick(dt);
            if (Time.time > probeAt)
            {
                probeAt = Time.time + .15f;
                Atmosphere.Probe(movement.head, AssetLoader.Char("Items"));
                Atmosphere.Probe(movement.head, AssetLoader.Char("Props"));
                Atmosphere.Probe(movement.head, AssetLoader.Char("Ruins"));
                Atmosphere.Probe(movement.head, AssetLoader.Char("Camp"));
                Atmosphere.Probe(movement.head, AssetLoader.Char("Gear"));
                Atmosphere.Probe(movement.head, AssetLoader.Char("Hall"));
                if (DungeonRun.phase == RunPhase.Camp || GameOwner.Hammer || Player.All.Count > 1)
                {
                    Atmosphere.Probe(movement.head, AssetLoader.Char("Owner"));
                    if (AssetLoader.Exists("mod_door"))
                        Atmosphere.Probe(movement.head, AssetLoader.Char("Staff"));
                }

                if (DungeonRun.phase == RunPhase.Camp)
                    Atmosphere.Probe(movement.head, AssetLoader.Char("Machine"));
            }

            SaveSystem.Tick();
            TestSettings.Tick(dt);
            MultiplayerManager.Flush();
            TestSettings.End_();
        }

        void LateUpdate()
        {
            if (!ready || Time.timeScale <= 0 && MultiplayerManager.role == MultiplayerManager.Role.Solo && Player.LocalPlayer == null)
                return;
            float dt = Mathf.Max(1e-4f, Mathf.Min(Time.timeScale <= 0 ? Time.unscaledDeltaTime : Time.deltaTime, .05f));
            if (Player.LocalPlayer != null && Time.timeScale <= 0)
                Player.LocalPlayer.Tick(0);
            foreach (var player in Player.All)
                player.Late(dt);
            CameraTablet.Late(dt);
            CameraController.Late(dt);
        }

        void OnApplicationPause(bool p)
        {
            if (!ready)
                return;
            if (p)
            {
                CameraRecorder.Stop();
                SaveSystem.Write();
                Away();
            }
            else if (ControllerInput.mode == ControllerInput.Mode.XR)
            {
                Headset();
            }
        }

        void OnApplicationFocus(bool f)
        {
            if (ready && !f && Application.platform == RuntimePlatform.Android)
                Away();
        }

        static bool gone, held;
        /// <summary>The headset's menu opens or closes. Alone, the whole game waits for you. With friends it goes on, but your hands are out of the way.</summary>
        static void Gone()
        {
            if (ControllerInput.away != gone)
            {
                gone = ControllerInput.away;
                if (gone)
                {
                    SaveSystem.Write();
                }
                else
                {
                    if (held && !GameMenus.PanelOpen)
                        Time.timeScale = baseScale;
                    held = false;
                    PlayerMovement.Instance.Wake();
                }
            }

            if (gone && !MultiplayerManager.Online && Time.timeScale > 0
                && (DungeonRun.phase == RunPhase.Camp || DungeonRun.phase == RunPhase.Dungeon))
            {
                Away();
                if (Time.timeScale > 0)
                {
                    held = true;
                    Time.timeScale = 0;
                }
            }
        }

        /// <summary>Taking the headset off or opening the Quest menu pauses the game when you play alone.</summary>
        static void Away()
        {
            if ((ControllerInput.mode == ControllerInput.Mode.XR || testing) && !MultiplayerManager.Online && !GameMenus.PanelOpen
                && DungeonRun.phase == RunPhase.Dungeon && Time.timeScale > 0)
                GameMenus.Pause();
        }

        void OnApplicationQuit()
        {
            if (!ready)
                return;
            CameraRecorder.Stop();
            SaveSystem.Write();
            MultiplayerManager.Stop();
            OnlineLobby.CloseGame();
        }

        void OnDestroy()
        {
            if (Instance != this)
                return;
            if (ready)
                SaveSystem.Write();
            MultiplayerManager.Stop();
            OnlineLobby.CloseGame();
            FriendsManager.Close();
            Time.timeScale = 1;
            Enemy.All.Clear();
            Player.All.Clear();
            Instance = null;
        }

    }
}
