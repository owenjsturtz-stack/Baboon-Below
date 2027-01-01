using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>A monster. The host thinks for it; every headset animates it and checks if it hits its own player.</summary>
    public abstract partial class Enemy
    {
        // ---------- body parts
        public sealed class Bone
        {
            public Transform transform;
            public Quaternion rest, p, pinv;
            public Vector3 restP, restScale;
            public float ps = 1;
            public void Rotate(float x, float y = 0, float z = 0) => transform.localRotation = pinv * Quaternion.Euler(x, y, z) * p * rest;
            public void Rotate(Quaternion rotation) => transform.localRotation = pinv * rotation * p * rest;
            public void Move(Vector3 offset) => transform.localPosition = restP + pinv * offset / ps;
            public void Scale(float x, float y, float z) => transform.localScale = Vector3.Scale(restScale, new Vector3(x, y, z));
            public void Reset()
            {
                transform.localRotation = rest;
                transform.localPosition = restP;
                transform.localScale = restScale;
            }
        }

        public sealed class BodyPart
        {
            public Transform bone;
            public Vector3 offset;
            public float radius;
            public float damageFactor = 1;
            public bool weak, disabled;
            public string label;
            public Vector3 Position => bone.TransformPoint(offset);
        }

        sealed class Body
        {
            public GameObject model;
            public Dictionary<string, Bone> bones = new Dictionary<string, Bone>();
            public Material material;
            public Renderer rend;
            public Transform shadow, healthBar, barFill;
            public Material barMat;
        }

        static readonly Dictionary<EnemyKind, Stack<Body>> pool = new Dictionary<EnemyKind, Stack<Body>>();
        public static readonly List<Enemy> All = new List<Enemy>();
        static readonly List<Corpse> corpses = new List<Corpse>();
        static int nextId = 1;
        public static void Forget()
        {
            All.Clear();
            pool.Clear();
            corpses.Clear();
        }

        sealed class Corpse
        {
            public Body body;
            public EnemyKind kind;
            public Vector3 position, velocity;
            public Quaternion rotation;
            public float time, life, scale;
            public Vector3 spin;
        }

        public int id, step, targetId;
        public EnemyKind kind;
        public EnemyType type;
        public EliteKind elite;
        public Vector3 position, knockback, aimPoint, velocity;
        public float yaw;
        public float health;
        public float maxHp;
        public float scale = 1;
        public float stateStart;
        public float radius;
        public float dmgMul = 1;
        public EnemyState state = EnemyState.Spawn;
        public bool dead, reveal;
        Vector3 netPos;
        float netYaw;
        bool hasNet;
        Body body;
        protected Transform root;
        protected Material material;
        protected readonly List<BodyPart> parts = new List<BodyPart>();
        public readonly Dictionary<int, float> cooldowns = new Dictionary<int, float>();
        protected float phase;
        protected float move;
        protected float flash;
        protected float hitStop;
        protected float squash;
        protected float struckAt;
        protected float stunFor = 1;
        protected float cool;
        protected float retarget;
        protected float wobble;
        protected float stuck;
        protected float highT;
        protected bool struck;
        float idleAt;
        float burnDps;
        float burnUntil;
        float burnTick;
        float chill;
        float frozenUntil;
        float freezeImm;
        float flinchAt;
        float barT;
        float probeAt;
        float hpShown;
        float spreadAt;
        protected float shieldHp;
        bool fxBurn, fxFrozen, fxShield;
        GameObject shieldGo;
        protected Room room;
        public bool Boss => EnemyType.IsBoss(kind);
        public virtual Vector3 Center => position + Vector3.up * (type.flies ? 0 : type.height * .5f * scale);
        public virtual Vector3 AimPoint => Center;
        public virtual float Bound => Mathf.Max(type.radius, type.height * .6f) * scale + .2f;
        public bool Frozen => fxFrozen;
        public bool Burning => fxBurn;
        public virtual bool Hittable => state != EnemyState.Held && (state != EnemyState.Spawn || StateTime > .55f);
        public string HitSound => type.sound;
        public float StateTime => MultiplayerManager.Clock - stateStart;
        public float Hp01 => Mathf.Clamp01(health / maxHp);
        public Transform Root => root;
        public virtual bool ParryOpen => false;
        protected float SpeedFactor => CurseRules.Speed * (elite != EliteKind.None ? 1.08f : 1);

        static readonly List<Enemy> near = new List<Enemy>();
        static Material barBack;
        // ---------- getting hit
        MonsterHitShape shape;
        BodyPart limb;
        bool shown;
        Vector3 toldPos;
        int toldSum;
        float tellAt, pace;
        static float gotAt;
        static float gotGap = .1f;
    }
}
