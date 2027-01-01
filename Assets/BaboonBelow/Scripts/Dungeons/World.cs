using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Builds and runs the dungeon.</summary>
    public static partial class World
    {
        public static readonly List<Room> rooms = new List<Room>();
        public static readonly List<Corridor> links = new List<Corridor>();
        public static Biome biome = Biome.All[0];
        public static bool lava, ready;
        public static Room currentRoom;
        static Transform root;
        static Material wallM, floorM, propM, lavaM, flameM;
        static readonly int[] stepX = { 0, 1, 0, -1 };
        static readonly int[] stepZ = { 1, 0, -1, 0 };
        public static readonly int[] IconOf = { 14, 0, 1, 2, 13, 5, 8, 9, 4, 15, 6, 14, 3, 14, 1, 15, 3, 11, 4, 3 };
        public static Color TypeCol(RoomType roomType) => roomType switch
        {
            RoomType.Combat => new Color(1, .95f, .85f),
            RoomType.Elite => new Color(1, .35f, .3f),
            RoomType.Treasure => new Color(1, .8f, .25f),
            RoomType.Shop => new Color(1, .9f, .4f),
            RoomType.Shrine => new Color(.6f, .9f, 1),
            RoomType.Cursed => new Color(.85f, .4f, 1),
            RoomType.Challenge => new Color(1, .6f, .2f),
            RoomType.Rest => new Color(.5f, 1, .5f),
            RoomType.Boss => new Color(1, .25f, .2f),
            RoomType.Exit => new Color(.5f, .85f, 1),
            RoomType.Climb => new Color(.6f, 1, .6f),
            RoomType.Arena => new Color(1, .45f, .35f),
            RoomType.Levers => new Color(.7f, .8f, 1),
            RoomType.Well => new Color(.45f, .8f, 1),
            RoomType.Smith => new Color(1, .7f, .35f),
            RoomType.Captive => new Color(1, .85f, .6f),
            RoomType.Idol => new Color(1, .82f, .35f),
            _ => Color.white
        };
        public static readonly string[] TypeName =
        {
            "Entrance", "Fight", "Elite Fight", "Treasure", "Uncle Bo's Shop", "Boon Shrine", "Cursed Totem", "Orb Rush", "Resting Spot",
            "Secret Stash", "BOSS", "Way Down", "Castle", "Climbing Tower", "The Arena", "Rune Levers", "Wishing Well", "The Smith",
            "Prisoner", "Golden Idol"
        };
        // ---------- planning
        static readonly bool Tall = false;
        static void Grid(Room room)
        {
            room.navWidth = room.width * 2;
            room.navHeight = room.height * 2;
            room.walkable = new byte[room.navWidth * room.navHeight];
            room.shadeSpots.Clear();
            room.holes.Clear();
            for (int x = 0; x < room.width; x++)
            {
                for (int z = 0; z < room.height; z++)
                {
                    char letter = room.map[x, z];
                    byte navOf = NavOf(letter);
                    var point = room.TilePos(x, z);
                    if (letter == '#')
                        room.shadeSpots.Add(new Vector4(point.x, point.z, .55f, 9));
                    else if (TopOf(letter) > 0)
                        room.shadeSpots.Add(new Vector4(point.x, point.z, 1.05f, TopOf(letter)));
                    if (navOf == 3)
                        room.holes.Add(point);
                    if (navOf == 0)
                        continue;
                    int cx = x * 2;
                    int cz = (room.height - 1 - z) * 2;
                    for (int a = 0; a < 2; a++)
                    {
                        for (int b = 0; b < 2; b++)
                            room.walkable[(cz + b) * room.navWidth + cx + a] = navOf;
                    }
                }
            }
        }

        // ---------- building
        static void Mats()
        {
            Material M(string first, bool lay)
            {
                var material = new Material(AssetLoader.Shader("World"));
                material.SetTexture(ShaderIds.Main, AssetLoader.Texture(first + "_a"));
                material.SetTexture(ShaderIds.Pack, AssetLoader.Texture(first + "_n"));
                material.SetTexture(ShaderIds.Lay, AssetLoader.Texture(biome.lay + "_a"));
                material.SetFloat(ShaderIds.LayAmt, lay ? biome.lay0 : 0);
                material.SetColor(ShaderIds.Glow, biome.glow);
                material.enableInstancing = false;
                return material;
            }

            wallM = M(biome.wall, true);
            floorM = M(biome.floor, true);
            propM = M("Props", false);
            AssetLoader.Detail(propM);
            propM.SetColor(ShaderIds.Glow, new Color(1.5f, 1.4f, 1.3f));
            propM.SetFloat(ShaderIds.Facet, 1);
            propM.SetColor(ShaderIds.Tint, biome.props);
            ruinM = M("Ruins", false);
            AssetLoader.Detail(ruinM);
            ruinM.SetColor(ShaderIds.Glow, new Color(1.9f, 1.75f, 1.6f));
            ruinM.SetColor(ShaderIds.Tint, biome.props);
            AssetLoader.Char("Ruins").SetColor(ShaderIds.Mul, biome.props);
            campM = M("Camp", false);
            showM = M("Items", false);
            showM.SetColor(ShaderIds.Glow, new Color(1.5f, 1.4f, 1.3f));
            showM.SetFloat(ShaderIds.Facet, 1);
            hatM = M("Gear", false);
            AssetLoader.Detail(campM);
            campM.SetColor(ShaderIds.Glow, new Color(1.9f, 1.75f, 1.6f));
            campM.SetColor(ShaderIds.Tint, biome.props);
            AssetLoader.Char("Camp").SetColor(ShaderIds.Mul, biome.props);
            if (AssetLoader.HasTex("Decor_a"))
            {
                decorM = M("Decor", false);
                AssetLoader.Detail(decorM);
                decorM.SetColor(ShaderIds.Glow, new Color(1.5f, 1.4f, 1.3f));
                decorM.SetFloat(ShaderIds.Facet, 1);
                decorM.SetColor(ShaderIds.Tint, biome.props);
            }

            AssetLoader.Char("Props").SetColor(ShaderIds.Mul, biome.props);
            if (!lavaM)
            {
                lavaM = new Material(AssetLoader.Shader("Lava"));
                lavaM.SetTexture(ShaderIds.Main, AssetLoader.Texture("lava_a"));
                lavaM.SetTexture(ShaderIds.Noise, AssetLoader.Texture("fx_noise"));
            }

            if (!flameM)
                flameM = AssetLoader.Make("Flame");
            HallMats();
            hallM.SetColor(ShaderIds.Tint, biome.props);
        }

        public static void ClearAll()
        {
            ready = false;
            feel.Clear();
            if (root)
                Helpers.Kill(root.gameObject);
            root = null;
            rooms.Clear();
            links.Clear();
            clouds.Clear();
            geysers.Clear();
            fields.Clear();
            currentRoom = null;
            Atmosphere.Clear();
        }

        public static Transform NewRoot(string name)
        {
            ClearAll();
            root = new GameObject(name).transform;
            root.SetParent(GameManager.Instance.transform, false);
            return root;
        }

        public static IEnumerator Build(int seed, int floor)
        {
            NewRoot("Dungeon");
            int fi = floor % 6;
            biome = Biome.All[DungeonRun.Realm(floor)];
            lava = biome.hazard == "lava";
            Mats();
            Atmosphere.Use(biome);
            Plan(seed, floor);
            var mine = root;
            yield return null;
            if (!mine)
                yield break;
            foreach (var room in new List<Room>(rooms))
            {
                BuildRoom(room);
                yield return null;
                if (!mine)
                    yield break;
            }

            foreach (var corridor in new List<Corridor>(links))
            {
                BuildLink(corridor);
                yield return null;
                if (!mine)
                    yield break;
            }

            Physics.SyncTransforms();
            ready = true;
            Visible(rooms[0]);
        }

        static readonly LitMeshBuilder decorMesh2 = new LitMeshBuilder();
        static readonly Vector2[] bprof =
        {
            new Vector2(0, 1.0f), new Vector2(.11f, .995f), new Vector2(.17f, .945f), new Vector2(.60f, .94f), new Vector2(.93f, .945f),
            new Vector2(.98f, .995f), new Vector2(1.13f, .995f), new Vector2(1.2f, .93f)
        };
        static readonly LitMeshBuilder wallMesh = new LitMeshBuilder();
        static readonly LitMeshBuilder floorMesh = new LitMeshBuilder();
        static readonly LitMeshBuilder propMesh = new LitMeshBuilder();
        static readonly LitMeshBuilder decorMesh = new LitMeshBuilder();
        static Material decorM;
        static readonly List<(Vector3 p, float s, float kind, Color c)> flames = new List<(Vector3, float, float, Color)>();
        static readonly List<Vector4> noOcc = new List<Vector4>();
        static Material dark;
        static readonly Dictionary<int, Mesh> iconM = new Dictionary<int, Mesh>();
        static readonly Dictionary<Color, Material> iconC = new Dictionary<Color, Material>();
        static readonly List<FlowField> fields = new List<FlowField>();
        static readonly Queue<int> searchQueue = new Queue<int>();
        static float crackAt;
        static readonly List<DamageCloud> clouds = new List<DamageCloud>();
        static readonly List<Geyser> geysers = new List<Geyser>();
        static readonly Dictionary<int, float> foeCd = new Dictionary<int, float>();
        // ---------- each frame
        public static void Tick(float deltaTime)
        {
            if (!ready || rooms.Count == 0)
                return;
            var h = PlayerMovement.Instance.head;
            var room = Inside(h, 0);
            if (room != null && room != currentRoom)
                Visible(room);
            else if (room == null)
                VisCheck();
            Dangers(deltaTime);
            Doors(deltaTime);
            Fall();
            if (room != null && !room.seen && room.Contains(h, room.Fight ? 1.25f : .4f))
            {
                room.seen = true;
                DungeonRun.Entered(room);
            }
        }

        static float visAt;
    }
}
