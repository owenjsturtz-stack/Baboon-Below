using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Action = System.Action;

namespace BB
{
    /// <summary>The clearing in front of the temple, at night. The game begins here, far away from the castle hall.</summary>
    public static partial class World
    {
        public static readonly Vector3 YardAt = new Vector3(240, 0, 0);
        public static Transform YardRoot { get; private set; }
        /// <summary>The air of the clearing: cold, with a little mist.</summary>
        public static Biome YardAir { get; private set; }

        /// <summary>Where the game begins, and the sign that stands there. All places are counted from the middle of the clearing.</summary>
        public static readonly Vector3 YardSpawn = new Vector3(1.24f, 0, -2.55f);
        static readonly Vector3 signAt = new Vector3(1.99f, 0, -.86f);
        static readonly Quaternion signTurn = Quaternion.Euler(0, 211, 0);
        const float SignScale = .60f;
        public static readonly Vector3 YardFire = new Vector3(.26f, 0, -.16f);
        public static readonly Vector3[] YardBowls = { new Vector3(-4.7f, 1, TempleZ - 2.7f), new Vector3(4.7f, 1, TempleZ - 2.7f) };
        /// <summary>The baboon sits here on its log and looks at the fire.</summary>
        public static readonly Vector3 YardSeat = new Vector3(-.42f, .05f, .62f);
        /// <summary>The planks with the choices of the main menu, from the top to the bottom.</summary>
        public static readonly List<GameObject> YardPlanks = new List<GameObject>();
        public static Transform YardTitle { get; private set; }

        static readonly LitMeshBuilder grassMesh = new LitMeshBuilder();
        static readonly List<LightSource> yardLights = new List<LightSource>();
        static readonly Vector3 yardMoon = new Vector3(-.36f, .36f, .86f);

        const float TempleZ = 13;
        const float GateFloor = .6f;

        /// <summary>Behind the trees or inside of the temple nobody should ever be.</summary>
        static bool OutOfYard(Vector3 point)
        {
            var place = point - YardAt;
            return place.x < -6.4f || place.x > 7.6f || place.z < -5 || place.z > TempleZ + 3.6f || place.y < -1.5f || place.y > 9;
        }

        /// <summary>Somebody who climbed the steps and walks through the gate wants to go in.</summary>
        public static bool AtTempleGate(Vector3 point) => YardRoot && Mathf.Abs(point.x - YardAt.x) < 1.5f && point.z - YardAt.z > TempleZ + 2.1f;

        static Vector3 Yard(float x, float y, float z) => YardAt + new Vector3(x, y, z);

        /// <summary>Builds the clearing in small steps, so the picture does not freeze in the headset.
        /// Has to be finished before the castle, because both use the same materials and lists.</summary>
        public static IEnumerator BuildYard()
        {
            DropYard();
            var air = Biome.All[0].Copy();
            air.fog = new Color(.060f, .088f, .165f);
            air.fogD = .017f;
            YardAir = biome = air;
            lava = false;
            Mats();
            HallMats();
            // the glass of the lanterns is warm, not green
            ruinM.SetColor(ShaderIds.Glow, new Color(1.6f, .98f, .50f));
            flames.Clear();
            yardLights.Clear();
            foreach (var mesh in new[] { wallMesh, floorMesh, propMesh, hallMesh, ruinMesh, campMesh, decorMesh, showMesh, grassMesh })
                mesh.Clear();
            YardRoot = new GameObject("front yard").transform;
            YardRoot.SetParent(GameManager.Instance.transform, false);
            YardRoot.position = YardAt;
            foreach (var part in new Action[] { YardGround, Temple, TempleSteps, YardTrees, YardFires, YardSign, YardSky })
            {
                part();
                yield return null;
            }

            LitMeshBuilder.sun = new Color(.17f, .28f, .35f);
            LitMeshBuilder.sunDir = yardMoon.normalized;
            Skin(YardRoot, wallMesh, YardAt);
            Skin(YardRoot, floorMesh, YardAt);
            foreach (var (name, mesh, material) in new[]
            {
                ("walls", wallMesh, wallM), ("stones", floorMesh, floorM), ("grass", grassMesh, YardGrass()), ("props", propMesh, propM),
                ("hall things", hallMesh, hallM), ("ruins", ruinMesh, ruinM), ("camp", campMesh, campM)
            })
            {
                AddMeshObject(YardRoot, name, mesh, material, yardLights, noOcc, YardAt);
                yield return null;
            }

            LitMeshBuilder.sun = Color.black;
            Flames(YardRoot, YardAt);
            flames.Clear();
            YardRoot.gameObject.SetActive(false);
        }

