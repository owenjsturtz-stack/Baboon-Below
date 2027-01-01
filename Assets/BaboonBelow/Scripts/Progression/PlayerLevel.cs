using UnityEngine;

namespace BB
{
    /// <summary>Experience: every fight makes your baboon a little stronger, for good.</summary>
    public static class PlayerLevel
    {
        static readonly string[] titles =
        {
            "Banana Cadet", "Vine Swinger", "Bone Breaker", "Dungeon Runner", "Relic Hunter", "Temple Raider", "Boss Basher", "Golden Ape",
            "Mandrill Slayer", "Baboon Legend"
        };
        public static int Level => SaveSystem.Data.level;

        public static int Need(int level) => 60 + 40 * (level - 1) + 3 * (level - 1) * (level - 1);
        public static string Title(int level) => titles[Mathf.Clamp(level / 4, 0, titles.Length - 1)];
        public static float DamageBonus => .01f * Mathf.Min(40, Level - 1);
        public static float HealthBonus => 2 * Mathf.Min(40, Level - 1);

        public static int gained;
        public static void AddExperience(int count)
        {
            if (count <= 0 || TestSettings.robot && !GameManager.testing)
                return;
            var data = SaveSystem.Data;
            data.xp += count;
            data.xpTotal += count;
            gained += count;
            bool up = false;
            while (data.xp >= Need(data.level))
            {
                data.xp -= Need(data.level);
                data.level++;
                int g = data.level % 5 == 0 ? 6 : 2;
                data.golden += g;
                up = true;
                GameMenus.Toast("LEVEL " + data.level + "!", (data.level % 4 == 0 ? "New title: " + Title(data.level) + "   " : "")
                    + "+1% damage, +2 health, +" + g + " golden", 4, new Color(1, .85f, .35f));
            }

            SaveSystem.Dirty();
            if (!up)
                return;
            SoundPlayer.Jingle("levelup");
            var player = Player.LocalPlayer;
            if (player != null)
            {
                player.maxHp = RunInventory.MaxHp;
                player.Heal(player.maxHp * .3f, false);
                player.SendInfo();
                VisualEffects.Shock(player.Feet, 2.2f, new Color(1, .85f, .3f), .6f, 1.4f);
                for (int i = 0; i < 22; i++)
                {
                    var offset = Helpers.OnCircle(Helpers.RandomBetween(0, 6.28f), Helpers.RandomBetween(.4f, .9f));
                    VisualEffects.Emit(VisualEffects.T.Star, player.Feet + offset, Vector3.up * Helpers.RandomBetween(1, 2.6f), .16f, 1.2f,
                        new Color(1, .85f, .35f));
                }
            }

            Achievement.Check();
        }
    }
}
