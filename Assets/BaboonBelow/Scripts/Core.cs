using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Numbers used everywhere.</summary>
    public static class K
    {
        /// <summary>Only games that speak the same language can play together. This changes when the messages between headsets change.</summary>
        public const string Version = "1.2.1";
        /// <summary>The version players see, and the number that has to go up with every new file for the store.</summary>
        public const string Release = "1.3.0"; public const int Build = 7;
        /// <summary>Small things are only for the hands. Your body walks over them and monsters see past them.</summary>
        public const int World = 8, Barrier = 9, Climb = 10, Small = 11, Bulk = 12;
        /// <summary>Who sees what. Film: only the film camera (your own baboon with its head). Mine: your body without a head, never seen by others or in a selfie. Eyes: menus and health, never on film. Tablet: the camera in your hands. Window: the picture for the PC window.</summary>
        public const int Film = 13, Mine = 14, Eyes = 15, Tablet = 16, Window = 17;
        public const int Solid = 1 << World | 1 << Barrier | 1 << Bulk, HandMask = 1 << World | 1 << Barrier | 1 << Climb | 1 << Small, Sight = 1 << World | 1 << Bulk; // Bulk is only for bodies, Small only for hands
        public const float Tile = 2f, Grid = 26f, WallH = 4.4f;
        public const int MaxPlayers = 4;
    }

    /// <summary>Repeatable random numbers: the same seed builds the same dungeon on every headset.</summary>
    public sealed class Rng
    {
        uint s;
        public Rng(int seed) { s = (uint)seed * 2654435761u ^ 0x9E3779B9u; if (s == 0) s = 1; for (int i = 0; i < 4; i++) Next(); }
        public uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public float F() => (Next() & 0xFFFFFF) / 16777216f;
        public float R(float a, float b) => a + (b - a) * F();
        public int I(int n) => n <= 0 ? 0 : (int)(Next() % (uint)n);
        public int I(int a, int b) => a + I(b - a + 1);
        public bool P(float p) => F() < p;
        public T Pick<T>(IList<T> l) => l[I(l.Count)];
        public void Shuffle<T>(IList<T> l) { for (int i = l.Count - 1; i > 0; i--) { int j = I(i + 1); (l[i], l[j]) = (l[j], l[i]); } }
        public int Weighted(params float[] w) { float t = 0; foreach (var x in w) t += x; t *= F(); for (int i = 0; i < w.Length; i++) { t -= w[i]; if (t < 0) return i; } return w.Length - 1; }
    }

    public static class U
    {
        public static float Rand => UnityEngine.Random.value;
        public static float R(float a, float b) => UnityEngine.Random.Range(a, b);
        public static bool P(float p) => UnityEngine.Random.value < p;
        public static Vector3 Flat(this Vector3 v) => new Vector3(v.x, 0, v.z);
        public static Vector3 WithY(this Vector3 v, float y) => new Vector3(v.x, y, v.z);
        public static float Damp(float rate, float dt) => 1 - Mathf.Exp(-rate * dt);
        public static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        public static float Bump(float x) => x <= 0 || x >= 1 ? 0 : Mathf.Sin(x * Mathf.PI);
        public static float OutBack(float x) { x = Mathf.Clamp01(x) - 1; return 1 + 2.7f * x * x * x + 1.7f * x * x; }
        public static Color A(this Color c, float a) { c.a = a; return c; }
        public static Color Mul(this Color c, float m) => new Color(c.r * m, c.g * m, c.b * m, c.a);
        public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
        public static Vector3 OnCircle(float ang, float r) => new Vector3(Mathf.Cos(ang) * r, 0, Mathf.Sin(ang) * r);
        public static float YawOf(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        public static Vector3 SegClosest(Vector3 a, Vector3 b, Vector3 p) { var d = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(1e-6f, d.sqrMagnitude)); return a + d * t; }
        /// <summary>Launch speed that lands a thrown thing on a target after the given time.</summary>
        public static Vector3 Lob(Vector3 from, Vector3 to, float time, float g) { var d = to - from; return new Vector3(d.x / time, d.y / time + .5f * g * time, d.z / time); }
        public static string Time(float s) { int t = Mathf.Max(0, (int)s); return (t / 60) + ":" + (t % 60).ToString("00"); }
        public static GameObject Go(string name, Transform parent = null, Mesh mesh = null, Material mat = null)
        {
            var g = new GameObject(name); if (parent) g.transform.SetParent(parent, false);
            if (mesh) { g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; Plain(r); }
            return g;
        }
        public static void Plain(Renderer r) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion; }
        /// <summary>A round post from the ground up, for the body. The hands feel the picture itself, see Solids.cs.</summary>
        public static void Post(Transform parent, Vector3 foot, float r, float h, string name) { var g = new GameObject(name) { layer = K.Bulk }; g.transform.SetParent(parent, false); g.transform.localPosition = foot; var c = g.AddComponent<CapsuleCollider>(); c.radius = r; c.height = h + r * 2; c.center = Vector3.up * h * .5f; }
        public static BoxCollider Box(Transform parent, Vector3 c, Vector3 size, int layer, string name = "col")
        {
            var g = new GameObject(name) { layer = layer }; g.transform.SetParent(parent, false); g.transform.localPosition = c; var b = g.AddComponent<BoxCollider>(); b.size = size; return b;
        }
        public static void Kill(UnityEngine.Object o) { if (!o) return; if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
    }

    /// <summary>Loads models, textures, sounds and shaders once and keeps them.</summary>
    public static class Res
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>(); static readonly Dictionary<string, string> kits = new Dictionary<string, string>(); /// <summary>The set of models one belongs to, for example Props or Hall.</summary>
        public static string KitOf(string n) => kits.TryGetValue(n, out var k) ? k : "";
        static readonly Dictionary<string, Texture2D> tex = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        public static TMPro.TMP_FontAsset font; public static Material fontOut, fontOver;

        public static void Init()
        {
            meshes.Clear(); tex.Clear(); clips.Clear(); shaders.Clear(); mats.Clear();
            foreach (var kit in new[] { "Items", "Props", "Hall", "Gear", "Machine", "Owner", "Decor", "Staff", "Camera" }) foreach (var m in Resources.LoadAll<Mesh>("Models/" + kit)) { meshes[m.name] = m; kits[m.name] = kit; } foreach (var c in Resources.LoadAll<AudioClip>("Audio")) clips[c.name] = c;
            font = Resources.Load<TMPro.TMP_FontAsset>("Fonts/Bangers"); if (!font) font = TMPro.TMP_Settings.defaultFontAsset; else { fontOut = Resources.Load<Material>("Fonts/Bangers Outline"); fontOver = Resources.Load<Material>("Fonts/Bangers Over"); }
        }
        /// <summary>Whether a model or a texture is there at all.</summary>
        public static bool Has(string n) => meshes.ContainsKey(n); public static bool HasTex(string n) { if (!tex.TryGetValue(n, out var t)) { t = Resources.Load<Texture2D>("Tex/" + n); if (!t) return false; tex[n] = t; } return t; }
        /// <summary>False only in tests without a graphics chip.</summary>
        public static readonly bool Draws = SystemInfo.supportsInstancing;
        public static Mesh Mesh(string n) { if (!meshes.TryGetValue(n, out var m)) { Debug.LogError("Missing model " + n); meshes[n] = m = Shapes.Cube; } return m; }
        public static Texture2D Tex(string n) { if (!tex.TryGetValue(n, out var t)) { t = Resources.Load<Texture2D>("Tex/" + n); if (!t) Debug.LogError("Missing texture " + n); tex[n] = t; } return t; }
        public static AudioClip Clip(string n) { if (!clips.TryGetValue(n, out var t)) { t = Resources.Load<AudioClip>("Audio/" + n); if (!t) Debug.LogError("Missing sound " + n); clips[n] = t; } return t; }
        public static Shader Shader(string n) { if (!shaders.TryGetValue(n, out var t)) { t = Resources.Load<Shader>("Shaders/" + n); if (!t) Debug.LogError("Missing shader " + n); shaders[n] = t; } return t; }

        /// <summary>Fine grit that shows up close, for big things that share one picture.</summary>
        public static void Detail(Material m) { m.SetTexture(P.Det, Tex("detail_n")); m.SetFloat(P.DetS, 40); }
        /// <summary>A shared lit material for a model made with the art kit.</summary>
        public static Material Char(string set, bool unique = false)
        {
            string k = "char/" + set; if (!unique && mats.TryGetValue(k, out var m)) return m;
            m = new Material(Shader("Char")) { name = set, enableInstancing = true }; m.SetTexture(P.Main, Tex(set + "_a")); m.SetTexture(P.Pack, Tex(set + "_n")); if (set == "Props" || set == "Hall" || set == "Decor") Detail(m); if (!unique) mats[k] = m; return m;
        }
        public static Material Flat(Color c, float glow = 0)
        {
            string k = "flat/" + ColorUtility.ToHtmlStringRGBA(c) + glow; if (mats.TryGetValue(k, out var m)) return m;
            m = new Material(Shader("Char")) { name = "flat", enableInstancing = true }; m.SetTexture(P.Main, Texture2D.whiteTexture); m.SetTexture(P.Pack, FlatPack); m.SetColor(P.Tint, c.Mul(1 / 2.1f)); m.SetFloat(P.TintOn, 1); m.SetFloat(P.Bump, 0); Even(m); if (glow > 0) m.SetColor(P.Amb, c.Mul(glow)); mats[k] = m; return m;
        }
        /// <summary>Soft, even light, so signs and buttons are always easy to read.</summary>
        static void Even(Material m) { m.SetColor(P.Amb, new Color(.86f, .84f, .82f)); m.SetColor(P.AmbG, new Color(.62f, .58f, .56f)); m.SetVector(P.D0, new Vector4(-.35f, .8f, -.48f, 0)); m.SetColor(P.C0, new Color(.42f, .38f, .32f)); m.SetColor(P.C1, Color.black); m.SetColor(P.Rim, new Color(.10f, .10f, .10f)); }
        /// <summary>Painted wooden planks for signs.</summary>
        public static Material Wood(Color mul) { string k = "wood/" + ColorUtility.ToHtmlStringRGBA(mul); if (mats.TryGetValue(k, out var m)) return m; m = Char("wood", true); Even(m); m.SetColor(P.Mul, mul); mats[k] = m; return m; }
        static Texture2D flatPack;
        public static Texture2D FlatPack { get { if (!flatPack) { flatPack = new Texture2D(2, 2, TextureFormat.RGBA32, false, true); var c = new Color(.5f, .5f, 0, .25f); flatPack.SetPixels(new[] { c, c, c, c }); flatPack.Apply(); } return flatPack; } }
        /// <summary>Glow (additive) or normal see-through material.</summary>
        public static Material Fx(string t, bool add = true, int zt = 4)
        {
            string k = "fx/" + t + add + zt; if (mats.TryGetValue(k, out var m)) return m;
            m = new Material(Shader("Fx")) { name = "fx " + t }; m.SetTexture(P.Main, t == "" ? Texture2D.whiteTexture : Tex(t)); m.SetFloat(P.Dst, add ? 1 : 10); m.SetFloat(P.Add, add ? 1 : 0); m.SetFloat(P.ZT, zt); mats[k] = m; return m;
        }
        public static Material Make(string shader, string key = null)
        {
            if (key != null && mats.TryGetValue(key, out var m)) return m;
            m = new Material(Shader(shader)) { name = key ?? shader }; if (m.HasProperty(P.Noise)) m.SetTexture(P.Noise, Tex("fx_noise")); if (key != null) mats[key] = m; return m;
        }
    }

    /// <summary>Shader property ids.</summary>
    public static class P
    {
        static int I(string s) => UnityEngine.Shader.PropertyToID(s);
        public static readonly int Main = I("_MainTex"), Pack = I("_PackTex"), Lay = I("_LayTex"), Noise = I("_NoiseTex"), Tint = I("_Tint"), TintOn = I("_TintOn"), Glow = I("_Glow"), Flash = I("_Flash"), Rim = I("_Rim"), Dis = I("_Dis"), DisCol = I("_DisCol"),
            Bump = I("_Bump"), Amb = I("_Amb"), AmbG = I("_AmbG"), D0 = I("_D0"), C0 = I("_C0"), D1 = I("_D1"), C1 = I("_C1"), Color = I("_Color"), Mul = I("_Mul"), Facet = I("_Facet"), Stone = I("_Stone"), Dst = I("_Dst"), Add = I("_Add"), ZT = I("_ZT"), Amt = I("_Amt"), Cull = I("_Cull"),
            Fog = I("_BBFog"), Fog2 = I("_BBFog2"), DynP = I("_BBDynP"), DynC = I("_BBDynC"), LayAmt = I("_Lay"), Det = I("_DetTex"), DetS = I("_DetS"), Spec = I("_Spec"), Env = I("_EnvTex"), EnvC = I("_EnvC"), EnvH = I("_EnvH"), Wet = I("_WetTex"), Core = I("_Core"), Round = I("_Round"), Mirror = I("_Mirror");
    }

    /// <summary>Simple meshes built in code.</summary>
    public static class Shapes
    {
        static Mesh cube, quad, disc, ring, sphere, arc;
        public static Mesh Cube { get { if (!cube) cube = RoundBox(Vector3.one * .5f, .04f); return cube; } }
        public static Mesh Quad { get { if (!quad) { quad = new Mesh { name = "quad" }; quad.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }; quad.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }; quad.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }; quad.tangents = new[] { new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1), new Vector4(1, 0, 0, -1) }; quad.colors32 = White(4); quad.triangles = new[] { 0, 2, 1, 0, 3, 2 }; quad.RecalculateBounds(); } return quad; } }
        /// <summary>Flat square lying on the ground, facing up.</summary>
        public static Mesh Disc { get { if (!disc) { disc = new Mesh { name = "disc" }; disc.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, 0, .5f) }; disc.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }; disc.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }; disc.colors32 = White(4); disc.triangles = new[] { 0, 2, 1, 0, 3, 2 }; disc.RecalculateBounds(); } return disc; } }
        static Color32[] White(int n) { var c = new Color32[n]; for (int i = 0; i < n; i++) c[i] = new Color32(255, 255, 255, 255); return c; }
        /// <summary>Ring wall used for shockwaves: radius 1, height 1, u goes around, v goes up.</summary>
        public static Mesh Ring
        {
            get
            {
                if (ring) return ring; int n = 40; var v = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color32>(); var t = new List<int>();
                for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v.Add(d); v.Add(d * 1.02f + Vector3.up); u.Add(new Vector2(i * 8f / n, 0)); u.Add(new Vector2(i * 8f / n, 1)); c.Add(new Color32(255, 255, 255, 255)); c.Add(new Color32(255, 255, 255, 0)); if (i < n) { int k = i * 2; t.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); } }
                ring = new Mesh { name = "ring" }; ring.SetVertices(v); ring.SetUVs(0, u); ring.SetColors(c); ring.SetTriangles(t, 0); ring.RecalculateNormals(); ring.RecalculateBounds(); return ring;
            }
        }
        public static Mesh Sphere
        {
            get
            {
                if (sphere) return sphere; int a = 20, b = 12; var v = new List<Vector3>(); var u = new List<Vector2>(); var t = new List<int>();
                for (int j = 0; j <= b; j++) for (int i = 0; i <= a; i++) { float th = j * Mathf.PI / b, ph = i * Mathf.PI * 2 / a; v.Add(new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph))); u.Add(new Vector2(i * 4f / a, j * 2f / b)); if (i < a && j < b) { int k = j * (a + 1) + i; t.AddRange(new[] { k, k + 1, k + a + 1, k + 1, k + a + 2, k + a + 1 }); } }
                sphere = new Mesh { name = "sphere" }; sphere.SetVertices(v); sphere.SetNormals(v); sphere.SetUVs(0, u); var c = new Color32[v.Count]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 255, 255, 255); sphere.colors32 = c; var tan = new Vector4[v.Count]; for (int i = 0; i < tan.Length; i++) tan[i] = new Vector4(1, 0, 0, 1); sphere.tangents = tan; sphere.SetTriangles(t, 0); sphere.RecalculateBounds(); return sphere;
            }
        }
        /// <summary>Crescent used for sword slashes and swing trails, lying in the xz plane, facing +z.</summary>
        public static Mesh Arc
        {
            get
            {
                if (arc) return arc; int n = 14; var v = new List<Vector3>(); var u = new List<Vector2>(); var c = new List<Color32>(); var t = new List<int>();
                for (int i = 0; i <= n; i++) { float f = i / (float)n, a = Mathf.Lerp(-70, 70, f) * Mathf.Deg2Rad, w = Mathf.Sin(f * Mathf.PI); var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); v.Add(d); v.Add(d * (1 - .42f * w)); u.Add(new Vector2(f, .5f)); u.Add(new Vector2(f, 0)); byte q = (byte)(255 * w); c.Add(new Color32(255, 255, 255, q)); c.Add(new Color32(255, 255, 255, 0)); if (i < n) { int k = i * 2; t.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 }); } }
                arc = new Mesh { name = "arc" }; arc.SetVertices(v); arc.SetUVs(0, u); arc.SetColors(c); arc.SetTriangles(t, 0); arc.RecalculateNormals(); arc.RecalculateBounds(); return arc;
            }
        }
        /// <summary>Box with soft edges, half size h.</summary>
        public static Mesh RoundBox(Vector3 h, float r, float uvs = 0)
        {
            r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .95f); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tan = new List<Vector4>(); var t = new List<int>(); var ix = new[] { -1f, -.5f, .5f, 1f };
            foreach (var d in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
            {
                Vector3 a = Mathf.Abs(d.y) > .5f ? Vector3.right : Vector3.Cross(Vector3.up, d), b = Vector3.Cross(d, a); int s = v.Count;
                for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++)
                    {
                        float ha = Mathf.Abs(Vector3.Dot(a, h)), hb = Mathf.Abs(Vector3.Dot(b, h)), hd = Mathf.Abs(Vector3.Dot(d, h)); bool ei = i == 0 || i == 3, ej = j == 0 || j == 3; float x = Mathf.Sign(ix[i]) * (ha - (ei ? 0 : r)), y = Mathf.Sign(ix[j]) * (hb - (ej ? 0 : r)); float q = ei && ej ? .577f : ei || ej ? .7071f : 1;
                        var nn = (d * q + a * (ei ? Mathf.Sign(ix[i]) * q : 0) + b * (ej ? Mathf.Sign(ix[j]) * q : 0)).normalized; var core = d * (hd - r) + a * Mathf.Sign(ix[i]) * (ha - r) + b * Mathf.Sign(ix[j]) * (hb - r); v.Add(core + nn * r); n.Add(nn); uv.Add(uvs == 0 ? new Vector2(x / ha * .5f + .5f, y / hb * .5f + .5f) : uvs > 0 ? new Vector2(x, y) * uvs : new Vector2(y, x) * -uvs); tan.Add(new Vector4(a.x, a.y, a.z, 1));
                    }
                for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++) { int k = s + j * 4 + i; t.AddRange(new[] { k, k + 1, k + 5, k, k + 5, k + 4 }); }
            }
            var m = new Mesh { name = "roundbox" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTangents(tan); var c = new Color32[v.Count]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(255, 255, 255, 255); m.colors32 = c; m.SetTriangles(t, 0);
            // make sure faces point outwards
            var tr = m.triangles; if (Vector3.Dot(Vector3.Cross(v[tr[1]] - v[tr[0]], v[tr[2]] - v[tr[0]]), n[tr[0]]) < 0) { for (int i = 0; i < tr.Length; i += 3) (tr[i + 1], tr[i + 2]) = (tr[i + 2], tr[i + 1]); m.triangles = tr; }
            m.RecalculateBounds(); return m;
        }
    }

    [Serializable]
    public class SaveData
    {
        public int version = 2, golden, runs, wins, bestFloor, curse, maxCurse, kills, bossKills, slams, parries, bananasTotal, bestCombo, dailyDone, dailyBest, deaths, revives, thrown, bestLoop, climbDay;
        public float playTime, bestTime;
        public int[] up = new int[12]; public int[] kindKills = new int[24]; public int[] worn = new int[4]; public int level = 1, xp, xpTotal, realms = 1, invites, events, thieves; public string uid = "";
        public List<int> weapons = new List<int> { 0, 1 }; public List<int> feats = new List<int>(); public List<int> hats = new List<int> { 0 }; public List<int> seenBoons = new List<int>(), gear = new List<int>(), seenGear = new List<int>(), relics = new List<int>(), seenKinds = new List<int>();
        public FriendData friends = new FriendData();
        /// <summary>The last code you typed, and the key for online play. The key is empty until you play online for the first time.</summary>
        public string myCode = "", online = ""; public int net;
        public int startWeapon = 1, fur, hat; public string name = "";
        public bool tutorial;
        // settings
        public float music = .6f, sfx = 1f, vignette = .5f, weaponPitch = 45f; public int turn = 1; public int res; public bool hud = true, leftHanded, toggle, easy, numbers = true, haptics = true, badge = true;
        public CameraSettings camera = new CameraSettings();
        public RunSave run = new RunSave();
    }
    /// <summary>People you know. Kept on this headset.</summary>
    [Serializable] public class Buddy { public string uid = "", name = ""; public int fur, hat, level, bestFloor, wins; public int[] worn = new int[4]; public long seen; }
    [Serializable] public class FriendData { public List<Buddy> list = new List<Buddy>(), asked = new List<Buddy>(), wants = new List<Buddy>(), blocked = new List<Buddy>(), recent = new List<Buddy>(); public int seeMe, joinMe; public bool requests = true, invites = true; }
    /// <summary>A run you stopped in the middle, so you can go on another day.</summary>
    [Serializable]
    public class RunSave { public bool on, daily, won; public int back, realms, seed, floor, curse, kills, bananas, golden, rerolls, lives, wind, floorsDone; public float time, hp, bonusHp, dealt; public int[] boon, wpn; public List<int> order = new List<int>(); public RunStat stat = new RunStat(); }

    public static class Save
    {
        public static SaveData D = new SaveData();
        static string Dir => string.IsNullOrEmpty(overrideDir) ? Application.persistentDataPath : overrideDir; public static string Folder => Dir;
        public static string overrideDir; static float dirtyAt = -1;
        static string Path => System.IO.Path.Combine(Dir, "baboon_save.json");
        public static void Load()
        {
            D = null;
            foreach (var p in new[] { Path, Path + ".bak" })
                try { if (System.IO.File.Exists(p)) { D = JsonUtility.FromJson<SaveData>(System.IO.File.ReadAllText(p)); if (D != null) break; } } catch (Exception e) { Debug.LogWarning("Save file problem: " + e.Message); }
            if (D == null) D = new SaveData();
            if (D.up == null || D.up.Length < 12) Array.Resize(ref D.up, 12); if (D.kindKills == null || D.kindKills.Length < 24) Array.Resize(ref D.kindKills, 24); if (D.worn == null || D.worn.Length < 4) Array.Resize(ref D.worn, 4); D.level = Mathf.Max(1, D.level); D.realms |= 1; if (D.friends == null) D.friends = new FriendData(); if (string.IsNullOrEmpty(D.uid)) { D.uid = Guid.NewGuid().ToString("N").Substring(0, 12); Dirty(); }
            // people who played the first version: arms only from now on, and no free levels lost
            if (D.version < 2) { D.version = 2; if (D.bestFloor >= 3) D.realms |= 2; if (D.bestFloor >= 5) D.realms |= 4; Dirty(); }
            if (D.run == null) D.run = new RunSave(); if (D.weapons.Count == 0) { D.weapons.Add(0); D.weapons.Add(1); }
        }
        public static void Dirty() { if (dirtyAt < 0) dirtyAt = UnityEngine.Time.unscaledTime + 1.5f; }
        public static void Tick() { if (dirtyAt >= 0 && UnityEngine.Time.unscaledTime > dirtyAt) Write(); }
        public static void Write()
        {
            dirtyAt = -1;
            try { System.IO.Directory.CreateDirectory(Dir); string j = JsonUtility.ToJson(D, true), tmp = Path + ".tmp"; System.IO.File.WriteAllText(tmp, j); if (System.IO.File.Exists(Path)) System.IO.File.Copy(Path, Path + ".bak", true); System.IO.File.Copy(tmp, Path, true); System.IO.File.Delete(tmp); }
            catch (Exception e) { Debug.LogWarning("Could not save: " + e.Message); }
        }
    }
}
