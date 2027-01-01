namespace BB
{
    /// <summary>One castle upgrade: its name, price and highest level.</summary>
    public sealed class UpgradeType
    {
        public string name, what;
        public int maxLevel, cost, step;
        public int icon;
        public int Price(int lvl) => cost + step * lvl;
        public static readonly UpgradeType[] All =
        {
            new UpgradeType { name = "Thick Fur", what = "+10 maximum health", maxLevel = 6, cost = 3, step = 3, icon = 4 },
            new UpgradeType { name = "Strong Arms", what = "+5% damage", maxLevel = 6, cost = 4, step = 3, icon = 11 },
            new UpgradeType
            {
                name = "Springy Palms",
                what = "+5% push power, so you run and hop further",
                maxLevel = 4,
                cost = 4,
                step = 4,
                icon = 14
            },
            new UpgradeType { name = "Banana Luck", what = "+10% bananas and a little luck", maxLevel = 5, cost = 4, step = 3, icon = 12 },
            new UpgradeType
            {
                name = "Pocket Change",
                what = "Start each run with +20 bananas",
                maxLevel = 4,
                cost = 3,
                step = 3,
                icon = 3
            },
            new UpgradeType { name = "Second Wind", what = "Get back up once more per run", maxLevel = 2, cost = 15, step = 15, icon = 4 },
            new UpgradeType
            {
                name = "Fresh Picks",
                what = "Reroll boon choices once more per run",
                maxLevel = 4,
                cost = 5,
                step = 5,
                icon = 15
            },
            new UpgradeType { name = "Head Start", what = "Begin each run with a boon choice", maxLevel = 1, cost = 20, step = 0, icon = 5 }
        };
    }
}
