namespace BB
{
    /// <summary>Extra difficulty you can switch on after your first win. Each level adds one rule and pays more.</summary>
    public static class CurseRules
    {
        public static readonly string[] Text =
        {
            "No curse", "Enemies are 15% tougher", "Enemies hit 15% harder", "More elite enemies", "Healing is 30% weaker",
            "Enemies attack faster", "Shops cost 30% more", "Traps are everywhere", "Enemies are another 25% tougher", "Bosses are furious",
            "You only get one life"
        };
        public static int Level => DungeonRun.curse;
        public static float EnemyHealth => (Level >= 1 ? 1.15f : 1) * (Level >= 8 ? 1.25f : 1);
        public static float EnemyDamage => Level >= 2 ? 1.15f : 1;
        public static float Elite => Level >= 3 ? 1.8f : 1;
        public static float Heal => Level >= 4 ? .7f : 1;
        public static float Speed => Level >= 5 ? 1.18f : 1;
        public static float Price => Level >= 6 ? 1.3f : 1;
        public static bool Traps => Level >= 7;
        public static bool Fury => Level >= 9;
        public static bool OneLife => Level >= 10;
        public static float BananaFactor => 1 + .25f * Level;
    }
}
