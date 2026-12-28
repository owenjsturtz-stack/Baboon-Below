using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    public struct LightSrc { public Vector3 p; public Color c; public float range; public LightSrc(Vector3 p, Color c, float r) { this.p = p; this.c = c; range = r; } }

    public sealed class Biome
    {
        public string name, wall, floor, lay, music, amb; public Color sky, ground, torch, fog, glow, accent; public float fogD, lay0, bright = 1; public string hazard; public Color props = Color.white;
        public static readonly Biome[] All = {
            new Biome { name = "MOSSY CRYPT", wall = "crypt_wall", floor = "crypt_floor", lay = "moss", music = "m_crypt", amb = "a_crypt", sky = new Color(.22f,.27f,.30f), ground = new Color(.13f,.15f,.13f), torch = new Color(1.25f,.72f,.34f), fog = new Color(.050f,.082f,.085f), fogD = .040f, glow = new Color(.4f,1f,.6f), accent = new Color(.45f,.95f,.55f), lay0 = 1f, hazard = "pit" },
            new Biome { name = "EMBER FORGE", wall = "forge_wall", floor = "forge_floor", lay = "ash", music = "m_forge", amb = "a_forge", sky = new Color(.30f,.21f,.19f), ground = new Color(.27f,.12f,.07f), torch = new Color(1.4f,.62f,.24f), fog = new Color(.125f,.050f,.030f), fogD = .036f, glow = new Color(1.5f,.62f,.2f), accent = new Color(1f,.55f,.2f), props = new Color(1.02f,.86f,.78f), lay0 = .6f, hazard = "lava" },
            new Biome { name = "CRYSTAL DEEP", wall = "crystal_wall", floor = "crystal_floor", lay = "ice", music = "m_crystal", amb = "a_crystal", sky = new Color(.25f,.25f,.42f), ground = new Color(.16f,.12f,.25f), torch = new Color(.50f,.95f,1.30f), fog = new Color(.052f,.050f,.130f), fogD = .034f, glow = new Color(.8f,1.2f,1.4f), accent = new Color(.5f,.85f,1f), props = new Color(.84f,.88f,1.14f), lay0 = .55f, hazard = "pit" },
            new Biome { name = "BABOON CASTLE", wall = "hall_wall", floor = "hall_floor", lay = "moss", music = "m_camp", amb = "a_camp", sky = new Color(.30f,.28f,.38f), ground = new Color(.26f,.20f,.19f), torch = new Color(1.35f,.80f,.42f), fog = new Color(.085f,.062f,.095f), fogD = .011f, glow = Color.white, accent = new Color(1f,.75f,.3f), lay0 = .55f, hazard = "pit" },
            new Biome { name = "FROZEN PALACE", wall = "hall_wall", floor = "hall_floor", lay = "snow", music = "m_palace", amb = "a_palace", sky = new Color(.30f,.36f,.54f), ground = new Color(.18f,.20f,.32f), torch = new Color(.62f,.85f,1.35f), fog = new Color(.105f,.130f,.215f), fogD = .036f, glow = new Color(.8f,1.1f,1.5f), accent = new Color(.62f,.80f,1f), props = new Color(.86f,.92f,1.12f), lay0 = 1f, hazard = "pit" } };
        /// <summary>The castle between runs.</summary>
        public static Biome Camp => All[3];
        public bool IsCamp => this == All[3];
    }

    /// <summary>Mood of the current place: fog, light on characters, and short light flashes.</summary>
    public static class Look
    {
        public static Biome biome = Biome.Camp; public static readonly List<LightSrc> lights = new List<LightSrc>();
        struct Flash { public Vector3 p; public Color c; public float r, t, life; public Transform follow; }
        static readonly List<Flash> flashes = new List<Flash>(); static readonly Vector4[] dp = new Vector4[6], dc = new Vector4[6]; static float bright = 1, brightTo = 1; static Color fog; static float fogD;
        public static float gloom, dim, lantern = 1; public static Color haze = Color.black;
        public static void Set(Biome b, bool now = true) { biome = b; Snd.Echo(b); if (now) { fog = b.fog; fogD = b.fogD; } if (Rig.I != null) Rig.I.cam.backgroundColor = b.fog; }
        public static void Clear() { lights.Clear(); flashes.Clear(); }
        public static void AddFlash(Vector3 p, Color c, float range, float life, Transform follow = null) { if (flashes.Count > 14) flashes.RemoveAt(0); flashes.Add(new Flash { p = p, c = c, r = range, t = 0, life = life, follow = follow }); }
        public static void Tick(float dt)
        {
            fog = Color.Lerp(fog, biome.fog, U.Damp(2, dt)); fogD = Mathf.Lerp(fogD, biome.fogD, U.Damp(2, dt)); bright = Mathf.MoveTowards(bright, 1 - Mathf.Max(gloom, dim), dt);
            Shader.SetGlobalVector(P.Fog, new Vector4(fog.r + haze.r, fog.g + haze.g, fog.b + haze.b, fogD)); Shader.SetGlobalVector(P.Fog2, new Vector4(biome.IsCamp ? 12 : 5, biome.IsCamp ? -5 : .35f, .5f, bright * biome.bright));
            for (int i = flashes.Count - 1; i >= 0; i--) { var f = flashes[i]; f.t += dt; if (f.follow) f.p = f.follow.position; if (f.t >= f.life) { flashes.RemoveAt(i); continue; } flashes[i] = f; }
            for (int i = 0; i < 6; i++) { dp[i] = new Vector4(0, -500, 0, 1); dc[i] = Vector4.zero; }
            if (Rig.I != null && !biome.IsCamp) { dp[0] = V(Rig.I.head + Vector3.up * .3f, 1 / 5.5f); dc[0] = new Vector4(.24f, .22f, .20f, 0) * lantern; }
            int k = 1; for (int i = flashes.Count - 1; i >= 0 && k < 6; i--, k++) { var f = flashes[i]; float a = 1 - f.t / f.life; dp[k] = V(f.p, 1 / f.r); dc[k] = new Vector4(f.c.r, f.c.g, f.c.b, 0) * a; }
            Shader.SetGlobalVectorArray(P.DynP, dp); Shader.SetGlobalVectorArray(P.DynC, dc);
        }
        static Vector4 V(Vector3 p, float w) => new Vector4(p.x, p.y, p.z, w);
        /// <summary>Lights a moving object from the two strongest nearby torches.</summary>
        public static void Probe(Vector3 p, Material m)
        {
            Vector3 d0 = new Vector3(.3f, .8f, .4f), d1 = new Vector3(-.5f, .3f, -.6f); Color c0 = Color.black, c1 = Color.black, rest = Color.black; float b0 = 0, b1 = 0;
            for (int i = 0; i < lights.Count; i++)
            {
                var l = lights[i]; var d = l.p - p; float q = d.sqrMagnitude; if (q > l.range * l.range) continue; float r = Mathf.Sqrt(q), a = 1 - r / l.range; a = a * a * 1.5f / (1 + q * .10f); float w = a * (l.c.r + l.c.g + l.c.b); d /= Mathf.Max(r, .01f); d.y = Mathf.Max(d.y, .12f);
                if (w > b0) { rest += c1 * .5f; b1 = b0; c1 = c0; d1 = d0; b0 = w; c0 = l.c * a; d0 = d; } else if (w > b1) { rest += c1 * .5f; b1 = w; c1 = l.c * a; d1 = d; } else rest += l.c * (a * .5f);
            }
            if (biome.IsCamp) { c0 += new Color(.20f, .17f, .18f); if (b0 < .05f) d0 = new Vector3(.3f, .75f, .55f); }
            m.SetVector(P.D0, d0.normalized); m.SetVector(P.D1, d1.normalized); m.SetColor(P.C0, c0 * bright); m.SetColor(P.C1, c1 * bright); m.SetColor(P.Amb, (biome.sky * 1.15f + rest) * bright); m.SetColor(P.AmbG, (biome.ground * 1.1f + rest * .7f) * bright);
        }
    }

    /// <summary>Particles, flying chunks, shockwaves, slashes and damage numbers.</summary>
    public static class Fx
    {
        public enum T { Glow, Spark, Smoke, Star }
        static readonly ParticleSystem[] ps = new ParticleSystem[4]; static Transform root;
        class Chunk { public Mesh mesh; public Material mat; public readonly List<Bit> l = new List<Bit>(); public readonly Matrix4x4[] mx = new Matrix4x4[128]; }
        struct Bit { public Vector3 p, v, w; public Quaternion r; public float s, t; }
        static readonly List<Chunk> chunks = new List<Chunk>();
        class Pop { public GameObject g; public Transform t; public Material m; public MeshRenderer r; public float time, life, a, b; public Color c; public int kind; public Vector3 v; public Transform follow; }
        static readonly List<Pop> pops = new List<Pop>(); static readonly Dictionary<string, Stack<Pop>> free = new Dictionary<string, Stack<Pop>>();
        class Num { public TMPro.TextMeshPro t; public float time; public Vector3 p, v; public float size; }
        static readonly List<Num> nums = new List<Num>(); static readonly Stack<Num> freeNum = new Stack<Num>();

        public static void Init(Transform parent)
        {
            root = new GameObject("Effects").transform; root.SetParent(parent, false); chunks.Clear(); pops.Clear(); free.Clear(); nums.Clear(); freeNum.Clear();
            ps[0] = Make("glow", Res.Fx("fx_glow"), 420, 0, false, 0); ps[1] = Make("spark", Res.Fx("fx_glow"), 300, 1.1f, true, 0); ps[2] = Make("smoke", Res.Fx("fx_smoke", false), 220, -.03f, false, 1); ps[3] = Make("star", Res.Fx("fx_star"), 90, 0, false, 2);
        }
        static ParticleSystem Make(string n, Material m, int max, float grav, bool stretch, int kind)
        {
            var g = new GameObject(n); g.transform.SetParent(root, false); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var mn = p.main; mn.maxParticles = max; mn.simulationSpace = ParticleSystemSimulationSpace.World; mn.playOnAwake = false; mn.loop = true; mn.gravityModifier = grav; mn.startSpeed = 0; mn.startLifetime = 1; mn.duration = 5; var em = p.emission; em.enabled = false; var sh = p.shape; sh.enabled = false;
            var sz = p.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, kind == 1 ? new AnimationCurve(new Keyframe(0, .45f), new Keyframe(1, 1.25f)) : new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0)));
            var co = p.colorOverLifetime; co.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(kind == 1 ? .7f : 1, 0), new GradientAlphaKey(kind == 1 ? .5f : 1, .35f), new GradientAlphaKey(0, 1) }); co.color = gr; var lv = p.limitVelocityOverLifetime; lv.enabled = true; lv.dampen = kind == 1 ? .12f : .05f; lv.limit = .5f;
            if (kind != 0) { var ro = p.rotationOverLifetime; ro.enabled = true; ro.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f); }
            var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; U.Plain(r); if (stretch) { r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .035f; r.lengthScale = 1.4f; } r.maxParticleSize = 3; p.Play(); return p;
        }
        public static void Emit(T k, Vector3 p, Vector3 v, float size, float life, Color c) { var e = new ParticleSystem.EmitParams { position = p, velocity = v, startSize = size, startLifetime = life, startColor = c, rotation = U.R(0, 360) }; ps[(int)k].Emit(e, 1); }
        public static void Burst(T k, Vector3 p, int n, float speed, float size, float life, Color c, Vector3 dir = default, float up = 0)
        {
            for (int i = 0; i < n; i++) { var v = UnityEngine.Random.insideUnitSphere * speed + dir * U.R(.3f, 1.2f); v.y += up * U.R(.4f, 1); Emit(k, p + v * .02f, v, size * U.R(.55f, 1.3f), life * U.R(.6f, 1.2f), c); }
        }
        public static void Chunks(string mesh, Material mat, Vector3 p, int n, float speed, float size, Vector3 dir = default)
        {
            var m = Res.Mesh(mesh); Chunk c = null; foreach (var q in chunks) if (q.mesh == m && q.mat == mat) { c = q; break; } if (c == null) chunks.Add(c = new Chunk { mesh = m, mat = mat });
            for (int i = 0; i < n && c.l.Count < 128; i++) { var v = UnityEngine.Random.insideUnitSphere * speed + dir; v.y = Mathf.Abs(v.y) + speed * .5f; c.l.Add(new Bit { p = p + UnityEngine.Random.insideUnitSphere * .12f, v = v, w = UnityEngine.Random.insideUnitSphere * 700, r = UnityEngine.Random.rotation, s = size * U.R(.5f, 1.2f), t = U.R(1.1f, 2.2f) }); }
        }
        static Pop Get(string key, Mesh mesh, System.Func<Material> mk)
        {
            if (!free.TryGetValue(key, out var st)) free[key] = st = new Stack<Pop>(); Pop p; if (st.Count > 0) { p = st.Pop(); p.g.SetActive(true); } else { p = new Pop { m = mk() }; p.g = U.Go(key, root, mesh, p.m); p.t = p.g.transform; p.r = p.g.GetComponent<MeshRenderer>(); } p.time = 0; p.follow = null; p.v = Vector3.zero; pops.Add(p); return p;
        }
        /// <summary>Expanding ring wall that shows how far a shockwave reaches.</summary>
        public static void Shock(Vector3 p, float r, Color c, float life = .45f, float h = .6f) { var q = Get("ring", Shapes.Ring, () => new Material(Res.Fx("", true))); q.kind = 0; q.t.position = p + Vector3.up * .03f; q.t.rotation = Quaternion.identity; q.a = r; q.b = h; q.c = c; q.life = life; Place(q); GroundRing(p, r, c, life); }
        public static void GroundRing(Vector3 p, float r, Color c, float life) { var q = Get("gring", Shapes.Disc, () => new Material(Res.Fx("fx_ring", true))); q.kind = 1; q.t.position = p + Vector3.up * .04f; q.t.rotation = Quaternion.identity; q.a = r; q.c = c; q.life = life; Place(q); }
        /// <summary>Marks a danger spot on the floor that fills up until the attack lands.</summary>
        public static void Warn(Vector3 p, float r, Color c, float life) { var q = Get("warn", Shapes.Disc, () => new Material(Res.Fx("fx_ring", true))); q.kind = 2; q.t.position = p + Vector3.up * .05f; q.t.rotation = Quaternion.identity; q.a = r; q.c = c; q.life = life; Place(q); var i = Get("warnin", Shapes.Disc, () => new Material(Res.Fx("fx_blob", true))); i.kind = 3; i.t.position = p + Vector3.up * .045f; i.t.rotation = Quaternion.identity; i.a = r; i.c = c.Mul(.55f); i.life = life; Place(i); }
        public static void Slash(Vector3 p, Quaternion rot, float size, Color c, float life = .16f) { var q = Get("slash", Shapes.Arc, () => new Material(Res.Fx("fx_glow", true))); q.kind = 4; q.t.position = p; q.t.rotation = rot; q.a = size; q.c = c; q.life = life; Place(q); }
        public static void Ball(Vector3 p, float r, Color c, float life) { var q = Get("ball", Shapes.Sphere, () => { var m = Res.Make("Barrier"); return m; }); q.kind = 5; q.t.position = p; q.a = r; q.c = c; q.life = life; Place(q); }
        /// <summary>Jagged lightning between two points.</summary>
        public static void Bolt(Vector3 a, Vector3 b, Color c, float w = .05f)
        {
            float l = Vector3.Distance(a, b); int n = Mathf.Clamp((int)(l / .35f), 2, 14); var p0 = a; for (int i = 1; i <= n; i++) { var p1 = Vector3.Lerp(a, b, i / (float)n) + (i < n ? UnityEngine.Random.insideUnitSphere * .16f : Vector3.zero); var q = Get("bolt", Shapes.Cube, () => new Material(Res.Fx("", true))); q.kind = 6; q.t.position = (p0 + p1) * .5f; q.t.rotation = Quaternion.LookRotation(p1 - p0 + Vector3.up * 1e-4f); q.a = (p1 - p0).magnitude; q.b = w; q.c = c; q.life = .16f; Place(q); p0 = p1; }
            Burst(T.Spark, b, 6, 2.5f, .05f, .3f, c);
        }
        static void Place(Pop p)
        {
            float k = p.time / p.life, e = 1 - (1 - k) * (1 - k);
            switch (p.kind)
            {
                case 0: { float r = Mathf.Max(.05f, p.a * e); p.t.localScale = new Vector3(r, p.b * (1 - k * .6f), r); p.m.SetColor(P.Color, p.c.A((1 - k) * .75f)); break; }
                case 1: { float r = Mathf.Max(.1f, p.a * 2.4f * e); p.t.localScale = new Vector3(r, 1, r); p.m.SetColor(P.Color, p.c.A(1 - k)); break; }
                case 2: { float r = p.a * 2.4f; p.t.localScale = new Vector3(r, 1, r); p.m.SetColor(P.Color, p.c.A(.55f + .45f * Mathf.Sin(p.time * 22))); break; }
                case 3: { float r = p.a * 2.1f * k; p.t.localScale = new Vector3(r, 1, r); p.m.SetColor(P.Color, p.c.A(.85f)); break; }
                case 4: p.t.localScale = Vector3.one * p.a * (.85f + .25f * e); p.m.SetColor(P.Color, p.c.A(1 - k)); break;
                case 5: p.t.localScale = Vector3.one * p.a * (.3f + .7f * e); p.m.SetColor(P.Color, p.c); p.m.SetFloat(P.Amt, (1 - k) * 1.6f); break;
                case 6: p.t.localScale = new Vector3(p.b * (1 - k), p.b * (1 - k), p.a); p.m.SetColor(P.Color, p.c.A(1)); break;
            }
        }
        public static void Number(Vector3 p, string s, Color c, float size)
        {
            if (!Save.D.numbers) return; Num n; if (freeNum.Count > 0) n = freeNum.Pop(); else if (nums.Count > 14) { n = nums[0]; nums.RemoveAt(0); } else { var g = new GameObject("num"); g.transform.SetParent(root, false); var t = g.AddComponent<TMPro.TextMeshPro>(); t.font = Res.font; t.alignment = TMPro.TextAlignmentOptions.Center; t.textWrappingMode = TMPro.TextWrappingModes.NoWrap; t.rectTransform.sizeDelta = new Vector2(2, .5f); if (Res.fontOut) t.fontSharedMaterial = Res.fontOut; U.Plain(t.renderer); n = new Num { t = t }; }
            n.t.gameObject.SetActive(true); n.t.text = s; n.t.color = c; n.t.fontSize = 2.1f; n.time = 0; n.p = p; n.v = new Vector3(U.R(-.5f, .5f), 1.7f, U.R(-.5f, .5f)); n.size = size; nums.Add(n);
        }
        public static void Boom(Vector3 p, float r, Color c)
        {
            Shock(new Vector3(p.x, Mathf.Max(0, p.y - .3f), p.z), r, c, .4f, .9f); Ball(p, r * .75f, c.Mul(.8f), .28f); Burst(T.Glow, p, 14, 3.5f * r * .4f, .35f * r * .4f, .4f, c); Burst(T.Smoke, p, 9, 1.8f, .8f, 1f, new Color(.30f, .27f, .26f, .6f), default, 1.2f); Burst(T.Spark, p, 16, 6, .08f, .5f, c); Look.AddFlash(p, c.Mul(3), r * 2.6f, .35f);
        }
        public static void Hit(Vector3 p, Vector3 d, Color c, float pow) { Emit(T.Star, p, Vector3.zero, .30f + .28f * pow, .13f, Color.Lerp(c, Color.white, .5f)); Burst(T.Spark, p, 4 + (int)(7 * pow), 2 + 3 * pow, .05f, .32f, c, d * (2 + 2 * pow)); Look.AddFlash(p, c.Mul(.7f), 2.2f, .12f); }
        public static void Dust(Vector3 p, int n, float r, Color c) { for (int i = 0; i < n; i++) { var d = U.OnCircle(U.R(0, 6.28f), 1); Emit(T.Smoke, p + d * r * .3f, d * r * U.R(1, 2) + Vector3.up * U.R(.1f, .6f), U.R(.25f, .55f), U.R(.5f, 1), c); } }

        public static void Tick(float dt)
        {
            for (int i = pops.Count - 1; i >= 0; i--) { var p = pops[i]; p.time += dt; if (p.time >= p.life) { p.g.SetActive(false); free[p.g.name].Push(p); pops.RemoveAt(i); } else Place(p); }
            var cam = Rig.I.head; for (int i = nums.Count - 1; i >= 0; i--) { var n = nums[i]; n.time += dt; if (n.time > .85f) { n.t.gameObject.SetActive(false); freeNum.Push(n); nums.RemoveAt(i); continue; } n.v.y -= 3.6f * dt; n.p += n.v * dt; var d = n.p - cam; float l = Mathf.Max(.15f, d.magnitude), pull = Mathf.Min(.25f, l * .3f), s = n.size * Mathf.Clamp((l - pull) * .37f, .06f, 2.6f) * (n.time < .12f ? U.OutBack(n.time / .12f) : 1) * (n.time > .6f ? 1 - (n.time - .6f) / .25f : 1); n.t.transform.SetPositionAndRotation(n.p - d / l * pull, Quaternion.LookRotation(d)); n.t.transform.localScale = Vector3.one * s; }
            foreach (var c in chunks)
            {
                for (int i = c.l.Count - 1; i >= 0; i--) { var b = c.l[i]; b.t -= dt; if (b.t <= 0) { c.l[i] = c.l[c.l.Count - 1]; c.l.RemoveAt(c.l.Count - 1); continue; } b.v.y -= 11 * dt; b.p += b.v * dt; if (b.p.y < .04f && b.v.y < 0) { b.p.y = .04f; b.v = new Vector3(b.v.x * .55f, -b.v.y * .32f, b.v.z * .55f); b.w *= .5f; } b.r = Quaternion.Euler(b.w * dt) * b.r; c.l[i] = b; }
                if (c.l.Count == 0) continue; for (int i = 0; i < c.l.Count; i++) { var b = c.l[i]; c.mx[i] = Matrix4x4.TRS(b.p, b.r, Vector3.one * (b.s * Mathf.Min(1, b.t * 3))); }
                if (!Res.Draws) continue; var rp = new RenderParams(c.mat) { worldBounds = new Bounds(cam, Vector3.one * 60) }; Graphics.RenderMeshInstanced(rp, c.mesh, 0, c.mx, c.l.Count);
            }
        }
        public static void ClearAll() { foreach (var c in chunks) c.l.Clear(); for (int i = pops.Count - 1; i >= 0; i--) { pops[i].g.SetActive(false); free[pops[i].g.name].Push(pops[i]); } pops.Clear(); foreach (var n in nums) { n.t.gameObject.SetActive(false); freeNum.Push(n); } nums.Clear(); foreach (var p in ps) if (p) p.Clear(); }
    }

    /// <summary>Sounds and layered music.</summary>
    public static class Snd
    {
        static readonly AudioSource[] src = new AudioSource[22]; static int next; static AudioSource ui, a, b, amb, jing; static string cur = "", ambCur = ""; static AudioReverbZone echo; static readonly List<(AudioSource s, float v)> loops = new List<(AudioSource, float)>(); static float mixTo, mix, duck, fade = 1; static readonly Dictionary<string, float> last = new Dictionary<string, float>();
        static readonly Dictionary<string, int> vary = new Dictionary<string, int> { { "swing", 3 }, { "hit", 3 }, { "banana", 3 }, { "hurt", 2 } };
        public static bool mute; public static int played;
        public static void Init(Transform parent)
        {
            var r = new GameObject("Sound").transform; r.SetParent(parent, false); last.Clear(); loops.Clear(); cur = ambCur = ""; echo = new GameObject("echo").AddComponent<AudioReverbZone>(); echo.transform.SetParent(r, false); echo.minDistance = 900; echo.maxDistance = 1000; echo.reverbPreset = AudioReverbPreset.Off;
            for (int i = 0; i < src.Length; i++) { var s = new GameObject("s" + i).AddComponent<AudioSource>(); s.transform.SetParent(r, false); s.spatialBlend = 1; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 1.2f; s.maxDistance = 26; s.dopplerLevel = 0; s.playOnAwake = false; s.reverbZoneMix = .55f; src[i] = s; }
            AudioSource Flat(string n, bool loop) { var s = new GameObject(n).AddComponent<AudioSource>(); s.transform.SetParent(r, false); s.spatialBlend = 0; s.loop = loop; s.playOnAwake = false; s.bypassReverbZones = true; return s; }
            ui = Flat("ui", false); a = Flat("music a", true); b = Flat("music b", true); amb = Flat("ambience", true); jing = Flat("jingle", false);
        }
        public static void Play(string n, Vector3 p, float vol = 1, float pitch = 1, float rnd = .07f)
        {
            if (mute) return; float t = Time.unscaledTime; if (last.TryGetValue(n, out var l) && t - l < .035f) return; last[n] = t; played++; if (vary.TryGetValue(n, out var k)) n += UnityEngine.Random.Range(1, k + 1); var c = Res.Clip(n); if (!c) return;
            var s = src[next]; for (int i = 0; i < src.Length; i++) { int q = (next + i) % src.Length; if (!src[q].isPlaying) { s = src[q]; next = q; break; } } next = (next + 1) % src.Length; s.transform.position = p; s.clip = c; s.volume = vol * Save.D.sfx; s.pitch = pitch * U.R(1 - rnd, 1 + rnd); s.Play();
        }
        public static void Ui(string n, float vol = .7f, float pitch = 1) { if (mute) return; if (vary.TryGetValue(n, out var k)) n += UnityEngine.Random.Range(1, k + 1); var c = Res.Clip(n); if (c) { ui.pitch = 1; ui.PlayOneShot(c, vol * Save.D.sfx); } }
        /// <summary>Plays a song. Dungeon songs have a calm and a fighting layer that blend into each other.</summary>
        public static void Music(string n, bool layered)
        {
            if (n == cur || mute) return; cur = n; a.Stop(); b.Stop(); mix = mixTo = 0; fade = 0; if (string.IsNullOrEmpty(n)) return; a.clip = Res.Clip(layered ? n + "_a" : n); b.clip = layered ? Res.Clip(n + "_b") : null; double t = AudioSettings.dspTime + .15; a.volume = b.volume = 0; a.PlayScheduled(t); if (b.clip) b.PlayScheduled(t);
        }
        /// <summary>How the place echoes.</summary>
        public static void Echo(Biome b) { if (!echo) return; var want = b.IsCamp ? AudioReverbPreset.Livingroom : b == Biome.All[0] ? AudioReverbPreset.Stoneroom : b == Biome.All[1] ? AudioReverbPreset.Cave : b == Biome.All[2] ? AudioReverbPreset.StoneCorridor : AudioReverbPreset.Auditorium; if (b.IsCamp) want = AudioReverbPreset.Hallway; if (echo.reverbPreset != want) echo.reverbPreset = want; }
        /// <summary>A sound that belongs to a place, for example a fire. You hear it when you are close.</summary>
        public static void Loop(Transform parent, string clip, Vector3 p, float vol, float range) { if (mute) return; var c = Res.Clip(clip); if (!c) return; var s = new GameObject("loop " + clip).AddComponent<AudioSource>(); s.transform.SetParent(parent, false); s.transform.position = p; s.clip = c; s.loop = true; s.spatialBlend = 1; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = .8f; s.maxDistance = range; s.dopplerLevel = 0; s.reverbZoneMix = .4f; s.volume = vol * Save.D.sfx; s.time = U.Rand * c.length * .9f; s.Play(); loops.Add((s, vol)); }
        public static void Fight(bool on) { mixTo = on ? 1 : 0; }
        public static void Ambience(string n) { if (n == ambCur || mute) return; ambCur = n; amb.Stop(); if (string.IsNullOrEmpty(n)) return; amb.clip = Res.Clip(n); amb.Play(); }
        public static void Jingle(string n) { if (mute) return; jing.clip = Res.Clip(n); jing.volume = Save.D.music * .95f; jing.Play(); duck = n == "j_clear" ? 1.6f : 5; }
        public static void Tick(float dt)
        {
            mix = Mathf.MoveTowards(mix, mixTo, dt * .8f); duck = Mathf.Max(0, duck - dt); fade = Mathf.MoveTowards(fade, duck > 0 ? .15f : 1, dt * 1.6f); float v = Save.D.music * .55f * fade; a.volume = v * (b.clip ? Mathf.Cos(mix * Mathf.PI * .5f) * .9f + .1f : 1); b.volume = b.clip ? v * Mathf.Sin(mix * Mathf.PI * .5f) : 0; amb.volume = Save.D.sfx * .30f; for (int i = loops.Count - 1; i >= 0; i--) { if (!loops[i].s) { loops.RemoveAt(i); continue; } loops[i].s.volume = loops[i].v * Save.D.sfx; }
        }
    }
}
