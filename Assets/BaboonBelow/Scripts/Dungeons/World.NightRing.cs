using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>The ring of Old Mossjaw: a ruin that lost its roof, under the night sky. All other bosses get a high hall.</summary>
    public static partial class World
    {
        const float BossHall = 7.4f;
        static readonly Vector3 moonDirection = new Vector3(-.42f, .62f, .66f);
        static Material nightDome;

        static bool OpenToSky(Room room) => room.type == RoomType.Boss && biome == Biome.All[0];

        /// <summary>Giants need space above their heads.</summary>
        static float BossWalls => biome == Biome.All[0] ? GameConstants.WallH : BossHall;

        /// <summary>The direction of the moon, for everybody who stands in the ring.</summary>
        public static Vector3 MoonDirection => MainMenu.IsOpen ? yardMoon.normalized : moonDirection;

        /// <summary>The light of the moon on players and monsters. Black in a room with a roof.</summary>
        public static Color Moonlight => MainMenu.IsOpen || currentRoom != null && OpenToSky(currentRoom) ? new Color(.42f, .66f, .74f) : Color.black;

        /// <summary>The broken teeth on top of a castle wall.</summary>
        static void Battlements(Vector3 start, Vector3 end, Vector3 inn, float y)
        {
            float length = (end - start).magnitude;
            var along = (end - start) / length;
            int count = Mathf.Max(1, Mathf.RoundToInt(length / 1.85f));
            float step = length / count;
            for (int i = 0; i < count; i++)
            {
                int number = PlaceNumber(start + along * (i * step)) + 900;
                float luck = Dice(number, 1);
                if (luck < .16f)
                    continue;
                // some teeth lost their upper stone
                int rows = luck < .42f ? 1 : 2;
                float wide = step * Mathf.Lerp(.54f, .64f, Dice(number, 2));
                float left = (step - wide) * .5f;
                float low = y - .01f;
                for (int r = 0; r < rows; r++)
                {
                    float high = low + Mathf.Lerp(.42f, .56f, Dice(number, r, 3));
                    float shift = r == 1 ? (Dice(number, 5) - .5f) * .12f : 0;
                    var a = start + along * (i * step + left + shift);
                    var b = a + along * wide;
                    Stone(wallMesh, a.WithY(low), b.WithY(low), b.WithY(high - .012f), a.WithY(high - .012f), inn, .55f, number + r, .9f, point => 1, .5f);
                    low = high;
                }
            }
        }

        /// <summary>Four big wheels with candles hang under the roof of a high hall.</summary>
        static void HallLights(Room room)
        {
            const float high = 4.5f;
            const float big = 1.55f;
            for (int i = 0; i < 4; i++)
            {
                var place = room.center + new Vector3((i % 2 * 2 - 1) * room.HalfWidth * .46f, high, (i / 2 * 2 - 1) * room.HalfHeight * .46f);
                var turn = Quaternion.Euler(0, Dice(room.seed, i, 31) * 60, 0);
                campMesh.Add("wheel_light", place, turn, big, 1);
                var hook = place + Vector3.up * (.93f * big);
                ruinMesh.Add("chain_heavy", hook, turn, new Vector3(.8f, (RoofY(room, place) - hook.y) / 2f, .8f), 1);
                for (int k = 0; k < 6; k++)
                {
                    var flame = turn * Quaternion.Euler(0, k * 60 + 30, 0) * Vector3.right * .70f + Vector3.up * .27f;
                    flames.Add((place + flame * big, .075f * big, 0, biome.torch));
                }

                room.lights.Add(new LightSource(place + Vector3.up * .5f, biome.torch * .95f, 10.5f));
            }
        }

        /// <summary>Moonlight, a sky with stars, and fallen stones along the walls.</summary>
        static void NightRing(Room room)
        {
            var moon = new Color(.30f, .52f, .62f);
            float x = room.HalfWidth * .5f;
            float z = room.HalfHeight * .5f;
            foreach (var place in new[] { new Vector3(-x, 6.4f, -z), new Vector3(x, 6.4f, -z), new Vector3(-x, 6.4f, z), new Vector3(x, 6.4f, z) })
                room.lights.Add(new LightSource(room.center + place, moon * .9f, 12));
            if (!nightDome)
            {
                nightDome = new Material(AssetLoader.Shader("Sky")) { name = "night" };
                nightDome.SetColor("_Top", new Color(.012f, .024f, .060f));
                nightDome.SetColor("_Mid", new Color(.030f, .062f, .115f));
                nightDome.SetColor("_Low", new Color(.060f, .115f, .150f));
                nightDome.SetVector("_Moon", moonDirection);
                nightDome.SetTexture("_NoiseTex", AssetLoader.Texture("fx_noise"));
            }

            var ball = Object.Instantiate(MeshShapes.Sphere);
            ball.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
            var sky = Helpers.NewObject("night sky", room.root, ball, nightDome);
            sky.transform.position = Vector3.zero;
            sky.transform.localScale = Vector3.one * 60;
            var random = new SeededRandom(room.seed + 8123);
            foreach (var edge in room.edges)
            {
                if (edge.near || edge.door || !random.Chance(.42f))
                    continue;
                var foot = edge.foot + edge.inward * random.FloatBetween(.55f, .95f);
                var turn = Quaternion.Euler(0, random.FloatBetween(0, 360), 0);
                if (random.Chance(.45f))
                    ruinMesh.Add("boulder", foot, turn, random.FloatBetween(.8f, 1.2f));
                else
                    ruinMesh.Add("stones_loose", foot, turn, random.FloatBetween(1.3f, 2.0f));
                propMesh.Add("fern", foot + edge.inward * .35f + Vector3.Cross(Vector3.up, edge.inward) * .5f, turn, random.FloatBetween(1.0f, 1.6f));
            }
        }
    }
}
