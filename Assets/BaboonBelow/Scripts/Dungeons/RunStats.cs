using System;

namespace BB
{
    /// <summary>The numbers shown at the end of a run.</summary>
    [Serializable]
    public sealed class RunStats
    {
        public float taken, dealt, biggest;
        public int parries, specials, slams, rooms, bosses;
    }
}
