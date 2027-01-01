using System;
using System.Text;

namespace BB
{
    /// <summary>Random codes for public games, and a filter for words nobody wants to read.</summary>
    public static class CodeWords
    {
        static readonly string[] nice =
        {
            "BANANA", "MANGO", "KIWI", "COCO", "PAPAYA", "JUNGLE", "BABOON", "MONKEY", "CASTLE", "HAMMER", "GOLDEN", "LAVA", "MOSS",
            "TIGER", "PARROT", "COCOA", "LEMON", "PEACH", "MELON", "BERRY", "CHERRY", "TURBO", "ROCKET", "PIRATE", "CROWN", "WIZARD",
            "GHOST", "SPIDER", "PORTAL", "CRYPT", "EMBER", "FROST", "TOTEM", "DRUM", "VINE", "CAVE", "KNIGHT", "SHIELD", "BOMB", "TREASURE"
        };
        public static string Random()
        {
            var word = nice[UnityEngine.Random.Range(0, nice.Length)];
            int count;
            do count = UnityEngine.Random.Range(10, word.Length < 8 ? 1000 : 100);
            while (Array.IndexOf(silly, count) >= 0);
            return word + count;
        }

        static readonly int[] silly = { 13, 14, 18, 28, 69, 88, 187, 311, 420, 666, 911 };
        // moved by one letter, so nobody has to read them here either
        static readonly string[] any =
            "gvdl,tiju,cjudi,dvou,ojhhfs,ojhhb,gbhhpu,gbhpu,ojhhvi,qpso,qfojt,wbhjob,sbqjtu,ijumfs,xipsf,tmvu,ejmep,cbtubse,qvttz,sfubse,cpofs,ljlf,ezlf,usbooz,dijol,ljmmzpvstfmg,ljmmvstfmg,npmftu,nbtuvscbu,cppcjft,xbolfs,ipmpdbvtu,qfepqijmf,kfslpgg,cmpxkpc,iboekpc,bttipmf,evncbtt,kbdlbtt,gbubtt".Split(',');
        static readonly string[] whole =
            "btt,dpdl,ejdl,gbh,ob{j,ob{jt,lll,tfy,tfyz,dvn,bobm,bovt,ujut,cppct,dpdlt,ejdlt,bttft,sbqf,sbqfe,tqjd,lzt,qfep,xbol,bstf,ipf,ipft,gvl,gdl,tugv,xug,dppo,ipnp,mftcp,uxbu".Split(',');
        static string Plain(string text)
        {
            var output = new StringBuilder();
            foreach (char c0 in (text ?? "").ToLowerInvariant())
            {
                char letter = c0 switch
                {
                    '0' => 'o',
                    '1' => 'i',
                    '3' => 'e',
                    '4' => 'a',
                    '5' => 's',
                    '7' => 't',
                    '8' => 'b',
                    _ => c0
                };
                if (letter >= 'a' && letter <= 'z')
                    output.Append(letter);
            }

            return output.ToString();
        }

        static string Back(string text)
        {
            var output = new StringBuilder();
            foreach (char letter in text)
                output.Append((char)(letter - 1));
            return output.ToString();
        }

        static string[] a, w;
        public static bool IsBadWord(string text)
        {
            if (a == null)
            {
                a = Array.ConvertAll(any, Back);
                w = Array.ConvertAll(whole, Back);
            }

            var part = Plain(text);
            if (part == "")
                return false;
            foreach (var other in a)
            {
                if (part.Contains(other))
                    return true;
            }

            return Array.IndexOf(w, part) >= 0;
        }
    }
}
