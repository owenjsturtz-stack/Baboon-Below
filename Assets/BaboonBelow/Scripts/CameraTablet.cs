using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// The camera you hold in your hands: a wooden frame with a live picture and buttons for everything it can do.
    /// Hold it by the ropes. When you let go it stays in the air, or flies along with you when FOLLOW ME is on.
    /// </summary>
    public static class CameraTablet
    {
        /// <summary>Stands in UI.holding for the hand that carries the camera.</summary>
        public const int Carried = -3;
        const float Size = .85f, HandleX = .272f, HandleHalf = .080f, GrabReach = .085f, FarAway = 20;
        // places on the model, in metres, seen from the front: x to the right, y up, z away from you
        const float ScreenW = .288f, ScreenH = .162f, ButtonZ = -.0025f;
        static readonly Vector3 screenAt = new Vector3(-.062f, .020f, -.0092f), frontLens = new Vector3(0, .163f, -.045f), backLens = new Vector3(0, .004f, .095f);

        static Transform root, screen, recDot;
        static Material screenMat;
        static TextMeshPro recText, countText, note, fovText, smoothText, distanceText, distanceName;
        static readonly List<Btn> buttons = new List<Btn>();
        static Btn[] views;
        static Btn flip, follow, shape, timer, video, minus, plus;
        static int hand = -1;
        static Vector3 holdPos;
        static Quaternion holdRot;
        static float pop, probeAt, noteUntil, flash, hintAt;
        static bool waiting, tallWas;
        static Texture frozen; static float frozenUntil;

        static CameraSettings Set => Save.D.camera;
        public static Transform Root => root;
        public static bool Out => root && root.gameObject.activeSelf;
        /// <summary>The hand that holds the camera, or -1.</summary>
        public static int HeldBy => Out ? hand : -1;
        public static bool InMyHand => HeldBy >= 0;

        public static void Init() { root = null; buttons.Clear(); hand = -1; waiting = false; frozen = null; flash = 0; hintAt = Time.unscaledTime + 14; Save.D.camera ??= new CameraSettings(); Set.Repair(); }

        // ---------- taking it out and putting it away
        public static void Toggle() { if (Out) PutAway(); else TakeOut(); }
        public static void TakeOut()
        {
            if (Run.phase == Phase.Loading || Player.Me == null) return; if (!root) Build(); hand = -1; waiting = false; pop = 0; root.gameObject.SetActive(true); InFront(.50f, 0); Refresh(); Snd.Ui("rune", .4f, 1.3f);
            if (!Set.used) { Set.used = true; Save.Dirty(); } Tell(Inp.mode == Inp.Mode.Desktop ? "Click the buttons. V puts it away" : "Hold it by the ropes. Trigger = photo", 8);
        }
        public static void PutAway()
        {
            if (!Out) return; LetGo(); root.gameObject.SetActive(false); waiting = false; Snd.Ui("click", .5f);
            if (CameraRecorder.Recording) UI.Toast("STILL FILMING", "Take the camera out again to stop", 3, new Color(1, .55f, .45f));
        }
        /// <summary>Puts the camera in front of you, turned to your eyes, and never into a wall.</summary>
        static void InFront(float far, float aside)
        {
            var r = Rig.I; var eye = r.camT.position; var dir = Quaternion.Euler(0, aside, 0) * r.Flat; if (Physics.SphereCast(eye, .10f, dir, out var hit, far, K.Sight, QueryTriggerInteraction.Ignore)) far = Mathf.Max(.28f, hit.distance);
            root.position = eye + dir * far + Vector3.down * .10f; root.rotation = Quaternion.LookRotation(root.position - eye); CameraController.Jump();
        }

        // ---------- hands
        /// <summary>Asked for each free hand. True when the hand is at one of the ropes, so that squeezing does not draw a weapon.</summary>
        public static bool Hand(int i, Hand h)
        {
            if (!Out || UI.PanelOpen || UI.holding[i] != 0 || h.climb || Player.Me.drawn[i] || !Near(h.pos)) return false;
            if (h.gripDown) Take(i, h); return true;
        }
        static bool Near(Vector3 p)
        {
            var l = root.InverseTransformPoint(p); if (Inp.mode == Inp.Mode.Desktop) return Inp.carry && l.magnitude * Size < .45f;
            for (int s = -1; s <= 1; s += 2) if ((U.SegClosest(new Vector3(HandleX * s, -HandleHalf, 0), new Vector3(HandleX * s, HandleHalf, 0), l) - l).magnitude * Size < GrabReach) return true;
            // the back can be held too, there are no buttons
            return l.z > .02f && l.z < .12f && Mathf.Abs(l.x) < .25f && Mathf.Abs(l.y) < .17f;
        }
        /// <summary>Arms that swing past while you run must not press anything by accident.</summary>
        public static bool Calm(Hand h) { var mine = InMyHand ? Rig.I.hands[hand].vel : Vector3.zero; return (h.vel - mine).sqrMagnitude < 4 && (InMyHand || Rig.I.vel.sqrMagnitude < 1); }
        /// <summary>A thumb can press the stick in by accident while the hand runs or fights. That must not call the camera.</summary>
        static bool Swinging => Inp.mode == Inp.Mode.XR && Rig.I.hands[Save.D.leftHanded ? 1 : 0].localVel.sqrMagnitude > 2.25f;
        static void Take(int i, Hand h) { if (hand >= 0) UI.holding[hand] = 0; hand = i; UI.holding[i] = Carried; var q = Quaternion.Inverse(h.rot); holdRot = q * root.rotation; holdPos = q * (root.position - h.pos); Snd.Play("grab", h.pos, .6f); Inp.Buzz(i, .5f, .05f); }
        static void LetGo() { if (hand >= 0 && UI.holding[hand] == Carried) UI.holding[hand] = 0; hand = -1; }

        // ---------- each frame
        /// <summary>Before the bodies move: buttons, timers and the stick that calls the camera.</summary>
        public static void Tick(float dt)
        {
            if (Inp.filmDown && !UI.PanelOpen && Run.phase != Phase.Loading && !Swinging) Toggle(); Hint(); CameraPhotos.Tick(); CameraRecorder.Tick();
            // a new floor is being built: the camera waits and comes back with you
            if (Run.phase == Phase.Loading) { if (Out) { LetGo(); root.gameObject.SetActive(false); waiting = true; } return; }
            if (waiting && !HUD.IsBlack) { waiting = false; root.gameObject.SetActive(true); InFront(.70f, -32); }
            if (hand >= 0 && UI.holding[hand] != Carried) hand = -1; if (!Out) return; if (hand >= 0) { var h = Rig.I.hands[hand]; if (!h.grip || Player.Me.down) LetGo(); else if (h.trigDown) CameraPhotos.Press(); }
            pop = Mathf.MoveTowards(pop, 1, dt * 4); root.localScale = Vector3.one * (Size * Mathf.Max(.02f, U.OutBack(pop))); Refresh();
            if (Time.time > probeAt) { probeAt = Time.time + .15f; Look.Probe(root.position, Res.Char("Camera")); }
        }
        /// <summary>After the hands have moved, so that the camera sits still in them.</summary>
        public static void Late(float dt)
        {
            if (!Out) return; var head = Rig.I.head;
            if (hand >= 0) { var h = Rig.I.hands[hand]; root.SetPositionAndRotation(h.pos + h.rot * holdPos, h.rot * holdRot); return; }
            if (Set.follow && Set.View == CameraView.Selfie) { FlyAlong(head, dt); return; } if ((root.position - head).sqrMagnitude > FarAway * FarAway) { InFront(.70f, -32); Tell("I came along with you"); }
        }
        static void FlyAlong(Vector3 head, float dt)
        {
            var side = (root.position - head).Flat(); side = side.sqrMagnitude < .01f ? Rig.I.Flat : side.normalized; var from = head + Vector3.up * .05f; var to = head + side * (Set.followDistance * CameraSettings.MetresPerStep) + Vector3.up * .16f; var way = to - from; float far = way.magnitude;
            if (Physics.SphereCast(from, .15f, way / far, out var hit, far, K.Sight, QueryTriggerInteraction.Ignore)) to = from + way / far * Mathf.Max(.30f, hit.distance);
            root.position = Vector3.Lerp(root.position, to, U.Damp(1 / (.2f + Set.Smooth * .005f), dt)); var look = root.position - from; if (look.sqrMagnitude > .001f) root.rotation = Quaternion.Slerp(root.rotation, Quaternion.LookRotation(look), U.Damp(9, dt));
        }
        /// <summary>Where one of the two lenses is and where it looks. The small one in the baboon's mouth looks at you, the big one away from you.</summary>
        public static void Lens(bool back, out Vector3 at, out Quaternion turn) { float s = Size; at = root.position + root.rotation * ((back ? backLens : frontLens) * s); turn = back ? root.rotation : root.rotation * Quaternion.Euler(0, 180, 0); }
        /// <summary>People who never used the camera hear about it a few times in the castle.</summary>
        static void Hint()
        {
            if (Set.used || Set.hints >= 3 || Run.phase != Phase.Camp || Time.unscaledTime < hintAt || UI.PanelOpen || Main.testing) return; hintAt = Time.unscaledTime + 100000; Set.hints++; Save.Dirty();
            UI.Toast("NEW: A CAMERA!", Inp.mode == Inp.Mode.Desktop ? "Press V to take it out" : Save.D.leftHanded ? "Press the right stick in to take it out" : "Press the left stick in to take it out", 6, new Color(1, .84f, .36f));
        }

        // ---------- what the tablet shows
        /// <summary>A short line under the picture.</summary>
        public static void Tell(string s, float seconds = 4) { if (!note) return; note.text = s; noteUntil = Time.unscaledTime + seconds; }
        public static bool Frozen => frozen && Out && Time.unscaledTime < frozenUntil;
        /// <summary>Shows a finished photo for a moment instead of the live picture.</summary>
        public static void Freeze(Texture t, float seconds) { frozen = t; frozenUntil = Time.unscaledTime + seconds; flash = 1; }
        static void Refresh()
        {
            var s = Set; if (!Frozen) frozen = null; flash = Mathf.MoveTowards(flash, 0, Time.unscaledDeltaTime * 3.5f);
            screenMat.SetTexture(P.Main, frozen ? frozen : CameraController.Picture ? CameraController.Picture : Texture2D.blackTexture); screenMat.SetFloat(P.Mirror, !frozen && CameraController.Mirrored ? 1 : 0); screenMat.SetFloat(P.Flash, flash);
            if (tallWas != s.tall || pop < 1) { tallWas = s.tall; screen.localScale = s.tall ? new Vector3(ScreenH * 9 / 16, ScreenH, 1) : new Vector3(ScreenW, ScreenH, 1); }
            for (int i = 0; i < views.Length; i++) views[i].Color_(i == s.view ? UI.Gold : UI.Wood); fovText.text = Number(s.Fov); smoothText.text = Number(s.Smooth);
            bool far = s.HasDistance; distanceText.text = far ? Number(s.Distance) : "-"; if (minus.t.gameObject.activeSelf != far) { minus.t.gameObject.SetActive(far); plus.t.gameObject.SetActive(far); distanceText.gameObject.SetActive(far); distanceName.gameObject.SetActive(far); }
            follow.Color_(s.follow && s.View == CameraView.Selfie ? UI.Green : UI.Grey); int left = CameraPhotos.Countdown; string c = left > 0 ? Number(left) : ""; if (countText.text != c) countText.text = c;
            bool rec = CameraRecorder.Recording; if (recDot.gameObject.activeSelf != rec) recDot.gameObject.SetActive(rec); string t = rec ? U.Time(CameraRecorder.Seconds) : CameraRecorder.Saving ? "SAVING" : ""; if (recText.text != t) recText.text = t; if (rec) recDot.localScale = Vector3.one * (.011f + .002f * Mathf.Sin(Time.unscaledTime * 5));
            if (note.text != "" && Time.unscaledTime > noteUntil) note.text = "";
        }
        // numbers are asked for in every frame, so they are only written once
        static readonly string[] numbers = new string[101];
        static string Number(int n) => numbers[n] ??= n.ToString();

        // ---------- building it
        static void Build()
        {
            root = new GameObject("Film camera tablet").transform; root.SetParent(Main.I.transform, false); buttons.Clear();
            var model = U.Go("model", root, Res.Mesh("cam_body"), Res.Char("Camera")); model.transform.localRotation = Quaternion.Euler(0, 180, 0);
            screenMat = new Material(Res.Shader("Film")) { name = "film screen" }; screen = U.Go("screen", root, Shapes.Quad, screenMat).transform; screen.localPosition = screenAt; tallWas = !Set.tall;
            recDot = U.Go("recording", root, Shapes.Sphere, Res.Flat(new Color(1, .10f, .08f), 1.2f)).transform; recDot.localPosition = screenAt + new Vector3(-ScreenW * .5f + .014f, ScreenH * .5f - .014f, -.002f); recText = Say("", .20f, new Vector2(screenAt.x - ScreenW * .5f + .052f, screenAt.y + ScreenH * .5f - .014f), Color.white); recText.transform.localPosition += Vector3.back * .004f;
            countText = Say("", 1.3f, screenAt, new Color(1, .9f, .4f)); countText.transform.localPosition += Vector3.back * .004f; note = Say("", .125f, new Vector2(-.062f, -.1262f), UI.Cream);

            // under the picture: where the camera looks from, then the two things it makes
            views = new[] { Button(-.186f, -.0955f, .056f, .038f, "SELFIE", UI.Wood, () => Show(CameraView.Selfie)), Button(-.127f, -.0955f, .056f, .038f, "FIRST\nPERSON", UI.Wood, () => Show(CameraView.FirstPerson)), Button(-.068f, -.0955f, .056f, .038f, "THIRD\nPERSON", UI.Wood, () => Show(CameraView.ThirdPerson)) };
            Button(-.002f, -.0955f, .058f, .038f, "PHOTO", UI.Blue, CameraPhotos.Press); video = Button(.061f, -.0955f, .058f, .038f, "", UI.Red, VideoButton); video.text = VideoText;

            // right side: the numbers, then the switches
            fovText = Row(.098f, "FOV", d => Set.ChangeFov(d), out _, out _, out _); smoothText = Row(.052f, "SMOOTHING", d => Set.ChangeSmooth(d), out _, out _, out _); distanceText = Row(.006f, "DISTANCE", d => Set.ChangeDistance(d), out minus, out plus, out distanceName);
            flip = Button(.1285f, -.031f, .056f, .031f, "", UI.Blue, Flip); flip.can = () => Set.View != CameraView.FirstPerson; flip.text = FlipText; follow = Button(.1875f, -.031f, .056f, .031f, "", UI.Grey, () => { Set.follow = !Set.follow; Save.Dirty(); }); follow.can = () => Set.View == CameraView.Selfie; follow.text = () => Set.follow ? "FOLLOW\nON" : "FOLLOW\nOFF";
            shape = Button(.1285f, -.066f, .056f, .031f, "", UI.Blue, () => { if (CameraRecorder.Recording) { Tell("Not while filming"); return; } Set.tall = !Set.tall; Save.Dirty(); }); shape.text = () => Set.tall ? "SHAPE\nTALL" : "SHAPE\nWIDE"; timer = Button(.1875f, -.066f, .056f, .031f, "", UI.Blue, () => { Set.NextTimer(); Save.Dirty(); }); timer.text = () => Set.timer == 0 ? "TIMER\nOFF" : Set.timer == 1 ? "TIMER\n3 SEC" : "TIMER\n10 SEC";
            Button(.158f, -.1005f, .115f, .029f, "PUT AWAY", UI.Wood, PutAway); foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = K.Tablet;
        }
        static TextMeshPro Say(string s, float size, Vector2 at, Color c) { var t = UI.Text(root, s, size, c); t.transform.localPosition = new Vector3(at.x, at.y, -.0125f); return t; }
        static Btn Button(float x, float y, float w, float h, string s, Color c, Action act) { var b = new Btn(root, new Vector3(x, y, ButtonZ), w, h, s, c, act, .135f) { film = true }; b.label.textWrappingMode = TextWrappingModes.NoWrap; b.label.lineSpacing = -18; b.t.GetComponent<MeshFilter>().sharedMesh = Shapes.RoundBox(new Vector3(w * .5f, h * .5f, .008f), .006f); b.label.transform.localPosition = new Vector3(0, 0, -.0105f); buttons.Add(b); return b; }
        static TextMeshPro Row(float y, string name, Action<int> change, out Btn less, out Btn more, out TextMeshPro title)
        {
            title = Say(name, .125f, new Vector2(.158f, y + .0215f), UI.Cream); less = Button(.1165f, y, .032f, .028f, "-", UI.Grey, () => { change(-1); Save.Dirty(); }); more = Button(.1995f, y, .032f, .028f, "+", UI.Grey, () => { change(1); Save.Dirty(); }); return Say("", .24f, new Vector2(.158f, y), Color.white);
        }

        // ---------- what the buttons do
        static void Show(CameraView v) { Set.view = (int)v; Save.Dirty(); }
        static void Flip() { if (Set.View == CameraView.Selfie) Set.selfieBack = !Set.selfieBack; else Set.thirdFront = !Set.thirdFront; Save.Dirty(); CameraController.Jump(); }
        static string FlipText() => Set.View switch { CameraView.Selfie => Set.selfieBack ? "LENS\nBACK" : "LENS\nFRONT", CameraView.ThirdPerson => Set.thirdFront ? "FROM\nFRONT" : "FROM\nBEHIND", _ => "FLIP" };
        static void VideoButton() { if (CameraController.HasWindow && !CameraController.OnQuest) { Set.window = !Set.window; Save.Dirty(); Tell(Set.window ? "The PC window shows the film now" : "The PC window shows your eyes again", 6); } else CameraRecorder.Press(); }
        static string VideoText() => CameraController.OnQuest ? CameraRecorder.Recording ? "STOP" : CameraRecorder.Saving ? "SAVING" : "VIDEO" : Set.window ? "WINDOW\nFILM" : "WINDOW\nEYES";
    }
}
