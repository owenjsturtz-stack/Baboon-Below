using UnityEngine;

namespace BB
{
    /// <summary>
    /// The stonemason: walls, floors, arches and pillars out of single stones with worn edges. Every headset gets exactly the same stones,
    /// because each one is calculated from its place.
    /// </summary>
    public static partial class World
    {
        const float JointDepth = .075f;
        const float ThinnestRow = .16f;
        const float FootOut = .12f;
        const float LedgeOut = .13f;
        const float DeepStone = .2f;
        static readonly float[] rowEdges = new float[40];
        static StoneCut rowsFor;

        /// <summary>A number between 0 and 1 that is always the same for the same place.</summary>
        static float Dice(int a, int b, int c = 0)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + c * 2147483647);
                h = (h ^ h >> 13) * 1274126177;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        static int PlaceNumber(Vector3 point) => Mathf.RoundToInt(point.x * 10) * 7919 + Mathf.RoundToInt(point.z * 10) * 104729;

        /// <summary>The rows of stones run around the whole room at the same heights.</summary>
        static void PlanRows(StoneCut cut)
        {
            if (rowsFor == cut)
                return;
            rowsFor = cut;
            for (int i = 1; i < rowEdges.Length; i++)
                rowEdges[i] = rowEdges[i - 1] + Mathf.Lerp(cut.rowLow, cut.rowHigh, Dice(i, 77));
        }

        // ---------- one stone
        /// <summary>
        /// One stone. The four corners of its front go around: lower left, lower right, upper right, upper left. Its edges are worn round, and
        /// its sides go back to the joint.
        /// </summary>
        static void Stone(LitMeshBuilder mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 front, float back, int number, float moss,
            System.Func<Vector3, float> shade, float sideLight = .34f)
        {
            var cut = biome.cut;
            var right = (b - a + c - d).normalized;
            var up = Vector3.Cross(front, right);
            if (Vector3.Dot(up, d - a) < 0)
                up = -up;
            float width = Mathf.Min((b - a).magnitude, (c - d).magnitude);
            float height = Mathf.Min((d - a).magnitude, (c - b).magnitude);
            float edge = Mathf.Min(cut.edge, Mathf.Min(width, height) * .24f);
            var middle = (a + b + c + d) * .25f;
            float u0 = Dice(number, 1) * 7;
            float v0 = Dice(number, 2) * 7;
            var tangent = new Vector4(right.x, right.y, right.z, Vector3.Dot(Vector3.Cross(front, right), up) < 0 ? -1 : 1);
            float tone = 1 + (Dice(number, 3) - .5f) * 2 * cut.tones;
            float hue = (Dice(number, 4) - .5f) * 2 * cut.hues;
            mesh.paint = new Color(tone * (1 + hue), tone, tone * (1 - hue));
            int first = mesh.vertices.Count;
            bool sides = back > edge;
            bool deep = back > DeepStone;
            for (int ring = 0; ring < (sides && !deep ? 3 : 2); ring++)
            {
                for (int i = 0; i < 4; i++)
                {
                    var corner = i == 0 ? a : i == 1 ? b : i == 2 ? c : d;
                    float x = i == 1 || i == 2 ? 1 : -1;
                    float y = i >= 2 ? 1 : -1;
                    var point = corner;
                    if (ring == 0)
                        point += (right * -x + up * -y) * edge + front * ((Dice(number, 5 + i) - .5f) * cut.uneven * .6f);
                    else
                        point -= front * (ring == 1 ? edge * .9f : back);
                    var normal = ring == 0 ? front + (right * x + up * y) * .20f : front * (ring == 1 ? .55f : .1f) + (right * x + up * y) * .75f;
                    float u = Vector3.Dot(point - middle, right) / cut.picture + u0;
                    float v = (Vector3.Dot(point - middle, up) + (ring == 2 ? -y * back : 0)) / cut.picture + v0;
                    float grown = moss <= 0 ? 0 : Mathf.Clamp01((Noise(point.x + point.y * .7f, point.z) - .42f) * 1.7f * moss
                        + (ring > 0 ? .10f * moss : 0) + (ring > 0 && y > 0 ? .14f * moss : 0));
                    mesh.AddVertex(point, normal.normalized, right, new Vector2(u, v), grown, shade(point)
                        * (ring == 0 ? 1 : ring == 1 ? Mathf.Max(.58f, sideLight) : sideLight));
                    mesh.tangents[mesh.tangents.Count - 1] = tangent;
                }
            }

            mesh.paint = Color.white;
            bool turn = Vector3.Dot(Vector3.Cross(b - a, c - a), front) < 0;
            Face(mesh, first, first + 1, first + 2, first + 3, turn);
            for (int ring = 0; ring < (sides && !deep ? 2 : 1); ring++)
            {
                int inner = first + ring * 4;
                for (int i = 0; i < 4; i++)
                {
                    int next = (i + 1) % 4;
                    Face(mesh, inner + 4 + i, inner + 4 + next, inner + next, inner + i, turn);
                }
            }

            if (!deep)
                return;
            mesh.paint = new Color(tone * (1 + hue), tone, tone * (1 - hue));
            Side(mesh, a, b, -up, front, edge * .9f, back, u0, v0, moss, shade, sideLight, turn);
            Side(mesh, b, c, right, front, edge * .9f, back, u0, v0, moss, shade, sideLight, turn);
            Side(mesh, c, d, up, front, edge * .9f, back, u0, v0, moss, shade, sideLight, turn);
            Side(mesh, d, a, -right, front, edge * .9f, back, u0, v0, moss, shade, sideLight, turn);
            // and a back, because you can also walk around it
            int last = mesh.vertices.Count;
            for (int i = 0; i < 4; i++)
            {
                var point = (i == 0 ? a : i == 1 ? b : i == 2 ? c : d) - front * back;
                var flat = new Vector2(Vector3.Dot(point - middle, right), Vector3.Dot(point - middle, up)) / cut.picture;
                mesh.AddVertex(point, -front, right, flat + new Vector2(u0, v0), 0, shade(point) * .62f);
            }

            Face(mesh, last, last + 1, last + 2, last + 3, !turn);
            mesh.paint = Color.white;
        }

