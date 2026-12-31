using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>A button you push with your hand, point at and pull the trigger, or click with the mouse.</summary>
    public sealed class Btn
    {
        public readonly Transform t; public readonly float w, h; public Action act; public Func<string> text; public Func<bool> can; public readonly TextMeshPro label; readonly MeshRenderer r; public Color col; public float hot, push; float cd; /// <summary>A button on the film camera: only for a free hand that is close.</summary>
        public bool film; readonly bool[] front = new bool[2]; readonly Vector3 home; static readonly Dictionary<int, Mesh> boxes = new Dictionary<int, Mesh>(); bool lit, dim;
        public static void Forget() => boxes.Clear();
        static Mesh Box(float w, float h) { int k = Mathf.RoundToInt(w * 1000) * 4096 + Mathf.RoundToInt(h * 1000); if (!boxes.TryGetValue(k, out var m) || !m) boxes[k] = m = Shapes.RoundBox(new Vector3(w * .5f, h * .5f, .016f), .012f); return m; }
        public Btn(Transform parent, Vector3 lp, float w, float h, string s, Color c, Action act, float size = .30f, int icon = -1)
        {
            this.w = w; this.h = h; this.act = act; col = c; home = lp; var g = U.Go("button", parent, Box(w, h), Res.Flat(c)); t = g.transform; t.localPosition = lp; r = g.GetComponent<MeshRenderer>(); label = UI.Text(t, s, size, Color.white, w * .94f - (icon >= 0 ? h * .8f : 0)); label.transform.localPosition = new Vector3(icon >= 0 ? h * .38f : 0, 0, -.019f); label.rectTransform.sizeDelta = new Vector2(w * .92f - (icon >= 0 ? h * .8f : 0), h * .90f); label.textWrappingMode = TextWrappingModes.NoWrap; label.enableAutoSizing = true; label.fontSizeMin = size * .5f; label.fontSizeMax = size * 1.4f;
            if (icon >= 0) { var q = World.Icon(t, icon, Color.white, h * .72f); q.transform.localPosition = new Vector3(-w * .5f + h * .52f, 0, -.019f); q.transform.localRotation = Quaternion.identity; } UI.btns.Add(this);
        }
        public bool Ok => can == null || can(); public bool Shown => t && t.gameObject.activeInHierarchy;
        /// <summary>Did this fingertip just push the button in?</summary>
        public bool Poke(int i, Vector3 tip) { var l = t.InverseTransformPoint(tip); bool over = Mathf.Abs(l.x) < w * .5f + .012f && Mathf.Abs(l.y) < h * .5f + .012f; if (!over || l.z < -.30f || l.z > .16f) { front[i] = l.z < -.03f && over; return false; } if (l.z < -.035f) { front[i] = true; if (l.z > -.10f) hot = 1; return false; } hot = 1; if (front[i]) { front[i] = false; return true; } return false; }
        public bool Ray(Vector3 o, Vector3 d, float max, out float k) { k = 0; var a = t.InverseTransformPoint(o); var b = t.InverseTransformDirection(d); if (a.z > -.03f || b.z < .15f) return false; k = -a.z / b.z; var q = a + b * k; return k < max && Mathf.Abs(q.x) < w * .5f && Mathf.Abs(q.y) < h * .5f; }
        public void Press(int hand) { if (Time.unscaledTime < cd) return; cd = Time.unscaledTime + .28f; push = 1; if (!Ok) { Snd.Ui("deny"); if (hand >= 0) Inp.Buzz(hand, .3f, .05f); return; } Snd.Ui("click"); if (hand >= 0) Inp.Buzz(hand, .7f, .05f); act?.Invoke(); }
        public void Tick(float dt) { hot = Mathf.MoveTowards(hot, 0, dt * 7); push = Mathf.MoveTowards(push, 0, dt * 6); t.localPosition = home + Vector3.forward * (push * (film ? .005f : .014f)) + Vector3.back * (hot * .006f); bool l = hot > .25f, q = !Ok; if (l != lit || q != dim) { lit = l; dim = q; r.sharedMaterial = Res.Flat(q ? new Color(.26f, .25f, .26f) : l ? Color.Lerp(col, Color.white, .28f) : col); label.color = q ? new Color(.62f, .60f, .58f) : Color.white; } if (text != null) { var s = text(); if (label.text != s) label.text = s; } }
        public void Color_(Color c) { if (c == col) return; col = c; lit = !lit; }
    }

    /// <summary>Something in the world you can reach for: a weapon on a stand, a boon tablet, a chest.</summary>
    public sealed class Thing
    {
        public Transform t; public Vector3 off; public float r = .20f, hover, pop; public Action<int> use; public Func<bool> can; public Func<string> title, info; public Color col = Color.white; public bool gone, touch; public Room room; public string tag; public Action<float> tick; public float hoverLock; public Func<Wpn> data; public Vector3 P => t.TransformPoint(off); public bool On => !gone && t && t.gameObject.activeInHierarchy && (can == null || can()); public float bornAt = Time.time;
    }

    public static class UI
    {
        public static readonly List<Btn> btns = new List<Btn>(); public static readonly List<Thing> things = new List<Thing>(); static readonly bool[] busy = new bool[2]; public static readonly int[] holding = new int[2]; public static readonly float[] heldAt = new float[2]; static Transform root, card, cardBg; public static Transform Root => root; static TextMeshPro cardT, cardB; static Thing cardFor; static readonly Transform[] dot = new Transform[2], line = new Transform[2]; public static Transform panel; static Action<float> panelTick; public static bool PanelOpen => panel; static readonly Btn[] hovB = new Btn[2]; static readonly Thing[] hovT = new Thing[2];
        public static readonly Color Dark = new Color(.13f, .10f, .10f), Wood = new Color(.42f, .27f, .17f), Green = new Color(.30f, .62f, .26f), Red = new Color(.74f, .24f, .20f), Blue = new Color(.22f, .45f, .72f), Gold = new Color(.86f, .60f, .14f), Purple = new Color(.50f, .30f, .68f), Grey = new Color(.38f, .36f, .38f), Cream = new Color(1f, .94f, .80f);
        /// <summary>True when this hand is busy with a button, an item or a bomb, so it should not swing or shoot.</summary>
        public static bool HoldsItem(int i) => busy[i] || holding[i] != 0;

        public static void Init(Transform parent)
        {
            btns.Clear(); things.Clear(); toasts.Clear(); panel = null; holding[0] = holding[1] = 0; busy[0] = busy[1] = false; root = new GameObject("UI").transform; root.SetParent(parent, false);
            card = new GameObject("info card").transform; card.SetParent(root, false); cardBg = U.Go("back", card, Shapes.RoundBox(new Vector3(.5f, .5f, .02f), .02f), Res.Wood(Panel)).transform; cardT = Text(card, "", .42f, Color.white, .52f); cardB = Text(card, "", .27f, Cream, .52f); cardB.alignment = TextAlignmentOptions.Top; card.gameObject.SetActive(false);
            for (int i = 0; i < 2; i++) { var m = new Material(Res.Fx("fx_glow", true, 8)); m.SetColor(P.Color, new Color(1, .95f, .7f, 1)); dot[i] = U.Go("dot", root, Shapes.Quad, m).transform; dot[i].GetComponent<Renderer>().sortingOrder = 105; dot[i].localScale = Vector3.one * .05f; var lm = new Material(Res.Fx("")); lm.SetColor(P.Color, new Color(1, .9f, .6f, .35f)); line[i] = U.Go("line", root, Shapes.Cube, lm).transform; dot[i].gameObject.SetActive(false); line[i].gameObject.SetActive(false); }
        }

        // ---------- writing
        /// <summary>World text. Readable when you look along its forward direction. Size 1 is about 10 cm high.</summary>
        public static TextMeshPro Text(Transform parent, string s, float size, Color c, float width = 0, TextAlignmentOptions al = TextAlignmentOptions.Center, bool over = false)
        {
            var g = new GameObject("text"); g.transform.SetParent(parent, false); var t = g.AddComponent<TextMeshPro>(); t.font = Res.font; if (over && Res.fontOver) t.fontSharedMaterial = Res.fontOver; else if (Res.fontOut) t.fontSharedMaterial = Res.fontOut; t.fontSize = size; t.color = c; t.alignment = al; t.textWrappingMode = width > 0 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; t.overflowMode = TextOverflowModes.Overflow; t.rectTransform.sizeDelta = new Vector2(width > 0 ? width : 4, .1f); t.text = s; U.Plain(t.renderer); if (over) t.renderer.sortingOrder = 110; return t;
        }
        static readonly Dictionary<Vector4, Mesh> planks = new Dictionary<Vector4, Mesh>(); static readonly Color Frame = new Color(.95f, .82f, .72f), Panel = new Color(.50f, .43f, .41f);
        /// <summary>A wooden plate. Across means the planks lie sideways.</summary>
        static Transform Plank(Transform parent, Vector3 p, float w, float h, float thick, Color mul, bool across) { var k = new Vector4(w, h, thick, across ? 1 : 0); if (!planks.TryGetValue(k, out var m) || !m) planks[k] = m = Shapes.RoundBox(new Vector3(w * .5f, h * .5f, thick * .5f), .02f, across ? -1.05f : 1.3f); var g = U.Go("slab", parent, m, Res.Wood(mul)); g.transform.localPosition = p; return g.transform; }
        public static Transform Slab(Transform parent, Vector3 p, float w, float h, Color c, float thick = .03f) { var g = U.Go("slab", parent, Shapes.RoundBox(new Vector3(w * .5f, h * .5f, thick * .5f), .02f), Res.Flat(c)); g.transform.localPosition = p; return g.transform; }
        /// <summary>A wooden notice board. Its front looks towards the given direction.</summary>
        public static Transform Board(Transform parent, Vector3 pos, float faceYaw, float w, float h, string title, float tilt = 8, bool legs = true)
        {
            var b = new GameObject("board " + title).transform; b.SetParent(parent, false); b.localPosition = pos; b.localRotation = Quaternion.Euler(0, faceYaw + 180, 0) * Quaternion.Euler(tilt, 0, 0); Plank(b, new Vector3(0, 0, .045f), w + .11f, h + .11f, .06f, Frame, false); Plank(b, new Vector3(0, 0, .02f), w, h, .03f, Panel, true); if (!string.IsNullOrEmpty(title)) { var t = Text(b, title, .62f, new Color(1, .86f, .42f), w * .96f); t.transform.localPosition = new Vector3(0, h * .5f - .066f, -.004f); }
            if (legs) for (int s = -1; s <= 1; s += 2) { var l = U.Go("leg", b, Shapes.RoundBox(new Vector3(.03f, .5f, .03f), .012f, 1.3f), Res.Wood(Frame)).transform; l.localPosition = new Vector3(s * w * .42f, -h * .5f - .32f, .06f); } U.Box(b, new Vector3(0, 0, .055f), new Vector3(w + .09f, h + .09f, .09f), K.World, "board"); return b;
        }
        public static TextMeshPro Label(Transform b, string s, float size, Vector2 at, Color c, float width = 0, TextAlignmentOptions al = TextAlignmentOptions.Center) { var t = Text(b, s, size, c, width, al); t.transform.localPosition = new Vector3(at.x, at.y, -.006f); return t; }

        // ---------- pop-up messages
        sealed class Msg { public TextMeshPro a, b; public float t, life; public Transform r; } static readonly List<Msg> toasts = new List<Msg>();
        public static void Toast(string title, string sub, float time, Color c)
        {
            if (!root) return; while (toasts.Count >= 2) { U.Kill(toasts[0].r.gameObject); toasts.RemoveAt(0); } var r = new GameObject("toast").transform; r.SetParent(root, false); var m = new Msg { r = r, life = time, a = Text(r, title, 1.15f, c, 0, TextAlignmentOptions.Center, true), b = Text(r, sub, .56f, Color.white, 0, TextAlignmentOptions.Center, true) }; m.b.transform.localPosition = Vector3.down * .095f; toasts.Add(m); r.localScale = Vector3.one * .01f;
        }
        /// <summary>Host only: shows a message to every player.</summary>
        public static void ToastAll(string title, string sub, float time, Color c) => Net.All(Net.Begin(Ev.Toast).T(title).T(sub).F(time).F(c.r).F(c.g).F(c.b));
        static void Toasts(float dt)
        {
            bool up = PanelOpen || Mod.On || StaffUi.On; float y = PanelOpen ? .69f : up ? .84f : .20f; for (int i = toasts.Count - 1; i >= 0; i--) { var m = toasts[i]; m.t += dt; if (m.t > m.life) { U.Kill(m.r.gameObject); toasts.RemoveAt(i); continue; } HUD.Put(m.r, new Vector3(0, y, 1.35f)); float s = Mathf.Max(.01f, U.OutBack(m.t / .22f)) * Mathf.Clamp01((m.life - m.t) / .2f); m.r.localScale = Vector3.one * Mathf.Max(.01f, s) * (up ? .64f : .82f); y += up ? .17f : .22f; }
        }
        public static void ClearToasts() { foreach (var m in toasts) U.Kill(m.r.gameObject); toasts.Clear(); }

        // ---------- hands, pointing and the mouse
        public static Thing Add(Thing q) { things.Add(q); return q; }
        public static void ClearThings() { foreach (var q in things) q.gone = true; things.Clear(); card.gameObject.SetActive(false); }
        public static void Tick(float dt)
        {
            btns.RemoveAll(b => !b.t); things.RemoveAll(q => q.gone || !q.t); var r = Rig.I; bool dead = Player.Me != null && Player.Me.down && !panel; for (int i = 0; i < btns.Count; i++) if (btns[i].Shown) btns[i].Tick(dt); Thing near = null; float nd = 1.25f; var eye = r.camT.position;
            if (Inp.mode == Inp.Mode.Desktop) { Mouse(dt); if (CameraTablet.Hand(1, Rig.I.hands[1])) busy[0] = busy[1] = true; } else for (int i = 0; i < 2; i++) HandUse(i, dead);
            for (int i = 0; i < things.Count; i++) { var q = things[i]; if (q.gone || !q.t) continue; q.hover = Mathf.MoveTowards(q.hover, 0, dt * 5); q.pop = Mathf.MoveTowards(q.pop, 1, dt * 3); q.tick?.Invoke(dt); if (!q.t || !q.On || q.info == null) continue; float d = (q.P - r.Chest).magnitude; if (q.hover > .5f) d -= .8f; if (d < nd) { nd = d; near = q; } }
            Card(near, eye); Toasts(dt); panelTick?.Invoke(dt); Bombs();
        }
        static void HandUse(int i, bool dead)
        {
            var h = Rig.I.hands[i]; hovB[i] = null; var was = hovT[i]; hovT[i] = null; busy[i] = false; dot[i].gameObject.SetActive(false); line[i].gameObject.SetActive(false); if (dead || Inp.away) return; if (CameraTablet.HeldBy == i) { busy[i] = true; return; } var tip = h.pos + h.Fwd * .075f; Btn best = null; float bk = 1e9f; float max = panel ? 3 : 1.5f;
            for (int k = 0; k < btns.Count; k++) { var b = btns[k]; if (!b.Shown || panel && !b.t.IsChildOf(panel) || i == 0 && (Mod.Held && b.t.IsChildOf(Mod.Held) || StaffUi.Held && b.t.IsChildOf(StaffUi.Held)) || b.film && (Player.Me.drawn[i] || !CameraTablet.Calm(h))) continue; if (b.Poke(i, tip)) { b.Press(i); busy[i] = true; return; } if (b.hot > .9f && (b.t.position - tip).sqrMagnitude < .2f) busy[i] = true; if (b.Ray(h.pos, h.Fwd, b.film ? .9f : max, out float d) && d < bk) { bk = d; best = b; } }
            if (panel) { busy[i] = true; } else if (CameraTablet.Hand(i, h)) { busy[i] = true; return; }
            if (!panel && holding[i] == 0) { Thing bt = null; float bd = 1e9f; foreach (var q in things) { if (!q.On || q.use == null) continue; float d = Mathf.Min((q.P - h.pos).magnitude, (q.P - tip).magnitude); if (d < q.r + .05f && d < bd) { bd = d; bt = q; } } if (bt != null) { busy[i] = true; if (bt != was) { Inp.Buzz(i, .25f, .03f); Snd.Ui("tick", .25f); } bt.hover = 1; hovT[i] = bt; if (h.gripDown || h.trigDown || bt.touch) bt.use(i); return; } }
            if (best != null) { best.hot = Mathf.Max(best.hot, .8f); hovB[i] = best; busy[i] = true; var p = h.pos + h.Fwd * bk; dot[i].gameObject.SetActive(true); dot[i].position = p - h.Fwd * .02f; dot[i].rotation = best.t.rotation; line[i].gameObject.SetActive(true); var a = h.pos + h.Fwd * .10f; float l = Mathf.Max(.01f, bk - .10f); line[i].SetPositionAndRotation(a + h.Fwd * l * .5f, Quaternion.LookRotation(h.Fwd)); line[i].localScale = new Vector3(.004f, .004f, l); if (h.trigDown) best.Press(i); }
        }
        static void Mouse(float dt)
        {
            busy[0] = busy[1] = false; var cam = Rig.I.cam; var ms = UnityEngine.InputSystem.Mouse.current; Ray ray = Inp.locked || ms == null ? new Ray(cam.transform.position, cam.transform.forward) : cam.ScreenPointToRay(ms.position.ReadValue()); Btn best = null; float bk = 1e9f; foreach (var b in btns) { if (!b.Shown || panel && !b.t.IsChildOf(panel)) continue; if (b.Ray(ray.origin, ray.direction, 6, out float d) && d < bk) { bk = d; best = b; } } if (best != null) { best.hot = 1; busy[0] = busy[1] = true; if (Inp.click) best.Press(-1); return; } if (panel) return;
            Thing bt = null; float bs = .20f; foreach (var q in things) { if (!q.On || q.use == null) continue; var v = q.P - ray.origin; float l = Vector3.Dot(v, ray.direction); if (l < 0 || l > 2.3f) continue; float o = (v - ray.direction * l).magnitude - q.r; if (o < bs) { bs = o; bt = q; } } if (bt != null) { bt.hover = 1; busy[0] = busy[1] = true; if (Inp.click || bt.touch) bt.use(1); }
        }
        static void Card(Thing q, Vector3 eye)
        {
            bool on = q != null; if (card.gameObject.activeSelf != on) card.gameObject.SetActive(on); if (!on) { cardFor = null; return; } string a = q.title?.Invoke() ?? "", b = q.info(); if (cardFor != q || cardT.text != a || cardB.text != b) { cardFor = q; cardT.text = a; cardB.text = b; cardT.color = q.col; cardB.ForceMeshUpdate(); float hh = Mathf.Max(.04f, cardB.preferredHeight), tot = hh + .11f; cardBg.localScale = new Vector3(.58f, tot, 1); cardBg.localPosition = new Vector3(0, 0, .02f); cardT.transform.localPosition = new Vector3(0, tot * .5f - .045f, 0); cardB.transform.localPosition = new Vector3(0, tot * .5f - .085f - .05f, 0); cardBg.localScale = new Vector3(.58f, tot, .5f); }
            var p = q.P + Vector3.up * (.30f + cardBg.localScale.y * .5f); var d = p - eye; card.position = Vector3.Lerp(card.position, p, (card.position - p).sqrMagnitude > .5f ? 1 : .2f); card.rotation = Quaternion.LookRotation(d.sqrMagnitude < .01f ? Vector3.forward : d); card.localScale = Vector3.one * Mathf.Clamp(d.magnitude * .85f, .55f, 1.2f);
        }

        // ---------- pots, crates and barrels in your hands
        static readonly Transform[] heldT = new Transform[2]; static readonly int[] heldK = new int[2];
        static bool Prop(int i, Hand h, bool down)
        {
            if (holding[i] == -1)
            {
                var t = heldT[i]; if (t) { t.position = h.pos + h.rot * new Vector3(0, -.10f, .16f); t.rotation = h.rot * Quaternion.Euler(-20, 0, 0); } if (h.grip && !down) return true; holding[i] = 0; if (t) U.Kill(t.gameObject); heldT[i] = null; bool pc = Inp.mode == Inp.Mode.Desktop; var v = pc ? Rig.I.headRot * Vector3.forward * 10 + Vector3.up * 1.4f : h.vel * 1.45f;
                if (pc || h.Speed > 1.5f) { var dir = v.normalized; var aim = Enemy.Aim(h.pos, dir, 12, .84f); if (aim != null) { var to = aim.AimPoint; v = U.Lob(h.pos, to, Mathf.Clamp((to - h.pos).magnitude / Mathf.Max(8, v.magnitude), .2f, 1.2f), 9.8f); } Snd.Play("throw", h.pos, .8f); Inp.Buzz(i, .5f, .06f); } Proj.Fire(PK.Pot, h.pos + (pc || h.Speed > 1.5f ? v.normalized * .15f : Vector3.zero), v, (heldK[i] == 1 ? 34 : 26) * (1 + .12f * Run.floor) * Me.DmgMul(false), 0, heldK[i], i); return true;
            }
            if (!h.gripDown || busy[i] || h.climb || down || Run.phase != Phase.Dungeon) return false; int k = World.Loose(h.pos, Inp.mode == Inp.Mode.Desktop ? .55f : .15f); if (k < 0) return false; string kind = World.TakeLoose(k); heldK[i] = kind == "pot" ? 0 : 1; holding[i] = -1; heldT[i] = U.Go("held", root, Res.Mesh(kind), Res.Char("Props")).transform; heldT[i].localScale = Vector3.one * (kind == "pot" ? .62f : .46f); Snd.Play("grab", h.pos, .8f); Inp.Buzz(i, .6f, .06f); return true;
        }

        // ---------- picking up bombs (Fuselings) and throwing them
        static void Bombs()
        {
            var me = Player.Me; if (me == null) return; for (int i = 0; i < 2; i++)
            {
                var h = Rig.I.hands[i]; if (holding[i] == CameraTablet.Carried) continue; if (holding[i] == -2) { if (!h.grip) holding[i] = 0; continue; } if ((holding[i] == 0 || holding[i] == -1) && Prop(i, h, me.down)) continue; if (holding[i] != 0) { var e = Enemy.Get(holding[i]); if (e == null || e.dead || Time.time - heldAt[i] > .7f && e.state != ES.Held) { holding[i] = 0; continue; } if (!h.grip || me.down) { var v = h.vel * 1.5f; if (h.Speed > 1.6f) { var dir = v.normalized; var t = Enemy.FindBoss(); var aimAt = t != null && Vector3.Dot((t.AimPoint - h.pos).normalized, dir) > .55f ? t : Enemy.Aim(h.pos, dir, 13, .8f); if (aimAt != null && aimAt.id != holding[i]) { var to = aimAt.AimPoint; float tm = Mathf.Clamp((to - h.pos).magnitude / Mathf.Max(7, v.magnitude), .25f, 1.3f); v = U.Lob(h.pos, to, tm, 9.8f); } else v += Vector3.up * 1.2f; } Net.ToHost(Net.Begin(Ev.Drop).I(holding[i]).V(v)); Snd.Play("throw", h.pos, .8f); holding[i] = 0; } continue; }
                if (!h.gripDown || busy[i] || h.climb || me.down) continue; foreach (var e in Enemy.All) if (e is Fuseling && !e.dead && (e.state == ES.Move || e.state == ES.Act || e.state == ES.Stun || e.state == ES.Recover || e.state == ES.Idle) && (e.Center - h.pos).magnitude < .42f * Mathf.Sqrt(e.scale)) { holding[i] = e.id; heldAt[i] = Time.time; Net.ToHost(Net.Begin(Ev.Hold).I(e.id).B(i)); Snd.Play("grab", h.pos, .8f); Inp.Buzz(i, .7f, .08f); break; }
            }
        }

        // ---------- panels
        public static Transform Open(string title, float w, float h, Action<float> tick = null, float dist = .62f)
        {
            Close(); var r = Rig.I; var eye = r.camT.position; var f = r.Flat; panel = new GameObject("panel").transform; panel.SetParent(root, false); panel.position = eye + f * dist + Vector3.down * .06f; panel.rotation = Quaternion.LookRotation(f) * Quaternion.Euler(6, 0, 0); Plank(panel, new Vector3(0, 0, .035f), w + .06f, h + .06f, .04f, Frame, false); Plank(panel, new Vector3(0, 0, .018f), w, h, .02f, Panel, true); if (!string.IsNullOrEmpty(title)) { var t = Text(panel, title, .62f, new Color(1, .86f, .42f), w * .96f); t.transform.localPosition = new Vector3(0, h * .5f - .045f, -.002f); } panelTick = tick; return panel;
        }
        public static void Close() { if (panel) U.Kill(panel.gameObject); panel = null; panelTick = null; Time.timeScale = Main.baseScale; }
        static Btn Row(Transform p, float y, string name, Func<string> val, Action<int> change, float x = 0, float w = .46f)
        {
            Label(p, name, .27f, new Vector2(x - w * .5f + .09f, y), Cream, .20f, TextAlignmentOptions.Left).rectTransform.pivot = new Vector2(.5f, .5f); new Btn(p, new Vector3(x + w * .5f - .185f, y, -.012f), .046f, .046f, "-", Grey, () => { change(-1); Save.Dirty(); }, .40f); var v = Label(p, val(), .25f, new Vector2(x + w * .5f - .105f, y), Color.white, .11f); var b = new Btn(p, new Vector3(x + w * .5f - .026f, y, -.012f), .046f, .046f, "+", Grey, () => { change(1); Save.Dirty(); }, .40f); rows.Add((v, val)); return b;
        }
        static readonly List<(TextMeshPro t, Func<string> v)> rows = new List<(TextMeshPro, Func<string>)>();
        static void Rows(float dt) { foreach (var q in rows) if (q.t) { var s = q.v(); if (q.t.text != s) q.t.text = s; } }
        static string Pc(float v) => Mathf.RoundToInt(v * 100) + "%"; static string OnOff(bool b) => b ? "On" : "Off"; static float Step(float v, int d, float s, float a, float b) => Mathf.Clamp(Mathf.Round((v + d * s) / s) * s, a, b);
        /// <summary>The pause menu: map, boons, settings, leaving.</summary>
        public static void Pause()
        {
            if (panel) { Close(); return; } rows.Clear(); bool run = Run.phase == Phase.Dungeon || Run.phase == Phase.End; var p = Open(run ? "FLOOR " + (Run.floor + 1) + "  -  " + World.bm.name : "BABOON BELOW", 1.02f, .74f, Rows, .60f); if (!Net.Online) Time.timeScale = 0; var s = Save.D; Snd.Ui("click");
            float x = .245f, y = .262f, dy = .053f; Label(p, "SETTINGS", .34f, new Vector2(x, y), new Color(.7f, .9f, 1)); y -= .055f;
            Row(p, y, "Music", () => Pc(s.music), d => s.music = Step(s.music, d, .1f, 0, 1), x); y -= dy; Row(p, y, "Sounds", () => Pc(s.sfx), d => s.sfx = Step(s.sfx, d, .1f, 0, 1), x); y -= dy; Row(p, y, "Turning", () => s.turn == 0 ? "Smooth" : s.turn == 1 ? "Snap 45" : s.turn == 2 ? "Snap 30" : "Off", d => s.turn = (s.turn + d + 4) % 4, x); y -= dy; Row(p, y, "Turn with", () => s.leftHanded ? "Left stick" : "Right stick", d => s.leftHanded = !s.leftHanded, x); y -= dy; Row(p, y, "Comfort blinkers", () => Pc(s.vignette), d => s.vignette = Step(s.vignette, d, .25f, 0, 1), x); y -= dy; Row(p, y, "Weapon angle", () => Mathf.RoundToInt(s.weaponPitch) + "", d => s.weaponPitch = Step(s.weaponPitch, d, 5, 0, 80), x); y -= dy; Row(p, y, "Health display", () => s.hud ? "In view" : "On wrist", d => s.hud = !s.hud, x); y -= dy; Row(p, y, "Vibration", () => OnOff(s.haptics), d => s.haptics = !s.haptics, x); y -= dy; Row(p, y, "Weapon grip", () => s.toggle ? "Tap" : "Hold", d => s.toggle = !s.toggle, x);
            Btn back = new Btn(p, new Vector3(-.36f, -.305f, -.012f), .24f, .075f, "KEEP PLAYING", Green, Close, .32f); if (run) { bool sure = false; Btn q = null; q = new Btn(p, new Vector3(-.125f, -.305f, -.012f), .20f, .075f, Net.role == Net.Role.Client ? "LEAVE GAME" : "GIVE UP RUN", Red, () => { if (!sure) { sure = true; q.label.text = "REALLY?"; return; } Close(); if (Net.role == Net.Role.Client) Party.Alone("You left the game"); else Net.All(Net.Begin(Ev.RunEnd).B(0).B(1)); }, .30f); } else if (Net.Online) new Btn(p, new Vector3(-.125f, -.305f, -.012f), .20f, .075f, Net.IsHost ? "CLOSE GAME" : "LEAVE GAME", Red, () => { Close(); Party.Alone(Net.IsHost ? "You closed your game" : "You left the game"); }, .28f);
            else if (Application.platform != RuntimePlatform.Android || Inp.mode == Inp.Mode.XR) new Btn(p, new Vector3(-.125f, -.305f, -.012f), .20f, .075f, "QUIT GAME", Red, Quit, .30f);
            if (Run.phase == Phase.Dungeon && !Net.Online && Run.floor > 0) new Btn(p, new Vector3(-.10f, -.215f, -.012f), .22f, .075f, "CONTINUE LATER\n<size=70%>Go home, keep the run", Blue, () => { Close(); Run.ToCamp(); }, .25f);
            { int w = Social.Waiting; new Btn(p, new Vector3(-.36f, -.215f, -.012f), .24f, .075f, w > 0 ? "FRIENDS (" + w + ")" : "PLAY TOGETHER", w > 0 ? Gold : Blue, FriendsPanel, .32f); } CodeSign(p, .74f); if (Inp.mode == Inp.Mode.Desktop) new Btn(p, new Vector3(.245f, -.318f, -.012f), .40f, .062f, "SWITCH TO VR", Purple, () => Main.ToVr(true), .28f);
            new Btn(p, new Vector3(0, -.445f, -.012f), .36f, .062f, CameraTablet.Out ? "PUT THE CAMERA AWAY" : "TAKE OUT THE CAMERA", Purple, () => { Close(); CameraTablet.Toggle(); }, .28f);
            // left side: what you are carrying
            var sb = new System.Text.StringBuilder(); if (run) { sb.Append("<color=#FFD36B>Left hand:</color> ").Append(Me.wpn[0].Name).Append("\n<color=#FFD36B>Right hand:</color> ").Append(Me.wpn[1].Name).Append(Me.back.k == WK.Fist ? "" : "\n<color=#FFD36B>On your back:</color> " + Me.back.Name).Append("\n"); int n = 0; foreach (int i in Me.order) { if (Me.boon[i] <= 0) continue; if (n++ >= 13) { sb.Append("\n..."); break; } sb.Append("\n<color=#").Append(ColorUtility.ToHtmlStringRGB(BoonDef.FamCol[(int)BoonDef.All[i].fam])).Append(">").Append(BoonDef.All[i].name).Append(Me.boon[i] > 1 ? " " + Roman(Me.boon[i]) : "").Append("</color>"); } if (n == 0) sb.Append("\nNo boons yet. Clear rooms to find some!"); }
            else sb.Append(Help); var tx = Label(p, sb.ToString(), run ? .235f : .225f, new Vector2(run ? -.375f : -.245f, .285f), Cream, run ? .24f : .47f, TextAlignmentOptions.TopLeft); tx.rectTransform.pivot = new Vector2(.5f, 1); tx.lineSpacing = -8;
            if (run && World.rooms.Count > 0) { var g = new GameObject("map").transform; g.SetParent(p, false); g.localPosition = new Vector3(-.12f, .06f, -.004f); HUD.MapInto(g, .030f, 5, false); }
        }
        /// <summary>A small sign on top of the menu with the code of this game.</summary>
        static void CodeSign(Transform p, float h)
        {
            var g = new GameObject("code").transform; g.SetParent(p, false); g.localPosition = new Vector3(0, h * .5f + .085f, 0); Plank(g, new Vector3(0, 0, .035f), .80f, .115f, .04f, Frame, false); Plank(g, new Vector3(0, 0, .018f), .76f, .085f, .02f, Panel, true); var t = Text(g, "", .62f, new Color(1, .86f, .42f)); t.transform.localPosition = new Vector3(0, 0, -.002f); string was = "?"; Add(new Thing { t = g, r = .01f, tick = dt => { bool on = Party.mode != Party.Mode.Alone && Party.code != ""; string s = on ? "<size=70%><color=#FFF0CC>CODE  </color></size>" + Party.code + "<size=70%><color=#BFFFB0>   " + Player.All.Count + " of 4</color></size>" : Party.Sign; if (s == was) return; was = s; t.text = s; t.fontSize = .62f; PartyUi.Fit(t, .70f); } });
        }
        /// <summary>The friends board, wherever you are.</summary>
        public static void FriendsPanel()
        {
            Close(); var p = Open("PLAY TOGETHER", 1.36f, .90f, null, .78f); if (!Net.Online) Time.timeScale = 0; var g = new GameObject("friends").transform; g.SetParent(p, false); g.localPosition = new Vector3(0, .01f, 0); string key = ""; SocialUi.Reset(); new Btn(p, new Vector3(.58f, .40f, -.012f), .16f, .07f, "CLOSE", Red, Close, .30f); Add(new Thing { t = g, r = .01f, tick = dt => { SocialUi.Near(); string k = SocialUi.Key(); if (k == key) return; key = k; SocialUi.Draw(g); } });
        }
        public static string Help => Inp.mode == Inp.Mode.Desktop ? HelpPc : HelpVr;
        static readonly string HelpPc = "<color=#FFD36B>MOVE</color>  W A S D to walk, the mouse to look. Walk against a block to climb it.\n<color=#FFD36B>FIGHT</color>  Left click swings your right hand, right click your left hand.\n<color=#FFD36B>SPECIAL</color>  Hit things to charge it, then press E (right hand) or F (left hand).\n<color=#FFD36B>SLAM</color>  C smashes the floor with both fists. It stops shockwaves too.\n<color=#FFD36B>PARRY</color>  Hit an enemy right when it glints.\n<color=#FFD36B>SLAP</color>  Hit enemy shots to send them back.\n<color=#FFD36B>USE</color>  Look at a sign, a weapon or a chest and left click.\n<color=#FFD36B>GRAB</color>  Hold G to grab bombs, pots, ivy and vines. Let go to throw.\n<color=#FFD36B>MORE</color>  R swaps with the weapon on your back, Shift frees your hands, H hoots, V takes out the camera, Tab opens this menu.\n<color=#FFD36B>FRIENDS</color>  The Code Machine in the castle opens games with friends and other players.";
        static readonly string HelpVr = "<color=#FFD36B>MOVE</color>  Push off the floor and walls with your hands, like Gorilla Tag. The stick only turns you.\n<color=#FFD36B>FIGHT</color>  Hold grip to draw a weapon and swing it. Let go while swinging to throw it, it comes back.\n<color=#FFD36B>SPECIAL</color>  Hit things to charge it, then pull the trigger.\n<color=#FFD36B>SLAM</color>  Raise both hands over your head and smash the floor. It stops shockwaves too.\n<color=#FFD36B>PARRY</color>  Hit an enemy right when it glints.\n<color=#FFD36B>SLAP</color>  Knock enemy shots back at them.\n<color=#FFD36B>GRAB</color>  Use grip to climb vines and ivy, pull levers, and pick up bombs, pots and crates to throw them.\n<color=#FFD36B>BACK</color>  Reach over your shoulder and squeeze grip to swap with the weapon on your back.\n<color=#FFD36B>CAMERA</color>  Press the left stick in to take it out. Hold it by the ropes, the trigger takes a photo.\n<color=#FFD36B>HOOT</color>  B or Y. Slap a friend's hand for a high five!\n<color=#FFD36B>FRIENDS</color>  The Code Machine in the castle opens games with friends and other players.";
        static void Quit()
        {
            Save.Write(); Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
        public static string Roman(int n) => n switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V", 6 => "VI", _ => n.ToString() };
    }

    /// <summary>Everything that floats in your view: health, bananas, map, boss bar, screen tints.</summary>
    public static class HUD
    {
        public static Transform Root => root; static Transform root, low, top, mapG, combo; static readonly Transform[] chg = new Transform[2], chgF = new Transform[2]; static readonly Material[] chgM = new Material[2]; static readonly float[] warn = new float[2]; static TextMeshPro hpT, banT, golT, bossT, comboT, waitT; static Transform hpF, hpG, bossF, bossG; static Material hpM; static MeshRenderer vig, tun, black; static Material vigM, tunM, blackM; static float yaw, pitch, hpShow = 1, hpGhost = 1, bossGhost = 1, vigA, blackA = 1, blackTo, pulseA, tunA, dirA; static Color pulseC, vigC; public static float slowUntil = -1; static int mapKey; static Transform dirM; static Vector3 hurtFrom; static Quaternion view = Quaternion.identity; static float banPop; static int banWas; static Transform mapA, aim; static TextMeshPro askT, keysT, modeT; static float keysTill;
        const string Keys = "<color=#FFD36B>W A S D</color>  walk\n<color=#FFD36B>MOUSE</color>  look\n<color=#FFD36B>LEFT, RIGHT CLICK</color>  swing, use\n<color=#FFD36B>C</color>  slam   <color=#FFD36B>G</color>  grab\n<color=#FFD36B>E, F</color>  special\n<color=#FFD36B>SHIFT</color>  hands free   <color=#FFD36B>TAB</color>  menu";
        static Transform Q(Transform p, string n, Vector3 at, float w, float h, Color c, int order, string tex = "", bool add = false) { var m = new Material(Res.Fx(tex, add, 8)); m.SetColor(P.Color, c); var g = U.Go(n, p, Shapes.Quad, m); g.transform.localPosition = at; g.transform.localScale = new Vector3(w, h, 1); g.GetComponent<Renderer>().sortingOrder = order; return g.transform; }
        static Material M(Transform t) => t.GetComponent<Renderer>().sharedMaterial;
        static TextMeshPro T(Transform p, string s, float size, Color c, Vector3 at, TextAlignmentOptions al = TextAlignmentOptions.Center) { var t = UI.Text(p, s, size, c, 0, al, true); t.transform.localPosition = at; if (al == TextAlignmentOptions.Left) t.rectTransform.pivot = new Vector2(0, .5f); return t; }
        public static void Init(Transform parent)
        {
            root = new GameObject("HUD").transform; root.SetParent(parent, false); low = new GameObject("low").transform; low.SetParent(root, false); top = new GameObject("boss").transform; top.SetParent(root, false); mapG = new GameObject("map").transform; mapG.SetParent(root, false); combo = new GameObject("combo").transform; combo.SetParent(root, false); blackA = 1; blackTo = 0; vigA = pulseA = tunA = 0; slowUntil = -1; mapKey = 0; mapA = null; banWas = 0;
            Q(low, "back", new Vector3(.025f, 0, 0), .36f, .046f, new Color(.05f, .03f, .04f, .75f), 100); hpG = Q(low, "ghost", Vector3.zero, .34f, .030f, new Color(1, .85f, .5f, .9f), 101); hpF = Q(low, "fill", Vector3.zero, .34f, .030f, Color.white, 102); hpM = M(hpF); Q(low, "heart", new Vector3(-.178f, 0, 0), .070f, .070f, new Color(1, .30f, .28f), 103, "icons"); Uv(low.Find("heart"), 4); hpT = T(low, "", .27f, Color.white, new Vector3(.025f, 0, 0));
            var bi = Q(low, "banana", new Vector3(-.13f, -.050f, 0), .046f, .046f, new Color(1, .85f, .25f), 103, "icons"); Uv(bi, 3); banT = T(low, "0", .32f, new Color(1, .92f, .55f), new Vector3(-.100f, -.050f, 0), TextAlignmentOptions.Left); var gi = Q(low, "golden", new Vector3(.045f, -.050f, 0), .046f, .046f, new Color(1, .62f, .10f), 103, "icons"); Uv(gi, 6); golT = T(low, "0", .32f, new Color(1, .75f, .25f), new Vector3(.075f, -.050f, 0), TextAlignmentOptions.Left);
            Q(top, "back", Vector3.zero, .92f, .046f, new Color(.05f, .03f, .04f, .8f), 100); bossG = Q(top, "ghost", Vector3.zero, .90f, .030f, new Color(1, .9f, .6f, .9f), 101); bossF = Q(top, "fill", Vector3.zero, .90f, .030f, new Color(.95f, .22f, .20f), 102); bossT = T(top, "", .62f, new Color(1, .86f, .6f), new Vector3(0, .062f, 0)); comboT = T(combo, "", .8f, new Color(1, .85f, .3f), Vector3.zero); waitT = T(root, "", .42f, Color.white, Vector3.zero);
            for (int i = 0; i < 2; i++) { chg[i] = new GameObject("charge").transform; chg[i].SetParent(root, false); Q(chg[i], "b", Vector3.zero, .094f, .016f, new Color(.05f, .03f, .04f, .7f), 98).GetComponent<Renderer>().sharedMaterial.SetFloat(P.ZT, 4); chgF[i] = Q(chg[i], "f", Vector3.zero, .088f, .010f, Color.white, 99); chgM[i] = M(chgF[i]); chgM[i].SetFloat(P.ZT, 4); }
            var cam = Rig.I.camT; vig = Ring(cam, out vigM, 41, 27, 50); tun = Ring(cam, out tunM, 40, 24, 38); blackM = new Material(Res.Fx("", false, 8)); blackM.SetColor(P.Color, new Color(.01f, .008f, .012f)); vigM.SetColor(P.Color, Color.clear); tunM.SetColor(P.Color, Color.clear); var bs = UnityEngine.Object.Instantiate(Shapes.Sphere); bs.bounds = new Bounds(Vector3.zero, Vector3.one * 9); black = U.Go("black", cam, bs, blackM).GetComponent<MeshRenderer>(); black.transform.localScale = Vector3.one * .3f; black.sortingOrder = 50; dirM = Q(root, "hurt dir", Vector3.zero, .5f, .16f, new Color(1, .12f, .08f, 0), 60, "fx_glow", true); yaw = Rig.I.Yaw; Shut(); askT = keysT = modeT = null; aim = null; if (Inp.mode == Inp.Mode.Desktop) { askT = T(root, "CLICK TO PLAY", 1.7f, new Color(1, .84f, .35f), Vector3.zero); keysT = T(root, Keys, .50f, Color.white, Vector3.zero, TextAlignmentOptions.Left); keysT.lineSpacing = 12; modeT = T(root, "PRIVATE TEST MODE  -  PC", .44f, new Color(1, .75f, .35f, .85f), Vector3.zero); aim = Q(root, "aim", Vector3.zero, .016f, .016f, new Color(1, 1, 1, .75f), 104, "fx_blob"); keysTill = 0; }
        }
        /// <summary>Playing goes on in VR: the keyboard help is not needed any more.</summary>
        public static void PcOff() { foreach (var t in new[] { askT, keysT, modeT }) if (t) U.Kill(t.gameObject); if (aim) U.Kill(aim.gameObject); askT = keysT = modeT = null; aim = null; }
        /// <summary>One picture from the icon sheet that is drawn on top of everything.</summary>
        public static Transform Icon(Transform p, int i, float size, Color c, int order) { var t = Q(p, "icon", Vector3.zero, size, size, c, order, "icons"); Uv(t, i); return t; }
        static void Uv(Transform t, int i) { var m = UnityEngine.Object.Instantiate(Shapes.Quad); float x = i % 4 * .25f, y = 1 - (i / 4 + 1) * .25f; m.uv = new[] { new Vector2(x, y), new Vector2(x + .25f, y), new Vector2(x + .25f, y + .25f), new Vector2(x, y + .25f) }; t.GetComponent<MeshFilter>().sharedMesh = m; }
        static MeshRenderer Ring(Transform cam, out Material m, int order, float a0, float a1)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var ix = new List<int>(); const int n = 32; const float z = .22f; float[] r = { Mathf.Tan(a0 * Mathf.Deg2Rad) * z, Mathf.Tan(a1 * Mathf.Deg2Rad) * z, Mathf.Tan(82 * Mathf.Deg2Rad) * z }; float[] al = { 0, .85f, 1 }; for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n; for (int k = 0; k < 3; k++) { v.Add(new Vector3(Mathf.Cos(a) * r[k], Mathf.Sin(a) * r[k], z)); c.Add(new Color(1, 1, 1, al[k])); } if (i < n) for (int k = 0; k < 2; k++) { int q = i * 3 + k; ix.AddRange(new[] { q, q + 1, q + 4, q, q + 4, q + 3 }); } }
            var me = new Mesh { name = "vignette" }; me.SetVertices(v); me.SetColors(c); me.SetUVs(0, new Vector2[v.Count]); me.SetTriangles(ix, 0); me.bounds = new Bounds(Vector3.zero, Vector3.one * 9); m = new Material(Res.Fx("", false, 8)); m.SetColor(P.Color, Color.clear); var g = U.Go("vignette", cam, me, m); var mr = g.GetComponent<MeshRenderer>(); mr.sortingOrder = order; g.SetActive(false); return mr;
        }

        // ---------- things other code can trigger
        public static void Pulse(Color c, float a) { pulseC = c; pulseA = Mathf.Max(pulseA, a); }
        public static void Hurt(Vector3 from, float frac) { vigC = new Color(.85f, .05f, .04f); vigA = Mathf.Clamp01(Mathf.Max(vigA, .55f + frac * 2)); hurtFrom = from; dirA = 1; }
        public static void ChargeWarn(int i) { warn[i] = 1; }
        /// <summary>Quick blink to black.</summary>
        public static void Fade(float hold) { blackA = 1 + hold * 3; }
        public static void Shut() { blackA = 1; blackTo = 1; } public static void Black(bool on) { blackTo = on ? 1 : 0; } public static bool IsBlack => blackA >= 1;
        public static string wait = "";
        public static void Put(Transform t, Vector3 o) { var p = Rig.I.camT.position + view * o; t.SetPositionAndRotation(p, Quaternion.LookRotation(p - Rig.I.camT.position, view * Vector3.up)); }
        static void Fill(Transform t, float w, float f, float x0) { f = Mathf.Clamp01(f); var s = t.localScale; s.x = Mathf.Max(.0001f, w * f); t.localScale = s; var p = t.localPosition; p.x = x0 - w * .5f + w * f * .5f; t.localPosition = p; }

        public static void Tick(float dt)
        {
            var r = Rig.I; var me = Player.Me; if (me == null || !root) return; var f = r.camT.rotation * Vector3.forward; float ty = U.YawOf(f.Flat().sqrMagnitude > .03f ? f : r.Flat), tp = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(f.y, -1, 1)) * Mathf.Rad2Deg, -40, 40); if (Inp.mode != Inp.Mode.XR) { yaw = ty; pitch = tp; } else { float dy = Mathf.DeltaAngle(yaw, ty), dp = Mathf.DeltaAngle(pitch, tp); yaw += Mathf.Sign(dy) * Mathf.Max(0, Mathf.Abs(dy) - 5) * U.Damp(7, dt) + dy * U.Damp(1.1f, dt); pitch += Mathf.Sign(dp) * Mathf.Max(0, Mathf.Abs(dp) - 6) * U.Damp(7, dt) + dp * U.Damp(1.1f, dt); } view = Quaternion.Euler(pitch, yaw, 0); if (Inp.mode != Inp.Mode.XR) view = r.camT.rotation;
            // slow effects wear off
            if (slowUntil > 0 && Time.time > slowUntil) { slowUntil = -1; r.speedMul = 1; }
            bool run = Run.phase == Phase.Dungeon || Run.phase == Phase.End || Run.sparring, show = run && !UI.PanelOpen && blackA < .9f; low.gameObject.SetActive(show); if (show)
            {
                if (Save.D.hud || Inp.mode != Inp.Mode.XR) { Put(low, new Vector3(0, -.47f, 1.06f)); low.localScale = Vector3.one; } else { var h = r.hands[Save.D.leftHanded ? 1 : 0]; var p = h.pos - h.Fwd * .05f + h.rot * Vector3.up * .08f; low.SetPositionAndRotation(p, Quaternion.LookRotation(p - r.camT.position)); low.localScale = Vector3.one * .42f; }
                float k = me.hp / Mathf.Max(1, me.maxHp); hpShow = Mathf.Lerp(hpShow, k, U.Damp(14, dt)); hpGhost = hpGhost > hpShow ? Mathf.MoveTowards(hpGhost, hpShow, dt * .35f) : hpShow; Fill(hpF, .34f, hpShow, .025f); Fill(hpG, .34f, hpGhost, .025f); hpM.SetColor(P.Color, k < .3f ? Color.Lerp(new Color(1, .2f, .15f), new Color(1, .6f, .5f), Mathf.PingPong(Time.time * 3, 1)) : k < .6f ? new Color(1, .70f, .25f) : new Color(.45f, .88f, .38f)); Num(hpT, ref hpN, Mathf.CeilToInt(me.hp) * 10000 + Mathf.RoundToInt(me.maxHp), v => v / 10000 + " / " + v % 10000); if (Me.bananas != banWas) { if (Me.bananas > banWas) banPop = 1; banWas = Me.bananas; banT.text = banWas.ToString(); } banPop = Mathf.MoveTowards(banPop, 0, dt * 5); banT.transform.localScale = Vector3.one * (1 + .35f * banPop); Num(golT, ref golN, Save.D.golden, v => v.ToString());
            }
            // boss bar
            var bs = run ? Enemy.FindBoss() : null; bool tb = bs != null && bs.state != ES.Spawn && !UI.PanelOpen; top.gameObject.SetActive(tb); if (tb) { Put(top, new Vector3(0, .46f, 1.5f)); float k = bs.Hp01; bossGhost = bossGhost > k ? Mathf.MoveTowards(bossGhost, k, dt * .18f) : k; Fill(bossF, .90f, k, 0); Fill(bossG, .90f, bossGhost, 0); if (bossT.text != bs.d.name) bossT.text = bs.d.name; }
            // map
            bool mp = run && Run.phase == Phase.Dungeon && !Run.InFight && show && Save.D.hud && World.ready && World.cur != null; mapG.gameObject.SetActive(mp); if (mp) { Put(mapG, new Vector3(.50f, -.40f, 1.05f)); int key = World.cur.id + 1; foreach (var q in World.rooms) key = key * 7 + (q.seen ? 1 : 0) + (int)q.state * 2; if (key != mapKey) { mapKey = key; if (mapA) U.Kill(mapA.gameObject); mapA = new GameObject("m").transform; mapA.SetParent(mapG, false); MapInto(mapA, .036f, 2, true); } }
            // combo
            int c = Arms.I.combo; bool cb = c >= 4 && show; combo.gameObject.SetActive(cb); if (cb) { Put(combo, new Vector3(.52f, .06f, 1.15f)); Num(comboT, ref comboN, c, v => v + "<size=55%> HITS"); combo.localScale = Vector3.one * (1 + .3f * Mathf.Clamp01(1 - (Time.time - Arms.I.comboAt) * 6)); comboT.color = c >= 30 ? new Color(1, .45f, .3f) : c >= 15 ? new Color(1, .7f, .25f) : new Color(1, .92f, .5f); }
            bool wt = !string.IsNullOrEmpty(wait); waitT.gameObject.SetActive(wt); if (wt) { Put(waitT.transform, new Vector3(0, -.16f, 1.2f)); if (waitT.text != wait) waitT.text = wait; }
            // playing with keyboard and mouse: how to start, the keys and a small dot to aim with
            if (askT) { float hv = Mathf.Tan(r.cam.fieldOfView * .5f * Mathf.Deg2Rad) * 1.2f; Put(modeT.transform, new Vector3(0, hv - .055f, 1.2f)); bool ok = !UI.PanelOpen && blackA < .5f && Run.phase != Phase.Loading, ask = ok && !Inp.locked, keys = ok && (ask || Run.phase == Phase.Camp || Time.unscaledTime < keysTill); if (Run.phase == Phase.Camp || ask) keysTill = Time.unscaledTime + 25; askT.gameObject.SetActive(ask); if (ask) { Put(askT.transform, new Vector3(0, .10f, 1.2f)); askT.transform.localScale = Vector3.one * (1 + .04f * Mathf.Sin(Time.unscaledTime * 4)); } keysT.gameObject.SetActive(keys); if (keys) { float hh = Mathf.Tan(r.cam.fieldOfView * .5f * Mathf.Deg2Rad) * 1.2f; Put(keysT.transform, new Vector3(-hh * r.cam.aspect + .10f, -hh + .27f, 1.2f)); } aim.gameObject.SetActive(ok && Inp.locked); if (ok && Inp.locked) Put(aim, new Vector3(0, 0, 1.1f)); }
            // charge bars above the hands
            for (int i = 0; i < 2; i++) { var a = Arms.I.arm[i]; var d = a.Active.D; float k = a.Drawn ? a.charge : a.W.k == WK.Fist ? a.charge : 0; bool on = show && !Inp.away && !me.down && !a.thrown && (a.Drawn || a.W.k == WK.Fist && (k > .98f || warn[i] > 0) && Run.InFight); chg[i].gameObject.SetActive(on); warn[i] = Mathf.MoveTowards(warn[i], 0, dt * 3); if (!on) continue; var p = a.h.pos + Vector3.up * .085f - (a.h.pos - r.camT.position).normalized * .02f; chg[i].SetPositionAndRotation(p, Quaternion.LookRotation(p - r.camT.position)); Fill(chgF[i], .088f, k, 0); float need = d.Caster ? d.cost : 1; chgM[i].SetColor(P.Color, warn[i] > 0 ? new Color(1, .2f, .15f) : k >= need - .001f ? Color.Lerp(new Color(1, .85f, .3f), Color.white, .5f + .5f * Mathf.Sin(Time.time * 9)) : new Color(.55f, .65f, .8f)); }
            // screen tints
            vigA = Mathf.MoveTowards(vigA, 0, dt * 1.6f); pulseA = Mathf.MoveTowards(pulseA, 0, dt * 1.8f); float lowHp = run && !me.down && me.hp < me.maxHp * .3f ? .30f + .14f * Mathf.Sin(Time.time * 6) : me.down ? .65f : 0; float va = Mathf.Max(vigA, Mathf.Max(lowHp, pulseA)); bool von = va > .01f; if (vig.gameObject.activeSelf != von) vig.gameObject.SetActive(von); if (von) vigM.SetColor(P.Color, (pulseA > vigA && pulseA > lowHp ? pulseC : new Color(.80f, .04f, .03f)).A(va * .8f));
            float want = 0; if (Inp.mode == Inp.Mode.XR && Save.D.vignette > 0) want = Mathf.Clamp01((r.vel.magnitude - 1.6f) / 5) * Save.D.vignette; tunA = Mathf.MoveTowards(tunA, want, dt * 3); bool ton = tunA > .02f; if (tun.gameObject.activeSelf != ton) tun.gameObject.SetActive(ton); if (ton) tunM.SetColor(P.Color, new Color(0, 0, 0, tunA));
            dirA = Mathf.MoveTowards(dirA, 0, dt * 1.3f); bool don = dirA > .02f; dirM.gameObject.SetActive(don); if (don) { var l = Quaternion.Inverse(r.camT.rotation) * (hurtFrom - r.camT.position); float a = Mathf.Atan2(l.x, l.z); var q = new Vector3(Mathf.Sin(a) * .42f, Mathf.Cos(a) * .30f - .05f, .9f); dirM.SetPositionAndRotation(r.camT.position + r.camT.rotation * q, r.camT.rotation * Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg)); M(dirM).SetColor(P.Color, new Color(1, .12f, .08f, dirA)); }
            blackA = Mathf.MoveTowards(blackA, blackTo, dt * (blackTo > blackA ? 4 : 2.4f)); bool bon = blackA > .004f; if (black.gameObject.activeSelf != bon) black.gameObject.SetActive(bon); if (bon) blackM.SetColor(P.Color, new Color(.01f, .008f, .012f, Mathf.Clamp01(blackA)));
        }
        static int hpN = -1, golN = -1, comboN = -1; static void Num(TextMeshPro t, ref int old, int v, Func<int, string> s) { if (old == v && t.text.Length > 0) return; old = v; t.text = s(v); }

        // ---------- map
        /// <summary>Draws the rooms you know about. The map is two small meshes: squares and icons.</summary>
        public static void MapInto(Transform parent, float s, int range, bool follow)
        {
            var va = new List<Vector3>(); var ca = new List<Color>(); var ia = new List<int>(); var vb = new List<Vector3>(); var cb = new List<Color>(); var ub = new List<Vector2>(); var ib = new List<int>(); void Sq(float x, float y, float w, float h, Color c) { int k = va.Count; va.Add(new Vector3(x - w, y - h)); va.Add(new Vector3(x + w, y - h)); va.Add(new Vector3(x + w, y + h)); va.Add(new Vector3(x - w, y + h)); for (int i = 0; i < 4; i++) ca.Add(c); ia.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 }); }
            void Ic(float x, float y, float w, int i, Color c) { int k = vb.Count; vb.Add(new Vector3(x - w, y - w, -.001f)); vb.Add(new Vector3(x + w, y - w, -.001f)); vb.Add(new Vector3(x + w, y + w, -.001f)); vb.Add(new Vector3(x - w, y + w, -.001f)); float u = i % 4 * .25f, v = 1 - (i / 4 + 1) * .25f; ub.Add(new Vector2(u, v)); ub.Add(new Vector2(u + .25f, v)); ub.Add(new Vector2(u + .25f, v + .25f)); ub.Add(new Vector2(u, v + .25f)); for (int q = 0; q < 4; q++) cb.Add(c); ib.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 }); }
            var cur = World.cur; Vector2 mid = cur.cell; if (!follow) { Vector2 lo = Vector2.one * 99, hi = -lo; foreach (var q in World.rooms) if (Known(q)) { lo = Vector2.Min(lo, q.cell); hi = Vector2.Max(hi, q.cell); } mid = (lo + hi) * .5f; } foreach (var l in World.links) { if (!Known(l.a) || !Known(l.b) || l.secret && !l.opened || !l.a.seen && !l.b.seen) continue; var a = (Vector2)l.a.cell - mid; var b = (Vector2)l.b.cell - mid; if (follow && (Mathf.Max(Mathf.Abs(a.x), Mathf.Abs(a.y)) > range || Mathf.Max(Mathf.Abs(b.x), Mathf.Abs(b.y)) > range)) continue; var m = (a + b) * .5f * s; Sq(m.x, m.y, l.dir % 2 == 1 ? s * .2f : s * .07f, l.dir % 2 == 1 ? s * .07f : s * .2f, new Color(.75f, .70f, .62f, .8f)); }
            foreach (var q in World.rooms) { if (!Known(q)) continue; var p = (Vector2)q.cell - mid; if (follow && Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y)) > range) continue; bool here = q == cur; Sq(p.x * s, p.y * s, s * .40f, s * .40f, here ? new Color(1, .95f, .75f, .95f) : new Color(.10f, .08f, .09f, .85f)); Sq(p.x * s, p.y * s, s * .34f, s * .34f, q.state == RS.Done || q.seen && !q.Fight ? new Color(.33f, .40f, .34f, .92f) : q.seen ? new Color(.62f, .25f, .2f, .92f) : new Color(.24f, .20f, .24f, .85f)); bool empty = q.type == RT.Start || q.state == RS.Done && q.Fight && q.type != RT.Boss; if (!empty) Ic(p.x * s, p.y * s, s * .30f, World.Emblem(q), World.TypeCol(q.type).A(q.seen ? .75f : 1)); }
            var me = new Mesh { name = "map" }; me.SetVertices(va); me.SetColors(ca); me.SetUVs(0, new Vector2[va.Count]); me.SetTriangles(ia, 0); me.RecalculateBounds(); var g = U.Go("map squares", parent, me, Res.Fx("", false, 8)); g.GetComponent<Renderer>().sortingOrder = 100; if (vb.Count == 0) return; var mi = new Mesh { name = "map icons" }; mi.SetVertices(vb); mi.SetColors(cb); mi.SetUVs(0, ub); mi.SetTriangles(ib, 0); mi.RecalculateBounds(); g = U.Go("map icons", parent, mi, Res.Fx("icons", false, 8)); g.GetComponent<Renderer>().sortingOrder = 101;
        }
        static bool Known(Room q) { if (q.seen) return true; if (q.type == RT.Secret) return false; foreach (var l in q.links) if (l.Other(q).seen) return true; return false; }
    }
}
