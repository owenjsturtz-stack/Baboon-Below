using System;
using System.Collections.Generic;

namespace BB
{
    /// <summary>A run you stopped in the middle, so you can go on another day.</summary>
    [Serializable]
    public class SavedRun
    {
        public bool on, daily, won;
        public int back, realms, seed, floor, curse, kills, bananas, golden, rerolls, lives, wind, floorsDone;
        public float time, hp, bonusHp, dealt;
        public int[] boon, wpn;
        public List<int> order = new List<int>();
        public RunStats stat = new RunStats();
    }
}
