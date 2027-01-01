using UnityEngine;

namespace BB
{
    /// <summary>The badge on the chest: OWNER in gold, MODERATOR in silver. Only the real ones get it.</summary>
    public static class ChestBadge
    {
        // where it sits, in the space of the baboon model: upper left of the chest, clear of the charm. Armor is thicker than fur.
        static readonly Vector3 bare = new Vector3(-.108f, .492f, .128f);
        static readonly Vector3 armored = new Vector3(-.112f, .492f, .150f);
        static readonly Quaternion turn = Quaternion.Euler(-12, -32, 0);
        /// <summary>Runs every frame for each player after the body is posed. Only does something when the badge has to change.</summary>
        public static void Tick(Player player)
        {
            int kind = (player.local ? GameOwner.IsThisDevice : player.owner) ? 1
                : (player.local ? Moderators.Mine >= 0 : player.staff >= 0) ? 2 : 0;
            if (!(player.local ? SaveSystem.Data.badge : player.badge))
                kind = 0;
            Show(player.body, kind, !player.local && player.worn[1] != 0, ref player.badgeOn, ref player.badgeKey);
        }

        static Transform mirrorOn;
        static int mirrorKey;
        /// <summary>Shows my own badge on the baboon at the LOOK GOOD board, so I can see how it looks.</summary>
        public static void Mirror(BaboonModel body)
        {
            int kind = !SaveSystem.Data.badge ? 0 : GameOwner.IsThisDevice ? 1 : Moderators.Mine >= 0 ? 2 : 0;
            Show(body, kind, SaveSystem.Data.worn[1] != 0, ref mirrorOn, ref mirrorKey);
        }

        /// <summary>Puts badge 1 (owner), 2 (moderator) or 0 (none) on a baboon. "on" and "key" remember what hangs there.</summary>
        public static void Show(BaboonModel body, int kind, bool armor, ref Transform transform, ref int key)
        {
            int k = kind == 0 ? 0 : kind * 2 + (armor ? 1 : 0);
            if (k == key && (k == 0 || transform))
                return;
            key = k;
            if (transform)
                Object.Destroy(transform.gameObject);
            transform = null;
            if (k == 0)
                return;
            transform = Make(kind);
            body.OnChest(transform, armor ? armored : bare, turn);
        }

        static Transform Make(int kind)
        {
            string name = kind == 1 ? "badge_owner" : "badge_mod";
            if (AssetLoader.Exists(name))
                return Helpers.NewObject("badge", null, AssetLoader.Mesh(name), AssetLoader.Char("Staff")).transform;
            // until the models are in the game: a plain plate with the word on it
            var group = Helpers.NewObject("badge", null, MeshShapes.RoundBox(new Vector3(.063f, .024f, .006f), .006f),
                AssetLoader.Flat(kind == 1 ? new Color(.95f, .74f, .26f) : new Color(.55f, .62f, .75f))).transform;
            var label = GameMenus.Text(group, kind == 1 ? "OWNER" : "MODERATOR", kind == 1 ? .25f : .17f, new Color(.08f, .05f, .12f));
            label.transform.localPosition = new Vector3(0, 0, .0075f);
            label.transform.localRotation = Quaternion.Euler(0, 180, 0);
            return group;
        }
    }
}
