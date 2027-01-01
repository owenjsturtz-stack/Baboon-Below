using UnityEngine;

namespace BB
{
    /// <summary>Doorways: stone arches, mine frames, wooden doors on hinges, iron gates for a fight, and the sign above every door.</summary>
    public static partial class World
    {
        const float DoorWidth = 1.42f;
        const float GateBehindWall = .44f;
        const float GateParked = 3.14f;
        static readonly Color signPaint = new Color(.93f, .85f, .64f);

        /// <summary>What a room shows around one of its doors.</summary>
        static void Doorway(Room room, WallEdge edge)
        {
            var other = rooms[room.link[edge.side]];
            if (other.type == RoomType.Secret || room.type == RoomType.Secret)
                return;
            if (biome.cut.isRock)
                ruinMesh.Add("mine_frame", edge.foot + edge.inward * .04f, Quaternion.LookRotation(edge.inward), new Vector3(1.03f, 1.03f, 1.15f));
            else
                StoneArch(edge.foot, edge.inward);
            DoorSign(room, edge, other);
        }

        /// <summary>A round arch out of wedge stones. It fills the whole square opening, so that nothing shows behind it.</summary>
        static void StoneArch(Vector3 foot, Vector3 inn)
        {
            const float Inner = 1.22f;
            const float Spring = 1.74f;
            const float Side = 1.66f;
            const float Top = 3.26f;
            const float Out = .13f;
            const float Deep = .47f;
            const float Gap = .007f;
            var right = Vector3.Cross(Vector3.up, inn);
            int number = PlaceNumber(foot) + 4242;
            float Shade(Vector3 point) => Mathf.Lerp(.66f, 1, Mathf.Clamp01(point.y / .9f));
            Vector3 At(float x, float y, float more = 0) => foot + right * x + Vector3.up * y + inn * (Out + more);
            for (int s = -1; s <= 1; s += 2)
            {
                float y = 0;
                for (int i = 0; y < Spring - .01f; i++)
                {
                    float next = y + Mathf.Lerp(.36f, .54f, Dice(number, i, s + 5));
                    if (Spring - next < .18f)
                        next = Spring;
                    float a = s * Inner;
                    float b = s * (Side + Dice(number, i, s + 15) * .22f);
                    float x0 = Mathf.Min(a, b);
                    float x1 = Mathf.Max(a, b);
                    float more = Dice(number, i, s + 25) * .03f;
                    Stone(wallMesh, At(x0, y + Gap, more), At(x1, y + Gap, more), At(x1, next - Gap, more), At(x0, next - Gap, more), inn, Deep,
                        number + i * 7 + s, .8f, Shade, .82f);
                    y = next;
                }
            }

            // the wedges meet in the corners of the opening, and the one in the middle is the keystone
            float corner = Mathf.Atan2(Top - Spring, Side);
            for (int i = 0; i < 11; i++)
            {
                float a0 = Wedge(i, corner) + .004f;
                float a1 = Wedge(i + 1, corner) - .004f;
                bool key = i == 5;
                float more = key ? .07f : Dice(number, i, 44) * .03f;
                Vector3 On(float angle, bool rim)
                {
                    float x = Mathf.Cos(angle);
                    float y = Mathf.Sin(angle);
                    float far = Mathf.Min(Side / Mathf.Max(.001f, Mathf.Abs(x)), (Top - Spring) / Mathf.Max(.001f, y)) * (key ? 1.08f : 1);
                    float radius = rim ? far : Inner - (key ? .05f : 0);
                    return At(x * radius, Spring + y * radius, more);
                }

                Stone(wallMesh, On(a0, false), On(a0, true), On(a1, true), On(a1, false), inn, Deep, number + 100 + i * 3, .6f, Shade, .82f);
            }
        }

