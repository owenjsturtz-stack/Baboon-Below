using UnityEngine;

namespace BB
{
    /// <summary>Pieces that fly off a monster when you hit it: slivers of bone, shell or stone.</summary>
    public static partial class VisualEffects
    {
        static Mesh sliver;

        /// <summary>A thin broken piece with a pointed end, one unit long.</summary>
        static Mesh Sliver
        {
            get
            {
                if (sliver)
                    return sliver;
                var corners = new[]
                {
                    new Vector3(-.13f, -.05f, -.5f), new Vector3(.11f, -.05f, -.42f), new Vector3(.14f, -.04f, .22f), new Vector3(-.03f, -.02f, .5f), new Vector3(-.15f, -.05f, .12f),
                    new Vector3(-.11f, .05f, -.46f), new Vector3(.10f, .06f, -.5f), new Vector3(.12f, .04f, .26f), new Vector3(-.13f, .05f, .16f)
                };
                int[] faces = { 0, 1, 2, 0, 2, 4, 4, 2, 3, 5, 8, 7, 5, 7, 6, 8, 3, 7, 0, 5, 6, 0, 6, 1, 1, 6, 7, 1, 7, 2, 2, 7, 3, 3, 8, 4, 4, 8, 5, 4, 5, 0 };
                var points = new Vector3[faces.Length];
                var normals = new Vector3[faces.Length];
                var order = new int[faces.Length];
                for (int i = 0; i < faces.Length; i += 3)
                {
                    var a = corners[faces[i]];
                    var b = corners[faces[i + 1]];
                    var c = corners[faces[i + 2]];
                    var normal = Vector3.Cross(b - a, c - a).normalized;
                    // every face looks away from the middle
                    bool turn = Vector3.Dot(normal, a + b + c) < 0;
                    points[i] = a;
                    points[i + 1] = turn ? c : b;
                    points[i + 2] = turn ? b : c;
                    for (int k = 0; k < 3; k++)
                    {
                        normals[i + k] = turn ? -normal : normal;
                        order[i + k] = i + k;
                    }
                }

                sliver = new Mesh { name = "sliver", vertices = points, normals = normals, uv = new Vector2[points.Length], triangles = order };
                return sliver;
            }
        }

        /// <summary>Slivers fly off in the direction of the blow. Strong hits break off more and bigger ones.</summary>
        public static void Splinters(Vector3 point, Vector3 way, Color color, float amount)
        {
            var material = AssetLoader.Flat(color);
            Atmosphere.Probe(point, material);
            int count = 4 + Mathf.RoundToInt(8 * amount);
            Pieces(Sliver, material, point, count, 1.6f + 1.6f * amount, .055f + .035f * amount, way * (1.5f + 2 * amount));
            Emit(T.Smoke, point, way * .5f, .22f + .2f * amount, .35f, Color.Lerp(color, Color.gray, .4f).WithAlpha(.28f));
        }
    }
}
