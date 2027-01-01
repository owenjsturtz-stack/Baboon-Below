using System;
using UnityEngine;

namespace BB
{
    /// <summary>Something in the world you can reach for: a weapon on a stand, a boon tablet, a chest.</summary>
    public sealed class Interactable
    {
        public Transform transform;
        public Vector3 offset;
        public float radius = .20f;
        public float hover;
        public float pop;
        public Action<int> onUse;
        public Func<bool> isAllowed;
        public Func<string> title, info;
        public Color color = Color.white;
        public bool gone, touch;
        public Room room;
        public string label;
        public Action<float> tick;
        public float hoverLock;
        public Func<Weapon> data;
        public Vector3 Position => transform.TransformPoint(offset);
        public bool IsAvailable => !gone && transform && transform.gameObject.activeInHierarchy && (isAllowed == null || isAllowed());

        public float bornAt = Time.time;
    }
}
