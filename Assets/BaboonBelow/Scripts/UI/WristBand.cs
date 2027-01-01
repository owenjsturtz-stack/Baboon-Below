using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The leather band on my wrist with the beads of my life, and a wooden tag that counts my bananas.</summary>
    public static class WristBand
    {
        const float Ring = .0545f;
        const float BeadSize = .0078f;
        const float BetweenBeads = .300f;
        static Transform band, tag;
        static MeshFilter beads;
        static Material beadMaterial;
        static Texture2D colors;
        static TextMeshPro bananas, golden;
        static int beadCount, version, bananasShown, goldenShown, wornOn;
        static float pop;

        /// <summary>Puts the band on. It sits on the arm that does not hold the weapon.</summary>
        static void PutOn(BaboonModel body, int hand)
        {
            TakeOff();
            wornOn = hand;
            band = Helpers.NewObject("wrist band", null, AssetLoader.Mesh("wrist_band"), AssetLoader.Char("Ruins")).transform;
            body.OnWrist(band, hand, .030f);
            colors = new Texture2D(HealthBeads.Most, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            beadMaterial = new Material(AssetLoader.Flat(Color.white)) { name = "beads" };
            beadMaterial.SetFloat(ShaderIds.TintOn, 0);
            beadMaterial.SetTexture(ShaderIds.Main, colors);
            // rounder than a sign: light from above, darker below
            beadMaterial.SetColor(ShaderIds.Amb, new Color(.52f, .50f, .48f));
            beadMaterial.SetColor(ShaderIds.AmbG, new Color(.16f, .13f, .13f));
            beadMaterial.SetColor(ShaderIds.C0, new Color(.85f, .80f, .70f));
            beads = Helpers.NewObject("beads", band, StringOfBeads(HealthBeads.Count), beadMaterial).GetComponent<MeshFilter>();
            tag = Helpers.NewObject("tag", band, AssetLoader.Mesh("plank_button"), AssetLoader.Char("Ruins")).transform;
            float reading = hand == 0 ? 1 : -1;
            tag.localPosition = new Vector3(0, -.072f, .050f);
            tag.localRotation = Quaternion.LookRotation(Vector3.forward, Vector3.right * reading);
            tag.localScale = new Vector3(.155f, .285f, .30f);
            bananas = Counter(3, new Color(1, .84f, .42f), -1);
            golden = Counter(6, new Color(1, .66f, .26f), 1);
            foreach (var renderer in band.GetComponentsInChildren<Renderer>())
                renderer.gameObject.layer = GameConstants.Mine;
            beadCount = version = bananasShown = goldenShown = -1;
        }

        /// <summary>A small picture with a number next to it, painted on the tag.</summary>
        static TextMeshPro Counter(int icon, Color color, int side)
        {
            var paint = new GameObject("count").transform;
            paint.SetParent(band, false);
            paint.localPosition = tag.localPosition + Vector3.forward * .0085f;
            paint.localRotation = tag.localRotation * Quaternion.Euler(0, 180, 0);
            var picture = World.Icon(paint, icon, color, .019f);
            picture.transform.localPosition = new Vector3(side * .022f - .012f, 0, 0);
            picture.transform.localRotation = Quaternion.identity;
            var label = GameMenus.Text(paint, "0", .17f, new Color(.95f, .88f, .70f), 0, TextAlignmentOptions.Left);
            label.fontSharedMaterial = AssetLoader.font.material;
            label.rectTransform.pivot = new Vector2(0, .5f);
            label.transform.localPosition = new Vector3(side * .022f - .001f, 0, 0);
            return label;
        }

        static string Short(int count) => count < 10000 ? count.ToString() : count / 1000 + "k";

        public static void TakeOff()
        {
            if (band)
                Object.Destroy(band.gameObject);
            if (beadMaterial)
                Object.Destroy(beadMaterial);
            if (colors)
                Object.Destroy(colors);
            band = null;
        }

        public static void Tick(Player player, float deltaTime)
        {
            int hand = SaveSystem.Data.leftHanded ? 1 : 0;
            if (!band || wornOn != hand)
                PutOn(player.body, hand);
            if (beadCount != HealthBeads.Count)
            {
                beadCount = HealthBeads.Count;
                if (beads.sharedMesh)
                    Object.Destroy(beads.sharedMesh);
                beads.sharedMesh = StringOfBeads(beadCount);
            }

            if (version != HealthBeads.Version)
            {
                version = HealthBeads.Version;
                for (int i = 0; i < beadCount; i++)
                    colors.SetPixel(i, 0, HealthBeads.Colors[i]);
                colors.Apply(false);
            }

            if (bananasShown != RunInventory.bananas)
            {
                pop = RunInventory.bananas > bananasShown && bananasShown >= 0 ? 1 : 0;
                bananasShown = RunInventory.bananas;
                bananas.text = Short(bananasShown);
            }

            if (goldenShown != SaveSystem.Data.golden)
            {
                goldenShown = SaveSystem.Data.golden;
                golden.text = Short(goldenShown);
            }

            if (pop > 0)
            {
                pop = Mathf.MoveTowards(pop, 0, deltaTime * 5);
                bananas.transform.localScale = Vector3.one * (1 + .35f * pop);
            }
        }

        /// <summary>All beads in one mesh. Every bead takes its color from its own point of the color strip.</summary>
        static Mesh StringOfBeads(int count)
        {
            const int around = 10;
            const int rows = 6;
            const int points = (rows + 1) * (around + 1);
            var vertices = new Vector3[count * points];
            var normals = new Vector3[count * points];
            var uv = new Vector2[count * points];
            var triangles = new int[count * rows * around * 6];
            int t = 0;
            for (int b = 0; b < count; b++)
            {
                float angle = (b - (count - 1) * .5f) * BetweenBeads;
                var middle = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * Ring;
                for (int r = 0; r <= rows; r++)
                {
                    float down = Mathf.PI * r / rows;
                    for (int a = 0; a <= around; a++)
                    {
                        float turn = Mathf.PI * 2 * a / around;
                        var out_ = new Vector3(Mathf.Sin(down) * Mathf.Cos(turn), Mathf.Cos(down), Mathf.Sin(down) * Mathf.Sin(turn));
                        int v = b * points + r * (around + 1) + a;
                        vertices[v] = middle + Vector3.Scale(out_, new Vector3(1, 1.12f, 1)) * BeadSize;
                        normals[v] = out_;
                        uv[v] = new Vector2((b + .5f) / HealthBeads.Most, .5f);
                        if (r == rows || a == around)
                            continue;
                        triangles[t++] = v;
                        triangles[t++] = v + 1;
                        triangles[t++] = v + around + 2;
                        triangles[t++] = v;
                        triangles[t++] = v + around + 2;
                        triangles[t++] = v + around + 1;
                    }
                }
            }

            return new Mesh
            {
                name = "beads",
                vertices = vertices,
                normals = normals,
                uv = uv,
                triangles = triangles,
                bounds = new Bounds(Vector3.zero, Vector3.one * .2f)
            };
        }
    }
}