        /// <summary>The fires of the clearing also shine on hands and baboons.</summary>
        public static void LightYard() => Atmosphere.lights.AddRange(yardLights);

        public static void DropYard()
        {
            if (YardRoot)
                Helpers.Kill(YardRoot.gameObject);
            YardRoot = YardTitle = null;
            YardPlanks.Clear();
        }

        /// <summary>Grass at night is darker and less green.</summary>
        static Material YardGrass()
        {
            var material = Tile("grass", Color.black);
            material.SetColor(ShaderIds.Tint, new Color(.80f, .74f, .66f));
            return material;
        }

        static void YardGround()
        {
            const int Half = 26;
            int first = grassMesh.vertices.Count;
            int across = Half * 2 + 1;
            for (int z = -Half; z <= Half; z++)
            {
                for (int x = -Half; x <= Half; x++)
                {
                    // flat where you walk, uneven under the trees
                    float away = Mathf.Clamp01((new Vector2(x, z - 4).magnitude - 7) / 9);
                    float y = (Dice(x, z, 3) - .45f) * .7f * away - .02f;
                    grassMesh.AddVertex(Yard(x, y, z), Vector3.up, Vector3.right, new Vector2(x, z) / 2.4f, 0, Mathf.Lerp(1, .55f, away * Dice(x, z, 9)));
                }
            }

            for (int z = 0; z < Half * 2; z++)
            {
                for (int x = 0; x < Half * 2; x++)
                {
                    int k = first + z * across + x;
                    grassMesh.Quad(k, k + across, k + across + 1, k + 1);
                }
            }

            Helpers.NewBoxCollider(YardRoot, Vector3.down * .5f, new Vector3(60, 1, 60), GameConstants.World, "floor");
            // stepping stones from the fire to the steps
            for (int i = 0; i < 15; i++)
            {
                float z = -1.1f + i * .80f;
                float x = Mathf.Lerp(1.15f, 0, i / 11f) + Mathf.Sin(i * .9f) * .28f;
                float wide = Mathf.Lerp(.42f, .74f, Dice(i, 41));
                float deep = Mathf.Lerp(.26f, .36f, Dice(i, 42));
                YardSlab(x - wide + (Dice(i, 43) - .5f) * .5f, z - deep, wide * 2, deep * 2, .035f + .03f * Dice(i, 44), 300 + i, .8f);
            }
        }

        /// <summary>One flat stone with its top at a height.</summary>
        static void YardSlab(float x, float z, float width, float depth, float y, int number, float moss) =>
            Stone(floorMesh, Yard(x, y, z), Yard(x + width, y, z), Yard(x + width, y, z + depth), Yard(x, y, z + depth), Vector3.up, .25f, number, moss, point => 1, .7f);

