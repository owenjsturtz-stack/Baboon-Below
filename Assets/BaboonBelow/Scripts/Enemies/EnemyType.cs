using UnityEngine;

namespace BB
{
    /// <summary>The values of one kind of monster: health, damage, size, speed.</summary>
    public sealed class EnemyType
    {
        /// <summary>The colour of the pieces that fly off when it is hit.</summary>
        public Color PieceColor => chunk == "p_bone" ? new Color(.93f, .91f, .84f) : Color.Lerp(color, new Color(.42f, .38f, .34f), .45f).WithAlpha(1);
        /// <summary>How much bigger a boss is than its model.</summary>
        public static float BossSize(EnemyKind kind) => kind == EnemyKind.Mossjaw ? 1.8f : kind == EnemyKind.Widow ? 1.6f : kind == EnemyKind.Magmaw ? 1.5f : 1;
        public static bool IsBoss(EnemyKind kind) => kind >= EnemyKind.Mossjaw && kind <= EnemyKind.King || kind == EnemyKind.Widow;
        public string name;
        public string model;
        public string sound = "hit";
        public string chunk = "p_rock";
        public string idle;
        public float health;
        public float damage;
        public float speed;
        public float radius;
        public float height;
        public float weight = 1;
        public float turn = 420;
        public int bananas = 2;
        public int cost = 2;
        public int from;
        public bool flies;
        public Color color;
        public float glintAt = .28f;
        public float glow = 1;
        public static readonly EnemyType[] All =
        {
            new EnemyType
            {
                name = "Gloop",
                model = "Gloop",
                health = 32,
                damage = 8,
                speed = 1.9f,
                radius = .36f,
                height = .5f,
                weight = .8f,
                cost = 2,
                bananas = 1,
                color = new Color(.45f, .95f, .6f),
                chunk = "p_spore"
            },
            new EnemyType
            {
                name = "Rattler",
                model = "Rattler",
                health = 46,
                damage = 12,
                speed = 1.7f,
                radius = .28f,
                height = 1.2f,
                weight = 1,
                cost = 3,
                bananas = 2,
                color = new Color(.95f, .9f, .75f),
                sound = "hit_bone",
                chunk = "p_bone",
                idle = "rattle"
            },
            new EnemyType
            {
                name = "Flapjaw", model = "Flapjaw", health = 22, damage = 9, speed = 3.2f, radius = .28f, height = .4f, weight = .5f,
                cost = 2, bananas = 1, flies = true, color = new Color(.75f, .4f, .9f), from = 0
            },
            new EnemyType
            {
                name = "Sporeling", model = "Sporeling", health = 34, damage = 9, speed = 1.5f, radius = .30f, height = .7f, weight = .8f,
                cost = 3, bananas = 2, color = new Color(1f, .45f, .35f), chunk = "p_spore", from = 0
            },
            new EnemyType
            {
                name = "Shellback", model = "Shellback", health = 85, damage = 16, speed = 1.0f, radius = .42f, height = .7f, weight = 2.6f,
                cost = 5, bananas = 4, color = new Color(.6f, .65f, .8f), turn = 160, from = 1, glow = 1.35f, idle = "snort"
            },
            new EnemyType
            {
                name = "Fuseling", model = "Fuseling", health = 18, damage = 18, speed = 2.7f, radius = .24f, height = .6f, weight = .55f,
                cost = 2, bananas = 1, color = new Color(1f, .7f, .25f), from = 1
            },
            new EnemyType
            {
                name = "Hexer", model = "Hexer", health = 52, damage = 9, speed = 1.2f, radius = .30f, height = 1.35f, weight = 1, cost = 5,
                bananas = 4, color = new Color(1f, .4f, .85f), from = 2, glow = 1.35f
            },
            new EnemyType
            {
                name = "Skitter", model = "Skitter", health = 38, damage = 11, speed = 3.1f, radius = .36f, height = .45f, weight = .9f,
                cost = 3, bananas = 2, color = new Color(1f, .5f, .2f), turn = 700, from = 2, glow = 1.5f, idle = "skitter"
            },
            new EnemyType
            {
                name = "Mimic", model = "Mimic", health = 150, damage = 15, speed = 2.3f, radius = .38f, height = .6f, weight = 2, cost = 9,
                bananas = 14, color = new Color(1f, .8f, .3f), sound = "hit_rock", from = 99
            },
            new EnemyType
            {
                name = "OLD MOSSJAW", model = "Mossjaw", health = 1650, damage = 17, speed = .9f, radius = 1.25f, height = 3.3f,
                weight = 99, bananas = 40, color = new Color(.4f, 1f, .85f), sound = "hit_rock", turn = 70, from = 99, glow = 1.8f
            },
            new EnemyType
            {
                name = "MAGMAW", model = "Magmaw", health = 2800, damage = 17, speed = 0, radius = .9f, height = 4f, weight = 99,
                bananas = 55, color = new Color(1f, .55f, .15f), sound = "hit_rock", turn = 120, from = 99
            },
            new EnemyType
            {
                name = "THE MANDRILL KING", model = "King", health = 4600, damage = 18, speed = 2.2f, radius = .8f, height = 2.2f,
                weight = 99, bananas = 100, color = new Color(1f, .8f, .3f), sound = "hit_heavy", turn = 200, from = 99
            },
            new EnemyType
            {
                name = "Dummy", model = null, health = 100000, damage = 0, speed = 0, radius = .3f, height = 1.3f, weight = 99, bananas = 0,
                color = new Color(1f, .85f, .5f), from = 99
            },
            new EnemyType
            {
                name = "Royal Guard", model = "Guard", health = 74, damage = 15, speed = 1.55f, radius = .32f, height = 1.35f,
                weight = 1.9f, cost = 6, bananas = 5, color = new Color(.75f, .85f, 1f), sound = "hit_heavy", chunk = "p_shard", turn = 260,
                from = 2, glow = 1.35f, idle = "armor"
            },
            new EnemyType
            {
                name = "Ice Spirit", model = "Wisp", health = 34, damage = 9, speed = 2.1f, radius = .26f, height = .5f, weight = .6f,
                cost = 4, bananas = 3, flies = true, color = new Color(.55f, .9f, 1f), sound = "ice_hit", chunk = "p_shard", from = 1,
                idle = "ice_cast"
            },
            new EnemyType
            {
                name = "Banana Thief", model = "Thief", health = 62, damage = 4, speed = 3.7f, radius = .27f, height = .8f, weight = .8f,
                cost = 3, bananas = 3, color = new Color(1f, .85f, .35f), turn = 900, from = 99, glow = 1.3f, idle = "laugh"
            },
            new EnemyType
            {
                name = "Swamp Brute", model = "Brute", health = 118, damage = 18, speed = 1.1f, radius = .46f, height = 1.55f, weight = 3,
                cost = 7, bananas = 6, color = new Color(.65f, .9f, .4f), sound = "hit_heavy", turn = 190, from = 1, glow = 1.3f,
                idle = "growl"
            },
            new EnemyType
            {
                name = "VELVET WIDOW", model = "Widow", health = 2400, damage = 16, speed = 2.5f, radius = 1.0f, height = 2.0f, weight = 99,
                bananas = 50, color = new Color(1f, .55f, .95f), sound = "spider", chunk = "p_shard", turn = 150, from = 99, glow = 1.45f
            }
        };
    }
}
