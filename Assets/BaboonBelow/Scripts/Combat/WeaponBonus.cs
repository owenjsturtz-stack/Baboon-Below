using System;

namespace BB
{
    /// <summary>Extra effects a weapon can have.</summary>
    [Flags]
    public enum WeaponBonus
    {
        None = 0,
        Burning = 1,
        Freezing = 2,
        Shocking = 4,
        Vampiric = 8,
        Keen = 16,
        Heavy = 32,
        Swift = 64,
        Lucky = 128
    }
}