        /// <summary>Three steps of stone walls, one behind the other, with the gate and the head of the king.</summary>
        static void Temple()
        {
            void Front(float x0, float x1, float z, float y0, float y1) =>
                Wall(wallMesh, Yard(x0, 0, z), Yard(x1, 0, z), Vector3.back, y0, y1, 1, false);

            Front(-10.5f, -1.5f, TempleZ, 0, 5);
            Front(1.5f, 10.5f, TempleZ, 0, 5);
            Front(-1.5f, 1.5f, TempleZ, GateFloor + 3.1f, 5);
            Front(-6.6f, 6.6f, TempleZ + 1.7f, 4.6f, 8.6f);
            Front(-3.9f, 3.9f, TempleZ + 3.2f, 8.2f, 11.6f);
            for (int s = -1; s <= 1; s += 2)
            {
                var side = Vector3.right * s;
                Wall(wallMesh, Yard(s * 10.5f, 0, TempleZ), Yard(s * 10.5f, 0, TempleZ + 5), side, 0, 5, 1, false);
                Wall(wallMesh, Yard(s * 6.6f, 0, TempleZ + 1.7f), Yard(s * 6.6f, 0, TempleZ + 6), side, 4.6f, 8.6f, 1, false);
                Wall(wallMesh, Yard(s * 3.9f, 0, TempleZ + 3.2f), Yard(s * 3.9f, 0, TempleZ + 7), side, 8.2f, 11.6f, 1, false);
                // the way in
                Wall(wallMesh, Yard(s * 1.42f, 0, TempleZ), Yard(s * 1.42f, 0, TempleZ + 3.6f), -side, GateFloor, GateFloor + 3.2f, .5f, false);
                Torch(yardLights, Yard(s * 1.38f, GateFloor + 1.75f, TempleZ + 1.9f), -side, .9f);
                Helpers.NewBoxCollider(YardRoot, new Vector3(s * 6f, 3, TempleZ + 2), new Vector3(9, 6, 4), GameConstants.World, "wall");
            }

            Battlements(Yard(-10.5f, 0, TempleZ), Yard(-6.7f, 0, TempleZ), Vector3.back, 5);
            Battlements(Yard(6.7f, 0, TempleZ), Yard(10.5f, 0, TempleZ), Vector3.back, 5);
            Battlements(Yard(-6.6f, 0, TempleZ + 1.7f), Yard(-3.9f, 0, TempleZ + 1.7f), Vector3.back, 8.6f);
            Battlements(Yard(3.9f, 0, TempleZ + 1.7f), Yard(6.6f, 0, TempleZ + 1.7f), Vector3.back, 8.6f);
            Battlements(Yard(-3.9f, 0, TempleZ + 3.2f), Yard(3.9f, 0, TempleZ + 3.2f), Vector3.back, 11.6f);
            StoneArch(Yard(0, GateFloor, TempleZ), Vector3.back);
            for (int i = 0; i < 4; i++)
                YardSlab(-1.5f, TempleZ - .1f + i * .95f, 3, .94f, GateFloor, 500 + i, .4f);
            var down = GateFloor + 3.15f;
            Stone(wallMesh, Yard(-1.6f, down, TempleZ), Yard(1.6f, down, TempleZ), Yard(1.6f, down, TempleZ + 3.7f), Yard(-1.6f, down, TempleZ + 3.7f), Vector3.down, .2f, 77, .2f,
                point => .6f);
            var door = new GameObject("door").transform;
            door.SetParent(YardRoot, false);
            door.localPosition = new Vector3(0, GateFloor, TempleZ + 3.3f);
            for (int i = 0; i < 2; i++)
                PieceIn(door, "door_leaf", Vector3.right * (i == 0 ? -DoorWidth : DoorWidth), Quaternion.Euler(0, i == 0 ? 180 : 0, 0), Vector3.one, yardLights);
            Helpers.NewBoxCollider(YardRoot, new Vector3(0, 2, TempleZ + 3.5f), new Vector3(3.2f, 4, .3f), GameConstants.World, "door");
            campMesh.Add("temple_head", Yard(0, 4.95f, TempleZ + .5f), Quaternion.LookRotation(Vector3.back), 1.06f, .9f);
            for (int s = -1; s <= 1; s += 2)
            {
                propMesh.Add("vine", Yard(s * 3.1f, 4.9f, TempleZ - .08f), Quaternion.LookRotation(Vector3.back), 1.4f, 1);
                propMesh.Add("vine", Yard(s * 5.6f, 4.9f, TempleZ - .08f), Quaternion.LookRotation(Vector3.back), 1.1f, 1);
                propMesh.Add("vine", Yard(s * 4.7f, 8.5f, TempleZ + 1.62f), Quaternion.LookRotation(Vector3.back), 1.2f, 1);
                propMesh.Add("banner", Yard(s * 7.9f, 3.9f, TempleZ - .08f), Quaternion.LookRotation(Vector3.back), 1.3f, 1);
            }
        }