        /// <summary>One side of a deep stone. You can see it well, for example inside an arch, so it gets its own piece of the picture.</summary>
        static void Side(LitMeshBuilder mesh, Vector3 from, Vector3 to, Vector3 outside, Vector3 front, float near, float far, float u0, float v0,
            float moss, System.Func<Vector3, float> shade, float sideLight, bool turn)
        {
            float picture = biome.cut.picture;
            var along = (to - from).normalized;
            float length = (to - from).magnitude;
            var tangent = new Vector4(along.x, along.y, along.z, Vector3.Dot(Vector3.Cross(outside, along), front) > 0 ? -1 : 1);
            int first = mesh.vertices.Count;
            for (int i = 0; i < 4; i++)
            {
                float depth = i < 2 ? far : near;
                bool end = i is 1 or 2;
                var point = (end ? to : from) - front * depth;
                float grown = moss <= 0 ? 0 : Mathf.Clamp01((Noise(point.x + point.y * .7f, point.z) - .42f) * 1.7f * moss);
                mesh.AddVertex(point, outside, along, new Vector2((end ? length : 0) / picture + u0, depth / picture + v0), grown,
                    shade(point) * (i < 2 ? sideLight * .8f : Mathf.Max(.58f, sideLight)));
                mesh.tangents[mesh.tangents.Count - 1] = tangent;
            }

            Face(mesh, first, first + 1, first + 2, first + 3, turn);
        }

        static void Face(LitMeshBuilder mesh, int a, int b, int c, int d, bool turn)
        {
            if (turn)
                mesh.Quad(a, d, c, b);
            else
                mesh.Quad(a, b, c, d);
        }

        /// <summary>The dark bed behind the stones.</summary>
        static void Bed(LitMeshBuilder mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 front, float depth = JointDepth)
        {
            int first = mesh.vertices.Count;
            var right = (b - a).normalized;
            foreach (var point in new[] { a, b, c, d })
                mesh.AddVertex(point - front * depth, front, right, new Vector2(Vector3.Dot(point, right), point.y + point.z) / 2, .35f, .14f);
            Face(mesh, first, first + 1, first + 2, first + 3, Vector3.Dot(Vector3.Cross(b - a, c - a), front) < 0);
        }

