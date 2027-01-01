using System;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The visible body of a monster as rounded boxes that move with its bones. Decides whether something really touches it.</summary>
    public sealed class MonsterHitShape
    {
        struct Box
        {
            public int matrixIndex;
            public Vector3 center, halfSize, w;
            public float rounding, R;
        }

        readonly Box[] boxes;
        readonly Transform[] bones;
        readonly Matrix4x4[] boneMatrices, back;
        readonly Vector3[] size;
        int frame = -1;
        Vector3 center;
        float boundRadius;
        MonsterHitShape(List<Box> boxs, List<Transform> transforms)
        {
            boxes = boxs.ToArray();
            bones = transforms.ToArray();
            boneMatrices = new Matrix4x4[transforms.Count];
            back = new Matrix4x4[transforms.Count];
            size = new Vector3[transforms.Count];
        }

        /// <summary>Null when there is no table for this monster or its bones are not there yet.</summary>
        public static MonsterHitShape Make(string name, Func<string, Transform> bone)
        {
            if (!MonsterHitBoxes.All.TryGetValue(name, out var boxs))
                return null;
            var b = new List<Box>();
            var transforms = new List<Transform>();
            foreach (var box in boxs)
            {
                var transform = bone(box.bone);
                if (!transform)
                    return null;
                int indexOf = transforms.IndexOf(transform);
                if (indexOf < 0)
                {
                    indexOf = transforms.Count;
                    transforms.Add(transform);
                }

                b.Add(new Box { matrixIndex = indexOf, center = box.center,
                    halfSize = new Vector3(Mathf.Max(0, box.halfSize.x - box.rounding), Mathf.Max(0, box.halfSize.y - box.rounding),
                    Mathf.Max(0, box.halfSize.z - box.rounding)), rounding = box.rounding });
            }

            return new MonsterHitShape(b, transforms);
        }

        void Fresh()
        {
            if (frame == Time.frameCount)
                return;
            frame = Time.frameCount;
            for (int i = 0; i < bones.Length; i++)
            {
                var matrix = boneMatrices[i] = bones[i].localToWorldMatrix;
                back[i] = matrix.inverse;
                size[i] = new Vector3(matrix.GetColumn(0).magnitude, matrix.GetColumn(1).magnitude, matrix.GetColumn(2).magnitude);
            }

            for (int i = 0; i < boxes.Length; i++)
            {
                ref var box = ref boxes[i];
                var start = size[box.matrixIndex];
                box.w = boneMatrices[box.matrixIndex].MultiplyPoint3x4(box.center);
                box.R = Vector3.Scale(box.halfSize, start).magnitude + box.rounding * Mathf.Max(start.x, Mathf.Max(start.y, start.z));
                center = i == 0 ? box.w : center + box.w;
            }

            center /= boxes.Length;
            boundRadius = 0;
            foreach (var box in boxes)
                boundRadius = Mathf.Max(boundRadius, (box.w - center).magnitude + box.R);
        }

        /// <summary>A quick look whether p can be near the body at all.</summary>
        public bool Close(Vector3 point, float radius)
        {
            Fresh();
            radius += boundRadius;
            return (point - center).sqrMagnitude < radius * radius;
        }

        /// <summary>How far p is from the body, below zero inside, and never more than far. on is the closest point of the body.</summary>
        public float Dist(Vector3 point, float far, out Vector3 on)
        {
            Fresh();
            float best = far;
            int at = -1;
            Vector3 e = default;
            Vector3 forward = default;
            for (int i = 0; i < boxes.Length; i++)
            {
                ref var box = ref boxes[i];
                float lim = best + box.R;
                if (lim < 0 || (point - box.w).sqrMagnitude > lim * lim)
                    continue;
                var start = size[box.matrixIndex];
                var other = back[box.matrixIndex].MultiplyPoint3x4(point) - box.center;
                var middle = new Vector3(Mathf.Clamp(other.x, -box.halfSize.x, box.halfSize.x),
                    Mathf.Clamp(other.y, -box.halfSize.y, box.halfSize.y), Mathf.Clamp(other.z, -box.halfSize.z, box.halfSize.z));
                var delta = other - middle;
                float x = delta.x * start.x;
                float y = delta.y * start.y;
                float z = delta.z * start.z;
                float length = Mathf.Sqrt(x * x + y * y + z * z) - box.rounding * (start.x + start.y + start.z) / 3;
                if (length < best)
                {
                    best = length;
                    at = i;
                    e = middle;
                    forward = delta;
                }
            }

            on = point;
            if (at >= 0 && best > 0)
            {
                ref var box = ref boxes[at];
                on = boneMatrices[box.matrixIndex].MultiplyPoint3x4(box.center + e + Vector3.ClampMagnitude(forward, box.rounding));
            }

            return best;
        }

        /// <summary>Does the body touch a line from a to b with this thickness?</summary>
        public bool Line(Vector3 start, Vector3 end, float radius)
        {
            for (int i = 0; i < 6; i++)
            {
                if (Dist(Vector3.Lerp(start, end, i / 5f), radius, out _) < radius)
                    return true;
            }

            return false;
        }

        /// <summary>Only for test pictures: the boxes as glowing shapes.</summary>
        public void Show(Color color)
        {
            var material = new Material(AssetLoader.Make("Barrier"));
            material.SetColor(ShaderIds.Color, color);
            material.SetFloat(ShaderIds.Amt, .8f);
            foreach (var box in boxes)
            {
                var group = Helpers.NewObject("hit box", bones[box.matrixIndex],
                    MeshShapes.RoundBox(box.halfSize + Vector3.one * box.rounding, box.rounding), material).transform;
                group.localPosition = box.center;
            }
        }
    }
}
