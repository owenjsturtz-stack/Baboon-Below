using UnityEngine;

namespace BB
{
    /// <summary>What one controller does right now.</summary>
    public struct HandInput
    {
        public Vector3 position;
        public Quaternion rotation;
        public float grip, trig;
        public bool buttonA, buttonB;
        public Vector2 stick;
        /// <summary>False until the headset knows for the first time where this controller is.</summary>
        public bool found;
    }
}
