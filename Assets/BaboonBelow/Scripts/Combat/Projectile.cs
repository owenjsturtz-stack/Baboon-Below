using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Anything flying through the air. Runs on every headset from the same start values.</summary>
    public sealed partial class Projectile
    {
        public static readonly List<Projectile> All = new List<Projectile>();
        static int nextId = 1;
        static readonly Dictionary<ProjectileKind, Stack<Transform>> pool = new Dictionary<ProjectileKind, Stack<Transform>>();
        public int id, owner, home, data, hand, pierce;
        public ProjectileKind kind;
        public Vector3 position, velocity, start;
        public float damage, radius, life, age, gravity, spin;
        public bool done, slap, back, lob;
        Transform model;
        readonly HashSet<int> alreadyHit = new HashSet<int>();
        Weapon weapon;
        float trailAt;
        bool Mine => owner == MultiplayerManager.myId;

        static readonly Color fire = new Color(1, .5f, .15f);
        static readonly Color iceColor = new Color(.6f, .9f, 1);
        static readonly Color toxic = new Color(.75f, 1, .3f);
        static readonly Color hexColor = new Color(1, .35f, .85f);
        /// <summary>Your own shot (or an enemy's when called by the host with owner -1).</summary>
        public static void Fire(ProjectileKind projectileKind, Vector3 point, Vector3 vector, float damage, int home = 0, int data = 0,
            int hand = 0, int owner = -2)
        {
            if (owner == -2)
                owner = MultiplayerManager.myId;
            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Shot).Int(nextId++ * 8 + MultiplayerManager.myId)
                .Byte((int)projectileKind).Short(owner).Vector(point).Vector(vector).Float(damage).Int(home).Int(data).Byte(hand));
        }

        public static void Read(MessageBuffer message)
        {
            var projectile = new Projectile
            {
                id = message.Int(),
                kind = (ProjectileKind)message.Byte(),
                owner = message.Short(),
                position = message.Vector(),
                velocity = message.Vector(),
                damage = message.Float(),
                home = message.Int(),
                data = message.Int(),
                hand = message.Byte()
            };
            projectile.Setup();
            All.Add(projectile);
        }

        public static Projectile Get(int id)
        {
            foreach (var projectile in All)
            {
                if (projectile.id == id)
                    return projectile;
            }

            return null;
        }

        void Setup()
        {
            start = position;
            radius = .12f;
            life = 4;
            string mesh = null;
            float size = 1;
            slap = owner < 0;
            Material material = AssetLoader.Char("Items");
            switch (kind)
            {
                case ProjectileKind.Weapon:
                case ProjectileKind.Ghost:
                    weapon = Weapon.Unpack(data, owner == MultiplayerManager.myId ? GameOwner.IsThisDevice
                        : Player.Get(owner)?.owner ?? false);
                    mesh = weapon.Type.mesh ?? "w_club";
                    radius = .24f;
                    life = 5;
                    pierce = weapon.kind == WeaponKind.Shield ? home : 3;
                    home = 0;
                    spin = 1300;
                    material = kind == ProjectileKind.Ghost && weapon.rarity < 5 ? GhostMat(weapon.kind >= WeaponKind.Scythe)
                        : weapon.Type.SharedMaterial;
                    break;
                case ProjectileKind.Whirl:
                    weapon = Weapon.Unpack(data);
                    mesh = weapon.Type.mesh;
                    material = weapon.Type.SharedMaterial;
                    life = 3.2f;
                    radius = .42f;
                    pierce = 999;
                    size = 1.35f;
                    break;
                case ProjectileKind.Slash:
                    life = .75f;
                    radius = .55f;
                    pierce = 99;
                    break;
                case ProjectileKind.Dagger:
                    mesh = "w_dagger";
                    life = 1;
                    radius = .13f;
                    material = GhostMat(false);
                    break;
                case ProjectileKind.Fireball:
                    mesh = "p_fire";
                    size = 1.3f;
                    radius = .20f;
                    life = 2.5f;
                    break;
                case ProjectileKind.Shard:
                    mesh = "p_shard";
                    life = 1;
                    radius = .13f;
                    pierce = 0;
                    break;
                case ProjectileKind.Bolt:
                    mesh = "p_bolt";
                    life = 1.4f;
                    radius = .12f;
                    pierce = 3;
                    size = 1.3f;
                    break;
                case ProjectileKind.Homing:
                    mesh = "p_fire";
                    size = .8f;
                    radius = .2f;
                    life = 3.5f;
                    break;
                case ProjectileKind.Ember:
                    mesh = "p_fire";
                    size = .8f;
                    gravity = 9.8f;
                    radius = .22f;
                    life = 3;
                    break;
                case ProjectileKind.Spit:
                    mesh = "p_spore";
                    size = .6f;
                    radius = .14f;
                    life = 1.6f;
                    break;
                case ProjectileKind.Rock:
                    mesh = "p_rock";
                    gravity = 9.8f;
                    radius = .15f;
                    lob = true;
                    size = 1.15f;
                    break;
                case ProjectileKind.Bone:
                    mesh = "p_bone";
                    radius = .13f;
                    life = 3;
                    spin = 900;
                    break;
                case ProjectileKind.Spore:
                    mesh = "p_spore";
                    gravity = 9.8f;
                    radius = .14f;
                    lob = true;
                    size = 1.2f;
                    break;
                case ProjectileKind.Orb:
                    radius = .15f;
                    life = 5.5f;
                    mesh = "p_spore";
                    size = 1.1f;
                    material = OrbMat;
                    break;
                case ProjectileKind.Bomb:
                    mesh = "i_bomb";
                    gravity = 9.8f;
                    radius = .17f;
                    lob = true;
                    size = 1.6f;
                    break;
                case ProjectileKind.Banana:
                    mesh = "w_rang";
                    radius = .22f;
                    life = 4.5f;
                    spin = 900;
                    size = 1.6f;
                    break;
                case ProjectileKind.Lavaball:
                    mesh = "p_fire";
                    gravity = 7;
                    radius = .24f;
                    lob = true;
                    size = 2.2f;
                    life = 5;
                    break;
                case ProjectileKind.Wave:
                    life = data > 0 ? data / 100f : 1.4f;
                    slap = false;
                    radius = .3f;
                    break;
                case ProjectileKind.Nana:
                    mesh = "i_banana";
                    gravity = 6;
                    radius = .18f;
                    lob = true;
                    size = 1.5f;
                    life = 3;
                    break;
                case ProjectileKind.Pot:
                    mesh = data == 1 ? "crate" : data == 2 ? "skull" : data == 3 ? "rock_c" : "pot";
                    material = AssetLoader.Char(data == 2 ? "Items" : "Props");
                    gravity = 9.8f;
                    radius = .24f;
                    lob = true;
                    size = data == 1 ? .5f : data == 2 ? 1.6f : data == 3 ? .7f : .62f;
                    life = 4;
                    break;
                case ProjectileKind.Web:
                    mesh = "p_shard";
                    radius = .20f;
                    size = .9f;
                    life = 3;
                    gravity = 5;
                    break;
                case ProjectileKind.Shard2:
                    mesh = "p_shard";
                    radius = .13f;
                    size = 1.4f;
                    life = 3;
                    break;
            }

            if (mesh != null || kind == ProjectileKind.Slash)
            {
                if (!pool.TryGetValue(kind, out var st))
                    pool[kind] = st = new Stack<Transform>();
                if (st.Count > 0)
                {
                    model = st.Pop();
                    model.gameObject.SetActive(true);
                }
                else
                {
                    model = Helpers.NewObject(kind.ToString(), GameManager.Instance.transform, kind == ProjectileKind.Slash
                        ? MeshShapes.SlashArc : AssetLoader.Mesh(mesh), kind == ProjectileKind.Slash ? SlashMat : material).transform;
                }

                if (mesh != null)
                {
                    model.GetComponent<MeshFilter>().sharedMesh = AssetLoader.Mesh(mesh);
                    model.GetComponent<MeshRenderer>().sharedMaterial = material;
                }

                model.localScale = Vector3.one * size * (kind == ProjectileKind.Slash ? .9f : 1);
            }

            Look3();
        }

        static readonly Material[] ghost = new Material[2];
        static Material orbMaterial, slash;
        static Material GhostMat(bool gear)
        {
            int i = gear ? 1 : 0;
            if (!ghost[i])
            {
                ghost[i] = new Material(AssetLoader.Char(gear ? "Gear" : "Items"));
                ghost[i].SetColor(ShaderIds.Flash, new Color(.5f, .8f, 1f, .75f));
            }

            return ghost[i];
        }

        static Material OrbMat
        {
            get
            {
                if (!orbMaterial)
                {
                    orbMaterial = new Material(AssetLoader.Char("Items"));
                    orbMaterial.SetColor(ShaderIds.Flash, new Color(1f, .35f, .9f, .8f));
                }

                return orbMaterial;
            }
        }

        static Material SlashMat
        {
            get
            {
                if (!slash)
                {
                    slash = new Material(AssetLoader.EffectMaterial("fx_glow"));
                    slash.SetColor(ShaderIds.Color, new Color(.6f, .95f, 1f, 1));
                }

                return slash;
            }
        }

        readonly Dictionary<int, float> whirlCd = new Dictionary<int, float>();
        public static Color waveCol = new Color(1, .75f, .35f);
    }
}
