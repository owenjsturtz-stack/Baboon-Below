using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The badge on the chest: OWNER in gold, MODERATOR in silver. Only the real ones get it.</summary>
    public static class Badge
    {
        // where it sits, in the space of the baboon model: upper left of the chest, clear of the charm. Armor is thicker than fur.
        static readonly Vector3 bare = new Vector3(-.108f, .492f, .128f), armored = new Vector3(-.112f, .492f, .150f); static readonly Quaternion turn = Quaternion.Euler(-12, -32, 0);

        /// <summary>Runs every frame for each player after the body is posed. Only does something when the badge has to change.</summary>
        public static void Tick(Player p)
        {
            int kind = (p.local ? Owner.Is : p.owner) ? 1 : (p.local ? Staff.Mine >= 0 : p.staff >= 0) ? 2 : 0;
            if (!(p.local ? Save.D.badge : p.badge)) kind = 0;
            Put(p.body, kind, !p.local && p.worn[1] != 0, ref p.badgeOn, ref p.badgeKey);
        }

        static Transform mirrorOn; static int mirrorKey;
        /// <summary>Shows my own badge on the baboon at the LOOK GOOD board, so I can see how it looks.</summary>
        public static void Mirror(Baboon body) { int kind = !Save.D.badge ? 0 : Owner.Is ? 1 : Staff.Mine >= 0 ? 2 : 0; Put(body, kind, Save.D.worn[1] != 0, ref mirrorOn, ref mirrorKey); }

        /// <summary>Puts badge 1 (owner), 2 (moderator) or 0 (none) on a baboon. "on" and "key" remember what hangs there.</summary>
        public static void Put(Baboon body, int kind, bool armor, ref Transform on, ref int key)
        {
            int k = kind == 0 ? 0 : kind * 2 + (armor ? 1 : 0); if (k == key && (k == 0 || on)) return;
            key = k; if (on) Object.Destroy(on.gameObject); on = null; if (k == 0) return;
            on = Make(kind); body.OnChest(on, armor ? armored : bare, turn);
        }

        static Transform Make(int kind)
        {
            string n = kind == 1 ? "badge_owner" : "badge_mod";
            if (Res.Has(n)) return U.Go("badge", null, Res.Mesh(n), Res.Char("Staff")).transform;
            // until the models are in the game: a plain plate with the word on it
            var g = U.Go("badge", null, Shapes.RoundBox(new Vector3(.063f, .024f, .006f), .006f), Res.Flat(kind == 1 ? new Color(.95f, .74f, .26f) : new Color(.55f, .62f, .75f))).transform;
            var t = UI.Text(g, kind == 1 ? "OWNER" : "MODERATOR", kind == 1 ? .25f : .17f, new Color(.08f, .05f, .12f));
            t.transform.localPosition = new Vector3(0, 0, .0075f); t.transform.localRotation = Quaternion.Euler(0, 180, 0); return g;
        }
    }
}
