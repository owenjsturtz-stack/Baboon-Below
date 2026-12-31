using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The baboon body: follows a head and two hands. Used for you, your friends and the Mandrill King.</summary>
    public sealed class Baboon
    {
        class Finger { public Transform[] b = new Transform[2]; public Quaternion[] rest = new Quaternion[2]; public Vector3[] axis = new Vector3[2]; public float v; }
        class Arm { public Transform up, lo, hand; public Quaternion upR, loR, haR, fromAim; public Vector3 upP, loP, haP; public float l1, l2, side; public Finger thumb, index, mid; }
        public readonly Transform root, head; public readonly SkinnedMeshRenderer skin; public readonly Material mat; public readonly float scale; public readonly bool local; readonly Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
        readonly Quaternion headRest; readonly Arm[] arms = new Arm[2]; readonly Transform[] tail = new Transform[4]; readonly Quaternion[] tailRest = new Quaternion[4]; readonly Transform body; readonly Vector3 bodyScale; Vector3 lastPos, lean; float wag, nextLit; Transform hat; int hatId = -1; public Vector3 headOffset = new Vector3(0, -.10f, -.10f); public float turnSpeed = 8, wrist = .055f, elbowOut = .6f;
        /// <summary>Players have arms that are long enough for every reach, so they never have to stretch. For the last bit the shoulder leans towards the hand.</summary>
        public float longer = 1, shrug = 0;
        public Vector3 Bone(string n) => bones[n].position; public Transform BoneT(string n) => bones[n];

        public Baboon(Transform parent, bool local, string model = "Baboon", float scale = 1)
        {
            this.local = local; this.scale = scale; root = new GameObject(model).transform; root.SetParent(parent, false); var go = Object.Instantiate(Resources.Load<GameObject>("Models/" + model), root); go.transform.localPosition = Vector3.zero; go.name = "model";
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) bones[t.name] = t; mat = Res.Char(model, true); mat.SetFloat(P.TintOn, 0);
            foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { if (s.name.Contains("LOD1") || s.name.Contains("LOD2")) { s.gameObject.SetActive(false); continue; } skin = s; if (local) s.gameObject.layer = K.Mine; s.sharedMaterial = mat; s.updateWhenOffscreen = false; s.quality = SkinQuality.Bone2; U.Plain(s); s.localBounds = new Bounds(s.localBounds.center, s.localBounds.size * 2.2f); }
            head = bones["Head"]; headRest = Quaternion.Inverse(root.rotation) * head.rotation; arms[0] = Make("L", -1); arms[1] = Make("R", 1); body = bones["Body"]; bodyScale = body.localScale;
            for (int i = 0; i < 4; i++) if (bones.TryGetValue("Tail" + (i + 1), out var t)) { tail[i] = t; tailRest[i] = t.localRotation; }
            if (model == "Baboon" && bones.ContainsKey("Chest")) { bind = new Matrix4x4[5]; for (int i = 0; i < 5; i++) bind[i] = bones[gearBone[i]].worldToLocalMatrix * root.localToWorldMatrix; }
            root.localScale = Vector3.one * scale; if (local) head.localScale = Vector3.one * .0001f;
        }
        Arm Make(string s, float side)
        {
            var a = new Arm { up = bones["UpperArm_" + s], lo = bones["LowerArm_" + s], hand = bones["Hand_" + s], side = side }; a.upR = a.up.localRotation; a.loR = a.lo.localRotation; a.haR = a.hand.localRotation; a.upP = a.up.localPosition; a.loP = a.lo.localPosition; a.haP = a.hand.localPosition; a.l1 = Vector3.Distance(a.up.position, a.lo.position); a.l2 = Vector3.Distance(a.lo.position, a.hand.position);
            a.fromAim = Quaternion.Inverse(root.rotation * Quaternion.LookRotation(Vector3.right * side, Vector3.up)) * a.hand.rotation; a.thumb = Fin("Thumb", s); a.index = Fin("Index", s); a.mid = Fin("Middle", s); return a;
        }
        Finger Fin(string n, string s)
        {
            var f = new Finger(); f.b[0] = bones[n + "1_" + s]; f.b[1] = bones[n + "2_" + s]; var ax = Vector3.Cross(f.b[1].position - f.b[0].position, -root.up).normalized; for (int i = 0; i < 2; i++) { f.rest[i] = f.b[i].localRotation; f.axis[i] = f.b[i].parent.InverseTransformDirection(ax); } return f;
        }
        public void Look(Color fur, bool tinted, int hatIndex)
        {
            mat.SetColor(P.Tint, fur); mat.SetFloat(P.TintOn, tinted ? 1 : 0); if (hatIndex == hatId) return; hatId = hatIndex; if (hat) Object.Destroy(hat.gameObject); hat = null; if (local || hatIndex <= 0) return; var d = Cosmetics.Hats[Mathf.Clamp(hatIndex, 0, Cosmetics.Hats.Length - 1)]; if (d.mesh == null) return;
            hat = U.Go("hat", head, Res.Mesh(d.mesh), Res.Char(d.set)).transform; float bs = Mathf.Max(1e-4f, head.lossyScale.x / Mathf.Max(1e-4f, root.lossyScale.x)); hat.localRotation = Quaternion.Inverse(headRest) * Quaternion.Euler(d.rot); hat.localPosition = Quaternion.Inverse(headRest) * d.pos / bs; hat.localScale = Vector3.one * (d.size / bs);
        }
        // armor hangs on the bones exactly where it was modelled on the body
        readonly Transform[] gear = new Transform[5]; readonly int[] gearIs = new int[4]; Matrix4x4[] bind;
        static readonly string[] gearBone = { "Head", "Chest", "LowerArm_L", "Chest", "LowerArm_R" };
        /// <summary>Puts armor on: helmet, chest, bracers, charm.</summary>
        public void Wear(int[] v)
        {
            if (bind == null) return; for (int i = 0; i < 4; i++)
            {
                if (gearIs[i] == v[i]) continue; gearIs[i] = v[i]; Hang(i, i, v[i]); if (i == 2) Hang(i, 4, v[i]);
            }
        }
        void Hang(int slot, int k, int v)
        {
            if (gear[k]) Object.Destroy(gear[k].gameObject); gear[k] = null; if (v == 0 || local && slot != 2) return; var m = bind[k]; Vector3 lp = Vector3.zero, ls = Vector3.one; var lr = Quaternion.identity; if (slot == 3) { lp = new Vector3(0, .47f, .165f); lr = Quaternion.Euler(12, 0, 0); ls *= .95f; } else if (k == 4) ls.x = -1;
            var g = U.Go("gear", bones[gearBone[k]], Res.Mesh(Gear.Of(v).D.mesh), Res.Char("Gear")).transform; g.localPosition = m.MultiplyPoint3x4(lp); g.localRotation = m.rotation * lr; g.localScale = ls * m.lossyScale.x; gear[k] = g;
        }
        /// <summary>Hangs a thing on the chest bone, placed as if it were modelled on the body.</summary>
        public void OnChest(Transform g, Vector3 at, Quaternion rot) { if (bind == null) { g.SetParent(root, false); g.localPosition = at; g.localRotation = rot; return; } var m = bind[1]; g.SetParent(bones["Chest"], false); g.localPosition = m.MultiplyPoint3x4(at); g.localRotation = m.rotation * rot; g.localScale = Vector3.one * m.lossyScale.x; }
        public void Show(bool on) { if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); }
        public void Pose(Vector3 hp, Quaternion hr, Vector3 lp, Quaternion lr, Vector3 rp, Quaternion rr, Vector4 fl, Vector4 fr, float dt)
        {
            var f = (hr * Vector3.forward).Flat(); if (f.sqrMagnitude > .05f) root.rotation = Quaternion.Slerp(Quaternion.LookRotation(root.forward.Flat().normalized), Quaternion.LookRotation(f), U.Damp(turnSpeed, dt));
            var v = dt > 0 ? (hp - lastPos) / dt : Vector3.zero; lastPos = hp; if (v.sqrMagnitude > 400) v = Vector3.zero; lean = Vector3.Lerp(lean, Quaternion.Inverse(root.rotation) * v, U.Damp(5, dt)); float tilt = Mathf.Clamp(lean.z * 3.2f, -16, 24), roll = Mathf.Clamp(-lean.x * 2.5f, -14, 14); root.rotation = root.rotation * Quaternion.Euler(tilt, 0, roll);
            if (!local) head.localScale = Vector3.one; float sq = Mathf.Clamp(lean.y * .035f, -.10f, .12f); body.localScale = Vector3.Scale(bodyScale, new Vector3(1 - sq * .5f, 1 + sq, 1 - sq * .5f));
            head.rotation = hr * headRest; root.position += hp + hr * (headOffset * scale) - head.position;
            wag += dt * (2.5f + Mathf.Min(6, v.magnitude)); for (int i = 0; i < 4; i++) if (tail[i]) tail[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(wag - i * .7f) * (7 + 3 * i)) * tailRest[i];
            Solve(arms[0], lp, lr, fl, dt); Solve(arms[1], rp, rr, fr, dt); if (Time.time > nextLit) { nextLit = Time.time + .1f; BB.Look.Probe(hp, mat); }
        }
        void Solve(Arm a, Vector3 target, Quaternion src, Vector4 fin, float dt)
        {
            float s = scale; var handRot = src * Quaternion.Euler(0, 0, a.side > 0 ? -90 : 90) * a.fromAim; var wristP = target + src * new Vector3(0, 0, -wrist * s); a.up.localPosition = a.upP; a.up.localRotation = a.upR; a.lo.localRotation = a.loR; a.hand.localRotation = a.haR; a.lo.localPosition = a.loP; a.hand.localPosition = a.haP;
            var sh = a.up.position; var reach = wristP - sh; float dist = Mathf.Max(reach.magnitude, .001f); var dir = reach / dist; float l1 = a.l1 * s * longer, l2 = a.l2 * s * longer, full = (l1 + l2) * .999f; if (dist > full && shrug > 0) { float m = Mathf.Min(dist - full, shrug * s); sh += dir * m; dist -= m; a.up.position = sh; } if (Main.testing && local) Tests.Arm(dist, full); float st = Mathf.Max(1, dist / full); l1 *= st; l2 *= st; float d = Mathf.Max(dist, Mathf.Abs(l1 - l2) + .001f);
            var bend = Vector3.ProjectOnPlane(root.right * (a.side * elbowOut) - root.up - root.forward * .5f, dir); if (bend.sqrMagnitude < 1e-4f) bend = Vector3.ProjectOnPlane(-root.forward, dir); bend.Normalize(); float al = (d * d + l1 * l1 - l2 * l2) / (2 * d), ou = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - al * al)); var el = sh + dir * al + bend * ou;
            a.up.rotation = Quaternion.FromToRotation(a.lo.position - sh, el - sh) * a.up.rotation; a.lo.position = el; a.lo.rotation = Quaternion.FromToRotation(a.hand.position - el, wristP - el) * a.lo.rotation; var ax = (wristP - el).normalized; var dq = handRot * Quaternion.Inverse(a.hand.rotation); float ang = 2 * Mathf.Atan2(Vector3.Dot(new Vector3(dq.x, dq.y, dq.z), ax), dq.w) * Mathf.Rad2Deg; a.lo.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(0, ang) * .5f, ax) * a.lo.rotation;
            a.hand.position = wristP; a.hand.rotation = handRot; Curl(a.thumb, fin.x, 45, dt); Curl(a.index, fin.y, 84, dt); Curl(a.mid, fin.z, 84, dt);
        }
        static void Curl(Finger f, float t, float deg, float dt) { f.v = Mathf.MoveTowards(f.v, Mathf.Clamp01(t), dt * 10); for (int i = 0; i < 2; i++) f.b[i].localRotation = Quaternion.AngleAxis(deg * f.v, f.axis[i]) * f.rest[i]; }
        public void Destroy() { Object.Destroy(root.gameObject); Object.Destroy(mat); }
    }

    public static class Cosmetics
    {
        public struct Hat { public string name, mesh, set; public Vector3 pos, rot; public float size; public int price; public Hat(string n, string m, string s, Vector3 p, Vector3 r, float z, int pr) { name = n; mesh = m; set = s; pos = p; rot = r; size = z; price = pr; } }
        public static readonly Hat[] Hats = {
            new Hat("No hat", null, null, Vector3.zero, Vector3.zero, 1, 0), new Hat("Straw Hat", "h_straw", "Items", new Vector3(0, .17f, .02f), new Vector3(-6, 0, 0), 1f, 8), new Hat("Skull Cap", "skull", "Items", new Vector3(0, .20f, 0), Vector3.zero, 1.1f, 15), new Hat("Toadstool", "shroom_big", "Props", new Vector3(0, .05f, 0), new Vector3(4, 20, -5), .32f, 20), new Hat("Barrel Bot", "barrel", "Props", new Vector3(0, .13f, 0), Vector3.zero, .32f, 30), new Hat("Crystal Horn", "crystal_small", "Props", new Vector3(0, .15f, .02f), Vector3.zero, .42f, 40), new Hat("Royal Crown", "h_crown", "Items", new Vector3(0, .155f, .01f), new Vector3(-4, 0, 3), 1.25f, 60) };
        public struct Fur { public string name; public Color c; public bool tint; public Fur(string n, Color c, bool t) { name = n; this.c = c; tint = t; } }
        public static readonly Fur[] Furs = { new Fur("Olive", Color.white, false), new Fur("Cocoa", U.Hex("8A5A34"), true), new Fur("Ginger", U.Hex("D9762B"), true), new Fur("Snow", U.Hex("DDE3EA"), true), new Fur("Midnight", U.Hex("3A4160"), true), new Fur("Jungle", U.Hex("4C9A3E"), true), new Fur("Berry", U.Hex("B4478F"), true), new Fur("Sky", U.Hex("4AA0DC"), true), new Fur("Gold", U.Hex("F2BE3A"), true), new Fur("Lava", U.Hex("D8402A"), true) };
    }
}