        /// <summary>Three long steps up to the gate.</summary>
        static void TempleSteps()
        {
            for (int i = 0; i < 3; i++)
            {
                float half = 3.9f - i * .45f;
                float z = TempleZ - 1.95f + i * .62f;
                float top = (i + 1) * GateFloor / 3;
                int count = 6 - i;
                float wide = half * 2 / count;
                for (int k = 0; k < count; k++)
                {
                    float x = -half + k * wide;
                    int number = 700 + i * 20 + k;
                    Stone(floorMesh, Yard(x + .01f, top - .2f, z), Yard(x + wide - .01f, top - .2f, z), Yard(x + wide - .01f, top, z), Yard(x + .01f, top, z), Vector3.back, .3f, number, .8f,
                        point => .9f, .6f);
                    YardSlab(x + .01f, z, wide - .02f, i == 2 ? .72f : .70f, top, number + 200, .7f);
                }

                float deep = TempleZ - z;
                Helpers.NewBoxCollider(YardRoot, new Vector3(0, top - .5f, z + deep * .5f), new Vector3(half * 2, 1, deep), GameConstants.World, "step");
            }

            Helpers.NewBoxCollider(YardRoot, new Vector3(0, GateFloor - .5f, TempleZ + 1.8f), new Vector3(3, 1, 3.8f), GameConstants.World, "floor");
        }

        static void YardTrees()
        {
            var trees = new[]
            {
                new Vector3(-4.7f, 0, 4.9f), new Vector3(7.0f, 0, 4.3f), new Vector3(-8.6f, 0, 8.6f), new Vector3(10.4f, 0, 9.4f), new Vector3(-6.9f, 0, -1.2f),
                new Vector3(8.2f, 0, -1.4f), new Vector3(-3.2f, 0, -7.2f), new Vector3(4.6f, 0, -7.6f), new Vector3(-11.4f, 0, 3.4f), new Vector3(12.2f, 0, 3.0f)
            };
            for (int i = 0; i < trees.Length; i++)
            {
                float big = Mathf.Lerp(.95f, 1.25f, Dice(i, 11));
                var foot = YardAt + trees[i];
                campMesh.Add("tree_big", foot, Quaternion.Euler(0, Dice(i, 12) * 360, 0), new Vector3(big, big * 1.4f, big), .5f);
                for (int k = 0; k < 3; k++)
                {
                    var way = Quaternion.Euler(0, k * 120 + Dice(i, k, 13) * 80, 0);
                    campMesh.Add("tree_crown", foot + Vector3.up * (big * (11.8f + k * .9f)) + way * Vector3.forward * 1.5f, way, big * Mathf.Lerp(1.0f, 1.35f, Dice(i, k, 14)), .7f);
                }
            }

            // ferns and rocks where the clearing ends
            for (int i = 0; i < 26; i++)
            {
                float angle = i / 26f * 360 + Dice(i, 21) * 9;
                var place = new Vector3(.6f, 0, 4) + Quaternion.Euler(0, angle, 0) * Vector3.forward * Mathf.Lerp(5.6f, 7.8f, Dice(i, 22));
                if (Mathf.Abs(place.x) < 4.4f && place.z > 8.4f || (place - YardSpawn).magnitude < 3.2f || (place - signAt).magnitude < 2.4f)
                    continue;
                var turn = Quaternion.Euler(0, Dice(i, 23) * 360, 0);
                if (i % 5 == 2)
                    ruinMesh.Add("boulder", YardAt + place, turn, Mathf.Lerp(.9f, 1.7f, Dice(i, 24)));
                else
                    propMesh.Add("fern", YardAt + place, turn, Mathf.Lerp(1.3f, 2.5f, Dice(i, 25)));
            }
        }