        static float Wedge(int i, float corner) => i <= 3 ? corner * i / 3 : i >= 8 ? Mathf.PI - corner * (11 - i) / 3
            : Mathf.Lerp(corner, Mathf.PI - corner, (i - 3) / 5f);

        // ---------- doors
        /// <summary>Two wooden leaves on hinges in the middle of a corridor.</summary>
        static void HangDoor(Corridor corridor, Quaternion facing)
        {
            corridor.slab = new GameObject("door").transform;
            corridor.slab.SetParent(corridor.root, false);
            corridor.slab.localRotation = facing;
            for (int i = 0; i < 2; i++)
            {
                var leaf = new GameObject("leaf");
                leaf.transform.SetParent(corridor.slab, false);
                leaf.transform.localPosition = Vector3.right * (i == 0 ? -DoorWidth : DoorWidth);
                leaf.transform.localRotation = Quaternion.Euler(0, i == 0 ? 180 : 0, 0);
                PieceIn(leaf.transform, "door_leaf", Vector3.zero, Quaternion.identity, Vector3.one, corridor.lights);
                corridor.leaves[i] = leaf.transform;
            }

            corridor.slabCol = Helpers.NewBoxCollider(corridor.slab, Vector3.up * 1.55f, new Vector3(3, 3.1f, .4f), GameConstants.World);
        }

        /// <summary>Swings the door away from the player. At 1 both leaves stand at the walls.</summary>
        static void SwingDoor(Corridor corridor, float open)
        {
            if (corridor.swing == 0)
            {
                var head = PlayerMovement.Instance != null ? PlayerMovement.Instance.head : corridor.middle;
                corridor.swing = Vector3.Dot(head - corridor.middle, corridor.slab.forward) > 0 ? -1 : 1;
                foreach (Transform child in corridor.slab)
                {
                    if (child.name != "leaf")
                        child.gameObject.SetActive(false);
                }
            }

            // the door is heavy: it starts slowly and gives a little when it hits the wall
            float turn = 96 * Mathf.Min(1, open * 1.08f) - 3 * Mathf.Max(0, Mathf.Sin((open - .9f) * 31.4f));
            corridor.leaves[0].localRotation = Quaternion.Euler(0, 180 - turn * corridor.swing, 0);
            corridor.leaves[1].localRotation = Quaternion.Euler(0, turn * corridor.swing, 0);
            if (corridor.slabCol.enabled && open > .3f)
            {
                corridor.slabCol.enabled = false;
                Physics.SyncTransforms();
            }
        }

        // ---------- gates
        /// <summary>An iron gate that waits above the doorway until a fight starts.</summary>
        static Transform HangGate(Room room, Vector3 foot, Vector3 into, Quaternion facing)
        {
            var gate = Piece(room.root, "gate_iron", foot + into * GateBehindWall, facing, Vector3.one, room.lights).transform;
            gate.position += Vector3.up * GateParked;
            gate.gameObject.SetActive(false);
            return gate;
        }

        /// <summary>Lets a gate fall, or pulls it up again. Shut goes from 0 to 1.</summary>
        static void MoveGate(Corridor corridor, int side, bool on, float deltaTime)
        {
            float was = corridor.barA[side];
            float shut = corridor.barA[side] = Mathf.MoveTowards(was, on ? 1 : 0, deltaTime * (on ? 3.2f : 1.1f));
            var gate = corridor.gateBars[side];
            bool show = shut > .001f;
            if (gate.gameObject.activeSelf != show)
                gate.gameObject.SetActive(show);
            if (was == shut)
                return;
            var point = gate.position;
            point.y = GateParked * (1 - (on ? shut * shut : Mathf.SmoothStep(0, 1, shut)));
            gate.position = point;
            if (on && shut >= 1)
            {
                point.y = .1f;
                VisualEffects.Dust(point, 7, 1.3f, new Color(.55f, .5f, .45f, .45f));
                SoundPlayer.Play("door_lock", point, .8f);
            }
        }
    }
}
