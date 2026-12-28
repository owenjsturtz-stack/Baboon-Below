using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    public enum EK { Gloop, Rattler, Flapjaw, Sporeling, Shellback, Fuseling, Hexer, Skitter, Mimic, Mossjaw, Magmaw, King, Dummy, Guard, Wisp, Thief, Brute, Widow }
    public enum ES { Spawn, Idle, Move, Wind, Act, Recover, Stun, Held, Flung, Hide, Dead }
    public enum El { None, Giant, Blazing, Frosty, Shielded, Vampiric, Splitter }

    public sealed class EDef
    {
        public static bool IsBoss(EK k) => k >= EK.Mossjaw && k <= EK.King || k == EK.Widow;
        public string name, model, snd = "hit", chunk = "p_rock", idle; public float hp, dmg, speed, r, h, weight = 1, turn = 420; public int bananas = 2, cost = 2, from; public bool fly; public Color col; public float glintAt = .28f, lit = 1;
        public static readonly EDef[] All = {
            new EDef { name = "Gloop", model = "Gloop", hp = 32, dmg = 8, speed = 1.9f, r = .36f, h = .5f, weight = .8f, cost = 2, bananas = 1, col = new Color(.45f,.95f,.6f), chunk = "p_spore" },
            new EDef { name = "Rattler", model = "Rattler", hp = 46, dmg = 12, speed = 1.7f, r = .28f, h = 1.2f, weight = 1, cost = 3, bananas = 2, col = new Color(.95f,.9f,.75f), snd = "hit_bone", chunk = "p_bone", idle = "rattle" },
            new EDef { name = "Flapjaw", model = "Flapjaw", hp = 22, dmg = 9, speed = 3.2f, r = .28f, h = .4f, weight = .5f, cost = 2, bananas = 1, fly = true, col = new Color(.75f,.4f,.9f), from = 0 },
            new EDef { name = "Sporeling", model = "Sporeling", hp = 34, dmg = 9, speed = 1.5f, r = .30f, h = .7f, weight = .8f, cost = 3, bananas = 2, col = new Color(1f,.45f,.35f), chunk = "p_spore", from = 0 },
            new EDef { name = "Shellback", model = "Shellback", hp = 85, dmg = 16, speed = 1.0f, r = .42f, h = .7f, weight = 2.6f, cost = 5, bananas = 4, col = new Color(.6f,.65f,.8f), turn = 160, from = 1, lit = 1.35f, idle = "snort" },
            new EDef { name = "Fuseling", model = "Fuseling", hp = 18, dmg = 18, speed = 2.7f, r = .24f, h = .6f, weight = .55f, cost = 2, bananas = 1, col = new Color(1f,.7f,.25f), from = 1 },
            new EDef { name = "Hexer", model = "Hexer", hp = 52, dmg = 9, speed = 1.2f, r = .30f, h = 1.35f, weight = 1, cost = 5, bananas = 4, col = new Color(1f,.4f,.85f), from = 2, lit = 1.35f },
            new EDef { name = "Skitter", model = "Skitter", hp = 38, dmg = 11, speed = 3.1f, r = .36f, h = .45f, weight = .9f, cost = 3, bananas = 2, col = new Color(1f,.5f,.2f), turn = 700, from = 2, lit = 1.5f, idle = "skitter" },
            new EDef { name = "Mimic", model = "Mimic", hp = 150, dmg = 15, speed = 2.3f, r = .38f, h = .6f, weight = 2, cost = 9, bananas = 14, col = new Color(1f,.8f,.3f), snd = "hit_rock", from = 99 },
            new EDef { name = "OLD MOSSJAW", model = "Mossjaw", hp = 1650, dmg = 17, speed = .9f, r = 1.25f, h = 3.3f, weight = 99, bananas = 40, col = new Color(.4f,1f,.85f), snd = "hit_rock", turn = 70, from = 99, lit = 1.8f },
            new EDef { name = "MAGMAW", model = "Magmaw", hp = 2800, dmg = 17, speed = 0, r = .9f, h = 4f, weight = 99, bananas = 55, col = new Color(1f,.55f,.15f), snd = "hit_rock", turn = 120, from = 99 },
            new EDef { name = "THE MANDRILL KING", model = "King", hp = 4600, dmg = 18, speed = 2.2f, r = .8f, h = 2.2f, weight = 99, bananas = 100, col = new Color(1f,.8f,.3f), snd = "hit_heavy", turn = 200, from = 99 },
            new EDef { name = "Dummy", model = null, hp = 100000, dmg = 0, speed = 0, r = .3f, h = 1.3f, weight = 99, bananas = 0, col = new Color(1f,.85f,.5f), from = 99 },
            new EDef { name = "Royal Guard", model = "Guard", hp = 74, dmg = 15, speed = 1.55f, r = .32f, h = 1.35f, weight = 1.9f, cost = 6, bananas = 5, col = new Color(.75f,.85f,1f), snd = "hit_heavy", chunk = "p_shard", turn = 260, from = 2, lit = 1.35f, idle = "armor" },
            new EDef { name = "Ice Spirit", model = "Wisp", hp = 34, dmg = 9, speed = 2.1f, r = .26f, h = .5f, weight = .6f, cost = 4, bananas = 3, fly = true, col = new Color(.55f,.9f,1f), snd = "ice_hit", chunk = "p_shard", from = 1, idle = "ice_cast" },
            new EDef { name = "Banana Thief", model = "Thief", hp = 62, dmg = 4, speed = 3.7f, r = .27f, h = .8f, weight = .8f, cost = 3, bananas = 3, col = new Color(1f,.85f,.35f), turn = 900, from = 99, lit = 1.3f, idle = "laugh" },
            new EDef { name = "Swamp Brute", model = "Brute", hp = 118, dmg = 18, speed = 1.1f, r = .46f, h = 1.55f, weight = 3, cost = 7, bananas = 6, col = new Color(.65f,.9f,.4f), snd = "hit_heavy", turn = 190, from = 1, lit = 1.3f, idle = "growl" },
            new EDef { name = "VELVET WIDOW", model = "Widow", hp = 2400, dmg = 16, speed = 2.5f, r = 1.0f, h = 2.0f, weight = 99, bananas = 50, col = new Color(1f,.55f,.95f), snd = "spider", chunk = "p_shard", turn = 150, from = 99, lit = 1.45f } };
    }

    /// <summary>A monster. The host thinks for it; every headset animates it and checks if it hits its own player.</summary>
    public abstract class Enemy
    {
        // ---------- body parts
        public sealed class Bone
        {
            public Transform t; public Quaternion rest, p, pinv; public Vector3 restP, restScale; public float ps = 1;
            public void Rot(float x, float y = 0, float z = 0) => t.localRotation = pinv * Quaternion.Euler(x, y, z) * p * rest;
            public void Rot(Quaternion q) => t.localRotation = pinv * q * p * rest;
            public void Pos(Vector3 o) => t.localPosition = restP + pinv * o / ps;
            public void Scale(float x, float y, float z) => t.localScale = Vector3.Scale(restScale, new Vector3(x, y, z));
            public void Reset() { t.localRotation = rest; t.localPosition = restP; t.localScale = restScale; }
        }
        public sealed class Part { public Transform t; public Vector3 o; public float r, mul = 1; public bool weak, off; public string tag; public Vector3 P => t.TransformPoint(o); }
        sealed class Body { public GameObject go; public Dictionary<string, Bone> bones = new Dictionary<string, Bone>(); public Material mat; public Renderer rend; public Transform shadow, bar, barFill; public Material barMat; }
        static readonly Dictionary<EK, Stack<Body>> pool = new Dictionary<EK, Stack<Body>>();
        public static readonly List<Enemy> All = new List<Enemy>(); static readonly List<Corpse> corpses = new List<Corpse>(); static int nextId = 1; public static void Forget() { All.Clear(); pool.Clear(); corpses.Clear(); }
        sealed class Corpse { public Body b; public EK k; public Vector3 p, v; public Quaternion r; public float t, life, scale; public Vector3 spin; }

        public int id, sub, tgt; public EK kind; public EDef d; public El elite; public Vector3 pos, kv, aim, vel; public float yaw, hp, maxHp, scale = 1, t0, radius, dmgMul = 1; public ES state = ES.Spawn; public bool dead, reveal; Vector3 netPos; float netYaw; bool hasNet;
        Body body; protected Transform root; protected Material mat; protected readonly List<Part> parts = new List<Part>(); public readonly Dictionary<int, float> cds = new Dictionary<int, float>();
        protected float phase, move, flash, hitStop, squash, struckAt, stunFor = 1, cool, retarget, wob, stuck, highT; protected bool struck; float idleAt, burnDps, burnUntil, burnTick, chill, frozenUntil, freezeImm, flinchAt, barT, probeAt, hpShown, spreadAt; protected float shieldHp; bool fxBurn, fxFrozen, fxShield; GameObject shieldGo; protected Room room;
        public bool Boss => EDef.IsBoss(kind); public virtual Vector3 Center => pos + Vector3.up * (d.fly ? 0 : d.h * .5f * scale); public virtual Vector3 AimPoint => Center; public virtual float Bound => Mathf.Max(d.r, d.h * .6f) * scale + .2f; public bool Frozen => fxFrozen; public bool Burning => fxBurn; public virtual bool Hittable => state != ES.Held && (state != ES.Spawn || T > .55f) ; public string HitSound => d.snd; public float T => Net.Clock - t0; public float Hp01 => Mathf.Clamp01(hp / maxHp); public Transform Root => root;
        public virtual bool ParryOpen => false; protected float Spd => Curse.Speed * (elite != El.None ? 1.08f : 1);

        // ---------- making and finding
        public static Enemy Get(int id) { foreach (var e in All) if (e.id == id) return e; return null; }
        static readonly List<Enemy> near = new List<Enemy>();
        public static List<Enemy> Near(Vector3 p, float r) { var l = new List<Enemy>(); foreach (var e in All) if (!e.dead && e.Hittable) { var c = e.Center; float h = (c - p).Flat().magnitude - e.d.r * e.scale; if (h < r && Mathf.Abs(c.y - p.y) < r + e.d.h * e.scale) l.Add(e); } return l; }
        public static Enemy Nearest(Vector3 p, float r, Enemy not, HashSet<int> skip = null) { Enemy b = null; float bd = r * r; foreach (var e in All) { if (e.dead || e == not || !e.Hittable || e.state == ES.Hide || skip != null && skip.Contains(e.id)) continue; float q = (e.Center - p).sqrMagnitude; if (q < bd) { bd = q; b = e; } } return b; }
        /// <summary>The enemy closest to where you point.</summary>
        public static Enemy Aim(Vector3 p, Vector3 dir, float range, float cone) { Enemy b = null; float bs = -1; foreach (var e in All) { if (e.dead || !e.Hittable || e.state == ES.Hide) continue; var v = e.AimPoint - p; float l = v.magnitude; if (l > range || l < .05f) continue; float c = Vector3.Dot(v / l, dir); if (c < cone) continue; float s = c - l * .012f; if (s > bs && !Physics.Linecast(p, e.AimPoint, K.Sight)) { bs = s; b = e; } } return b; }
        public static Enemy FindBoss() { foreach (var e in All) if (e.Boss && !e.dead) return e; return null; }
        public static int Alive { get { int n = 0; foreach (var e in All) if (!e.dead && e.kind != EK.Dummy && e.state != ES.Hide) n++; return n; } }

        /// <summary>Host only: puts a monster into the room.</summary>
        public static int Spawn(EK k, Vector3 p, float yaw, El el, float hpMul, float dmgMul, float scale = 1, ES first = ES.Spawn)
        {
            int id = nextId++; if (el == El.Giant) { hpMul *= 1.9f; scale *= 1.4f; dmgMul *= 1.25f; } else if (el != El.None) { hpMul *= 1.7f; scale *= 1.18f; dmgMul *= 1.1f; }
            Net.All(Net.Begin(Ev.Spawn).I(id).B((int)k).V(p).S((int)yaw).B((int)el).F(EDef.All[(int)k].hp * hpMul).F(dmgMul).F(scale).F(Net.Clock).B((int)first)); return id;
        }
        public static void ReadSpawn(Buf b)
        {
            int id = b.I(); var k = (EK)b.B(); if (Get(id) != null) return; Enemy e = k switch { EK.Gloop => new Gloop(), EK.Rattler => new Rattler(), EK.Flapjaw => new Flapjaw(), EK.Sporeling => new Sporeling(), EK.Shellback => new Shellback(), EK.Fuseling => new Fuseling(), EK.Hexer => new Hexer(), EK.Skitter => new Skitter(), EK.Mimic => new Mimic(), EK.Mossjaw => new Mossjaw(), EK.Magmaw => new Magmaw(), EK.King => new King(), EK.Guard => new Guard(), EK.Wisp => new Wisp(), EK.Thief => new Thief(), EK.Brute => new Brute(), EK.Widow => new Widow(), _ => new Dummy() };
            e.id = id; e.kind = k; e.d = EDef.All[(int)k]; e.pos = e.netPos = b.V(); e.yaw = e.netYaw = b.S(); e.elite = (El)b.B(); e.hp = e.maxHp = e.hpShown = b.F(); e.dmgMul = b.F(); e.scale = b.F(); e.t0 = b.F(); e.state = (ES)b.B(); if (id >= nextId) nextId = id + 1; e.radius = e.d.r * e.scale; e.phase = U.Rand * 6; e.cool = U.R(.4f, 1.4f); e.wob = U.Rand * 9; e.room = World.At(e.pos); e.Build(); All.Add(e); e.Setup(); if (e.elite == El.Shielded) e.shieldHp = e.maxHp * .35f; e.Entered();
        }
        /// <summary>Describes this monster to a friend who joins later.</summary>
        public void WriteSpawn(Buf b) => b.I(id).B((int)kind).V(pos).S((int)yaw).B((int)elite).F(maxHp).F(dmgMul).F(scale).F(t0).B((int)state);
        void Build()
        {
            if (!pool.TryGetValue(kind, out var st)) pool[kind] = st = new Stack<Body>();
            if (st.Count > 0) { body = st.Pop(); body.go.SetActive(true); foreach (var x in body.bones.Values) x.Reset(); } else body = NewBody(kind);
            root = body.go.transform; mat = body.mat; body.shadow.gameObject.SetActive(true); body.bar.gameObject.SetActive(false); mat.SetFloat(P.Dis, 0); mat.SetColor(P.Flash, Color.clear); mat.SetFloat(P.TintOn, 0); mat.SetColor(P.Glow, Color.white); parts.Clear(); root.localScale = Vector3.one; root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
        /// <summary>Gets monsters ready while the screen is black, so nothing stutters in the middle of a fight.</summary>
        public static System.Collections.IEnumerator Warm(List<EK> kinds)
        {
            foreach (var k in kinds)
            {
                if (!pool.TryGetValue(k, out var st)) pool[k] = st = new Stack<Body>(); if (st.Count > 0) continue; var b = NewBody(k); st.Push(b); var c = Rig.I.camT; b.go.transform.SetPositionAndRotation(c.position + c.forward * 4 + Vector3.down * .6f, Quaternion.identity); b.shadow.position = c.position + c.forward * 3; b.bar.position = c.position + c.forward * 3; Baboon king = null; if (k == EK.King) { king = new Baboon(Main.I.transform, false, "King", 1); king.root.position = c.position + c.forward * 3; } yield return null; yield return null; if (king != null) king.Destroy(); b.go.SetActive(false); b.shadow.gameObject.SetActive(false); b.bar.gameObject.SetActive(false);
            }
        }
        static Body NewBody(EK kind)
        {
            var d = EDef.All[(int)kind]; Body body;
            {
                body = new Body(); body.go = new GameObject(d.name); body.go.transform.SetParent(Main.I.transform, false); body.go.transform.localPosition = Vector3.zero;
                if (d.model != null && kind != EK.King)
                {
                    var g = Object.Instantiate(Resources.Load<GameObject>("Models/" + d.model), body.go.transform); g.name = "model"; g.transform.localPosition = Vector3.zero; body.mat = Res.Char(d.model, true); body.mat.SetColor(P.Rim, Color.Lerp(d.col, Color.white, .3f) * .55f); body.mat.SetColor(P.Mul, new Color(d.lit, d.lit, d.lit));
                    foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterial = body.mat; U.Plain(r); body.rend = r; if (r is SkinnedMeshRenderer s) { s.updateWhenOffscreen = false; s.quality = SkinQuality.Bone2; s.localBounds = new Bounds(s.localBounds.center, s.localBounds.size * 2); } }
                    foreach (var t in g.GetComponentsInChildren<Transform>(true)) { if (t == g.transform || t.GetComponent<Renderer>() || body.bones.ContainsKey(t.name)) continue; var pr = Quaternion.Inverse(body.go.transform.rotation) * t.parent.rotation; body.bones[t.name] = new Bone { t = t, rest = t.localRotation, restP = t.localPosition, restScale = t.localScale, p = pr, pinv = Quaternion.Inverse(pr), ps = Mathf.Max(1e-4f, t.parent.lossyScale.x) }; }
                }
                else if (kind == EK.King) body.mat = Res.Char("King", true);
                else { body.mat = Res.Char("Props", true); var g = U.Go("model", body.go.transform, Res.Mesh("dummy"), body.mat); body.rend = g.GetComponent<Renderer>(); body.bones["Body"] = new Bone { t = g.transform, rest = Quaternion.identity, p = Quaternion.identity, pinv = Quaternion.identity, restScale = Vector3.one }; }
                body.shadow = U.Go("shadow", Main.I.transform, Shapes.Disc, Player.Blob).transform; body.bar = U.Go("bar", Main.I.transform, Shapes.Quad, BarBack).transform; body.barMat = new Material(Res.Fx("", false)); body.barFill = U.Go("fill", body.bar, Shapes.Quad, body.barMat).transform;
            }
            return body;
        }
        static Material barBack; static Material BarBack { get { if (!barBack) { barBack = new Material(Res.Fx("", false)); barBack.SetColor(P.Color, new Color(.06f, .04f, .05f, .8f)); } return barBack; } }
        protected Bone B(string n) => body.bones[n];
        /// <summary>Adds a hittable ball, given where it sits on the unposed model.</summary>
        protected Part Ball(string bone, Vector3 at, float r, float mul = 1, bool weak = false, string tag = null) { var t = bone == null ? root : B(bone).t; var p = new Part { t = t, o = t.InverseTransformPoint(root.TransformPoint(at)), r = r, mul = mul, weak = weak, tag = tag }; parts.Add(p); return p; }
        protected virtual void Setup() { Ball(null, Vector3.up * d.h * .5f, d.r + .05f); }
        protected virtual void Entered() { if (state == ES.Spawn && !Boss && kind != EK.Dummy) { Fx.Warn(pos.WithY(d.fly ? .02f : pos.y), radius * 1.6f, SpawnCol, .75f); Snd.Play("spawn", pos, .7f); } }
        protected Color SpawnCol => elite != El.None ? EliteCol(elite) : new Color(.75f, .35f, 1);
        public static Color EliteCol(El e) => e switch { El.Giant => new Color(1, .3f, .25f), El.Blazing => new Color(1, .5f, .1f), El.Frosty => new Color(.4f, .85f, 1), El.Shielded => new Color(1, .85f, .3f), El.Vampiric => new Color(.9f, .1f, .35f), El.Splitter => new Color(.5f, 1, .3f), _ => Color.white };

        // ---------- state changes (host decides, everyone follows)
        protected void Set(ES s, int sub = 0, Vector3 aim = default) { Net.All(Net.Begin(Ev.State).I(id).B((int)s).B(sub).V(pos).S((int)yaw).V(aim).F(Net.Clock)); }
        public void ReadState(Buf b) { var s = (ES)b.B(); sub = b.B(); var p = b.V(); int y = b.S(); aim = b.V(); t0 = b.F(); if (!Net.IsHost) { netPos = p; netYaw = y; pace = Mathf.Max(pace, (p - pos).magnitude / .12f); if ((p - pos).sqrMagnitude > 4) pos = p; } state = s; struck = false; Enter(); }
        protected virtual void Enter() { if (state == ES.Stun) { Snd.Play("stun", Center, .5f); } }
        public void SendParry() { Net.ToHost(Net.Begin(Ev.Status).I(id).B(1)); }
        public virtual void OnParry() { if (dead) return; stunFor = Boss ? 1.2f : 2.1f; if (!Boss) { Set(ES.Stun); } }

        // ---------- getting hit
        HitShape shape; Part limb; bool shown; protected virtual Transform HitBone(string n) => body != null && body.bones.TryGetValue(n, out var b) ? b.t : null; protected HitShape Shape => shape ??= HitShape.Make(kind.ToString(), HitBone);
        /// <summary>The part of the body a monster attacks with, and how far from the player it already counts.</summary>
        protected virtual HitShape Claw => Shape; protected virtual float Pad => .10f; protected virtual float PartDist(Part q, Vector3 p, float far, out Vector3 on) => Shape.Dist(p, far, out on);
        void ShowShape() { if (shown || Shape == null) return; shown = true; shape.Show(new Color(.1f, 1, .3f)); if (Claw != shape) Claw?.Show(new Color(1, .3f, .1f)); }
        /// <summary>What a ball at p with radius r touches. The visible body decides whether it is a hit, the balls decide where: armour, weak spot, shield.</summary>
        public Part Touch(Vector3 p, float r, out Vector3 at)
        {
            Part best = null, near = null; float bd = 1e9f, nd = 1e9f; at = p; if (Shape != null && !shape.Close(p, r + .4f)) return null;
            foreach (var q in parts) { if (q.off) continue; var c = q.P; float R = q.r * scale, rr = R + r; float s = (c - p).sqrMagnitude; if (s < rr * rr) { float k = s - (q.weak ? 100 : 0) - q.mul; if (k < bd) { bd = k; best = q; at = c + (p - c).normalized * Mathf.Min((p - c).magnitude, R); } } float e = Mathf.Sqrt(s) - R; if (!q.weak && e < nd) { nd = e; near = q; } }
            if (Shape == null || best != null && best.weak) return best; float far = r + .03f; if (best != null && best.tag != null) { if (PartDist(best, p, far, out var hit) >= far) return null; at = hit; return best; }
            if (best == null && near == null || shape.Dist(p, far, out var on) >= far) return null; at = on; if (best != null) return best;
            if (near.tag == null && (near.mul <= 1 || nd < r + .08f)) return near; limb ??= new Part { t = root, r = .1f }; limb.mul = Mathf.Min(1, near.mul); return limb;
        }
        public void LocalHit(float dmg, Vector3 dir, float pow) { flash = 1; hitStop = .035f + .05f * pow; squash = Mathf.Min(1, squash + .4f + pow); barT = 3; if (!Net.IsHost) hpShown = Mathf.Max(0, hpShown - dmg); if (d.chunk == "p_bone" && U.P(.3f)) Fx.Chunks("p_bone", Res.Char("Items"), Center, 1, 2.5f, .5f, dir * 2); }
        public void SendHit(HitInfo h, float dmg = -1) { if (dmg >= 0) h.dmg = dmg; h.by = Net.me; var b = Net.Begin(Ev.Hit).I(id); h.Write(b); Net.ToHost(b); }
        /// <summary>Host only: the hit really lands.</summary>
        public virtual void Apply(HitInfo h, int from)
        {
            if (dead || !Net.IsHost) return; h.by = from; if (state == ES.Hide) Reveal(); if (state != ES.Flung) tgt = U.P(.5f) ? from : tgt; float dmg = h.dmg; if (shieldHp > 0) { shieldHp -= dmg; if (shieldHp > 0) { h.knock *= .2f; h.stun = 0; dmg = 0; h.burn = h.chill = 0; } else { dmg = -shieldHp; h.stun = 1; Snd.Play("bone_break", Center, .8f); } }
            if (h.burn > 0) { burnDps = Mathf.Max(burnDps * (burnUntil > Time.time ? 1 : 0), h.burn); burnUntil = Time.time + 3.2f; } if (h.chill > 0 && Time.time > freezeImm && elite != El.Frosty) { chill += h.chill * (Boss ? .16f : 1); if (chill >= 1) { chill = 0; float f = Boss ? 1.0f : 1.5f + .3f * Me.L(Bn.ColdKnuckles); frozenUntil = Time.time + f; freezeImm = frozenUntil + (Boss ? 7 : 1.2f); Snd.Play("ice_hit", Center, .8f); if (state == ES.Wind || state == ES.Act && !Boss) { if (!Boss) Set(ES.Recover); } } }
            hp -= dmg; barT = 3; if (hp <= 0) { Die(h); return; } float k = h.knock / d.weight; if (k > .2f && !Boss) { var f = h.dir.Flat(); if (f.sqrMagnitude > .001f) kv += f.normalized * Mathf.Min(k, 11); if (kv.magnitude > 12) kv = kv.normalized * 12; }
            if (!Boss) { if (h.stun > .3f && state != ES.Flung && state != ES.Held && state != ES.Spawn) { stunFor = h.stun; Set(ES.Stun); } else if ((dmg > maxHp * .16f || h.knock > 4) && Time.time > flinchAt && (state == ES.Wind || state == ES.Move || state == ES.Idle || state == ES.Recover) && d.weight < 2 && elite != El.Giant) { flinchAt = Time.time + 1.1f; stunFor = .32f; Set(ES.Stun); } } OnHurt(h);
        }
        protected virtual void OnHurt(HitInfo h) { }
        /// <summary>You touched a special part of the body, for example a shield.</summary>
        public virtual void PartTouched(Part q, float dmg) { }
        /// <summary>Host only: how hard a special part was hit.</summary>
        public virtual void PartHit(int i, float dmg) { }
        /// <summary>Special messages for one enemy, sent to everyone.</summary>
        public virtual void Msg(int code, Buf b) { }
        protected Buf Tell(int code) => Net.Begin(Ev.Boss).I(id).B(code);
        protected virtual void Reveal() { Set(ES.Wind); }
        public void Die(HitInfo h) { if (dead) return; Net.All(Net.Begin(Ev.Die).I(id).B(h.by).V(pos).V(h.dir).S((int)(h.knock * 100)).B((h.thrown ? 1 : 0) | (h.slam ? 2 : 0) | (h.back ? 4 : 0) | (h.crit ? 8 : 0))); }
        public void ReadDie(Buf b, int from) { var h = new HitInfo { by = b.B() }; var p = b.V(); h.dir = b.V(); h.knock = b.S() / 100f; int f = b.B(); h.thrown = (f & 1) != 0; h.slam = (f & 2) != 0; h.back = (f & 4) != 0; h.crit = (f & 8) != 0; if (!Net.IsHost) pos = p; if (dead) return; dead = true; state = ES.Dead; Died(h); if (kind == EK.Dummy || h.back) return; Hero.Add(Mathf.RoundToInt(Boss ? 40 : d.cost * 1.3f * (elite != El.None ? 3 : 1) * (.6f + .4f * scale))); if (Boss) return; var q = World.At(pos); if (q == null) return; if (elite != El.None && U.P(.16f * Events.GearLuck)) Rewards.GearStand(World.Free(q, pos.WithY(0)), Rewards.RollGear(1), q); if (Events.now == Fe.Feast && U.P(.25f)) Loot.Heart(Center); }
        protected virtual string DieSound => "poof";
        protected virtual void Died(HitInfo h)
        {
            var c = Center; Snd.Play(DieSound, c, .9f); Fx.Burst(Fx.T.Glow, c, 12, 2.6f, .16f * scale, .5f, d.col); Fx.Burst(Fx.T.Smoke, c, 5, 1.2f, .5f * scale, .8f, new Color(.6f, .55f, .55f, .5f)); Fx.Chunks(d.chunk, Res.Char("Items"), c, d.chunk == "p_bone" ? 7 : 4, 3, .55f * scale, h.dir * Mathf.Min(4, h.knock * .5f));
            int by = h.by; if (kind != EK.Dummy) { float mul = (elite != El.None ? 3 : 1); if (h.back) mul = 0; int n = Mathf.RoundToInt(d.bananas * mul * U.R(.7f, 1.35f)); if (n > 0) Loot.Bananas(c, n); if (elite != El.None && Net.IsHost && !h.back) EliteDeath(c); } if (by == Net.me && !h.back) Arms.I.OnKill(this, h); Run.OnDeath(this); Retire(h.dir * Mathf.Clamp(h.knock, 1.5f, 7) * .8f / Mathf.Max(.6f, d.weight * .5f) + Vector3.up * 2.4f, .75f);
        }
        void EliteDeath(Vector3 c) { if (elite == El.Blazing) for (int i = 0; i < 5; i++) Proj.Fire(PK.Lavaball, c + Vector3.up * .3f, U.OnCircle(i * 1.257f + U.Rand, U.R(2, 3.5f)) + Vector3.up * 4.5f, 8 * dmgMul, 0, 0, 0, -1); else if (elite == El.Splitter) for (int i = 0; i < 3; i++) Spawn(kind == EK.Shellback || kind == EK.Hexer ? EK.Gloop : kind, World.Clamp(pos + U.OnCircle(i * 2.1f, .7f), .4f), yaw, El.None, maxHp / d.hp * .16f, dmgMul * .6f, scale * .55f); }
        void Retire(Vector3 v, float life) { if (shieldGo) shieldGo.SetActive(false); body.shadow.gameObject.SetActive(false); body.bar.gameObject.SetActive(false); corpses.Add(new Corpse { b = body, k = kind, p = root.position, v = v, r = root.rotation, life = life, scale = scale, spin = new Vector3(U.R(-1, 1), U.R(-.4f, .4f), U.R(-1, 1)) * 320 / Mathf.Max(1, d.weight) }); body = null; }
        protected Corpse2 LastCorpse => new Corpse2(); protected struct Corpse2 { public void Slow(float life) { if (corpses.Count > 0) { var c = corpses[corpses.Count - 1]; c.life = life; c.spin = Vector3.zero; c.v = Vector3.down * .15f; } } }
        public void Vanish() { if (body != null) { body.go.SetActive(false); body.shadow.gameObject.SetActive(false); body.bar.gameObject.SetActive(false); pool[kind].Push(body); body = null; } if (shieldGo) Object.Destroy(shieldGo); dead = true; Gone(); }
        protected virtual void Gone() { }
        public static void ClearAll() { foreach (var e in All) e.Vanish(); All.Clear(); foreach (var c in corpses) { c.b.go.SetActive(false); c.b.go.transform.localScale = Vector3.one; pool[c.k].Push(c.b); } corpses.Clear(); foreach (var st in pool.Values) foreach (var b in st) if (b.go.activeSelf || b.shadow.gameObject.activeSelf) { b.go.SetActive(false); b.shadow.gameObject.SetActive(false); b.bar.gameObject.SetActive(false); } }

        // ---------- each frame
        public static void TickAll(float dt)
        { if (Main.testing && Tests.extra.ContainsKey("-bb-hitview")) foreach (var q in All) q.ShowShape();
            Token.Count(); for (int i = All.Count - 1; i >= 0; i--) { if (i >= All.Count) continue; var e = All[i]; if (e.dead) { All.Remove(e); if (e.shieldGo) Object.Destroy(e.shieldGo); e.Gone(); continue; } try { e.Tick(dt); } catch (System.Exception x) { Debug.LogException(x); } }
            for (int i = corpses.Count - 1; i >= 0; i--) { var c = corpses[i]; c.t += dt; c.v.y -= 9 * dt * (c.spin == Vector3.zero ? 0 : 1); c.p += c.v * dt; if (c.p.y < .02f && c.v.y < 0 && c.spin != Vector3.zero) { c.p.y = .02f; c.v *= .5f; c.v.y = -c.v.y * .4f; c.spin *= .5f; } c.r = Quaternion.Euler(c.spin * dt) * c.r; var t = c.b.go.transform; t.SetPositionAndRotation(c.p, c.r); float k = c.t / c.life; c.b.mat.SetFloat(P.Dis, Mathf.Clamp01(k * 1.05f)); c.b.mat.SetColor(P.DisCol, EDef.All[(int)c.k].col); c.b.mat.SetColor(P.Flash, new Color(1, 1, 1, Mathf.Clamp01(.5f - k * 3))); if (c.t > c.life) { c.b.go.SetActive(false); t.localScale = Vector3.one; pool[c.k].Push(c.b); corpses.RemoveAt(i); } }
            // tell the others where everyone is
            if (Net.role == Net.Role.Host && Net.Beat) { var b = Net.Begin(Ev.Snap).F(Net.Clock); int at = b.n, n = 0; b.B(0); foreach (var e in All) { if (n >= 80) break; int y = (int)(Mathf.Repeat(e.yaw, 360) / 360 * 255), h = Mathf.Clamp(Mathf.CeilToInt(e.Hp01 * 255), 0, 255), f = (e.Burning ? 1 : 0) | (e.Frozen ? 2 : 0) | (e.shieldHp > 0 ? 4 : 0), sum = (y * 31 + h) * 31 + f; if (sum == e.toldSum && (e.pos - e.toldPos).sqrMagnitude < .0004f && Time.unscaledTime < e.tellAt) continue; e.toldSum = sum; e.toldPos = e.pos; e.tellAt = Time.unscaledTime + .8f; b.S(e.id).V(e.pos).B(y).B(h).B(f); n++; } b.d[at] = (byte)n; Net.Others(b, false); }
        }
        Vector3 toldPos; int toldSum; float tellAt, pace; static float gotAt, gotGap = .1f;
        public static void ReadSnap(Buf b) { Net.SyncClock(b.F()); float t = Time.unscaledTime; if (t - gotAt < .5f) gotGap = Mathf.Lerp(gotGap, t - gotAt, .1f); gotAt = t; int n = b.B(); for (int i = 0; i < n; i++) { int id = b.S() & 0xFFFF; var p = b.V(); float y = b.B() / 255f * 360; float h = b.B() / 255f; int f = b.B(); Enemy e = null; foreach (var x in All) if ((x.id & 0xFFFF) == id) { e = x; break; } if (e == null) continue; e.pace = (p - e.pos).magnitude / (gotGap * 1.25f + .01f); e.netPos = p; e.netYaw = y; e.hp = h * e.maxHp; e.hpShown = Mathf.Min(e.hpShown, e.hp + e.maxHp * .1f); if (e.hp > e.hpShown + e.maxHp * .1f) e.hpShown = e.hp; e.fxBurn = (f & 1) != 0; e.fxFrozen = (f & 2) != 0; e.fxShield = (f & 4) != 0; e.hasNet = true; } }

        void Tick(float dt)
        {
            var o = pos; bool frozen; if (Net.IsHost)
            {
                hpShown = hp; frozen = Time.time < frozenUntil; fxFrozen = frozen; fxBurn = Time.time < burnUntil; fxShield = shieldHp > 0; chill = Mathf.Max(0, chill - dt * .12f); if (fxBurn) { burnTick += dt; if (burnTick > .5f) { burnTick = 0; float a = burnDps * .5f; hp -= a; Fx.Number(Center + Vector3.up * .2f, Mathf.Max(1, Mathf.RoundToInt(a)).ToString(), new Color(1, .55f, .2f), .65f); if (hp <= 0) { Die(new HitInfo { by = Net.me, dir = Vector3.up }); return; } if (Me.Has(Bn.Wildfire) && Time.time > spreadAt) { spreadAt = Time.time + 1; var q = Nearest(Center, 2.2f, this); if (q != null && !q.Burning) { q.burnDps = burnDps; q.burnUntil = Time.time + 3; } } } }
                if (frozen) { t0 += dt; } else if (state != ES.Dead) { retarget -= dt; if (retarget <= 0 || Tgt == null || Tgt.down) { retarget = U.R(2, 4); tgt = PickTarget(); } cool -= dt; Think(dt); if (dead) return; } Knock(dt); if (dead) return;
            }
            else { float k = U.Damp(13, dt); if (hasNet || true) { if ((netPos - pos).sqrMagnitude > 6) pos = netPos; else if (!OwnsMotion) pos = Vector3.MoveTowards(pos, netPos, Mathf.Max(pace, .4f) * dt); yaw = Mathf.LerpAngle(yaw, netYaw, k); } frozen = fxFrozen; }
            vel = dt > 0 ? Vector3.Lerp(vel, (pos - o) / dt, .3f) : vel; move = Mathf.Lerp(move, vel.Flat().magnitude, U.Damp(12, dt)); if (!frozen) { if (hitStop > 0) hitStop -= dt; else phase += dt * Mathf.Max(.25f, move) ; Shared(dt); if (d.idle != null && state == ES.Move && Time.time > idleAt) { if (idleAt > 0) Snd.Play(d.idle, Center, .30f, U.R(.8f, 1.1f) / Mathf.Sqrt(scale)); idleAt = Time.time + U.R(4, 11); } }
            Visual(dt, frozen);
        }
        protected virtual bool OwnsMotion => false;
        protected Player Tgt => Player.Get(tgt);
        int PickTarget() { int b = tgt; float bd = 1e9f; foreach (var p in Player.All) { if (p.down) continue; float q = (p.head - pos).sqrMagnitude * U.R(.7f, 1.3f); if (q < bd) { bd = q; b = p.id; } } return b; }
        void Knock(float dt) { if (kv.sqrMagnitude < .02f) { kv = Vector3.zero; return; } if (state == ES.Flung) return; var s = kv * dt; float sp = kv.magnitude; if (World.MoveFoe(ref pos, s, radius, d.fly, true) && sp > 5 && !Boss) { kv *= -.25f; hp -= sp * 1.6f; Fx.Hit(Center, -s.normalized, Color.white, .5f); Snd.Play("hit_heavy", pos, .7f); Fx.Number(Center, "SPLAT " + Mathf.RoundToInt(sp * 1.6f), new Color(1, .7f, .5f), .9f); if (hp <= 0) { Die(new HitInfo { by = Net.me, dir = kv.normalized }); return; } } kv *= Mathf.Exp(-dt * 4.2f); if (!d.fly && !Boss && kind != EK.Dummy && World.IsPit(pos) ) { Fx.Number(Center, World.lava ? "SIZZLE!" : "BYE BYE!", new Color(1, .8f, .3f), 1.3f); if (World.lava) { Fx.Burst(Fx.T.Glow, pos, 20, 3, .3f, .6f, new Color(1, .5f, .1f), default, 3); Snd.Play("sizzle", pos); } Die(new HitInfo { by = tgt >= 0 && Player.Get(tgt) != null ? tgt : Net.me, dir = Vector3.down, knock = 1 }); } }

        protected abstract void Think(float dt);
        /// <summary>Runs everywhere: attack checks against your own player.</summary>
        protected virtual void Shared(float dt) { }
        protected virtual void Anim(float dt) { }
        void Visual(float dt, bool frozen)
        {
            if (body == null) return; flash = Mathf.MoveTowards(flash, 0, dt * 9); squash = Mathf.MoveTowards(squash, 0, dt * 5); float s = scale * (state == ES.Spawn && !Boss ? Mathf.Max(.01f, U.OutBack((T - .35f) / .4f)) : 1); if (state == ES.Spawn && T < .35f && !Boss) s = .01f; float q = Mathf.Sin(squash * 9) * squash * .16f; root.localScale = new Vector3(s * (1 + q), s * (1 - q), s * (1 + q)); root.SetPositionAndRotation(pos + VisOff, Quaternion.Euler(0, yaw, 0)); if (!frozen && hitStop <= 0) Anim(dt);
            var fl = frozen ? new Color(.45f, .8f, 1, .62f) : elite != El.None ? EliteCol(elite).A(.16f + .07f * Mathf.Sin(Time.time * 5)) : Color.clear; if (state == ES.Stun && !Boss) fl = new Color(1, 1, .6f, .18f); fl = Extra(fl); fl = Color.Lerp(fl, new Color(1, 1, 1, .9f), flash * flash); mat.SetColor(P.Flash, fl); if (Time.time > probeAt) { probeAt = Time.time + .12f; Look.Probe(Center, mat); }
            if (fxBurn && U.P(dt * 26)) Fx.Emit(Fx.T.Glow, Center + Random.insideUnitSphere * d.r * scale * 1.2f, Vector3.up * U.R(.8f, 1.8f), .22f * scale, .4f, new Color(1, .5f, .12f)); if (elite != El.None && U.P(dt * 9)) Fx.Emit(Fx.T.Glow, Center + Random.insideUnitSphere * d.r * scale * 1.3f, Vector3.up * .5f, .11f, .7f, EliteCol(elite)); if (state == ES.Stun && U.P(dt * 8)) { var a = Time.time * 6; Fx.Emit(Fx.T.Star, pos + Vector3.up * (d.fly ? .4f : d.h * scale + .15f) + U.OnCircle(a, .28f), Vector3.zero, .16f, .4f, new Color(1, .95f, .4f)); }
            if (fxShield) { if (!shieldGo) { shieldGo = U.Go("shield", Main.I.transform, Shapes.Sphere, new Material(Res.Make("Barrier"))); shieldGo.GetComponent<Renderer>().sharedMaterial.SetColor(P.Color, new Color(1, .8f, .3f)); } shieldGo.SetActive(true); shieldGo.transform.position = Center; shieldGo.transform.localScale = Vector3.one * (Mathf.Max(d.r, d.h * .5f) * scale * 1.35f); } else if (shieldGo && shieldGo.activeSelf) shieldGo.SetActive(false);
            float gy = World.GroundY(pos + Vector3.up * .3f); body.shadow.position = new Vector3(pos.x, gy + .025f, pos.z); body.shadow.localScale = Vector3.one * (radius * 2.7f * Mathf.Clamp01(s / Mathf.Max(.01f, scale)) / (1 + Mathf.Max(0, pos.y - gy) * .35f)); barT -= dt; bool bar = barT > 0 && !Boss && kind != EK.Dummy; if (body.bar.gameObject.activeSelf != bar) body.bar.gameObject.SetActive(bar); if (bar) { float w = .5f + radius * .5f; body.bar.position = pos + Vector3.up * (d.fly ? .45f * scale : d.h * scale + .22f); body.bar.rotation = Quaternion.LookRotation(body.bar.position - Rig.I.head); body.bar.localScale = new Vector3(w, .075f, 1); float f = Mathf.Clamp01(hpShown / maxHp); body.barFill.localScale = new Vector3(.96f * f, .7f, 1); body.barFill.localPosition = new Vector3(-.48f * (1 - f), 0, -.01f); body.barMat.SetColor(P.Color, elite != El.None ? EliteCol(elite) : Color.Lerp(new Color(1, .25f, .2f), new Color(.5f, 1, .35f), f)); }
        }
        protected virtual Vector3 VisOff => Vector3.zero; protected virtual Color Extra(Color c) => c;

        // ---------- helpers for thinking
        protected Vector3 To(Player p) => p == null ? Vector3.zero : (p.Feet - pos).Flat(); protected float Dist => Tgt == null ? 99 : To(Tgt).magnitude;
        protected void Face(Vector3 dir, float dt, float mul = 1) { if (dir.sqrMagnitude > .001f) yaw = Mathf.MoveTowardsAngle(yaw, U.YawOf(dir), d.turn * mul * dt); }
        protected Vector3 Fwd => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        protected bool Go(Vector3 dir, float speed, float dt, bool face = true)
        {
            var sep = Vector3.zero; foreach (var e in All) { if (e == this || e.dead || e.d.fly != d.fly || e.state == ES.Flung) continue; var v = (pos - e.pos).Flat(); float m = v.magnitude, r = (radius + e.radius) * 1.15f; if (m < r) sep += (m < .01f ? U.OnCircle(id, 1) : v / m) * (1 - m / r) * 2.2f; } if (face) Face(dir, dt); return World.MoveFoe(ref pos, (dir * speed + sep) * dt, radius, d.fly, false);
        }
        /// <summary>Walks around obstacles towards the target player. Throws a rock when the player cannot be reached.</summary>
        protected bool Chase(float speed, float dt)
        {
            var p = Tgt; if (p == null) return false; var dir = World.Flow(pos, p.Feet); if (dir == Vector3.zero) dir = To(p).normalized; Go(dir, speed, dt); bool high = p.Feet.y - pos.y > 1.05f || World.IsPit(p.Feet); highT = high ? highT + dt : Mathf.Max(0, highT - dt * 2); if (highT > 2.2f && Dist < 11 && cool <= 0 && World.Sees(Center + Vector3.up * .3f, p.Chest)) { highT = .6f; Set(ES.Wind, 9, p.Chest); return true; } return false;
        }
        protected bool RockThink() { if (sub != 9) return false; if (state == ES.Wind) { if (T > .6f) { Set(ES.Act, 9, Tgt != null ? Tgt.Chest : aim); var from = pos + Vector3.up * (d.h * scale + .1f); Proj.Fire(PK.Rock, from, U.Lob(from, aim, Mathf.Clamp((aim - from).magnitude / 9, .45f, 1.2f), 9.8f), 8 * dmgMul, 0, 0, 0, -1); Snd.Play("throw", pos, .7f); } } else if (T > .4f) { cool = U.R(1, 2); Set(ES.Move); } return true; }
        protected bool May(bool melee = true) => cool <= 0 && Token.Take(this, melee);
        protected bool StunThink() { if (state != ES.Stun) return false; if (T > stunFor) { cool = Mathf.Max(cool, .25f); Set(ES.Move); } return true; }
        protected bool SpawnThink() { if (state != ES.Spawn) return false; if (T > .85f) Set(ES.Move); return true; }
        /// <summary>Does this ball touch the local player?</summary>
        protected bool Bite(Vector3 c, float r, float mul = 1, float push = 2.6f) { if (struck) return false; var me = Player.Me; if (me == null || me.down) return false; var q = U.SegClosest(Rig.I.Feet + Vector3.up * .1f, me.head + Vector3.up * .05f, c); if ((q - c).sqrMagnitude > (r + Rig.BodyR) * (r + Rig.BodyR)) return false; if (Main.testing) Tests.Bite(this, t0, false); if (Claw != null && !Claw.Line(Rig.I.Feet + Vector3.up * .1f, me.head + Vector3.up * .05f, Rig.BodyR + Pad)) return false; struck = true; if (Main.testing) Tests.Bite(this, t0, true); if (me.Hurt(d.dmg * dmgMul * mul, pos, push, this)) { if (elite == El.Vampiric) Net.ToHost(Net.Begin(Ev.Status).I(id).B(2)); if (elite == El.Frosty) { Rig.I.speedMul = .55f; HUD.slowUntil = Time.time + 2; } } return true; }
        public void VampHeal() { hp = Mathf.Min(maxHp, hp + maxHp * .15f); Fx.Burst(Fx.T.Glow, Center, 8, 1, .14f, .6f, new Color(.4f, 1, .4f)); }
        protected void Glint(string bone, Vector3 off) { var p = bone == null ? Center + off : B(bone).t.position + Quaternion.Euler(0, yaw, 0) * off * scale; Fx.Emit(Fx.T.Star, p, Vector3.zero, .55f * Mathf.Sqrt(scale), .2f, new Color(1, .95f, .6f)); Snd.Play("tick", p, .7f, 1.5f); }
        protected bool Once(float at, float dt) => T >= at && T - dt < at;
    }

    /// <summary>Only a few enemies attack the same player at once, so fights stay fair.</summary>
    static class Token
    {
        static readonly int[] melee = new int[K.MaxPlayers], range = new int[K.MaxPlayers];
        public static void Count() { System.Array.Clear(melee, 0, 4); System.Array.Clear(range, 0, 4); foreach (var e in Enemy.All) if (!e.dead && (e.state == ES.Wind || e.state == ES.Act) && e.tgt >= 0 && e.tgt < 4) { if (e.kind == EK.Hexer || e.kind == EK.Sporeling || e.kind == EK.Wisp) range[e.tgt]++; else melee[e.tgt]++; } }
        public static bool Take(Enemy e, bool m) { if (e.tgt < 0 || e.tgt >= 4) return false; int max = m ? 2 + (Run.floor >= 3 ? 1 : 0) + (Curse.Lv >= 5 ? 1 : 0) : 2; var a = m ? melee : range; if (a[e.tgt] >= max) return false; a[e.tgt]++; return true; }
    }

    /// <summary>Practice dummy in the camp.</summary>
    public sealed class Dummy : Enemy
    {
        float sw, swv; protected override void Setup() { Ball(null, new Vector3(0, .95f, 0), .22f); Ball(null, new Vector3(0, .62f, 0), .26f); Ball(null, new Vector3(0, 1.1f, 0), .19f, 1, true); state = ES.Idle; }
        protected override void Think(float dt) { hp = maxHp; kv = Vector3.zero; if (state != ES.Idle) state = ES.Idle; } public override bool Hittable => true; public override void Apply(HitInfo h, int from) { }
        protected override void Anim(float dt) { if (squash > .5f) swv += squash * dt * 60; swv += (-sw * 60 - swv * 3) * dt; sw += swv * dt; B("Body").Rot(Mathf.Clamp(sw * 9, -28, 28), Mathf.Sin(Time.time * 20) * squash * 12, 0); }
    }
}