        static void YardFires()
        {
            foreach (var bowl in YardBowls)
            {
                var foot = YardAt + bowl.WithY(0);
                campMesh.Add("stump_seat", foot, Quaternion.Euler(0, bowl.x * 11, 0), new Vector3(1.25f, 1.5f, 1.25f));
                hallMesh.Add("firebowl", foot + Vector3.up * .62f, Quaternion.Euler(0, bowl.x * 7, 0), .9f);
                flames.Add((foot + Vector3.up * 1.12f, .34f, 0, biome.torch));
                yardLights.Add(new LightSource(foot + Vector3.up * 1.6f, biome.torch * 1.25f, 11));
            }

            yardLights.Add(new LightSource(Yard(0, 4.6f, TempleZ - 3.6f), biome.torch * .75f, 7.5f));
            var fire = YardAt + YardFire;
            ruinMesh.Add("fire_ring", fire, Quaternion.Euler(0, 40, 0), .80f, 1);
            flames.Add((fire + Vector3.up * .28f, .24f, 0, biome.torch));
            yardLights.Add(new LightSource(fire + Vector3.up * .70f, biome.torch * 1.1f, 7.5f));
            campMesh.Add("log_bench", YardAt + new Vector3(YardSeat.x, 0, YardSeat.z), Quaternion.Euler(0, 139, 0), .80f);
            foreach (var (x, z, size) in new[] { (-2.9f, 9.2f, 2.1f), (-5.6f, 9.6f, 1.7f), (3.1f, 9.0f, 1.9f), (6.0f, 9.5f, 2.2f), (-2.6f, 2.6f, 1.5f), (4.9f, 1.8f, 1.6f) })
                propMesh.Add("fern", Yard(x, 0, z), Quaternion.Euler(0, x * 77, 0), size);
            // invisible walls keep you in the clearing
            foreach (var (place, size) in new[]
            {
                (new Vector3(-5.9f, 3, 5), new Vector3(.3f, 9, 22)), (new Vector3(7.0f, 3, 5), new Vector3(.3f, 9, 22)), (new Vector3(.6f, 3, -4.4f), new Vector3(14, 9, .3f))
            })
                Helpers.NewBoxCollider(YardRoot, place, size, GameConstants.Barrier, "edge of the clearing");
        }

        /// <summary>Two posts with the name of the game and four planks on ropes.</summary>
        static void YardSign()
        {
            var foot = YardAt + signAt;
            Vector3 At(float x, float y, float z) => foot + signTurn * (new Vector3(x, y, z) * SignScale);
            campMesh.Add("menu_post", foot, signTurn, SignScale, 1);
            var hook = At(1.36f, 2.12f, 0);
            ruinMesh.Add("chain_heavy", hook + Vector3.down * .25f, signTurn, new Vector3(.30f, .12f, .30f), 1);
            var lantern = hook + Vector3.down * .24f;
            ruinMesh.Add("lantern_old", lantern, signTurn, .80f, 1);
            Glow(yardLights, lantern + Vector3.down * .15f, biome.torch * .62f, 3.4f, .10f);
            // this small warm light in front of the sign makes its letters easy to read
            yardLights.Add(new LightSource(At(.25f, 1.9f, 1.5f), biome.torch * .55f, 2.6f));
            foreach (float s in new[] { -.93f, .93f })
                Helpers.NewBoxCollider(YardRoot, signAt + signTurn * new Vector3(s * SignScale, .74f, 0), new Vector3(.10f, 1.5f, .10f), GameConstants.World, "post").transform.localRotation = signTurn;
            for (int i = 0; i < 4; i++)
                YardPlanks.Add(Piece(YardRoot, "menu_plank", At(0, 1.60f - i * .315f, 0), signTurn * Quaternion.Euler(0, 0, (Dice(i, 91) - .5f) * 2.4f), Vector3.one * SignScale, yardLights));
            YardTitle = new GameObject("title").transform;
            YardTitle.SetParent(YardRoot, false);
            YardTitle.SetPositionAndRotation(At(0, 2.03f, .066f), signTurn * Quaternion.Euler(0, 180, 0));
        }

        static void YardSky()
        {
            var material = new Material(AssetLoader.Shader("Sky")) { name = "night" };
            material.SetColor("_Top", new Color(.030f, .054f, .150f));
            material.SetColor("_Mid", new Color(.066f, .106f, .245f));
            material.SetColor("_Low", new Color(.100f, .150f, .300f));
            material.SetVector("_Moon", yardMoon);
            material.SetTexture("_NoiseTex", AssetLoader.Texture("fx_noise"));
            var ball = Object.Instantiate(MeshShapes.Sphere);
            ball.bounds = new Bounds(Vector3.zero, Vector3.one * 200);
            var sky = Helpers.NewObject("night sky", YardRoot, ball, material);
            sky.transform.localScale = Vector3.one * 60;
        }
    }
}