        // ---------- walls
        /// <summary>A wall out of stones. The lowest row is a foot that sticks out a bit, and the highest one a ledge.</summary>
        static void StoneWall(LitMeshBuilder mesh, Vector3 start, Vector3 end, Vector3 inn, float y0, float y1, float moss, bool trim, float e0,
            float e1)
        {
            var cut = biome.cut;
            PlanRows(cut);
            var along = (end - start).normalized;
            float length = (end - start).magnitude;
            if (length < .03f)
                return;
            int wall = PlaceNumber((start + end) * .5f) + Mathf.RoundToInt(inn.x * 3 + inn.z * 5);
            float dark = y1 > 3.3f ? y1 - 1.4f : 3;
            float Shade(Vector3 point) => Mathf.Lerp(.60f, 1, Mathf.Clamp01(point.y / .9f))
                * Mathf.Lerp(1, .58f, Mathf.Clamp01((point.y - dark) / 1.4f));
            Vector3 At(float x, float y, float out_) => new Vector3(start.x, y, start.z) + along * x + inn * out_;
            // in a corner of the room the two beds cross each other, so that no light comes through between the stones
            float bedStart = e0 < 0 ? -JointDepth - .02f : 0;
            float bedEnd = length + (e1 < 0 ? JointDepth + .02f : 0);
            bool onFloor = y0 <= 0;
            float foot = onFloor ? y0 - .1f : y0;
            Bed(mesh, At(bedStart, foot, 0), At(bedEnd, foot, 0), At(bedEnd, y1, 0), At(bedStart, y1, 0), inn);
            // the stones stand a little behind the end of the floor: this closes the gap between them
            if (onFloor)
                Bed(mesh, At(bedStart, y0, .09f), At(bedEnd, y0, .09f), At(bedEnd, y0, -JointDepth), At(bedStart, y0, -JointDepth), Vector3.up, .04f);
            trim &= y0 == 0 && y1 > 3.3f;
            for (int k = 0; k + 1 < rowEdges.Length && rowEdges[k] < y1 - .01f; k++)
            {
                float low = Mathf.Max(rowEdges[k], y0);
                float high = Mathf.Min(rowEdges[k + 1], y1);
                if (high <= y0 + .01f)
                    continue;
                if (low > y0 && low - y0 < ThinnestRow)
                    low = y0;
                else if (low == y0 && high - y0 < ThinnestRow && high < y1)
                    continue;
                bool last = y1 - high < ThinnestRow;
                if (last)
                    high = y1;
                float stick = !trim ? 0 : low == 0 ? FootOut : last ? LedgeOut : 0;
                float from = e0 > 0 ? -stick : 0;
                float to = length + (e1 > 0 ? stick : 0);
                float x = from - Dice(wall, k, 11) * cut.lengthLow;
                for (int n = 0; x < to - .02f; n++)
                {
                    float next = x + Mathf.Lerp(cut.lengthLow, cut.lengthHigh, Dice(wall, k, n + 20)) * (stick > 0 ? 1.2f : 1);
                    if (to - next < cut.lengthLow * .55f)
                        next = to;
                    float a = Mathf.Max(x, from) + cut.joint * .5f;
                    float b = Mathf.Min(next, to) - cut.joint * .5f;
                    x = next;
                    if (b - a < .05f)
                        continue;
                    int number = wall + k * 977 + n * 13;
                    float out_ = stick + .016f - Dice(number, 9) * 2 * cut.uneven;
                    float j = cut.joint * .5f;
                    Stone(mesh, At(a, low + j, out_), At(b, low + j, out_), At(b, high - j, out_), At(a, high - j, out_), inn,
                        out_ + JointDepth, number, moss, Shade);
                }

                if (last)
                    break;
            }
        }

