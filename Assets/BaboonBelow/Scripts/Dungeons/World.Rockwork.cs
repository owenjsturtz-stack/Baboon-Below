using UnityEngine;

namespace BB
{
    /// <summary>Natural rock: walls, roof and floor of a mine. Broken faces, no glow, no masonry.</summary>
    public static partial class World
    {
        const float RockOut = .30f;
        static Vector3[] rockGrid = new Vector3[512];

        /// <summary>How far the rock comes into the room at a place. The same for both walls of a corner.</summary>
        static float RockBulge(Vector3 point)
        {
            float big = Mathf.PerlinNoise(point.x * .55f + point.y * .48f + 13.7f, point.z * .55f - point.y * .31f + 41.2f);
            return Mathf.Lerp(-.04f, RockOut, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, .78f, big)));
        }

        /// <summary>One broken face of rock. Three corners, seen from the side of front.</summary>
        static void Shard(LitMeshBuilder mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 front, Vector3 right, float moss, float shade)
        {
            var normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-8f)
                return;
            bool turn = Vector3.Dot(normal, front) < 0;
            normal = normal.normalized * (turn ? -1 : 1);
            var up = Vector3.Cross(front, right);
            if (Mathf.Abs(front.y) < .5f ? up.y < 0 : up.z < 0)
                up = -up;
            float side = Vector3.Dot(Vector3.Cross(normal, right), up) < 0 ? -1 : 1;
            int number = Mathf.RoundToInt(a.x * 37) * 7 + Mathf.RoundToInt(a.y * 41) * 131 + Mathf.RoundToInt(a.z * 43) * 977
                + Mathf.RoundToInt(c.x * 29);
            float tone = 1 + (Dice(number, 3) - .5f) * 2 * biome.cut.tones;
            mesh.paint = new Color(tone, tone, tone);
            int first = mesh.vertices.Count;
            for (int i = 0; i < 3; i++)
            {
                var point = i == 0 ? a : i == 1 ? b : c;
                float grown = Mathf.Clamp01((Noise(point.x + point.y * .7f, point.z) - .48f) * 1.5f * moss + Mathf.Max(0, normal.y - .25f) * .5f * moss);
                mesh.AddVertex(point, normal, right, new Vector2(Vector3.Dot(point, right), Vector3.Dot(point, up)) / biome.cut.picture, grown,
                    shade * Mathf.Lerp(.62f, 1, Mathf.Clamp01(point.y / .9f)));
                mesh.tangents[mesh.tangents.Count - 1] = new Vector4(right.x, right.y, right.z, side);
            }

            mesh.paint = Color.white;
            mesh.indices.Add(first);
            mesh.indices.Add(first + (turn ? 2 : 1));
            mesh.indices.Add(first + (turn ? 1 : 2));
        }

        /// <summary>A rock face from the floor to the roof. It stays flat at a door, and both walls meet in a corner.</summary>
        static void RockWall(LitMeshBuilder mesh, Vector3 start, Vector3 end, Vector3 inn, float y0, float y1, float moss, float e0, float e1)
        {
            var along = (end - start).normalized;
            float length = (end - start).magnitude;
            if (length < .03f)
                return;
            int columns = Mathf.Max(1, Mathf.RoundToInt(length / .82f));
            int rows = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / .74f));
            int count = (columns + 1) * (rows + 1);
            if (rockGrid.Length < count)
                rockGrid = new Vector3[count * 2];
            for (int j = 0; j <= rows; j++)
            {
                for (int i = 0; i <= columns; i++)
                {
                    bool rim = i == 0 || i == columns;
                    var point = start + along * (length * i / columns);
                    point.y = Mathf.Lerp(y0, y1, j / (float)rows);
                    int place = PlaceNumber(point) + j * 31;
                    if (!rim)
                        point += along * ((Dice(place, 1) - .5f) * .42f);
                    if (j > 0 && j < rows)
                        point.y += (Dice(place, 2) - .5f) * .34f;
                    float bulge = RockBulge(point) + (rim ? 0 : (Dice(place, 3) - .35f) * .30f);
                    float e = i == 0 ? e0 : e1;
                    var away = inn;
                    if (rim)
                        away += e == 0 ? Vector3.zero : along * ((i == 0 ? 1 : -1) * (e < 0 ? 1 : -1));
                    // the foot of the wall always stands on the floor and goes a little into it, so that no slit stays open
                    if (j == 0 && y0 <= 0)
                    {
                        bulge = Mathf.Max(bulge, .03f);
                        point.y -= .08f;
                    }

                    if (rim && e == 0)
                        bulge = 0;
                    if (j == 0 && y0 > 0)
                        bulge *= .4f;
                    rockGrid[j * (columns + 1) + i] = point + away * bulge;
                }
            }

            float dark = y1 > 3.3f ? y1 - 1.4f : 3;
            for (int j = 0; j < rows; j++)
            {
                for (int i = 0; i < columns; i++)
                {
                    var a = rockGrid[j * (columns + 1) + i];
                    var b = rockGrid[j * (columns + 1) + i + 1];
                    var c = rockGrid[(j + 1) * (columns + 1) + i + 1];
                    var d = rockGrid[(j + 1) * (columns + 1) + i];
                    float shade = Mathf.Lerp(1, .6f, Mathf.Clamp01((c.y - dark) / 1.4f));
                    Facets(mesh, a, b, c, d, inn, along, moss, shade, PlaceNumber(a + c) + j);
                }
            }
        }

        static void Facets(LitMeshBuilder mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 front, Vector3 right, float moss, float shade,
            int number)
        {
            if (Dice(number, 7) < .5f)
            {
                Shard(mesh, a, b, c, front, right, moss, shade);
                Shard(mesh, a, c, d, front, right, moss, shade);
            }
            else
            {
                Shard(mesh, a, b, d, front, right, moss, shade);
                Shard(mesh, b, c, d, front, right, moss, shade);
            }
        }

        /// <summary>A rocky floor or roof over all tiles that a room has open, in steps of one meter.</summary>
        static void RockLayer(Room room, bool floor)
        {
            var corner = room.center + new Vector3(-room.HalfWidth, 0, -room.HalfHeight);
            bool Open(int x, int z)
            {
                char letter = room.map[x, room.height - 1 - z];
                return letter != 'W' && (!floor || letter != 'X' && !Deep(letter));
            }

            Vector3 At(int x, int z)
            {
                var point = corner + new Vector3(x, 0, z);
                // the rim of the floor stays where it is, so that no gap opens at walls and pits
                bool inside = (x & 1) == 1 && (z & 1) == 1;
                int place = PlaceNumber(point) + (floor ? 3 : 8);
                if (inside)
                    point += new Vector3(Dice(place, 1) - .5f, 0, Dice(place, 2) - .5f) * .5f;
                if (floor)
                {
                    point.y = -.004f - Dice(place, 4) * .045f;
                    return point;
                }

                point.y = RoofY(room, point) - .03f - RockBulge(point) * (x == 0 || z == 0 || x == room.width * 2 || z == room.height * 2 ? 0 : 1.3f) - Dice(place, 5) * .22f;
                return point;
            }

            RockCells(room.width, room.height, Open, At, floor ? floorMesh : wallMesh, floor, point => floor ? CornerShade(room, point) : .78f);
        }

        /// <summary>Floor and roof of a straight piece of corridor.</summary>
        static void RockSlab(LitMeshBuilder mesh, Vector3 corner, float width, float depth, bool floor, System.Func<Vector3, float> shade)
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt(width));
            int nz = Mathf.Max(1, Mathf.RoundToInt(depth));
            Vector3 At(int x, int z)
            {
                var point = corner + new Vector3(width * x / nx, 0, depth * z / nz);
                bool rim = x == 0 || z == 0 || x == nx || z == nz;
                point.y += floor ? -.004f - Dice(PlaceNumber(point), 4) * .045f : rim ? 0 : -RockBulge(point);
                return point;
            }

            for (int x = 0; x < nx; x++)
            {
                for (int z = 0; z < nz; z++)
                    RockCell(mesh, At(x, z), At(x + 1, z), At(x + 1, z + 1), At(x, z + 1), floor, shade);
            }
        }

        static void RockCells(int width, int height, System.Func<int, int, bool> open, System.Func<int, int, Vector3> at, LitMeshBuilder mesh, bool floor,
            System.Func<Vector3, float> shade)
        {
            for (int x = 0; x < width * 2; x++)
            {
                for (int z = 0; z < height * 2; z++)
                {
                    if (open(x / 2, z / 2))
                        RockCell(mesh, at(x, z), at(x + 1, z), at(x + 1, z + 1), at(x, z + 1), floor, shade);
                }
            }
        }

        static void RockCell(LitMeshBuilder mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool floor, System.Func<Vector3, float> shade) =>
            Facets(mesh, a, b, c, d, floor ? Vector3.up : Vector3.down, Vector3.right, floor ? .8f : .3f, shade((a + c) * .5f), PlaceNumber(a + c));

        /// <summary>A lump of rock with a flat top to climb on.</summary>
        static void RockBlock(Vector3 foot, float tall)
        {
            const int around = 12;
            float top = 1.2f * tall;
            int number = PlaceNumber(foot) + Mathf.RoundToInt(foot.y * 7);
            Vector3 At(int i, int j)
            {
                i %= around;
                // the corners of a square with cut edges: three steps on every side
                float side = i % 3 / 3f * 2 - 1;
                var front = new Vector3(stepX[i / 3], 0, stepZ[i / 3]);
                var right = Vector3.Cross(Vector3.up, front);
                float half = .99f - (j == 1 ? Dice(number, i, 2) * .05f : j == 0 ? Dice(number, i, 3) * .10f : .02f);
                if (i % 3 == 0)
                    half *= .93f;
                return foot + (front + right * side) * half + Vector3.up * (j == 0 ? 0 : j == 1 ? top * Mathf.Lerp(.42f, .66f, Dice(number, i, 4)) : top);
            }

            for (int i = 0; i < around; i++)
            {
                var front = (At(i, 0) + At(i + 1, 0) - foot * 2).Flat().normalized;
                var right = Vector3.Cross(Vector3.up, front);
                for (int j = 0; j < 2; j++)
                    Facets(wallMesh, At(i, j), At(i + 1, j), At(i + 1, j + 1), At(i, j + 1), front, right, .6f, j == 0 ? .8f : 1, number + i * 5 + j);
                Shard(wallMesh, foot + Vector3.up * top, At(i, 2), At(i + 1, 2), Vector3.up, Vector3.right, .6f, 1);
            }
        }

        /// <summary>A pillar that the miners left standing.</summary>
        static void RockPillar(LitMeshBuilder mesh, Vector3 foot, float radius, float height)
        {
            const int sides = 7;
            int rows = Mathf.Max(3, Mathf.RoundToInt(height / .8f));
            int number = PlaceNumber(foot);
            Vector3 At(int i, int j)
            {
                i %= sides;
                float angle = (i + (Dice(number, i, j) - .5f) * .5f) / sides * Mathf.PI * 2;
                float t = j / (float)rows;
                float wide = radius * (1 + .55f * Mathf.Pow(Mathf.Abs(t - .5f) * 2, 2.5f)) * Mathf.Lerp(.86f, 1.12f, Dice(number, i + 20, j));
                return foot + new Vector3(Mathf.Cos(angle) * wide, height * t + (j > 0 && j < rows ? (Dice(number, i + 40, j) - .5f) * .25f : 0),
                    Mathf.Sin(angle) * wide);
            }

            for (int j = 0; j < rows; j++)
            {
                for (int i = 0; i < sides; i++)
                {
                    var a = At(i, j);
                    var c = At(i + 1, j + 1);
                    var front = ((a + c) * .5f - foot).Flat().normalized;
                    Facets(mesh, a, At(i + 1, j), c, At(i, j + 1), front, Vector3.Cross(Vector3.up, front), .8f, Mathf.Lerp(1, .6f, (float)j / rows), number + i * 7 + j);
                }
            }
        }
    }
}
