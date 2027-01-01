using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>One room of the dungeon: its plan, walking grid and everything built inside it.</summary>
    public sealed class Room
    {
        public int id, width, height, seed, depth;
        public Vector2Int cell;
        public Vector3 center;
        public RoomType type;
        public RewardType reward;
        public RoomState state;
        public bool seen;
        public bool lockable = true;
        public bool taken;
        public readonly int[] link = { -1, -1, -1, -1 };
        public char[, ] map;
        public Transform root;
        public readonly List<LightSource> lights = new List<LightSource>();
        public readonly List<Breakable> breakables = new List<Breakable>();
        public readonly List<Trap> traps = new List<Trap>();
        public readonly List<Corridor> links = new List<Corridor>();
        public readonly List<Vector3> spots = new List<Vector3>();
        public readonly List<Vector3> holes = new List<Vector3>();
        public byte[] walkable;
        public int navWidth, navHeight;
        public float enterAt, clearAt;
        public Vector3 altar, exit;
        public GameObject plug;
        public Collider plugCol;
        public readonly List<Vector4> shadeSpots = new List<Vector4>();
        public readonly List<WallEdge> edges = new List<WallEdge>();
        /// <summary>What the room looks like (Themes.cs) and how high its walls are.</summary>
        public int theme;
        public float ceilingHeight = GameConstants.WallH;
        public float vault = 1.1f;
        public float[, ] wallDistance;
        /// <summary>How big a room has to be (0 small to 3 huge, -1 any), and how many of its tiles are not stone.</summary>
        public int size = -1;
        public int open;
        /// <summary>Whether a tile is solid stone. Everything outside of the room is.</summary>
        public bool Stone(int x, int z) => x < 0 || z < 0 || x >= width || z >= height || map[x, z] == 'W';
        /// <summary>The letter of the tile under a point.</summary>
        public char Tile(Vector3 point)
        {
            int floorToInt = Mathf.FloorToInt((point.x - center.x) * .5f + width * .5f);
            int z = height - 1 - Mathf.FloorToInt((point.z - center.z) * .5f + height * .5f);
            return Stone(floorToInt, z) ? 'W' : map[floorToInt, z];
        }

        /// <summary>How far a point is from the next stone, up to 2 meters.</summary>
        public float ToWall(Vector3 point)
        {
            float a = (point.x - center.x) * .5f + width * .5f;
            float b = height * .5f - (point.z - center.z) * .5f;
            float distance = 4;
            int floorToInt = Mathf.FloorToInt(a);
            int z = Mathf.FloorToInt(b);
            if (Stone(floorToInt, z))
                return 0;
            a = (a - floorToInt) * 2;
            b = (b - z) * 2;
            for (int i = -1; i <= 1; i++)
            {
                for (int j = -1; j <= 1; j++)
                {
                    if (Stone(floorToInt + i, z + j))
                    {
                        float u = i < 0 ? a : i > 0 ? 2 - a : 0;
                        float v = j < 0 ? b : j > 0 ? 2 - b : 0;
                        distance = Mathf.Min(distance, u * u + v * v);
                    }
                }
            }

            return Mathf.Sqrt(distance);
        }

        public float HalfWidth => width * GameConstants.Tile * .5f;
        public float HalfHeight => height * GameConstants.Tile * .5f;
        public bool Fight => type == RoomType.Combat || type == RoomType.Elite || type == RoomType.Boss || type == RoomType.Captive;

        public bool Contains(Vector3 point, float inset) => Mathf.Abs(point.x - center.x) < HalfWidth - inset
            && Mathf.Abs(point.z - center.z) < HalfHeight - inset;
        public Vector3 TilePos(int x, int z) => center + new Vector3((x - (width - 1) * .5f) * GameConstants.Tile, 0,
            ((height - 1) * .5f - z) * GameConstants.Tile);
        // walking grid: 0 free, 1 solid, 2 raised block, 3 pit
        public int Cell(Vector3 point)
        {
            int floorToInt = Mathf.FloorToInt(point.x - center.x + HalfWidth);
            int z = Mathf.FloorToInt(point.z - center.z + HalfHeight);
            return floorToInt < 0 || z < 0 || floorToInt >= navWidth || z >= navHeight ? -1 : z * navWidth + floorToInt;
        }

        public Vector3 CellPos(int i) => center + new Vector3(i % navWidth + .5f - HalfWidth, 0, i / navWidth + .5f - HalfHeight);
        public int WalkCode(Vector3 point)
        {
            int cell = Cell(point);
            return cell < 0 ? 1 : walkable[cell];
        }
    }
}
