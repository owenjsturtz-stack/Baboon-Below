using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Rare treasures. Each one stays on show in the castle and makes every banana count a little more.</summary>
    public sealed class Relic
    {
        public string name, mesh, line;
        public Relic(string label, string message, string l)
        {
            name = label;
            mesh = message;
            line = l;
        }

        public static readonly Relic[] All =
        {
            new Relic("Golden Ape Idol", "r_idol", "The first king, carved by his mother"),
            new Relic("Endless Mango Cup", "r_cup", "It is never quite empty"),
            new Relic("Shaman's Mask", "r_mask", "It winks when you look away"),
            new Relic("Frozen Hourglass", "r_glass", "Five o'clock forever"),
            new Relic("Dragon Egg", "r_egg", "Warm. Probably fine"),
            new Relic("Spirit Lantern", "r_lamp", "Something in there is humming"),
            new Relic("Key to Nothing", "r_key", "Fits every lock that does not exist"),
            new Relic("Bone Flute", "r_flute", "Rattlers love this song"),
            new Relic("Lucky Coin", "r_coin", "Baboons on both sides"),
            new Relic("Storm in a Ball", "r_orb", "Do not shake"),
            new Relic("Heart of the Mountain", "r_gem", "It still beats, very slowly")
        };
        /// <summary>A relic you do not have yet, or -1.</summary>
        public static int Next(SeededRandom random)
        {
            var l = new List<int>();
            for (int i = 0; i < All.Length; i++)
            {
                if (!SaveSystem.Data.relics.Contains(i))
                    l.Add(i);
            }

            return l.Count == 0 ? -1 : l[random.IntBelow(l.Count)];
        }

        public static float Bananas => .02f * SaveSystem.Data.relics.Count;

        public static void Take(int i)
        {
            if (i < 0 || SaveSystem.Data.relics.Contains(i))
                return;
            SaveSystem.Data.relics.Add(i);
            SaveSystem.Data.golden += 5;
            SaveSystem.Dirty();
            SoundPlayer.Jingle("rare");
            GameMenus.Toast("RELIC: " + All[i].name.ToUpper(), All[i].line + "   +5 golden, +2% bananas forever", 5,
                new Color(1, .82f, .3f));
            HUD.Pulse(new Color(1, .82f, .3f), .8f);
            PlayerLevel.AddExperience(40);
            Achievement.Check();
        }
    }
}
