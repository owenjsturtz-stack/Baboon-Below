using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Bananas, golden bananas and hearts that lie around and fly to you. Everybody has their own.</summary>
    public static class Loot
    {
        struct Bit
        {
            public Vector3 position, velocity;
            public float time;
            public int value, kind;
            public bool pull;
        }

        static readonly List<Bit> bits = new List<Bit>();
        static readonly Matrix4x4[][] matrices = { new Matrix4x4[96], new Matrix4x4[32], new Matrix4x4[16] };
        static float suckUntil;
        static readonly string[] mesh = { "i_banana", "i_golden", "i_heart" };
        public static int Count => bits.Count;

        static void Toss(int k, Vector3 point, int val, float pow)
        {
            if (bits.Count > 130)
            {
                Take(new Bit { kind = k, value = val, position = point });
                return;
            }

            bits.Add(new Bit { kind = k, position = point, value = val,
                velocity = Helpers.OnCircle(Helpers.RandomBetween(0, 6.28f), Helpers.RandomBetween(.4f, 1.7f) * pow)
                + Vector3.up * Helpers.RandomBetween(2.2f, 3.8f) * Mathf.Sqrt(pow), time = 0 });
        }

        public static void Bananas(Vector3 point, int count)
        {
            if (DungeonRun.phase != RunPhase.Dungeon || count <= 0)
                return;
            foreach (var weaponHand in FightingMoves.Instance.weaponHands)
            {
                if ((weaponHand.Weapon.bonuses & WeaponBonus.Lucky) != 0)
                {
                    count = Mathf.CeilToInt(count * 1.3f);
                    break;
                }
            }

            float m = count * RunInventory.BananaMul;
            count = (int)m + (Helpers.Chance(m - (int)m) ? 1 : 0);
            int c = Mathf.Min(count, 9);
            for (int i = 0; i < c; i++)
                Toss(0, point, count / c + (i < count % c ? 1 : 0), 1);
        }

        public static void Golden(Vector3 point, int count)
        {
            if (DungeonRun.phase != RunPhase.Dungeon)
                return;
            for (int i = 0; i < count; i++)
                Toss(1, point, 1, 1.1f);
        }

        public static void Heart(Vector3 point) => Toss(2, point, 12, .8f);
        /// <summary>Everything on the floor flies to you.</summary>
        public static void Suck()
        {
            suckUntil = Time.time + 6;
        }

        public static void Clear()
        {
            foreach (var bit in bits)
                Give(bit);
            bits.Clear();
        }

        static void Give(Bit bit)
        {
            if (bit.kind == 0)
            {
                RunInventory.bananas += bit.value;
                SaveSystem.Data.bananasTotal += bit.value;
            }
            else if (bit.kind == 1)
            {
                RunInventory.golden += bit.value;
                SaveSystem.Data.golden += bit.value;
            }

            SaveSystem.Dirty();
        }

        static void Take(Bit bit)
        {
            Give(bit);
            if (bit.kind == 0)
            {
                SoundPlayer.Play("banana", bit.position, .35f, 1 + Helpers.RandomBetween(0, .15f));
            }
            else if (bit.kind == 1)
            {
                SoundPlayer.PlayUi("golden", .6f);
                HUD.Pulse(new Color(1, .75f, .15f), .4f);
                VisualEffects.Number(PlayerMovement.Instance.head + PlayerMovement.Instance.Flat * .7f, "+1 GOLDEN",
                    new Color(1, .75f, .2f), 1);
            }
            else
            {
                Player.LocalPlayer.Heal(bit.value);
                SoundPlayer.PlayUi("heal", .5f);
            }
        }

        public static void Tick(float deltaTime)
        {
            if (bits.Count == 0)
                return;
            var localPlayer = Player.LocalPlayer;
            if (localPlayer == null)
                return;
            float mag = 1.5f + (RunInventory.Level(BoonKind.Magnet) > 0 ? 2 + 2 * RunInventory.Level(BoonKind.Magnet) : 0);
            bool suck = Time.time < suckUntil;
            int a = 0;
            int b = 0;
            int c = 0;
            var target = PlayerMovement.Instance.Chest;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var bit = bits[i];
                bit.time += deltaTime;
                var delta = target - bit.position;
                float length = delta.magnitude;
                bool may = !localPlayer.down && (bit.kind != 2 || localPlayer.health < localPlayer.maxHp - 1);
                if (!bit.pull && bit.time > .55f && may && (length < mag || suck && bit.time > .8f || bit.position.y < -1))
                    bit.pull = true;
                if (bit.pull)
                {
                    if (!may)
                        bit.pull = false;
                    bit.velocity = Vector3.Lerp(bit.velocity, delta / Mathf.Max(.01f, length) * (5 + bit.time * 5), deltaTime * 9);
                    bit.position += bit.velocity * deltaTime;
                    if (length < .26f || (target - bit.position).magnitude < .26f)
                    {
                        Take(bit);
                        bits.RemoveAt(i);
                        continue;
                    }
                }
                else
                {
                    bit.velocity.y -= 10 * deltaTime;
                    bit.position += bit.velocity * deltaTime;
                    float g = World.GroundY(bit.position + Vector3.up * .2f) + .09f;
                    if (bit.position.y < g && bit.velocity.y < 0 && g > -1)
                    {
                        bit.position.y = g;
                        bit.velocity = new Vector3(bit.velocity.x * .5f, bit.velocity.y < -1 ? -bit.velocity.y * .35f : 0,
                            bit.velocity.z * .5f);
                    }

                    var room = World.currentRoom;
                    if (room != null)
                    {
                        if (Mathf.Abs(bit.position.x - room.center.x) > room.HalfWidth - .2f && room.Contains(bit.position, -.5f))
                        {
                            bit.position.x = room.center.x + Mathf.Sign(bit.position.x - room.center.x) * (room.HalfWidth - .2f);
                            bit.velocity.x *= -.4f;
                        }

                        if (Mathf.Abs(bit.position.z - room.center.z) > room.HalfHeight - .2f && room.Contains(bit.position, -.5f))
                        {
                            bit.position.z = room.center.z + Mathf.Sign(bit.position.z - room.center.z) * (room.HalfHeight - .2f);
                            bit.velocity.z *= -.4f;
                        }
                    }

                    if (bit.time > 60)
                        bit.pull = true;
                }

                bits[i] = bit;
                float s = (bit.kind == 1 ? 1.25f : 1) * Mathf.Min(1, bit.time * 6) * (bit.pull ? .8f : 1);
                var matrix = Matrix4x4.TRS(bit.position + Vector3.up * (bit.pull ? 0 : .05f + Mathf.Sin(bit.time * 3 + i) * .02f),
                    Quaternion.Euler(20, bit.time * 140 + i * 40, 0), Vector3.one * s);
                if (bit.kind == 0 && a < 96)
                {
                    matrices[0][a++] = matrix;
                }
                else if (bit.kind == 1 && b < 32)
                {
                    matrices[1][b++] = matrix;
                    if (Helpers.Chance(deltaTime * 6))
                        VisualEffects.Emit(VisualEffects.T.Star, bit.position + UnityEngine.Random.insideUnitSphere * .12f,
                            Vector3.up * .2f, .12f, .4f, new Color(1, .85f, .3f));
                }
                else if (bit.kind == 2 && c < 16)
                {
                    matrices[2][c++] = matrix;
                }
            }

            if (!AssetLoader.Draws)
                return;
            var renderParams = new RenderParams(AssetLoader.Char("Items"))
            {
                worldBounds = new Bounds(target, Vector3.one * 60)
            };
            if (a > 0)
                Graphics.RenderMeshInstanced(renderParams, AssetLoader.Mesh(mesh[0]), 0, matrices[0], a);
            if (b > 0)
                Graphics.RenderMeshInstanced(renderParams, AssetLoader.Mesh(mesh[1]), 0, matrices[1], b);
            if (c > 0)
                Graphics.RenderMeshInstanced(renderParams, AssetLoader.Mesh(mesh[2]), 0, matrices[2], c);
        }
    }
}
