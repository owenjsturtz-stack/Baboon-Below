using System;

namespace BB
{
    /// <summary>People you know. Kept on this headset.</summary>
    [Serializable]
    public class KnownPlayer
    {
        public string uid = "";
        public string name = "";
        /// <summary>The number of this friend at Unity, to find them anywhere in the world.</summary>
        public string net = "";
        public int fur, hat, level, bestFloor, wins;
        public int[] worn = new int[4];
        public long seen;
    }
}
