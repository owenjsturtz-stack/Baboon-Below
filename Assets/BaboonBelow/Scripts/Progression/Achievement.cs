using System;

namespace BB
{
    /// <summary>Goals that pay out golden bananas once.</summary>
    public sealed class Achievement
    {
        public string name, what;
        public int reward;
        public Func<bool> done;
        public Achievement(string label, string word, int p, Func<bool> d)
        {
            name = label;
            what = word;
            reward = p;
            done = d;
        }

        static SaveData Data => SaveSystem.Data;

        public static readonly Achievement[] All =
        {
            new Achievement("First Bonk", "Beat 1 enemy", 1, () => Data.kills >= 1),
            new Achievement("Pest Control", "Beat 100 enemies", 4, () => Data.kills >= 100),
            new Achievement("Exterminator", "Beat 1000 enemies", 15, () => Data.kills >= 1000),
            new Achievement("Getting Deeper", "Reach floor 3", 3, () => Data.bestFloor >= 3),
            new Achievement("Hot Feet", "Reach floor 5", 6, () => Data.bestFloor >= 5),
            new Achievement("Rock Breaker", "Beat Old Mossjaw", 4, () => Data.kindKills[(int)EnemyKind.Mossjaw] > 0),
            new Achievement("Worm Food", "Beat Magmaw", 7, () => Data.kindKills[(int)EnemyKind.Magmaw] > 0),
            new Achievement("New King", "Beat the Mandrill King", 15, () => Data.wins >= 1),
            new Achievement("Long Live the King", "Win 5 runs", 25, () => Data.wins >= 5),
            new Achievement("Bottomless", "Finish a deeper loop", 20, () => Data.bestLoop >= 1),
            new Achievement("Nice Swing", "Reach a 15 hit combo", 3, () => Data.bestCombo >= 15),
            new Achievement("Drum Solo", "Reach a 40 hit combo", 10, () => Data.bestCombo >= 40),
            new Achievement("Slam Dunk", "Hit enemies with 25 ground slams", 4, () => Data.slams >= 25),
            new Achievement("Not Today", "Parry 20 attacks", 6, () => Data.parries >= 20),
            new Achievement("Fetch", "Hit 50 enemies with thrown weapons", 5, () => Data.thrown >= 50),
            new Achievement("Banana Baron", "Collect 1000 bananas", 6, () => Data.bananasTotal >= 1000),
            new Achievement("Good Friend", "Help 3 friends back up", 5, () => Data.revives >= 3),
            new Achievement("Collector", "Try 20 different boons", 6, () => Data.seenBoons.Count >= 20),
            new Achievement("Boon Master", "Try every boon", 20, () => Data.seenBoons.Count >= (int)BoonKind.Count),
            new Achievement("Armoury", "Unlock every weapon", 15, () => Data.weapons.Count >= WeaponType.All.Length),
            new Achievement("Daily Baboon", "Finish a daily run", 5, () => Data.dailyDone > 0),
            new Achievement("Cursed", "Win with curse 1 or more", 12, () => Data.maxCurse >= 2),
            new Achievement("Very Cursed", "Win with curse 5 or more", 40, () => Data.maxCurse >= 6),
            new Achievement("Speedy", "Win in under 30 minutes", 20, () => Data.bestTime > 0 && Data.bestTime < 1800),
            new Achievement("Web Cutter", "Beat the Velvet Widow", 7, () => Data.kindKills[(int)EnemyKind.Widow] > 0),
            new Achievement("Dressed Up", "Wear four pieces of armor", 4, () => Data.worn[0] != 0 && Data.worn[1] != 0 && Data.worn[2] != 0
            && Data.worn[3] != 0),
            new Achievement("Matching Outfit", "Wear a full armor set", 8, () =>
            {
                for (int i = 0; i < 6; i++)
                {
                    if (PlayerArmor.Full(i))
                        return true;
                }

                return false;
            }),
            new Achievement("Fashion Museum", "Find 18 kinds of armor", 15, () => Data.seenGear.Count >= 18),
            new Achievement("Growing Up", "Reach level 5", 4, () => Data.level >= 5),
            new Achievement("Big Baboon", "Reach level 15", 12, () => Data.level >= 15),
            new Achievement("Treasure Nose", "Find 3 relics", 5, () => Data.relics.Count >= 3),
            new Achievement("Curator", "Find all relics", 30, () => Data.relics.Count >= Relic.All.Length),
            new Achievement("Stop, Thief!", "Catch 3 Banana Thieves", 6, () => Data.thieves >= 3),
            new Achievement("Strange Weather", "Play 5 floors with an event", 5, () => Data.events >= 5),
            new Achievement("World Traveller", "Open every portal", 8, () => (Data.realms & 7) == 7),
            new Achievement("Best Friends", "Add a friend", 5, () => Data.friends.list.Count > 0)
        };
        public static void Check()
        {
            for (int i = 0; i < All.Length; i++)
            {
                if (!Data.feats.Contains(i) && All[i].done())
                {
                    Data.feats.Add(i);
                    Data.golden += All[i].reward;
                    SaveSystem.Dirty();
                    GameMenus.Toast("FEAT: " + All[i].name, All[i].what + "  +" + All[i].reward + " golden", 5,
                        Helpers.ColorFromHex("FFC83A"));
                    SoundPlayer.PlayUi("golden");
                }
            }
        }
    }
}
