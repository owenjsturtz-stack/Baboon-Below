using UnityEngine;

namespace BB
{
    /// <summary>One piece of armor you own: its kind, how rare it is and its bonus powers. Fits in one number, 0 means nothing.</summary>
    public struct ArmorPiece
    {
        public int id, rarity, quality, bonusA, bonusB, bonusC;
        public ArmorType Type => ArmorType.All[id];
        public Color Tint => Weapon.RarCol[rarity];
        public int Pack => id + 1 | rarity << 5 | quality << 8 | bonusA << 11 | bonusB << 15 | bonusC << 19;

        public static ArmorPiece FromNumber(int value) => new ArmorPiece
        {
            id = Mathf.Clamp((value & 31) - 1, 0, ArmorType.All.Length - 1),
            rarity = Mathf.Min(4, value >> 5 & 7),
            quality = value >> 8 & 7,
            bonusA = value >> 11 & 15,
            bonusB = value >> 15 & 15,
            bonusC = value >> 19 & 15
        };
        static readonly float[] unit = { 4, 10, 5, 6, .5f, 8, 4, 8, 3, 1.5f };
        static readonly float[] slotMul = { 1, 1.3f, .8f, 1.5f };
        static readonly float[] plate = { 3, 6, 2, 0 };
        static readonly string[] text =
        {
            "% less damage taken", " health", "% hit damage", "% special damage", " luck", "% bananas", "% push power", "% faster specials",
            "% critical hits", " health after each fight"
        };
        float QualityFactor => .85f + quality * .043f;

        float Main => unit[(int)Type.main] * slotMul[Type.slot] * (1 + .35f * rarity) * QualityFactor;

        float Bonus(int s) => unit[s - 1] * (.65f + .13f * rarity) * QualityFactor;
        /// <summary>Adds everything this piece gives to the list.</summary>
        public void AddTo(float[] o)
        {
            o[(int)ArmorStat.Armor] += plate[Type.slot] * (1 + .25f * rarity) * QualityFactor;
            o[(int)Type.main] += Main;
            if (bonusA > 0)
                o[bonusA - 1] += Bonus(bonusA);
            if (bonusB > 0)
                o[bonusB - 1] += Bonus(bonusB);
            if (bonusC > 0)
                o[bonusC - 1] += Bonus(bonusC);
        }

        public float Score
        {
            get
            {
                var o = new float[(int)ArmorStat.Count];
                AddTo(o);
                float s = 0;
                for (int i = 0; i < o.Length; i++)
                    s += o[i] / unit[i];
                return s;
            }
        }

        static string StatText(int i, float value) => "+" + (i == (int)ArmorStat.Luck || i == (int)ArmorStat.Regen ? value.ToString("0.0")
            : Mathf.Max(1, Mathf.RoundToInt(value)).ToString()) + text[i];
        public string Lines
        {
            get
            {
                var o = new float[(int)ArmorStat.Count];
                AddTo(o);
                string text = "";
                for (int i = 0; i < o.Length; i++)
                {
                    if (o[i] > 0)
                        text += (text == "" ? "" : "\n") + StatText(i, o[i]);
                }

                if (Type.set >= 0)
                    text += "\n<color=#" + ColorUtility.ToHtmlStringRGB(Type.color) + ">" + ArmorType.SetName[Type.set]
                        + "</color> <size=85%>(" + PlayerArmor.Pieces(Type.set) + "/3)  " + ArmorType.SetText[Type.set] + "</size>";
                return text;
            }
        }

        public string Head => "<color=#" + ColorUtility.ToHtmlStringRGB(Tint) + ">" + Weapon.RarName[rarity] + "</color>";
        public int Scrap => 1 + rarity * rarity;

        public static ArmorPiece Roll(SeededRandom random, int floor, float luck, int minRar = 0)
        {
            float length = floor * .33f + luck;
            int rar = Mathf.Max(minRar, random.Weighted(6, 3.2f + length, .7f + length * .85f, .1f + length * .42f, length * .14f));
            var piece = new ArmorPiece { rarity = Mathf.Min(4, rar), quality = random.IntBelow(8) };
            piece.id = random.Chance(.16f) ? 18 + random.IntBelow(4) : random.IntBelow(18);
            int count = piece.rarity;
            if (count > 0)
                piece.bonusA = 1 + random.IntBelow((int)ArmorStat.Count);
            if (count > 1)
                piece.bonusB = 1 + random.IntBelow((int)ArmorStat.Count);
            if (count > 3)
                piece.bonusC = 1 + random.IntBelow((int)ArmorStat.Count);
            return piece;
        }
    }
}