        // ---------- floors and roofs
        /// <summary>A surface somewhere in the room: meters along the rows and across them give a point.</summary>
        delegate Vector3 RowPoint(float along, float across);

        /// <summary>Calls back for every row of tiles that belong together, and turns the rows of some rooms.</summary>
        static void TileRows(Room room, System.Func<char, bool> take, System.Action<RowPoint, float, float, float, int> lay)
        {
            bool turned = Dice(room.id, 3, 1) < .5f;
            int rowsCount = turned ? room.width : room.height;
            int cells = turned ? room.height : room.width;
            var corner = room.center + new Vector3(-room.HalfWidth, 0, -room.HalfHeight);
            // the plan counts its rows from the back of the room, and this counts from the front
            bool Take(int cell, int row) => take(turned ? room.map[row, cells - 1 - cell] : room.map[cell, rowsCount - 1 - row]);
            Vector3 At(float along, float across) => corner + (turned ? new Vector3(across, 0, along) : new Vector3(along, 0, across));
            for (int row = 0; row < rowsCount; row++)
            {
                for (int cell = 0; cell < cells; cell++)
                {
                    if (!Take(cell, row))
                        continue;
                    int end = cell;
                    while (end + 1 < cells && Take(end + 1, row))
                        end++;
                    lay(At, cell * 2, (end + 1) * 2, row * 2, room.id * 31 + row);
                    cell = end;
                }
            }
        }

        /// <summary>A floor out of big worn slabs, everywhere where the room has normal ground.</summary>
        static void StoneFloor(Room room) => TileRows(room, letter => letter != 'W' && letter != 'X' && !Deep(letter),
            (at, from, to, side, number) => Slabs(floorMesh, at, from, to, side, 2, number, true, point => CornerShade(room, point)));

        /// <summary>The vault over a room: low at the walls, higher in the middle.</summary>
        static void StoneRoof(Room room) => TileRows(room, letter => letter != 'W', (at, from, to, side, number) => Slabs(wallMesh, (x, z) =>
        {
            var point = at(x, z);
            point.y = RoofY(room, point);
            return point;
        }, from, to, side, 2, number + 977, false, point => .72f));

        /// <summary>Rows of slabs next to each other, from one end to the other. Seen from above, or from below as a roof.</summary>
        static void Slabs(LitMeshBuilder mesh, RowPoint at, float from, float to, float side, float width, int number, bool floor,
            System.Func<Vector3, float> shade)
        {
            var cut = biome.cut;
            var front = floor ? Vector3.up : Vector3.down;
            int rows = Mathf.Max(1, Mathf.RoundToInt(width / 1.05f));
            float low = 0;
            // a vault is bent, so its bed follows in smaller steps and lies deeper
            float step = floor ? 2 : 1;
            for (float x = from; x < to - .01f; x += step)
            {
                float end = Mathf.Min(to, x + step);
                for (float z = 0; z < width - .01f; z += step)
                {
                    float far = Mathf.Min(width, z + step);
                    Bed(mesh, at(x, side + z), at(end, side + z), at(end, side + far), at(x, side + far), front, floor ? JointDepth : .17f);
                }
            }

            for (int r = 0; r < rows; r++)
            {
                float high = r + 1 == rows ? width : width * (r + 1) / rows + (Dice(number, r, 5) - .5f) * .36f;
                float x = from - Dice(number, r, 6) * cut.slabLow;
                for (int n = 0; x < to - .02f; n++)
                {
                    float next = x + Mathf.Lerp(cut.slabLow, cut.slabHigh, Dice(number, r, n + 30));
                    if (to - next < cut.slabLow * .6f)
                        next = to;
                    float a = Mathf.Max(x, from) + cut.joint * .7f;
                    float b = Mathf.Min(next, to) - cut.joint * .7f;
                    x = next;
                    if (b - a < .06f)
                        continue;
                    int slab = number * 131 + r * 37 + n * 7;
                    // never higher than the floor your hands and feet feel
                    var sunk = front * ((floor ? -.002f : 0) - Dice(slab, 9) * cut.uneven * .7f);
                    var back = front * JointDepth;
                    var p0 = at(a, side + low + cut.joint * .7f) + sunk;
                    var p1 = at(b, side + low + cut.joint * .7f) + sunk;
                    var p2 = at(b, side + high - cut.joint * .7f) + sunk;
                    var p3 = at(a, side + high - cut.joint * .7f) + sunk;
                    var way = floor ? front : Vector3.Cross(p1 - p0, p3 - p0).normalized;
                    Stone(mesh, p0, p1, p2, p3, way.y * front.y < 0 ? -way : way, back.magnitude, slab, floor ? 1 : .5f, shade);
                }

                low = high;
            }
        }

