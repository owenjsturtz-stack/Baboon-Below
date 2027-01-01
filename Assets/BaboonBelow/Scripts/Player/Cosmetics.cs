using UnityEngine;

namespace BB
{
    /// <summary>All fur colors and hats a baboon can wear.</summary>
    public static class Cosmetics
    {
        public struct Hat
        {
            public string name, mesh, textureSet;
            public Vector3 position, rotation;
            public float size;
            public int price;
            public Hat(string label, string message, string text, Vector3 point, Vector3 r, float z, int pr)
            {
                name = label;
                mesh = message;
                textureSet = text;
                position = point;
                rotation = r;
                size = z;
                price = pr;
            }
        }

        public static readonly Hat[] Hats =
        {
            new Hat("No hat", null, null, Vector3.zero, Vector3.zero, 1, 0),
            new Hat("Straw Hat", "h_straw", "Items", new Vector3(0, .17f, .02f), new Vector3(-6, 0, 0), 1f, 8),
            new Hat("Skull Cap", "skull", "Items", new Vector3(0, .20f, 0), Vector3.zero, 1.1f, 15),
            new Hat("Toadstool", "shroom_big", "Props", new Vector3(0, .05f, 0), new Vector3(4, 20, -5), .32f, 20),
            new Hat("Barrel Bot", "barrel", "Props", new Vector3(0, .13f, 0), Vector3.zero, .32f, 30),
            new Hat("Crystal Horn", "crystal_small", "Props", new Vector3(0, .15f, .02f), Vector3.zero, .42f, 40),
            new Hat("Royal Crown", "h_crown", "Items", new Vector3(0, .155f, .01f), new Vector3(-4, 0, 3), 1.25f, 60)
        };
        public struct Fur
        {
            public string name;
            public Color color;
            public bool tint;
            public Fur(string label, Color c, bool t)
            {
                name = label;
                this.color = c;
                tint = t;
            }
        }

        public static readonly Fur[] Furs =
        {
            new Fur("Olive", Color.white, false),
            new Fur("Cocoa", Helpers.ColorFromHex("8A5A34"), true),
            new Fur("Ginger", Helpers.ColorFromHex("D9762B"), true),
            new Fur("Snow", Helpers.ColorFromHex("DDE3EA"), true),
            new Fur("Midnight", Helpers.ColorFromHex("3A4160"), true),
            new Fur("Jungle", Helpers.ColorFromHex("4C9A3E"), true),
            new Fur("Berry", Helpers.ColorFromHex("B4478F"), true),
            new Fur("Sky", Helpers.ColorFromHex("4AA0DC"), true),
            new Fur("Gold", Helpers.ColorFromHex("F2BE3A"), true),
            new Fur("Lava", Helpers.ColorFromHex("D8402A"), true)
        };
    }
}
