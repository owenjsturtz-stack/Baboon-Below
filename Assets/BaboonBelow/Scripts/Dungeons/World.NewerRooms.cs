using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Builds the special things of the newer room types.</summary>
    public static partial class World
    {
        // ---------- picking up pots, crates and barrels
        public static void AddLight(Room room, Vector3 point, Color color, float range)
        {
            room.lights.Add(new LightSource(point, color, range));
            if (currentRoom == room)
                Atmosphere.lights.Add(new LightSource(point, color, range));
        }

        /// <summary>Something loose close to a hand, or -1.</summary>
        public static int Loose(Vector3 point, float reach)
        {
            if (currentRoom == null)
                return -1;
            int b = -1;
            float bestDistance = reach;
            for (int i = 0; i < currentRoom.breakables.Count; i++)
            {
                var breakable = currentRoom.breakables[i];
                if (breakable.gone || breakable.kind == "crackwall")
                    continue;
                var center = breakable.position + Vector3.up * Mathf.Clamp(point.y - breakable.position.y, .05f, breakable.height);
                float distance = Mathf.Max(0, (center - point).Flat().magnitude - breakable.radius * 1.15f) + Mathf.Abs(center.y - point.y);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    b = i;
                }
            }

            return b;
        }

        public static string TakeLoose(int i)
        {
            var breakable = currentRoom.breakables[i];
            MultiplayerManager.ToHost(MultiplayerManager.Begin(GameEvent.Act).Byte(currentRoom.id).Byte(3).Byte(i));
            breakable.gone = true;
            breakable.transform.gameObject.SetActive(false);
            Physics.SyncTransforms();
            return breakable.kind;
        }

        public static void Taken(Room room, int i)
        {
            if (i >= room.breakables.Count)
                return;
            var breakable = room.breakables[i];
            breakable.gone = true;
            if (breakable.transform)
                breakable.transform.gameObject.SetActive(false);
        }

        // ---------- palace furniture
        static void PalaceWall(Room room, List<LightSource> lights, SeededRandom random, Vector3 w, Vector3 inn, Quaternion rotation,
            float k)
        {
            if (k < .14f)
            {
                hallMesh.Add("longbanner", w + inn * .10f + Vector3.up * 1.25f, rotation, new Vector3(.92f, .98f, 1), 1);
            }
            else if (k < .42f)
            {
                ruinMesh.Add("window_cold", w + inn * .05f + Vector3.up * 1.15f, rotation, 1.08f, 1);
                Glow(lights, w + inn * 1.1f + Vector3.up * 2.1f, new Color(.50f, .72f, 1.20f), 5.4f, 0);
            }
            else if (k < .50f)
            {
                hallMesh.Add("icespikes", w + inn * .55f, Quaternion.Euler(0, random.FloatBetween(0, 360), 0),
                    random.FloatBetween(.8f, 1.15f));
                Glow(lights, w + inn * .7f + Vector3.up * .6f, new Color(.45f, .85f, 1.3f), 3.6f, .16f);
            }
            else if (k < .74f)
            {
                hallMesh.Add("snowpile", w + inn * .45f, rotation * Quaternion.Euler(0, random.FloatBetween(-20, 20), 0),
                    random.FloatBetween(1, 1.35f));
            }
            else if (k < .84f)
            {
                hallMesh.Add("statue", w + inn * .52f, rotation, .92f);
            }
            else if (k < .90f)
            {
                hallMesh.Add("crossed", w + inn * .05f + Vector3.up * 2.2f, rotation, .9f, 1);
            }

            if (random.Chance(.45f))
                hallMesh.Add("icicles", w + inn * .30f + Vector3.up * 4.32f,
                    rotation * Quaternion.Euler(0, random.FloatBetween(-12, 12), 0), random.FloatBetween(.75f, 1.25f), 1);
        }

        /// <summary>A tower of two blocks with ivy, so you can climb up on every side.</summary>
        static void TowerBlock(Room room, Vector3 point)
        {
            Block(point);
            Block(point + Vector3.up * 1.2f);
            Helpers.NewBoxCollider(room.root, point - room.center + Vector3.up * 1.18f, new Vector3(1.88f, 2.36f, 1.88f),
                GameConstants.World, "tower");
            for (int direction = 0; direction < 4; direction++)
            {
                var offset = new Vector3(stepX[direction], 0, stepZ[direction]);
                AddIvy(room.root, point + offset * .985f + Vector3.up * .02f, Helpers.YawOf(offset), .92f, .77f);
            }
        }

        /// <summary>A small mirror picture for every room makes wet stone, ice and marble shine.</summary>
        static Material RoomFloor(Room room)
        {
            float wet = biome == Biome.All[0] ? .52f : biome == Biome.All[1] ? .0f : biome == Biome.All[2] ? .22f : .30f;
            float amt = biome == Biome.All[0] ? .55f : biome == Biome.All[1] ? .30f : biome == Biome.All[2] ? .34f : .80f;
            var middle = room.center + Vector3.up * .9f;
            var h = new Vector3(room.HalfWidth, 2.2f, room.HalfHeight);
            var material = new Material(floorM);
            return Shiny(material, middle, h, Mirror(middle, h, room.lights, 24), amt, wet);
        }
    }
}
