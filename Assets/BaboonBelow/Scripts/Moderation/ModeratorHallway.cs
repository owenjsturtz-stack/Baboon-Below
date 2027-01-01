using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BB
{
    /// <summary>The hallway with the five moderator rooms. A door opens for its moderator and for the owner. For everybody else an invisible wall stays in it.</summary>
    public static class ModeratorHallway
    {
        sealed class Gate
        {
            public int room;
            public Transform door;
            public Vector3 position, outward, side;
            public float lift;
            public bool open, wasOpen;
            public TextMeshPro sign;
            public InvisibleBarrier veil;
        }

        static readonly List<Gate> gates = new List<Gate>();
        static Transform root;
        static int seen = -1;
        static float outT;
        static readonly Color iceColor = new Color(.72f, .88f, 1);
        static bool InDoorway(Vector3 point, Vector3 place, Vector3 offset, Vector3 side)
        {
            var delta = point - place;
            return Mathf.Abs(Vector3.Dot(delta, side)) < 1.05f && Mathf.Abs(Vector3.Dot(delta, offset)) < .5f;
        }

        /// <summary>The room somebody stands in, or -1.</summary>
        public static int Room(Vector3 point)
        {
            if (point.y > -1.5f && point.y < World.Mr + .4f)
            {
                for (int r = 0; r < 5; r++)
                {
                    var delta = point - World.DenMid(r);
                    if (Mathf.Abs(delta.x) < 2.25f && Mathf.Abs(delta.z) < 2.25f)
                        return r;
                }
            }

            return -1;
        }

        static bool Hall(Vector3 point) => point.y > -1.5f && point.y < World.HallwayHeight + .4f && point.x > World.HallwayMinX - .1f
            && point.x < World.HallwayMaxX + .1f && point.z > World.OwnerRoomMinZ - .1f && point.z < World.HallwayMaxZ + .1f;
        public static bool Contains(Vector3 point)
        {
            if (Hall(point) || Room(point) >= 0)
                return true;
            if (point.y < -1.5f || point.y > 3)
                return false;
            foreach (var gate in gates)
            {
                if (InDoorway(point, gate.position, gate.outward, gate.side))
                    return true;
            }

            return false;
        }

        public static void Gone()
        {
            gates.Clear();
            root = null;
            seen = -1;
            outT = 0;
        }

        static void Wake(Transform target, bool on)
        {
            if (target && target.gameObject.activeSelf != on)
            {
                target.gameObject.SetActive(on);
                Physics.SyncTransforms();
            }
        }

        /// <summary>Hops into a room, for its moderator and the owner.</summary>
        public static void HopIntoRoom(int room)
        {
            if (room < 0 || room >= 5 || !Moderators.MayEnter(room) || DungeonRun.phase != RunPhase.Camp || !World.ModRoot)
                return;
            Wake(World.ModRoot, true);
            Wake(World.denRoot[room], true);
            GameOwner.Poof(PlayerMovement.Instance.head, iceColor);
            PlayerMovement.Instance.Teleport(World.DenMid(room) + World.DenOut(room) * 1.1f, Helpers.YawOf(-World.DenOut(room)));
            HUD.Fade(.25f);
            GameOwner.Poof(PlayerMovement.Instance.head, iceColor);
        }

        public static void Furnish(Transform target)
        {
            Gone();
            var hall = World.ModRoot;
            if (!hall)
                return;
            root = target;
            bool exists = AssetLoader.Exists("mod_door");
            string N(string text) => (exists ? "mod_" : "owner_") + text;
            string kit = exists ? "Staff" : "Owner";
            var tile = World.Tile(kit, new Color(1.4f, 1.4f, 1.5f));
            var frames = new List<(string, Vector3, Quaternion, Vector3)>();
            for (int r = -1; r < 5; r++)
            {
                int k = r;
                var offset = r < 0 ? Vector3.back : World.DenOut(r);
                var place = r < 0 ? new Vector3(World.ModX, 0, World.HallFrontZ + .2f) : World.DenDoor(r);
                var side = Vector3.Cross(Vector3.up, -offset);
                var rotation = Quaternion.LookRotation(offset);
                var tint = r < 0 ? iceColor : Color.Lerp(World.denC[r], Color.white, .35f);
                var gate = new Gate { room = r, position = place, outward = offset, side = side };
                var home = r < 0 ? target : hall;
                gates.Add(gate);
                foreach (int s in new[] { -1, 1 })
                {
                    var box = Helpers.NewBoxCollider(target, place + offset * .27f + side * (s * 1.11f) + Vector3.up * 1.35f,
                        new Vector3(.3f, 2.7f, .14f), GameConstants.World, "post");
                    box.transform.localRotation = rotation;
                }

                var f = (N("frame"), place + offset * .22f, rotation, Vector3.one);
                if (r < 0)
                    World.Show(target, "hallway frame", tile, new List<(string, Vector3, Quaternion, Vector3)> { f });
                else
                    frames.Add(f);
                gate.door = new GameObject("moderator door").transform;
                gate.door.SetParent(target, false);
                gate.door.localPosition = place;
                gate.door.localRotation = rotation;
                for (int i = 0; i < 2; i++)
                {
                    var leaf = Helpers.NewObject("side", gate.door, AssetLoader.Mesh(N("door")), AssetLoader.Char(kit)).transform;
                    leaf.localPosition = new Vector3(0, 0, i == 0 ? .025f : -.025f);
                    if (i == 1)
                        leaf.localRotation = Quaternion.Euler(0, 180, 0);
                }

                Helpers.NewBoxCollider(gate.door, new Vector3(0, 1.3f, 0), new Vector3(1.94f, 2.6f, .16f), GameConstants.World, "door");
                var plank = BoardControls.Thing(home, "menu_plank", place + offset * .42f + Vector3.up * 2.90f,
                    new Vector3(2.1f / 1.62f, .40f / .255f, 1.2f), .72f);
                var lean = Quaternion.LookRotation(-offset + Vector3.up * .34f);
                plank.localRotation = lean * Quaternion.Euler(0, 180, 0);
                gate.sign = GameMenus.Text(home, r < 0 ? "MODERATORS" : "", 2.3f, tint);
                gate.sign.transform.localPosition = place + offset * .49f + Vector3.up * 2.925f;
                gate.sign.transform.localRotation = lean;
                if (r < 0)
                    continue;
                float right = r == 4 ? 1.48f : 1.62f;
                World.PieceIn(hall, "hand_plate", place + offset * .25f + side * right + Vector3.up * 1.12f, rotation, Vector3.one,
                    Atmosphere.lights);
                var pad = new GameObject("hand plate " + (r + 1)).transform;
                pad.SetParent(hall, false);
                pad.localPosition = place + offset * .29f + side * right + Vector3.up * 1.12f;
                gate.veil = new InvisibleBarrier(target, place, offset, World.denC[r], () => Moderators.Claimed(k)
                    ? Moderators.Sign(k) + " and the owner" : "its moderator and the owner");
                GameMenus.Add(new Interactable { transform = pad, radius = .24f, color = tint, title = () => "Hand of Room " + (k + 1),
                    info = () => Moderators.Claimed(k) ? "This room belongs to " + Moderators.Sign(k)
                    : "Nobody has this room yet.\nThe owner chooses who gets it", isAllowed = () => hall.gameObject.activeSelf
                    && !GameOwner.IsThisDevice && !Moderators.IsThisDevice, onUse = height => ModeratorMenus.TouchPlate(k) });
                var den = World.denRoot[r];
                var middle = World.DenMid(r);
                ModeratorMenus.RoomBoard(den, r, middle - offset * 1.95f + Vector3.up * 1.12f, Helpers.YawOf(offset));
                var things = new List<(string, Vector3, Quaternion, Vector3)>();
                void Put(string name, Vector3 point, Vector3 look, Vector3 size, float s = 1)
                {
                    if (!AssetLoader.Exists(name))
                        return;
                    things.Add((name, point, Quaternion.LookRotation(look), Vector3.one * s));
                    if (size.y > 0)
                    {
                        var box = Helpers.NewBoxCollider(den, point + Vector3.up * (size.y * .5f), size, GameConstants.World, name);
                        box.transform.localRotation = Quaternion.LookRotation(look);
                    }
                }

                Put("table_long", middle + side * 1.72f, -side, new Vector3(1.9f, .78f, .8f));
                Put("shelf", middle - side * 1.96f, side, new Vector3(1.6f, 2.2f, .4f));
                Put("lamp_hang", middle + Vector3.up * World.Mr, offset, Vector3.zero);
                if (things.Count > 0)
                    World.Show(den, "furniture", World.Tile("Decor", new Color(1.5f, 1.4f, 1.3f)), things);
            }

            World.Show(hall, "frames", tile, frames);
            if (AssetLoader.Exists("lamp_hang"))
            {
                var lamps = new List<(string, Vector3, Quaternion, Vector3)>();
                foreach (float z in new[] { 16.2f, 19.4f, 22.6f })
                    lamps.Add(("lamp_hang", new Vector3(World.ModX, World.HallwayHeight, z), Quaternion.identity, Vector3.one));
                World.Show(hall, "lamps", World.Tile("Decor", new Color(1.5f, 1.4f, 1.3f)), lamps);
            }
        }

        // ---------- each frame in the castle
        public static void Tick(float deltaTime)
        {
            if (!root || !World.ModRoot)
                return;
            var me = PlayerMovement.Instance.head;
            int den = Room(me);
            bool wake = den >= 0 || Hall(me);
            if (seen != Moderators.changes)
            {
                seen = Moderators.changes;
                foreach (var gate in gates)
                {
                    if (gate.room >= 0)
                    {
                        gate.sign.text = Moderators.Sign(gate.room).ToUpper();
                        gate.sign.fontSize = 2.3f;
                        CodeMachineScreen.FitText(gate.sign, 1.95f);
                    }
                }
            }

            foreach (var gate in gates)
            {
                bool near = false;
                bool way = false;
                foreach (var player in Player.All)
                {
                    if (!near && (player.head - gate.position).Flat().magnitude < 2.3f
                        && (gate.room < 0 || Moderators.MayEnter(player, gate.room)))
                        near = true;
                    if (InDoorway(player.head, gate.position, gate.outward, gate.side))
                        way = true;
                }

                gate.open = near || way && gate.lift > .3f;
                float to = gate.open ? 1 : 0;
                if (gate.lift != to)
                {
                    if (gate.open != gate.wasOpen)
                    {
                        gate.wasOpen = gate.open;
                        SoundPlayer.Play(gate.open ? "door_open" : "door_lock", gate.position + Vector3.up, .8f);
                    }

                    gate.lift = Mathf.MoveTowards(gate.lift, to, deltaTime * 1.25f);
                    gate.door.localPosition = gate.position + Vector3.up * (2.56f * Helpers.Smooth(0, 1, gate.lift));
                    Physics.SyncTransforms();
                }

                if (gate.room < 0)
                {
                    wake |= gate.lift > 0;
                    continue;
                }

                Wake(World.denRoot[gate.room], gate.lift > 0 || den == gate.room);
                gate.veil.Tick(den != gate.room && !Moderators.MayEnter(gate.room), gate.lift, deltaTime);
            }

            Wake(World.ModRoot, wake);
            if (den >= 0 && !Moderators.MayEnter(den))
            {
                outT += deltaTime;
                if (outT > 2.5f)
                {
                    outT = 0;
                    GameOwner.Poof(me, iceColor);
                    PlayerMovement.Instance.Teleport(World.DenDoor(den) + World.DenOut(den) * 1.3f, Helpers.YawOf(World.DenOut(den)));
                    HUD.Fade(.25f);
                    GameMenus.Toast("BACK TO THE HALLWAY", "This room is not yours", 3, iceColor);
                }
            }
            else
            {
                outT = 0;
            }
        }
    }
}
