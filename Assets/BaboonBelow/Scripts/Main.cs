using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Starts everything and runs the game loop. Put this on one empty object in an empty scene.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class Main : MonoBehaviour
    {
        public static Main I; public static bool cheatGod, testing; public static float baseScale = 1; float probeAt, lookAt; bool ready; static readonly Queue<(Ev e, int from, byte[] d)> late = new Queue<(Ev, int, byte[])>();
        static readonly string[] names = { "Bongo", "Kiki", "Momo", "Zuzu", "Bobo", "Tiki", "Coco", "Nana", "Jojo", "Pogo", "Mango", "Koko", "Bibi", "Rafi", "Yoyo", "Tango" };

        /// <summary>Keyboard and mouse only work while testing: in the Unity editor, in test builds, or with the private test file next to the game.</summary>
        public static bool PrivateTest
        {
            get
            {
                if (Application.isEditor) return true; if (Application.platform == RuntimePlatform.Android) return false; if (Debug.isDebugBuild) return true; foreach (var a in Environment.GetCommandLineArgs()) if (a == "-private-test") return true;
                try { return System.IO.File.Exists(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.dataPath), "PRIVATE TEST MODE.txt")); } catch { return false; }
            }
        }
        /// <summary>Asks the PC for a headset again. True when one is running.</summary>
        static bool WakeHeadset()
        {
            var s = UnityEngine.XR.Management.XRGeneralSettings.Instance; if (!s || !s.Manager) return false; try { if (s.Manager.activeLoader == null) s.Manager.InitializeLoaderSync(); if (s.Manager.activeLoader != null && !Inp.HeadsetActive() || Application.platform == RuntimePlatform.Android) s.Manager.StartSubsystems(); } catch (Exception e) { Debug.Log("No headset: " + e.Message); } return Inp.HeadsetActive();
        }
        /// <summary>No headset and no private test mode: wait here until somebody puts one on.</summary>
        static IEnumerator NeedHeadset()
        {
            var c = Rig.I.camT; c.localPosition = Vector3.up * 1.2f; var r = new GameObject("no headset").transform; r.SetParent(I.transform, false); TMPro.TextMeshPro T(string s, float size, float y, Color col) { var t = UI.Text(r, s, size, col, 3.4f); t.transform.position = c.position + new Vector3(0, y, 2); return t; } var a = T("PUT ON YOUR HEADSET", 2.6f, .25f, new Color(1, .84f, .35f)); T("Baboon Below is made for VR.\nTurn on your headset and connect it to this PC.\nThe game starts by itself.", 1.15f, -.12f, Color.white);
            float next = Time.unscaledTime + 1; while (!Inp.HeadsetActive()) { if (Time.unscaledTime > next) { next = Time.unscaledTime + 5; if (WakeHeadset()) break; } a.color = new Color(1, .84f, .35f, .7f + .3f * Mathf.Sin(Time.unscaledTime * 3)); yield return null; } U.Kill(r.gameObject);
        }
        /// <summary>Playing on the PC and a headset wakes up: carry on in VR, right where you are.</summary>
        public static bool ToVr(bool ask)
        {
            if (Inp.mode != Inp.Mode.Desktop || Player.Me == null) return false; if (!(ask ? WakeHeadset() : Inp.HeadsetActive())) { if (ask) UI.Toast("NO HEADSET FOUND", "Turn it on and connect it to this PC first", 3, new Color(1, .6f, .45f)); return false; } var f = Rig.I.Feet; float y = Rig.I.Yaw; Cursor.lockState = CursorLockMode.None; Inp.Init(Rig.I.cam, Inp.Mode.XR); HUD.PcOff(); Headset(); UI.Close(); I.StartCoroutine(Settle(f, y)); UI.Toast("HEADSET FOUND", "Now playing in VR", 3, new Color(.6f, 1, .7f)); return true;
        }
        static IEnumerator Settle(Vector3 f, float yaw) { yield return null; yield return null; Rig.I.Teleport(f, yaw); yield return new WaitForSecondsRealtime(1); Headset(); }

        void Awake()
        {
            ready = false;
#if UNITY_EDITOR
            // the scene holds a camp that is only there to look at while editing. The game builds its own
            foreach (var g in GameObject.FindGameObjectsWithTag("EditorOnly")) { g.SetActive(false); Destroy(g); }
#endif
        }

        IEnumerator Start()
        {
            I = this; gone = held = false; Application.runInBackground = true; Screen.sleepTimeout = SleepTimeout.NeverSleep; Physics.simulationMode = SimulationMode.Script; Physics.queriesHitTriggers = false; baseScale = 1; Time.timeScale = 1; late.Clear(); Run.phase = Phase.Loading; Run.sparring = false; Run.fight = null; Player.All.Clear(); Player.Me = null; Tests.Read();
            Save.Load(); if (string.IsNullOrEmpty(Save.D.name)) { Save.D.name = names[UnityEngine.Random.Range(0, names.Length)]; Save.Dirty(); } Owner.Load(); Staff.Load(); Res.Init(); Enemy.Forget(); Proj.Forget(); World.Forget(); Btn.Forget(); Look.Clear(); Party.Reset(); CameraTablet.Init(); CameraController.Init(); CameraDouble.Init(); CameraPhotos.Init(); CameraRecorder.Init();
            new Rig(transform); var mode = Tests.bot ? Inp.Mode.Bot : Inp.Mode.Desktop; if (!Tests.bot) { float t = Time.unscaledTime; while (!Inp.HeadsetActive() && Inp.HeadsetComing() && Time.unscaledTime - t < 3) yield return null; if (!Inp.HeadsetActive() && !PrivateTest) yield return NeedHeadset(); if (Inp.HeadsetActive()) mode = Inp.Mode.XR; } Inp.Init(Rig.I.cam, mode); if (mode == Inp.Mode.XR) Headset();
            // from here on you can see that something is happening
            Loading.Show("BABOON BELOW", Run.Tip, new Color(1, .84f, .35f)); Step("sign"); yield return null; yield return null; Fx.Init(transform); yield return null; Step("effects"); Snd.Init(transform); yield return null; Step("sounds"); UI.Init(transform); Wear.Refresh(); Me.Reset(); var p = Player.Add(0, true); new Arms(); p.SetInfo(Save.D.name, Save.D.fur, Save.D.hat); HUD.Init(transform); Inp.Tick(Rig.I.cam, .016f); Rig.I.Teleport(Vector3.zero, 0); ready = true; yield return null; Step("player"); yield return WarmUp(); Step("warm"); yield return Camp.Build(); Step("castle"); Run.Enter(); yield return null; yield return null; HUD.Black(false); Loading.Hide(); Step("open"); Updates.Begin(); Tests.Begin(); if (mode == Inp.Mode.XR) { yield return new WaitForSecondsRealtime(2); Headset(); }
        }
        /// <summary>Test builds write down how long each step of the start takes.</summary>
        static void Step(string s) { if (testing) { Tests.Say("START " + s + " at " + (Time.realtimeSinceStartup * 1000).ToString("0") + " ms"); if (s != "open") Tests.Shot("start_" + s); } }
        /// <summary>Shows one of everything behind the black start screen. The graphics chip gets to know every effect now instead of during a fight.</summary>
        static IEnumerator WarmUp()
        {
            Look.Set(Biome.Camp); Look.Tick(0); var c = Rig.I.camT; Vector3 At(float x, float y) => c.position + c.forward * 3 + c.right * x + c.up * y; var w = Color.white; var root = new GameObject("warm").transform; root.SetParent(I.transform, false);
            foreach (var k in new[] { Fx.T.Glow, Fx.T.Spark, Fx.T.Smoke, Fx.T.Star }) Fx.Burst(k, At(0, 0), 3, .1f, .1f, 1, w); Fx.Shock(At(0, 0), 1, w); Fx.Ball(At(0, 0), 1, w, 1); Fx.Bolt(At(-1, 0), At(1, 0), w); Fx.Warn(At(0, -.5f), 1, w, 1); Fx.Slash(At(0, 0), Quaternion.identity, 1, w, 1); Fx.Number(At(0, .5f), "0123456789!", w, 1); Fx.Chunks("p_bone", Res.Char("Items"), At(0, 0), 2, .1f, 1); Fx.Chunks("rock_c", Res.Char("Props"), At(0, 0), 2, .1f, 1);
            void Show(Mesh m, Material mt, float x) { var g = U.Go("w", root, m, mt); g.transform.position = At(x, 0); g.transform.localScale = Vector3.one * .3f; }
            Show(Shapes.Quad, new Material(Res.Make("Barrier")), -.8f); Show(Shapes.Quad, Res.Make("Lava"), -.4f); Show(Shapes.Quad, Res.Make("Flame"), 0); Show(Shapes.Quad, Res.Fx("icons", false), .4f); Show(Res.Mesh("w_club"), Res.Char("Items"), .8f); Show(Res.Mesh("pedestal"), Res.Char("Props"), 1.2f); Show(Res.Mesh("r_coin"), Res.Char("Gear"), 1.0f); Show(Res.Mesh("potions"), Res.Char("Hall"), 1.1f); Show(Shapes.Quad, Res.Wood(w), 1.4f); Show(Shapes.Quad, Res.Flat(w), 1.6f); foreach (var t in new[] { "", "fx_glow", "fx_blob", "fx_ring", "fx_rune", "fx_star", "fx_smoke" }) { Show(Shapes.Quad, Res.Fx(t), -.6f); Show(Shapes.Quad, Res.Fx(t, false), .6f); Show(Shapes.Quad, Res.Fx(t, false, 8), .2f); }
            for (int i = 0; i < 4; i++) yield return null; Fx.ClearAll(); U.Kill(root.gameObject);
        }
        static void Headset()
        {
            Smooth.Set();             var ds = new List<UnityEngine.XR.XRDisplaySubsystem>(); SubsystemManager.GetSubsystems(ds); foreach (var d in ds) { try { d.foveatedRenderingLevel = 1; d.foveatedRenderingFlags = UnityEngine.XR.XRDisplaySubsystem.FoveatedRenderingFlags.None; } catch (Exception e) { Debug.Log("No foveation: " + e.Message); } }
        }

        void Update()
        {
            if (!ready) return; Tests.Begin_(); float real = Mathf.Min(Time.unscaledDeltaTime, .05f), dt = Mathf.Min(Time.deltaTime, .05f); var r = Rig.I; var me = Player.Me; Net.Poll(); if (me == null) return; Owner.Tick(dt); Staff.Tick(dt); StaffUi.Tick(dt); if (Inp.mode == Inp.Mode.Desktop && Time.unscaledTime > lookAt) { lookAt = Time.unscaledTime + 1.5f; ToVr(false); } if (Inp.mode == Inp.Mode.XR) Smooth.Tick(Time.unscaledDeltaTime); r.launchMul = Me.LaunchMul * Owner.Fast; bool still = Time.timeScale <= 0; Inp.Tick(r.cam, still ? real : Mathf.Max(dt, 1e-4f)); Gone(); still = Time.timeScale <= 0; r.frozen = Run.phase == Phase.Loading || Run.phase == Phase.End || me.down || Owner.Frozen;
            if (Inp.menuDown && Run.phase != Phase.Loading && Run.phase != Phase.End) UI.Pause(); if (still) { r.Still(real); UI.Tick(real); CameraTablet.Tick(real); HUD.Tick(real); Snd.Tick(real); Net.Flush(); Save.Tick(); return; }
            r.Tick(dt); foreach (var p in Player.All) p.Tick(dt); if (Run.phase != Phase.Loading) { Arms.I.Tick(dt); if (Run.phase == Phase.Dungeon) World.Tick(dt); Enemy.TickAll(dt); Proj.TickAll(dt); Run.Tick(dt); if (Run.phase == Phase.Camp) Camp.Tick(dt); Loot.Tick(dt); Player.TickRevive(dt); Npc.Tick(dt); }
            UI.Tick(real); CameraTablet.Tick(dt); HUD.Tick(dt); Fx.Tick(dt); Snd.Tick(real); Look.Tick(dt); if (Time.time > probeAt) { probeAt = Time.time + .15f; Look.Probe(r.head, Res.Char("Items")); Look.Probe(r.head, Res.Char("Props")); Look.Probe(r.head, Res.Char("Gear")); Look.Probe(r.head, Res.Char("Hall")); if (Run.phase == Phase.Camp || Owner.Hammer || Player.All.Count > 1) { Look.Probe(r.head, Res.Char("Owner")); if (Res.Has("mod_door")) Look.Probe(r.head, Res.Char("Staff")); } if (Run.phase == Phase.Camp) Look.Probe(r.head, Res.Char("Machine")); } Save.Tick(); Tests.Tick(dt); Net.Flush(); Tests.End_();
        }
        void LateUpdate() { if (!ready || Time.timeScale <= 0 && Net.role == Net.Role.Solo && Player.Me == null) return; float dt = Mathf.Max(1e-4f, Mathf.Min(Time.timeScale <= 0 ? Time.unscaledDeltaTime : Time.deltaTime, .05f)); if (Player.Me != null && Time.timeScale <= 0) Player.Me.Tick(0); foreach (var p in Player.All) p.Late(dt); CameraTablet.Late(dt); CameraController.Late(dt); }
        void OnApplicationPause(bool p) { if (!ready) return; if (p) { CameraRecorder.Stop(); Save.Write(); Away(); } else if (Inp.mode == Inp.Mode.XR) Headset(); }
        void OnApplicationFocus(bool f) { if (ready && !f && Application.platform == RuntimePlatform.Android) Away(); }
        static bool gone, held;
        /// <summary>The headset's menu opens or closes. Alone, the whole game waits for you. With friends it goes on, but your hands are out of the way.</summary>
        static void Gone()
        {
            if (Inp.away != gone) { gone = Inp.away; if (gone) Save.Write(); else { if (held && !UI.PanelOpen) Time.timeScale = baseScale; held = false; Rig.I.Wake(); } }
            if (gone && !Net.Online && Time.timeScale > 0 && (Run.phase == Phase.Camp || Run.phase == Phase.Dungeon)) { Away(); if (Time.timeScale > 0) { held = true; Time.timeScale = 0; } }
        }
        /// <summary>Taking the headset off or opening the Quest menu pauses the game when you play alone.</summary>
        static void Away() { if ((Inp.mode == Inp.Mode.XR || testing) && !Net.Online && !UI.PanelOpen && Run.phase == Phase.Dungeon && Time.timeScale > 0) UI.Pause(); }
        void OnApplicationQuit() { if (!ready) return; CameraRecorder.Stop(); Save.Write(); Net.Stop(); Party.Bye(); }
        void OnDestroy() { if (I != this) return; if (ready) Save.Write(); Net.Stop(); Party.Bye(); Social.Close(); Time.timeScale = 1; Enemy.All.Clear(); Player.All.Clear(); I = null; }

        // ---------- messages from everyone (your own included)
        static bool World_(Ev e) => e switch { Ev.Spawn or Ev.State or Ev.Hit or Ev.Die or Ev.Shot or Ev.Turn or Ev.ShotEnd or Ev.RoomEnter or Ev.RoomStart or Ev.RoomClear or Ev.Door or Ev.Break or Ev.Orbs or Ev.Chest or Ev.Boss or Ev.Status or Ev.Hold or Ev.Drop or Ev.Down or Ev.Up or Ev.Effect or Ev.Floor or Ev.RunEnd or Ev.Act => true, _ => false };
        /// <summary>Things that happened while this headset was still building the floor.</summary>
        public static void Replay() { int n = late.Count; while (n-- > 0 && late.Count > 0) { var q = late.Dequeue(); var b = new Buf(); b.Raw(q.d, 0, q.d.Length); b.r = 2; try { On(q.e, q.from, b); } catch (Exception x) { Debug.LogException(x); } } }
        public static void On(Ev e, int from, Buf b)
        {
            if (Run.phase == Phase.Loading && World_(e)) { if (late.Count < 3000 && e != Ev.Effect) { var d = new byte[b.n]; Array.Copy(b.d, d, b.n); late.Enqueue((e, from, d)); } return; }
            switch (e)
            {
                case Ev.Welcome: Welcome(b); break; case Ev.Bye: { int id = b.B(); var p = Player.Get(id); if (p != null && !p.local) { UI.Toast(p.name + " left", "", 3, Color.white); Player.Remove(id); } break; }
                case Ev.Pose: { var p = Player.Get(from); if (p != null && !p.local) p.ReadPose(b); break; } case Ev.Snap: if (Run.phase == Phase.Dungeon) Enemy.ReadSnap(b); break;
                case Ev.Info: { int id = b.B(); var p = Player.Get(id); bool fresh = p == null; if (fresh) p = Player.Add(id, false); p.ReadLook(b); if (fresh) { UI.Toast(p.name + " joined!", "Level " + p.level, 4, Color.white); Snd.Ui("ooh"); } Social.Met(p); break; }
                case Ev.Spawn: Enemy.ReadSpawn(b); break; case Ev.State: { var x = Enemy.Get(b.I()); if (x != null && !x.dead) x.ReadState(b); break; } case Ev.Hit: { var x = Enemy.Get(b.I()); if (x != null) x.Apply(HitInfo.Read(b), from); break; } case Ev.Die: { var x = Enemy.Get(b.I()); if (x != null) x.ReadDie(b, from); break; }
                case Ev.Shot: Proj.Read(b); break; case Ev.Turn: { var p = Proj.Get(b.I()); var pos = b.V(); var v = b.V(); int h = b.I(); float d = b.F(); if (p != null) p.Turned(pos, v, from, h, d); break; } case Ev.ShotEnd: { var p = Proj.Get(b.I()); if (p != null) { p.pos = b.V(); p.End(true); } break; }
                case Ev.RunStart: Run.ReadStart(b); break; case Ev.Floor: Run.ReadFloor(b); break; case Ev.RoomEnter: Run.ReadEnter(b, from); break; case Ev.RoomStart: Run.ReadRoomStart(b); break; case Ev.RoomClear: Run.ReadClear(b); break; case Ev.RunEnd: Run.ReadEnd(b); break; case Ev.Camp: Run.ToCamp(); break;
                case Ev.Hold: { var x = Enemy.Get(b.I()) as Fuseling; int h = b.B(); if (x != null && Net.IsHost) x.Grab(from, h); break; } case Ev.Drop: { var x = Enemy.Get(b.I()) as Fuseling; var v = b.V(); if (x != null && Net.IsHost) x.Fling(v); break; }
                case Ev.Down: { var p = Player.Get(b.B()); if (p != null) { p.down = true; if (!p.local) { UI.Toast(p.name + " is down!", "Touch them to help", 3, new Color(1, .5f, .4f)); Snd.Play("death", p.head, .8f); } } break; } case Ev.Up: { var p = Player.Get(b.B()); float f = b.F(); if (p != null) { p.GetUp(f); Fx.Shock(p.head + Vector3.down * .6f, 1.5f, new Color(1, .9f, .4f)); Snd.Play("revive", p.head, .8f); } break; }
                case Ev.Cry: { float a = b.F(); var p = Player.Get(from); if (p == null) break; if (!p.local) Snd.Play("cheer", p.head, .9f); if (a > 0) { Me.cryAmt = a; Me.cryUntil = Time.time + 8; HUD.Pulse(new Color(1, .5f, .15f), .6f); UI.Toast("WAR CRY!", "+" + Mathf.RoundToInt(a * 100) + "% damage for 8 seconds", 1.6f, new Color(1, .6f, .25f)); } break; }
                case Ev.Break: World.ReadBreak(b); break; case Ev.Door: World.OpenDoor(b.B()); break; case Ev.Effect: if (from != Net.me) Effects.Read(b); break; case Ev.Orbs: Stuff.ReadOrbs(b); break; case Ev.Chest: Stuff.ReadRushFail(b); break; case Ev.Act: Stuff.ReadAct(b); break;
                case Ev.Boss: { var x = Enemy.Get(b.I()); int c = b.B(); if (x != null) x.Msg(c, b); break; } case Ev.Status: { var x = Enemy.Get(b.I()); int c = b.B(); if (x != null && Net.IsHost) { if (c == 1) x.OnParry(); else if (c == 2) x.VampHeal(); else x.PartHit(c - 3, b.F()); } break; }
                case Ev.Toast: { string a = b.T(), s = b.T(); float t = b.F(); UI.Toast(a, s, t, new Color(b.F(), b.F(), b.F())); break; } case Ev.Kick: { var why = b.T(); if (Owner.Is && !Net.joining && Player.Get(0)?.staff >= 0) break; Net.Stop(); if (!Party.Refused(why)) LeftGame(why); break; } case Ev.Mail: Social.Mail(b.T(), from); break; case Ev.Own: Owner.Read(b, from); break; case Ev.Staff: Staff.Read(b, from); break;
            }
        }
        static void Welcome(Buf b)
        {
            int id = b.B(); Net.me = id; Player.Me.id = id; Net.SyncClock(b.F()); Net.joining = false; Net.status = "Connected"; int n = b.B(); for (int i = 0; i < n; i++) { int q = b.B(); if (q == id) { Player.SkipLook(b); continue; } var p = Player.Get(q) ?? Player.Add(q, false); p.ReadLook(b); Social.Met(p); } string code = b.T(); Party.Inside(code, b.B()); UI.Toast("YOU ARE IN!", code == "" ? "Welcome to the party" : "The code is  " + code, 4, new Color(.7f, 1, .6f)); Snd.Ui("cheer", .6f); Social.Soon(); Run.Read(b); Owner.Joined(); Staff.Joined();
        }
        public static void WriteState(Buf b) => Run.Write(b);
        /// <summary>The connection is gone: tidy up and go back to playing alone.</summary>
        public static void LeftGame(string why)
        {
            if (I == null) return; for (int i = Player.All.Count - 1; i >= 0; i--) if (!Player.All[i].local) Player.Remove(Player.All[i].id); if (Player.Me != null) Player.Me.id = 0; late.Clear(); UI.Close(); UI.Toast(why.ToUpper(), "", 3.5f, new Color(1, .75f, .5f)); if (Run.phase != Phase.Camp) Run.ToCamp();
        }
    }
}
