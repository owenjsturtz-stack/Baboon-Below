using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>
    /// The place where a prize waits: a small wooden table, a hook on a big board, or a spot on a long counter.
    /// The metal around a small table shows the worth: iron, silver or gold. The price hangs on a wooden tag.
    /// </summary>
    public sealed class LootStand
    {
        public enum Kind
        {
            /// <summary>A small table.</summary>
            Table,
            /// <summary>A small table with a slanted board, for weapons.</summary>
            Easel,
            /// <summary>Pegs on a big wooden board, for weapons.</summary>
            Board,
            /// <summary>A spot on a long table that is already there.</summary>
            Counter
        }

        /// <summary>The height of the table top.</summary>
        public const float Top = .812f;
        const float EaselLean = -32;
        static readonly string[] rims = { null, "rim_iron", "rim_silver", "rim_gold", "rim_gold" };
        const float HookHeight = 1.45f;
        readonly Transform root, tag;
        readonly Kind kind;
        readonly MeshFilter rim;
        readonly TextMeshPro price;

        /// <summary>Where a hand has to go to take the prize.</summary>
        public Vector3 Grip => Vector3.up * (kind == Kind.Board ? HookHeight : .92f);

        /// <summary>The front says where the prize looks to. Without one it looks into the room.</summary>
        public LootStand(Transform root, Room room, Kind kind, Vector3 front = default)
        {
            this.root = root;
            this.kind = kind;
            root.rotation = Quaternion.LookRotation(front == default ? Facing(root.position, room) : front);
            var lights = World.LightsOf(room);
            if (kind == Kind.Table || kind == Kind.Easel)
                World.PieceIn(root, "item_stand", Vector3.zero, Quaternion.identity, Vector3.one, lights);
            rim = Helpers.NewObject("rim", root, AssetLoader.Mesh("rim_iron"), AssetLoader.Char("Camp")).GetComponent<MeshFilter>();
            rim.gameObject.SetActive(false);
            if (kind == Kind.Easel)
            {
                World.PieceIn(root, "plank_button", new Vector3(0, Top + .075f, -.05f), Quaternion.Euler(EaselLean, 0, 0), new Vector3(.72f, 1.25f, .8f), lights);
            }

            if (kind == Kind.Board)
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    World.PieceIn(root, "weapon_peg", new Vector3(s * .07f, HookHeight + .02f, 0), Quaternion.identity, Vector3.one, lights);
                }
            }

            tag = new GameObject("price").transform;
            tag.SetParent(root, false);
            tag.localPosition = kind == Kind.Board ? new Vector3(0, .74f, .05f) : kind == Kind.Counter ? new Vector3(0, .80f, .43f) : new Vector3(0, .79f, .375f);
            World.PieceIn(tag, "price_tag", Vector3.zero, Quaternion.identity, Vector3.one, lights);
            var coin = World.Icon(tag, 3, new Color(1, .82f, .36f), .105f).transform;
            coin.localPosition = new Vector3(.085f, -.135f, .016f);
            coin.localRotation = Quaternion.Euler(0, 180, 0);
            price = GameMenus.Text(tag, "", 1.05f, HUD.parchment);
            price.fontSharedMaterial = AssetLoader.font.material;
            price.transform.localPosition = new Vector3(-.045f, -.135f, .017f);
            price.transform.localRotation = Quaternion.Euler(0, 180, 0);
            tag.gameObject.SetActive(false);
        }

        /// <summary>A prize looks into the room, or to me when it lies in the middle of the room.</summary>
        static Vector3 Facing(Vector3 place, Room room)
        {
            var toMiddle = room != null ? (room.center - place).Flat() : Vector3.zero;
            if (toMiddle.magnitude > 1.9f)
                return toMiddle.normalized;
            var toMe = (PlayerMovement.Instance.head - place).Flat();
            if (toMe.sqrMagnitude > .2f && toMe.sqrMagnitude < 200)
                return toMe.normalized;
            return room != null ? Rewards.DoorDir(room) : Vector3.forward;
        }

        public void ShowWorth(int rarity)
        {
            string mesh = kind == Kind.Board || kind == Kind.Counter ? null : rims[Mathf.Clamp(rarity, 0, rims.Length - 1)];
            rim.gameObject.SetActive(mesh != null);
            if (mesh != null)
                rim.sharedMesh = AssetLoader.Mesh(mesh);
        }

        /// <summary>Writes the price on the tag. Nothing to pay means no tag.</summary>
        public void ShowPrice(int bananas)
        {
            tag.gameObject.SetActive(bananas > 0);
            if (bananas > 0)
                price.text = bananas.ToString();
        }

        /// <summary>Shows a weapon with its flat side to the front: on the slanted board, or hanging on its pegs. It lifts a little when a hand comes near.</summary>
        public void Lay(Transform model, Weapon weapon, float hover, float size)
        {
            // small weapons are shown a bit bigger, so that everybody sees what they are
            size *= Mathf.Clamp((kind == Kind.Board ? .86f : .62f) / Mathf.Max(.2f, weapon.Type.reach), .88f, 1.55f);
            if (kind == Kind.Board)
            {
                Hang(model, weapon, hover, size);
                return;
            }

            var lean = root.rotation * Quaternion.Euler(EaselLean, 0, 0);
            var front = lean * Vector3.forward;
            bool shield = weapon.kind == WeaponKind.Shield;
            float half = shield ? 0 : weapon.Type.reach * .5f * size;
            var turn = shield ? Quaternion.LookRotation(lean * Vector3.up, front) : Quaternion.LookRotation(root.right, lean * Vector3.up);
            var middle = root.TransformPoint(new Vector3(0, Top + .105f, -.05f)) + front * (.055f + .05f * hover) + Vector3.up * (.03f * hover);
            model.SetPositionAndRotation(middle - root.right * half, turn);
            model.localScale = Vector3.one * size;
        }

        void Hang(Transform model, Weapon weapon, float hover, float size)
        {
            bool bow = weapon.kind == WeaponKind.Bow;
            bool shield = weapon.kind == WeaponKind.Shield;
            var blade = bow ? root.right : Vector3.up;
            var turn = shield ? Quaternion.LookRotation(Vector3.up, root.forward) : Quaternion.LookRotation(blade, bow ? Vector3.up : root.right);
            float half = shield ? 0 : weapon.Type.reach * .5f * size;
            model.SetPositionAndRotation(root.position + Vector3.up * (HookHeight + .03f * hover) + root.forward * (.085f + .06f * hover) - blade * half, turn);
            model.localScale = Vector3.one * size;
        }

        /// <summary>Puts a thing on the table. It rises a little when a hand comes near.</summary>
        public void Put(Transform thing, float middleHeight, float hover, float size)
        {
            thing.SetPositionAndRotation(root.position + Vector3.up * (Top + middleHeight * size + .05f * hover), root.rotation * Quaternion.Euler(0, 24 * hover, 0));
            thing.localScale = Vector3.one * size;
        }
    }
}
