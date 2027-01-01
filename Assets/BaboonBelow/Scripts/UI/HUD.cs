using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>Everything that floats in your view: health, bananas, map, boss bar, screen tints.</summary>
    public static partial class HUD
    {
        public static Transform Root => root;

        static Transform root, bottomPanel, topPanel, mapG, combo;
        static readonly Transform[] chargeBars = new Transform[2];
        static readonly Transform[] chgF = new Transform[2];
        static readonly Material[] chgM = new Material[2];
        static readonly float[] warn = new float[2];
        static TextMeshPro healthText, banT, golT, bossT, comboT, waitT;
        static Transform healthFill, healthGhost, bossF, bossG;
        static Material healthMaterial;
        static MeshRenderer vignette, tunnel, black;
        static Material vigM, tunM, blackM;
        static float yaw;
        static float pitch;
        static float hpShow = 1;
        static float hpGhost = 1;
        static float bossGhost = 1;
        static float vigA;
        static float blackA = 1;
        static float blackTo;
        static float pulseA;
        static float tunA;
        static float dirA;
        static Color pulseC, vigC;
        public static float slowUntil = -1;
        static int mapKey;
        static Transform dirM;
        static Vector3 hurtFrom;
        static Quaternion view = Quaternion.identity;
        static float banPop;
        static int banWas;
        static Transform mapA, crosshair;
        static TextMeshPro askT, keysT, modeT;
        static float keysTill;
        const string Keys =
            "<color=#FFD36B>W A S D</color>  walk\n<color=#FFD36B>MOUSE</color>  look\n<color=#FFD36B>LEFT, RIGHT CLICK</color>  swing, use\n<color=#FFD36B>C</color>  slam   <color=#FFD36B>G</color>  grab\n<color=#FFD36B>E, F</color>  special\n<color=#FFD36B>SHIFT</color>  hands free   <color=#FFD36B>TAB</color>  menu";
        static Transform NewQuad(Transform parent, string name, Vector3 place, float width, float height, Color color, int order,
            string tex = "", bool add = false)
        {
            var material = new Material(AssetLoader.EffectMaterial(tex, add, 8));
            material.SetColor(ShaderIds.Color, color);
            var created = Helpers.NewObject(name, parent, MeshShapes.Quad, material);
            created.transform.localPosition = place;
            created.transform.localScale = new Vector3(width, height, 1);
            created.GetComponent<Renderer>().sortingOrder = order;
            return created.transform;
        }

        static Material MaterialOf(Transform target) => target.GetComponent<Renderer>().sharedMaterial;
        static TextMeshPro NewText(Transform parent, string text, float size, Color color, Vector3 place,
            TextAlignmentOptions textAlignmentOptions = TextAlignmentOptions.Center)
        {
            var label = GameMenus.Text(parent, text, size, color, 0, textAlignmentOptions, true);
            label.transform.localPosition = place;
            if (textAlignmentOptions == TextAlignmentOptions.Left)
                label.rectTransform.pivot = new Vector2(0, .5f);
            return label;
        }

        public static void Init(Transform parent)
        {
            root = new GameObject("HUD").transform;
            root.SetParent(parent, false);
            bottomPanel = new GameObject("low").transform;
            bottomPanel.SetParent(root, false);
            topPanel = new GameObject("boss").transform;
            topPanel.SetParent(root, false);
            mapG = new GameObject("map").transform;
            mapG.SetParent(root, false);
            combo = new GameObject("combo").transform;
            combo.SetParent(root, false);
            blackA = 1;
            blackTo = 0;
            vigA = pulseA = tunA = 0;
            slowUntil = -1;
            mapKey = 0;
            mapA = null;
            banWas = 0;
            NewQuad(bottomPanel, "back", new Vector3(.025f, 0, 0), .36f, .046f, new Color(.05f, .03f, .04f, .75f), 100);
            healthGhost = NewQuad(bottomPanel, "ghost", Vector3.zero, .34f, .030f, new Color(1, .85f, .5f, .9f), 101);
            healthFill = NewQuad(bottomPanel, "fill", Vector3.zero, .34f, .030f, Color.white, 102);
            healthMaterial = MaterialOf(healthFill);
            NewQuad(bottomPanel, "heart", new Vector3(-.178f, 0, 0), .070f, .070f, new Color(1, .30f, .28f), 103, "icons");
            SetIcon(bottomPanel.Find("heart"), 4);
            healthText = NewText(bottomPanel, "", .27f, Color.white, new Vector3(.025f, 0, 0));
            var quad = NewQuad(bottomPanel, "banana", new Vector3(-.13f, -.050f, 0), .046f, .046f, new Color(1, .85f, .25f), 103, "icons");
            SetIcon(quad, 3);
            banT = NewText(bottomPanel, "0", .32f, new Color(1, .92f, .55f), new Vector3(-.100f, -.050f, 0), TextAlignmentOptions.Left);
            var gi = NewQuad(bottomPanel, "golden", new Vector3(.045f, -.050f, 0), .046f, .046f, new Color(1, .62f, .10f), 103, "icons");
            SetIcon(gi, 6);
            golT = NewText(bottomPanel, "0", .32f, new Color(1, .75f, .25f), new Vector3(.075f, -.050f, 0), TextAlignmentOptions.Left);
            NewQuad(topPanel, "back", Vector3.zero, .92f, .046f, new Color(.05f, .03f, .04f, .8f), 100);
            bossG = NewQuad(topPanel, "ghost", Vector3.zero, .90f, .030f, new Color(1, .9f, .6f, .9f), 101);
            bossF = NewQuad(topPanel, "fill", Vector3.zero, .90f, .030f, new Color(.95f, .22f, .20f), 102);
            bossT = NewText(topPanel, "", .62f, new Color(1, .86f, .6f), new Vector3(0, .062f, 0));
            comboT = NewText(combo, "", .8f, new Color(1, .85f, .3f), Vector3.zero);
            waitT = NewText(root, "", .42f, Color.white, Vector3.zero);
            for (int i = 0; i < 2; i++)
            {
                chargeBars[i] = new GameObject("charge").transform;
                chargeBars[i].SetParent(root, false);
                NewQuad(chargeBars[i], "b", Vector3.zero, .094f, .016f, new Color(.05f, .03f, .04f, .7f),
                    98).GetComponent<Renderer>().sharedMaterial.SetFloat(ShaderIds.ZT, 4);
                chgF[i] = NewQuad(chargeBars[i], "f", Vector3.zero, .088f, .010f, Color.white, 99);
                chgM[i] = MaterialOf(chgF[i]);
                chgM[i].SetFloat(ShaderIds.ZT, 4);
            }

            var cam = PlayerMovement.Instance.camT;
            vignette = Ring(cam, out vigM, 41, 27, 50);
            tunnel = Ring(cam, out tunM, 40, 24, 38);
            blackM = new Material(AssetLoader.EffectMaterial("", false, 8));
            blackM.SetColor(ShaderIds.Color, new Color(.01f, .008f, .012f));
            vigM.SetColor(ShaderIds.Color, Color.clear);
            tunM.SetColor(ShaderIds.Color, Color.clear);
            var instantiate = UnityEngine.Object.Instantiate(MeshShapes.Sphere);
            instantiate.bounds = new Bounds(Vector3.zero, Vector3.one * 9);
            black = Helpers.NewObject("black", cam, instantiate, blackM).GetComponent<MeshRenderer>();
            black.transform.localScale = Vector3.one * .3f;
            black.sortingOrder = 50;
            dirM = NewQuad(root, "hurt dir", Vector3.zero, .5f, .16f, new Color(1, .12f, .08f, 0), 60, "fx_glow", true);
            yaw = PlayerMovement.Instance.Yaw;
            Shut();
            askT = keysT = modeT = null;
            crosshair = null;
            if (ControllerInput.mode == ControllerInput.Mode.Desktop)
            {
                askT = NewText(root, "CLICK TO PLAY", 1.7f, new Color(1, .84f, .35f), Vector3.zero);
                keysT = NewText(root, Keys, .50f, Color.white, Vector3.zero, TextAlignmentOptions.Left);
                keysT.lineSpacing = 12;
                modeT = NewText(root, "PRIVATE TEST MODE  -  PC", .44f, new Color(1, .75f, .35f, .85f), Vector3.zero);
                crosshair = NewQuad(root, "aim", Vector3.zero, .016f, .016f, new Color(1, 1, 1, .75f), 104, "fx_blob");
                keysTill = 0;
            }
        }

        /// <summary>Playing goes on in VR: the keyboard help is not needed any more.</summary>
        public static void PcOff()
        {
            foreach (var label in new[] { askT, keysT, modeT })
            {
                if (label)
                    Helpers.Kill(label.gameObject);
            }

            if (crosshair)
                Helpers.Kill(crosshair.gameObject);
            askT = keysT = modeT = null;
            crosshair = null;
        }

        /// <summary>One picture from the icon sheet that is drawn on top of everything.</summary>
        public static Transform Icon(Transform parent, int i, float size, Color color, int order)
        {
            var target = NewQuad(parent, "icon", Vector3.zero, size, size, color, order, "icons");
            SetIcon(target, i);
            return target;
        }

        static void SetIcon(Transform target, int i)
        {
            var mesh = UnityEngine.Object.Instantiate(MeshShapes.Quad);
            float x = i % 4 * .25f;
            float y = 1 - (i / 4 + 1) * .25f;
            mesh.uv = new[] { new Vector2(x, y), new Vector2(x + .25f, y), new Vector2(x + .25f, y + .25f), new Vector2(x, y + .25f) };
            target.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        static MeshRenderer Ring(Transform transform, out Material material, int order, float a0, float a1)
        {
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var ix = new List<int>();
            const int count = 32;
            const float z = .22f;
            float[] r = { Mathf.Tan(a0 * Mathf.Deg2Rad) * z, Mathf.Tan(a1 * Mathf.Deg2Rad) * z, Mathf.Tan(82 * Mathf.Deg2Rad) * z };
            float[] al = { 0, .85f, 1 };
            for (int i = 0; i <= count; i++)
            {
                float angle = i * Mathf.PI * 2 / count;
                for (int k = 0; k < 3; k++)
                {
                    vertices.Add(new Vector3(Mathf.Cos(angle) * r[k], Mathf.Sin(angle) * r[k], z));
                    colors.Add(new Color(1, 1, 1, al[k]));
                }

                if (i < count)
                {
                    for (int k = 0; k < 2; k++)
                    {
                        int q = i * 3 + k;
                        ix.AddRange(new[] { q, q + 1, q + 4, q, q + 4, q + 3 });
                    }
                }
            }

            var mesh = new Mesh { name = "vignette" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, new Vector2[vertices.Count]);
            mesh.SetTriangles(ix, 0);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 9);
            material = new Material(AssetLoader.EffectMaterial("", false, 8));
            material.SetColor(ShaderIds.Color, Color.clear);
            var created = Helpers.NewObject("vignette", transform, mesh, material);
            var meshRenderer = created.GetComponent<MeshRenderer>();
            meshRenderer.sortingOrder = order;
            created.SetActive(false);
            return meshRenderer;
        }

        // ---------- things other code can trigger
        public static void Pulse(Color color, float a)
        {
            pulseC = color;
            pulseA = Mathf.Max(pulseA, a);
        }

        public static void Hurt(Vector3 from, float frac)
        {
            vigC = new Color(.85f, .05f, .04f);
            vigA = Mathf.Clamp01(Mathf.Max(vigA, .55f + frac * 2));
            hurtFrom = from;
            dirA = 1;
        }

        public static void ChargeWarn(int i)
        {
            warn[i] = 1;
        }

        /// <summary>Quick blink to black.</summary>
        public static void Fade(float hold)
        {
            blackA = 1 + hold * 3;
        }

        public static void Shut()
        {
            blackA = 1;
            blackTo = 1;
        }

        public static void Black(bool on)
        {
            blackTo = on ? 1 : 0;
        }

        public static bool IsBlack => blackA >= 1;

        public static string wait = "";
        public static void PlaceInView(Transform target, Vector3 offset)
        {
            var point = PlayerMovement.Instance.camT.position + view * offset;
            target.SetPositionAndRotation(point, Quaternion.LookRotation(point - PlayerMovement.Instance.camT.position, view * Vector3.up));
        }

        static void Fill(Transform target, float width, float forward, float x0)
        {
            forward = Mathf.Clamp01(forward);
            var start = target.localScale;
            start.x = Mathf.Max(.0001f, width * forward);
            target.localScale = start;
            var point = target.localPosition;
            point.x = x0 - width * .5f + width * forward * .5f;
            target.localPosition = point;
        }

        static int shownHealth = -1;
        static int golN = -1;
        static int comboN = -1;
    }
}
