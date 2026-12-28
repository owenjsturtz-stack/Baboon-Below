using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The visible body of a monster as rounded boxes that move with its bones. Decides whether something really touches it.</summary>
    public sealed class HitShape
    {
        struct Box { public int m; public Vector3 c, h, w; public float r, R; }
        readonly Box[] boxes; readonly Transform[] bones; readonly Matrix4x4[] to, back; readonly Vector3[] size; int frame = -1; Vector3 mid; float all;
        HitShape(List<Box> b, List<Transform> t) { boxes = b.ToArray(); bones = t.ToArray(); to = new Matrix4x4[t.Count]; back = new Matrix4x4[t.Count]; size = new Vector3[t.Count]; }
        /// <summary>Null when there is no table for this monster or its bones are not there yet.</summary>
        public static HitShape Make(string name, Func<string, Transform> bone)
        {
            if (!HitData.All.TryGetValue(name, out var l)) return null; var b = new List<Box>(); var t = new List<Transform>();
            foreach (var q in l) { var k = bone(q.bone); if (!k) return null; int i = t.IndexOf(k); if (i < 0) { i = t.Count; t.Add(k); } b.Add(new Box { m = i, c = q.c, h = new Vector3(Mathf.Max(0, q.h.x - q.r), Mathf.Max(0, q.h.y - q.r), Mathf.Max(0, q.h.z - q.r)), r = q.r }); }
            return new HitShape(b, t);
        }
        void Fresh()
        {
            if (frame == Time.frameCount) return; frame = Time.frameCount;
            for (int i = 0; i < bones.Length; i++) { var m = to[i] = bones[i].localToWorldMatrix; back[i] = m.inverse; size[i] = new Vector3(m.GetColumn(0).magnitude, m.GetColumn(1).magnitude, m.GetColumn(2).magnitude); }
            for (int i = 0; i < boxes.Length; i++) { ref var b = ref boxes[i]; var s = size[b.m]; b.w = to[b.m].MultiplyPoint3x4(b.c); b.R = Vector3.Scale(b.h, s).magnitude + b.r * Mathf.Max(s.x, Mathf.Max(s.y, s.z)); mid = i == 0 ? b.w : mid + b.w; }
            mid /= boxes.Length; all = 0; foreach (var b in boxes) all = Mathf.Max(all, (b.w - mid).magnitude + b.R);
        }
        /// <summary>A quick look whether p can be near the body at all.</summary>
        public bool Close(Vector3 p, float r) { Fresh(); r += all; return (p - mid).sqrMagnitude < r * r; }
        /// <summary>How far p is from the body, below zero inside, and never more than far. on is the closest point of the body.</summary>
        public float Dist(Vector3 p, float far, out Vector3 on)
        {
            Fresh(); float best = far; int at = -1; Vector3 e = default, f = default;
            for (int i = 0; i < boxes.Length; i++)
            {
                ref var b = ref boxes[i]; float lim = best + b.R; if (lim < 0 || (p - b.w).sqrMagnitude > lim * lim) continue;
                var s = size[b.m]; var q = back[b.m].MultiplyPoint3x4(p) - b.c; var c = new Vector3(Mathf.Clamp(q.x, -b.h.x, b.h.x), Mathf.Clamp(q.y, -b.h.y, b.h.y), Mathf.Clamp(q.z, -b.h.z, b.h.z)); var d = q - c;
                float x = d.x * s.x, y = d.y * s.y, z = d.z * s.z, l = Mathf.Sqrt(x * x + y * y + z * z) - b.r * (s.x + s.y + s.z) / 3; if (l < best) { best = l; at = i; e = c; f = d; }
            }
            on = p; if (at >= 0 && best > 0) { ref var b = ref boxes[at]; on = to[b.m].MultiplyPoint3x4(b.c + e + Vector3.ClampMagnitude(f, b.r)); } return best;
        }
        /// <summary>Does the body touch a line from a to b with this thickness?</summary>
        public bool Line(Vector3 a, Vector3 b, float r) { for (int i = 0; i < 6; i++) if (Dist(Vector3.Lerp(a, b, i / 5f), r, out _) < r) return true; return false; }
        /// <summary>Only for test pictures: the boxes as glowing shapes.</summary>
        public void Show(Color c) { var m = new Material(Res.Make("Barrier")); m.SetColor(P.Color, c); m.SetFloat(P.Amt, .8f); foreach (var b in boxes) { var g = U.Go("hit box", bones[b.m], Shapes.RoundBox(b.h + Vector3.one * b.r, b.r), m).transform; g.localPosition = b.c; } }
    }
}
