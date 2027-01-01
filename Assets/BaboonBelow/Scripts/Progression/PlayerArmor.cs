using System;
using UnityEngine;

namespace BB
{
    /// <summary>The armor you wear and the pieces lying in your armoury.</summary>
    public static class PlayerArmor
    {
        static readonly float[] totals = new float[(int)ArmorStat.Count];
        static readonly int[] pieces = new int[6];
        public static float Stat(ArmorStat armorStat) => totals[(int)armorStat];
        public static int Pieces(int set) => set < 0 ? 0 : pieces[set];
        public static bool Full(int set) => pieces[set] >= 3;
        public const int MaxStored = 40;
        public static void Refresh()
        {
            Array.Clear(totals, 0, totals.Length);
            Array.Clear(pieces, 0, 6);
            foreach (int v in SaveSystem.Data.worn)
            {
                if (v == 0)
                    continue;
                var piece = ArmorPiece.FromNumber(v);
                piece.AddTo(totals);
                if (piece.Type.set >= 0)
                    pieces[piece.Type.set]++;
            }

            if (Full(0))
                totals[(int)ArmorStat.Regen] += 8;
            if (Full(1))
                totals[(int)ArmorStat.Melee] += 15;
            if (Full(2))
                totals[(int)ArmorStat.Armor] += 10;
            if (Full(5))
            {
                totals[(int)ArmorStat.Banana] += 30;
                totals[(int)ArmorStat.Luck] += 1;
            }

            totals[(int)ArmorStat.Armor] = Mathf.Min(55, totals[(int)ArmorStat.Armor]);
        }

        /// <summary>Puts a piece on. The old one goes to the armoury.</summary>
        public static void PutOn(int value)
        {
            var piece = ArmorPiece.FromNumber(value);
            var data = SaveSystem.Data;
            int s = piece.Type.slot;
            data.gear.Remove(value);
            if (data.worn[s] != 0)
                data.gear.Insert(0, data.worn[s]);
            data.worn[s] = value;
            if (!data.seenGear.Contains(piece.id))
                data.seenGear.Add(piece.id);
            Trim();
            Changed();
        }

        /// <summary>Sends a piece to the armoury without putting it on.</summary>
        public static void Store(int value)
        {
            var data = SaveSystem.Data;
            data.gear.Insert(0, value);
            int id = ArmorPiece.FromNumber(value).id;
            if (!data.seenGear.Contains(id))
                data.seenGear.Add(id);
            Trim();
            Changed();
        }

        public static void TakeOff(int s)
        {
            var data = SaveSystem.Data;
            if (data.worn[s] == 0)
                return;
            data.gear.Insert(0, data.worn[s]);
            data.worn[s] = 0;
            Trim();
            Changed();
        }

        /// <summary>Turns a piece into golden bananas.</summary>
        public static void Scrap(int value)
        {
            if (!SaveSystem.Data.gear.Remove(value))
                return;
            int count = ArmorPiece.FromNumber(value).Scrap;
            SaveSystem.Data.golden += count;
            SoundPlayer.PlayUi("buy");
            Changed();
        }

        /// <summary>Remembers the best piece of every kind for the stands in the castle.</summary>
        static void Trim()
        {
            var g = SaveSystem.Data.gear;
            while (g.Count > MaxStored)
            {
                int width = 0;
                for (int i = 1; i < g.Count; i++)
                {
                    if (ArmorPiece.FromNumber(g[i]).Score < ArmorPiece.FromNumber(g[width]).Score)
                        width = i;
                }

                SaveSystem.Data.golden += ArmorPiece.FromNumber(g[width]).Scrap;
                g.RemoveAt(width);
            }
        }

        static void Changed()
        {
            Refresh();
            SaveSystem.Dirty();
            var player = Player.LocalPlayer;
            if (player == null)
                return;
            float o = player.maxHp;
            player.maxHp = RunInventory.MaxHp;
            if (player.maxHp > o)
                player.health += player.maxHp - o;
            player.health = Mathf.Min(player.health, player.maxHp);
            player.Dress();
            player.SendInfo();
        }

        public static int Best(int id)
        {
            int b = -1;
            void T(int value)
            {
                if (value == 0)
                    return;
                var piece = ArmorPiece.FromNumber(value);
                if (piece.id == id)
                    b = Mathf.Max(b, piece.rarity);
            }

            foreach (int v in SaveSystem.Data.worn)
                T(v);
            foreach (int v in SaveSystem.Data.gear)
                T(v);
            return b;
        }
    }
}
