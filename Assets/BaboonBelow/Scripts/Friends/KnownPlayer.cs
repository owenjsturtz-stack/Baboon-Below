using System;

namespace BB
{
    /// <summary>People you know. Kept on this headset.</summary>
    [Serializable]
    public class KnownPlayer
    {
        public string uid = "";
        public string name = "";
        public int fur, hat, level, bestFloor, wins;
        public int[] worn = new int[4];
        public long seen;
    }
}