        // ---------- blocks to climb on
        /// <summary>A big block out of two rows of stones with a flat top that sticks out a bit, so that hands find an edge.</summary>
        static void StoneBlock(Vector3 foot, float tall)
        {
            const float Half = .935f;
            const float TopHalf = .995f;
            const float Corner = .033f;
            float body = tall > .7f ? .98f * tall : .36f;
            float top = 1.2f * tall;
            int number = PlaceNumber(foot) + Mathf.RoundToInt(foot.y * 7);
            float Shade(Vector3 point) => Mathf.Lerp(.58f, 1, Mathf.Clamp01((point.y - foot.y) / .6f));
            int rows = tall > .7f ? 2 : 1;
            for (int direction = 0; direction < 4; direction++)
            {
                var front = new Vector3(stepX[direction], 0, stepZ[direction]);
                var right = Vector3.Cross(Vector3.up, front);
                Vector3 At(float x, float y, float half) => foot + right * x + Vector3.up * y + front * half;
                for (int r = 0; r < rows; r++)
                {
                    float y0 = body * r / rows + .006f;
                    float y1 = body * (r + 1) / rows - .006f;
                    float split = Half * (Dice(number, direction, r) * .9f - .45f + (r == 0 ? .25f : -.25f));
                    for (int i = 0; i < 2; i++)
                    {
                        int stone = number + direction * 11 + r * 5 + i;
                        float half = Half - Dice(stone, 4) * .03f;
                        float x0 = i == 0 ? Corner - Half : split + .007f;
                        float x1 = i == 0 ? split - .007f : Half - Corner;
                        Stone(wallMesh, At(x0, y0, half), At(x1, y0, half), At(x1, y1, half), At(x0, y1, half), front, .12f, stone, 1, Shade, .80f);
                    }
                }

                const float Side = TopHalf - .016f;
                Stone(wallMesh, At(-Side, body + .004f, TopHalf), At(Side, body + .004f, TopHalf), At(Side, top - .014f, TopHalf), At(-Side, top - .014f, TopHalf),
                    front, .13f, number + direction, .8f, Shade, .80f);
            }

            float cut = (Dice(number, 21) - .5f) * .5f;
            for (int i = 0; i < 2; i++)
            {
                const float Flat = TopHalf - .016f;
                float x0 = i == 0 ? -Flat : cut + .008f;
                float x1 = i == 0 ? cut - .008f : Flat;
                Stone(wallMesh, foot + new Vector3(x0, top, -Flat), foot + new Vector3(x1, top, -Flat), foot + new Vector3(x1, top, Flat),
                    foot + new Vector3(x0, top, Flat), Vector3.up, .05f, number + 50 + i, 1, point => 1, .85f);
            }
        }

        // ---------- pillars
        /// <summary>A round pillar out of drums, with a square foot and a square head.</summary>
        static void DrumPillar(LitMeshBuilder mesh, Vector3 foot, float radius, float height)
        {
            int number = PlaceNumber(foot) + 5;
            float Shade(Vector3 point) => Mathf.Lerp(.62f, 1, Mathf.Clamp01(point.y / .8f)) * Mathf.Lerp(1, .6f, Mathf.Clamp01((point.y - height + 1.4f) / 1.4f));
            SquareStone(mesh, foot, radius * 1.34f, 0, .24f, number, Shade);
            Drum(mesh, foot, radius * 1.16f, .24f, .40f, number + 1, Shade);
            SquareStone(mesh, foot, radius * 1.38f, height - .30f, height + .05f, number + 2, Shade);
            Drum(mesh, foot, radius * 1.16f, height - .46f, height - .30f, number + 3, Shade);
            float y = .40f;
            for (int i = 0; y < height - .47f; i++)
            {
                float next = Mathf.Min(height - .46f, y + Mathf.Lerp(.46f, .72f, Dice(number, i, 4)));
                if (height - .46f - next < .2f)
                    next = height - .46f;
                var shift = new Vector3(Dice(number, i, 5) - .5f, 0, Dice(number, i, 6) - .5f) * .022f;
                Drum(mesh, foot + shift, radius * Mathf.Lerp(.975f, 1.02f, Dice(number, i, 7)), y, next, number + 10 + i, Shade);
                y = next;
            }
        }

