using UnityEngine;

namespace BB
{
    /// <summary>Small tools that many scripts use: random numbers, colors, curves, new objects.</summary>
    public static class Helpers
    {
        public static float Rand => UnityEngine.Random.value;

        public static float RandomBetween(float a, float b) => UnityEngine.Random.Range(a, b);
        public static bool Chance(float p) => UnityEngine.Random.value < p;
        public static Vector3 Flat(this Vector3 vector) => new Vector3(vector.x, 0, vector.z);
        public static Vector3 WithY(this Vector3 vector, float y) => new Vector3(vector.x, y, vector.z);
        public static float Damp(float rate, float deltaTime) => 1 - Mathf.Exp(-rate * deltaTime);
        public static float Smooth(float a, float b, float x)
        {
            x = Mathf.Clamp01((x - a) / (b - a));
            return x * x * (3 - 2 * x);
        }

        public static float Bump(float x) => x <= 0 || x >= 1 ? 0 : Mathf.Sin(x * Mathf.PI);
        public static float OutBack(float x)
        {
            x = Mathf.Clamp01(x) - 1;
            return 1 + 2.7f * x * x * x + 1.7f * x * x;
        }

        public static Color WithAlpha(this Color color, float a)
        {
            color.a = a;
            return color;
        }

        public static Color Brighter(this Color color, float factor) => new Color(color.r * factor, color.g * factor, color.b * factor,
            color.a);
        public static Color ColorFromHex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var color);
            return color;
        }

        public static Vector3 OnCircle(float ang, float radius) => new Vector3(Mathf.Cos(ang) * radius, 0, Mathf.Sin(ang) * radius);
        public static float YawOf(Vector3 delta) => Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg;
        public static Vector3 SegClosest(Vector3 start, Vector3 end, Vector3 point)
        {
            var delta = end - start;
            float amount = Mathf.Clamp01(Vector3.Dot(point - start, delta) / Mathf.Max(1e-6f, delta.sqrMagnitude));
            return start + delta * amount;
        }

        /// <summary>Launch speed that lands a thrown thing on a target after the given time.</summary>
        public static Vector3 LobVelocity(Vector3 from, Vector3 target, float time, float g)
        {
            var delta = target - from;
            return new Vector3(delta.x / time, delta.y / time + .5f * g * time, delta.z / time);
        }

        public static string Time(float s)
        {
            int t = Mathf.Max(0, (int)s);
            return (t / 60) + ":" + (t % 60).ToString("00");
        }

        public static GameObject NewObject(string name, Transform parent = null, Mesh mesh = null, Material material = null)
        {
            var created = new GameObject(name);
            if (parent)
                created.transform.SetParent(parent, false);
            if (mesh)
            {
                created.AddComponent<MeshFilter>().sharedMesh = mesh;
                var meshRenderer = created.AddComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = material;
                Plain(meshRenderer);
            }

            return created;
        }

        public static void Plain(Renderer renderer)
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        /// <summary>A round post from the ground up, for the body. The hands feel the picture itself, see Solids.cs.</summary>
        public static void Post(Transform parent, Vector3 foot, float range, float h, string name)
        {
            var created = new GameObject(name) { layer = GameConstants.Bulk };
            created.transform.SetParent(parent, false);
            created.transform.localPosition = foot;
            var capsuleCollider = created.AddComponent<CapsuleCollider>();
            capsuleCollider.radius = range;
            capsuleCollider.height = h + range * 2;
            capsuleCollider.center = Vector3.up * h * .5f;
        }

        public static BoxCollider NewBoxCollider(Transform parent, Vector3 center, Vector3 size, int layer, string name = "col")
        {
            var created = new GameObject(name) { layer = layer };
            created.transform.SetParent(parent, false);
            created.transform.localPosition = center;
            var box = created.AddComponent<BoxCollider>();
            box.size = size;
            return box;
        }

        public static void Kill(UnityEngine.Object o)
        {
            if (!o)
                return;
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(o);
            else
                UnityEngine.Object.DestroyImmediate(o);
        }
    }
}
