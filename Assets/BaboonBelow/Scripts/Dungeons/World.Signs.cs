using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>Wooden signs over the doors. The real thing that waits behind the door hangs below the sign.</summary>
    public static partial class World
    {
        /// <summary>Small things out of the item box, baked together with the room.</summary>
        static readonly LitMeshBuilder showMesh = new LitMeshBuilder();
        static Material showM;
        const float SignSize = 1.34f;

        /// <summary>Painted letters that fill the space of a board, as big as they fit.</summary>
        static TextMeshPro SignText(Transform parent, string line, Vector2 space, float biggest, Color color)
        {
            var label = GameMenus.Text(parent, line.ToUpperInvariant(), biggest, color, space.x);
            label.fontSharedMaterial = AssetLoader.font.material;
            label.rectTransform.sizeDelta = space;
            label.fontSizeMin = .6f;
            label.fontSizeMax = biggest;
            label.enableAutoSizing = true;
            label.lineSpacing = -18;
            return label;
        }

        /// <summary>The sign that hangs over a door.</summary>
        static void DoorSign(Room room, WallEdge edge, Room other)
        {
            var rotation = Quaternion.LookRotation(edge.inward);
            if (other.type == RoomType.Boss)
            {
                ruinMesh.Add("king_relief", edge.foot + edge.inward * .10f + Vector3.up * 3.22f, rotation, 1.02f, 1);
                return;
            }

            var hook = edge.foot + edge.inward * (biome.cut.isRock ? .50f : .36f) + Vector3.up * (GameConstants.WallH + .02f);
            ruinMesh.Add("sign_board", hook, rotation, SignSize, 1);
            if (room.ceilingHeight > GameConstants.WallH + 1)
            {
                // in a high hall the sign hangs on long chains
                for (int s = -1; s <= 1; s += 2)
                    ruinMesh.Add("chain_heavy", hook + rotation * Vector3.right * (.5f * SignSize * s), rotation, new Vector3(.35f, (room.ceilingHeight - GameConstants.WallH) / 2.05f, .35f), 1);
            }

            var label = SignText(room.root, DoorName(other), new Vector2(1.04f, .42f) * SignSize, 5, Color.Lerp(signPaint, TypeCol(other.type), .22f));
            label.transform.SetPositionAndRotation(hook + edge.inward * (.034f * SignSize) + Vector3.down * (.565f * SignSize), Quaternion.LookRotation(-edge.inward));
            HangThing(room, hook + edge.inward * .05f + Vector3.down * (.82f * SignSize + .16f), rotation, other);
        }

        static string DoorName(Room room) => room.type == RoomType.Combat || room.type == RoomType.Elite ? RewardName(room.reward)
            : TypeName[(int)room.type];

        /// <summary>What waits behind a door, as a thing. The turn shows its best side.</summary>
        static (string mesh, float size, Quaternion turn) SignThing(Room room)
        {
            var front = Quaternion.identity;
            var lying = Quaternion.LookRotation(Vector3.right, Vector3.up);
            switch (room.type)
            {
                case RoomType.Shop:
                    return ("h_straw", .55f, Quaternion.Euler(24, 0, 0));
                case RoomType.Smith:
                    return ("w_hammer", .66f, lying);
                case RoomType.Treasure:
                case RoomType.Secret:
                    return ("r_coin", .43f, front);
                case RoomType.Shrine:
                    return ("tablet", .45f, front);
                case RoomType.Idol:
                    return ("r_idol", .47f, front);
                case RoomType.Well:
                    return ("r_cup", .45f, front);
                case RoomType.Cursed:
                case RoomType.Arena:
                    return ("skull", .43f, front);
                case RoomType.Rest:
                    return ("i_heart", .43f, front);
                case RoomType.Combat:
                case RoomType.Elite:
                    break;
                default:
                    return (null, 0, front);
            }

            return room.reward switch
            {
                RewardType.Bananas => ("i_banana", .53f, front),
                RewardType.Boon => ("tablet", .45f, front),
                RewardType.Weapon => ("w_sword", .74f, lying),
                RewardType.Heal => ("i_heart", .40f, front),
                RewardType.MaxHp => ("i_heart", .53f, front),
                RewardType.Golden => ("i_golden", .53f, front),
                RewardType.Upgrade => ("w_hammer", .66f, lying),
                RewardType.Gear => ("h_crown", .50f, front),
                _ => ("skull", .43f, front)
            };
        }

        static void HangThing(Room room, Vector3 middle, Quaternion facing, Room other)
        {
            var (mesh, size, turn) = SignThing(other);
            if (mesh == null || !AssetLoader.Exists(mesh))
                return;
            var bounds = AssetLoader.Mesh(mesh).bounds;
            float scale = size / Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            var rotation = facing * turn;
            var place = middle - rotation * bounds.center * scale;
            string kit = AssetLoader.KitOf(mesh);
            if (kit == "Items")
                showMesh.Add(mesh, place, rotation, scale, 1);
            else if (kit == "Gear")
                Piece(room.root, mesh, place, rotation, Vector3.one * scale, room.lights);
            else
                Batch(mesh).Add(mesh, place, rotation, scale, 1);
        }
    }
}
