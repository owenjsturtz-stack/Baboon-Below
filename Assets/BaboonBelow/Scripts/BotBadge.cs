using UnityEngine;

namespace BB
{
    /// <summary>Picture test for the badges. Only test builds use this.</summary>
    public static partial class Bot
    {
        /// <summary>"badges X Z": four baboons facing south, with owner and moderator badge, bare and in armor.</summary>
        static bool StepBadge(string a)
        {
            if (a == "fakemod") { foreach (var p in Player.All) if (!p.local) p.staff = 0; return true; } // as if the others had claimed a room
            if (a != "badges") return false;
            for (int i = 0; i < 4; i++)
            {
                var worn = new int[4]; if (i >= 2) for (int k = 0; k < 4; k++) worn[k] = new Gear { id = k < 3 ? 6 + k : 18, rar = 3 }.Pack;
                var n = Npc.Add(World.CampRoot, new Vector3(-3f + i * 2f, 0, -3.5f), 180, 0, 0, "Badge").Set(0, 0, worn);
                Transform on = null; int key = 0; Badge.Put(n.Body, 1 + i % 2, i >= 2, ref on, ref key);
            }
            return true;
        }
    }
}