        static void SquareStone(LitMeshBuilder mesh, Vector3 foot, float half, float y0, float y1, int number, System.Func<Vector3, float> shade)
        {
            for (int direction = 0; direction < 4; direction++)
            {
                var front = new Vector3(stepX[direction], 0, stepZ[direction]);
                var right = Vector3.Cross(Vector3.up, front);
                var middle = foot + front * half;
                Stone(mesh, middle - right * half + Vector3.up * y0, middle + right * half + Vector3.up * y0, middle + right * half + Vector3.up * y1,
                    middle - right * half + Vector3.up * y1, front, 0, number, .6f, shade);
            }

            bool top = y0 < 1;
            float y = top ? y1 : y0;
            Stone(mesh, foot + new Vector3(-half, y, -half), foot + new Vector3(half, y, -half), foot + new Vector3(half, y, half),
                foot + new Vector3(-half, y, half), top ? Vector3.up : Vector3.down, 0, number, .8f, shade);
        }

        const int DrumSides = 12;
        static void Drum(LitMeshBuilder mesh, Vector3 foot, float radius, float y0, float y1, int number, System.Func<Vector3, float> shade)
        {
            var cut = biome.cut;
            float edge = Mathf.Min(cut.edge * .8f, (y1 - y0) * .25f);
            float tone = 1 + (Dice(number, 3) - .5f) * 2 * cut.tones;
            float hue = (Dice(number, 4) - .5f) * 2 * cut.hues;
            float turn = Dice(number, 8) * .5f;
            float u0 = Dice(number, 1) * 7;
            int first = mesh.vertices.Count;
            mesh.paint = new Color(tone * (1 + hue), tone, tone * (1 - hue));
            for (int ring = 0; ring < 4; ring++)
            {
                bool outer = ring == 1 || ring == 2;
                float y = ring == 0 ? y0 + cut.joint * .5f : ring == 1 ? y0 + edge : ring == 2 ? y1 - edge : y1 - cut.joint * .5f;
                for (int i = 0; i <= DrumSides; i++)
                {
                    float angle = (i + turn) / DrumSides * Mathf.PI * 2;
                    var away = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    var point = foot + away * (radius - (outer ? 0 : edge * .8f)) + Vector3.up * y;
                    var normal = (away + Vector3.up * (ring == 0 ? -.9f : ring == 3 ? .9f : 0)).normalized;
                    var right = new Vector3(-away.z, 0, away.x);
                    float grown = Mathf.Clamp01((Noise(point.x * 2 + y, point.z * 2) - .48f) * 1.5f + (outer ? 0 : .08f));
                    mesh.AddVertex(point, normal, right, new Vector2(angle * radius / cut.picture + u0, y / cut.picture + u0), grown,
                        shade(point) * (outer ? 1 : .55f));
                    mesh.tangents[mesh.tangents.Count - 1] = new Vector4(right.x, 0, right.z, Vector3.Cross(away, right).y < 0 ? -1 : 1);
                }
            }

            mesh.paint = Color.white;
            for (int ring = 0; ring < 3; ring++)
            {
                for (int i = 0; i < DrumSides; i++)
                {
                    int a = first + ring * (DrumSides + 1) + i;
                    mesh.Quad(a, a + DrumSides + 1, a + DrumSides + 2, a + 1);
                }
            }
        }
    }
}
