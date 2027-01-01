using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The pale sheet of air behind a fast blade. It follows the real way of the weapon and is gone after a moment.</summary>
    public sealed class SwingRibbon
    {
        const float Life = .24f;
        const int Most = 30;
        /// <summary>How many pieces are drawn between two frames, so that the curve is round.</summary>
        const int Steps = 3;
        const int Columns = (Most - 1) * Steps + 1;
        static readonly List<SwingRibbon> all = new List<SwingRibbon>();

        readonly Vector3[] inner = new Vector3[Most];
        readonly Vector3[] outer = new Vector3[Most];
        readonly float[] born = new float[Most];
        readonly Vector3[] points = new Vector3[Columns * 2];
        readonly Color32[] colors = new Color32[Columns * 2];
        readonly Mesh mesh = new Mesh { name = "swing" };
        readonly GameObject view;
        Color tint = Color.white;
        int count;

        public SwingRibbon()
        {
            mesh.MarkDynamic();
            var indices = new int[(Columns - 1) * 6];
            for (int i = 0; i < Columns - 1; i++)
            {
                int k = i * 2;
                int at = i * 6;
                indices[at] = k;
                indices[at + 1] = k + 1;
                indices[at + 2] = k + 2;
                indices[at + 3] = k + 2;
                indices[at + 4] = k + 1;
                indices[at + 5] = k + 3;
            }

            mesh.vertices = points;
            mesh.uv = new Vector2[points.Length];
            mesh.triangles = indices;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000);
            view = Helpers.NewObject("swing", GameManager.Instance.transform, mesh, new Material(AssetLoader.EffectMaterial("", false)));
            view.SetActive(false);
            all.Add(this);
        }

        /// <summary>Tells where the blade is now. A slow blade leaves nothing behind.</summary>
        public void Follow(Vector3 start, Vector3 end, bool fast, Color color)
        {
            if (!fast)
                return;
            if (count > 0 && (outer[count - 1] - end).sqrMagnitude > 6)
                count = 0;
            if (count == Most)
                Forget(1);
            inner[count] = start;
            outer[count] = end;
            born[count] = Time.time;
            tint = color;
            count++;
        }

        void Forget(int oldest)
        {
            count -= oldest;
            for (int i = 0; i < count; i++)
            {
                inner[i] = inner[i + oldest];
                outer[i] = outer[i + oldest];
                born[i] = born[i + oldest];
            }
        }

        public static void TickAll()
        {
            foreach (var ribbon in all)
                ribbon.Draw();
        }

        public static void ForgetAll()
        {
            foreach (var ribbon in all)
            {
                ribbon.count = 0;
                ribbon.view.SetActive(false);
            }
        }

        void Draw()
        {
            int old = 0;
            while (old < count && Time.time - born[old] > Life)
                old++;
            if (old > 0)
                Forget(old);
            bool seen = count > 2;
            if (view.activeSelf != seen)
                view.SetActive(seen);
            if (!seen)
                return;
            int used = (count - 1) * Steps + 1;
            for (int i = 0; i < Columns; i++)
            {
                int column = Mathf.Min(i, used - 1);
                int k = Mathf.Min(column / Steps, count - 2);
                float between = (column - k * Steps) / (float)Steps;
                float fresh = 1 - Mathf.Clamp01((Time.time - Mathf.Lerp(born[k], born[k + 1], between)) / Life);
                var tip = Round(outer, k, between);
                // the sheet gets thinner towards its old end
                points[i * 2] = Vector3.Lerp(tip, Round(inner, k, between), Mathf.Sqrt(fresh));
                points[i * 2 + 1] = tip;
                float strength = fresh * (2 - fresh);
                colors[i * 2] = tint.WithAlpha(.07f * strength);
                colors[i * 2 + 1] = tint.WithAlpha(.50f * strength);
            }

            mesh.vertices = points;
            mesh.colors32 = colors;
        }

        /// <summary>A round line through all places (Catmull-Rom).</summary>
        Vector3 Round(Vector3[] line, int k, float t)
        {
            var b = line[k];
            var c = line[k + 1];
            var a = k > 0 ? line[k - 1] : b * 2 - c;
            var d = k + 2 < count ? line[k + 2] : c * 2 - b;
            return .5f * (b * 2 + (c - a) * t + (a * 2 - b * 5 + c * 4 - d) * (t * t) + (b * 3 - a - c * 3 + d) * (t * t * t));
        }
    }
}
