using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace BB
{
    /// <summary>Test steps for the film camera, used in scripts for the test robot: film on, film view third, film fov 90, film shot NAME ...</summary>
    public static partial class Bot
    {
        static bool StepCamera(string step, string[] w, ref Func<bool> ok, ref float max)
        {
            if (step != "film") return false; var s = Save.D.camera; string what = w.Length > 1 ? w[1] : "", v = w.Length > 2 ? w[2] : ""; int Number() => int.Parse(v);
            switch (what)
            {
                case "on": CameraTablet.TakeOut(); break;
                case "off": CameraTablet.PutAway(); break;
                case "view": s.view = (int)Enum.Parse(typeof(CameraView), v == "first" ? "FirstPerson" : v == "third" ? "ThirdPerson" : "Selfie"); break;
                case "fov": s.fov[s.view] = Number(); break;
                case "smooth": s.smooth[s.view] = Number(); break;
                case "distance": s.distance = s.followDistance = Number(); break;
                case "timer": s.timer = Number(); break;
                case "flip": if (s.View == CameraView.Selfie) s.selfieBack = !s.selfieBack; else s.thirdFront = !s.thirdFront; CameraController.Jump(); break;
                case "follow": s.follow = v != "off"; break;
                case "tall": s.tall = v != "off"; break;
                case "window": s.window = v != "off"; break;
                case "press": { var b = UI.btns.Find(x => x.film && x.Shown && x.label.text.Replace("\n", " ") == string.Join(" ", w, 2, w.Length - 2)); if (b == null) Tests.Say("FILM no button " + string.Join(" ", w, 2, w.Length - 2)); else b.Press(1); break; }
                case "photo": { int was = CameraPhotos.saved; CameraPhotos.Press(); max = 16; ok = () => CameraPhotos.saved > was; break; }
                case "hold": filmHand = w.Length > 3 && w[3] == "right" ? 1 : 0; filmHold = float.Parse(v, System.Globalization.CultureInfo.InvariantCulture); max = 3; ok = () => CameraTablet.HeldBy == filmHand; break;
                case "record": CameraRecorder.Press(); break;
                case "saved": max = 25; ok = () => CameraRecorder.result != ""; break;
                case "state": Tests.Say("FILM " + State()); break;
                case "shot": FilmShot(v); break;
                case "reload": { string was = JsonUtility.ToJson(s); Save.Write(); Save.Load(); string now = JsonUtility.ToJson(Save.D.camera); Tests.Say("FILM after saving and loading: " + (was == now ? "the same" : "DIFFERENT " + was + " / " + now)); break; }
                default: Tests.Say("UNKNOWN FILM STEP " + what); break;
            }
            return true;
        }
        // ---------- a robot hand that takes the camera by one of its ropes and carries it
        static float filmHold = -1; static int filmHand;
        static void FilmHand(float dt)
        {
            if (filmHold < 0) return; if (!CameraTablet.Out) { filmHold = -1; return; } filmHold -= dt; var r = Rig.I; bool have = CameraTablet.HeldBy == filmHand; float side = filmHand == 0 ? -1 : 1;
            var at = have ? r.head + r.headRot * new Vector3(.24f * side, -.08f, .44f) : CameraTablet.Root.TransformPoint(new Vector3(.272f * side, 0, 0)); var turn = have ? r.headRot * Quaternion.Euler(0, 6 * Mathf.Sin(Time.time * 3), 0) : CameraTablet.Root.rotation; float grip = have || (r.hands[filmHand].pos - at).magnitude < .06f ? 1 : 0; if (filmHold < 0) grip = 0;
            if (filmHand == 0) { Inp.L.pos = Loc(at); Inp.L.rot = Loc(turn); Inp.L.grip = grip; } else { Inp.R.pos = Loc(at); Inp.R.rot = Loc(turn); Inp.R.grip = grip; }
        }
        // ---------- a normal robot game with the camera out all the time: -bb-filming SECONDS_PER_VIEW
        internal static IEnumerator TestCamera() => Tests.extra.ContainsKey("-bb-filming") ? Filming() : null;
        static IEnumerator Filming()
        {
            float each = float.Parse(Tests.extra["-bb-filming"], System.Globalization.CultureInfo.InvariantCulture); var s = Save.D.camera; int n = 0, walls = 0, looks = 0, held = 0; yield return new WaitForSeconds(3);
            while (true)
            {
                if (Run.phase == Phase.Loading || HUD.IsBlack) { yield return null; continue; } if (!CameraTablet.Out) { CameraTablet.TakeOut(); yield return null; }
                s.view = n % 3; s.thirdFront = n % 6 > 2; s.follow = n % 2 == 0; s.tall = n % 7 == 6; s.distance = 1 + n % 5; if (n % 4 == 1) { filmHand = n / 4 % 2; filmHold = each * .7f; }
                for (float end = Time.time + each; Time.time < end; looks++)
                {
                    yield return null; if (!CameraController.On || Run.phase == Phase.Loading) break; if (CameraTablet.InMyHand) held++;
                    if (CameraController.View == CameraView.ThirdPerson && Physics.Linecast(Rig.I.head, CameraController.Position, out var hit, K.Sight, QueryTriggerInteraction.Ignore)) { if (walls++ < 8) Tests.Say("FILM a wall is between me and the camera: " + hit.collider.name + " " + hit.distance.ToString("0.00") + " of " + (CameraController.Position - Rig.I.head).magnitude.ToString("0.00")); }
                }
                if (Run.phase == Phase.Loading) continue; FilmShot("run_" + n.ToString("000")); n++; if (n % 5 == 0) Tests.Say("FILM " + n + " views, " + looks + " frames, wall in between " + walls + ", in my hand " + held + " | " + State());
            }
        }
        static string State()
        {
            var s = Save.D.camera; var p = CameraController.Picture; float far = (CameraController.Position - Rig.I.head).magnitude;
            return s.View + " fov " + s.Fov + " smoothing " + s.Smooth + " distance " + s.Distance + (s.HasDistance ? "" : " (not used)") + ", out " + CameraTablet.Out + ", on " + CameraController.On + ", picture " + (p ? p.width + "x" + p.height : "none") + ", " + far.ToString("0.00") + " m from my head, photos " + CameraPhotos.saved + " " + CameraPhotos.last + ", video " + CameraRecorder.frames + " frames, left out " + CameraRecorder.dropped + " " + CameraRecorder.result;
        }
        /// <summary>Saves what the film camera sees right now, next to the other test pictures.</summary>
        static void FilmShot(string name)
        {
            var p = CameraController.Picture; if (!p) { Tests.Say("FILM no picture"); return; } var paper = new Texture2D(p.width, p.height, TextureFormat.RGB24, false); var old = RenderTexture.active; RenderTexture.active = p; paper.ReadPixels(new Rect(0, 0, p.width, p.height), 0, 0); RenderTexture.active = old;
            File.WriteAllBytes(Path.Combine(Tests.shots, "film_" + name + ".png"), paper.EncodeToPNG()); U.Kill(paper);
        }
    }
}
