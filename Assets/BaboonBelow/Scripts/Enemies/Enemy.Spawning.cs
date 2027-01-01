using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>How monsters appear, and how their model is put together.</summary>
    public abstract partial class Enemy
    {
        // ---------- making and finding
        public static Enemy Get(int id)
        {
            foreach (var enemy in All)
            {
                if (enemy.id == id)
                    return enemy;
            }

            return null;
        }

        public static List<Enemy> Near(Vector3 point, float range)
        {
            var enemies = new List<Enemy>();
            foreach (var enemy in All)
            {
                if (!enemy.dead && enemy.Hittable)
                {
                    var center = enemy.Center;
                    float h = (center - point).Flat().magnitude - enemy.type.radius * enemy.scale;
                    if (h < range && Mathf.Abs(center.y - point.y) < range + enemy.type.height * enemy.scale)
                        enemies.Add(enemy);
                }
            }

            return enemies;
        }

        public static Enemy Nearest(Vector3 point, float radius, Enemy enemy, HashSet<int> skip = null)
        {
            Enemy b = null;
            float bestDistance = radius * radius;
            foreach (var e in All)
            {
                if (e.dead || e == enemy || !e.Hittable || e.state == EnemyState.Hide || skip != null && skip.Contains(e.id))
                    continue;
                float squaredLength = (e.Center - point).sqrMagnitude;
                if (squaredLength < bestDistance)
                {
                    bestDistance = squaredLength;
                    b = e;
                }
            }

            return b;
        }

        /// <summary>The enemy closest to where you point.</summary>
        public static Enemy ClosestToAim(Vector3 point, Vector3 direction, float range, float cone)
        {
            Enemy enemy = null;
            float bs = -1;
            foreach (var e in All)
            {
                if (e.dead || !e.Hittable || e.state == EnemyState.Hide)
                    continue;
                var vector = e.AimPoint - point;
                float length = vector.magnitude;
                if (length > range || length < .05f)
                    continue;
                float alignment = Vector3.Dot(vector / length, direction);
                if (alignment < cone)
                    continue;
                float s = alignment - length * .012f;
                if (s > bs && !Physics.Linecast(point, e.AimPoint, GameConstants.Sight))
                {
                    bs = s;
                    enemy = e;
                }
            }

            return enemy;
        }

        public static Enemy FindBoss()
        {
            foreach (var enemy in All)
            {
                if (enemy.Boss && !enemy.dead)
                    return enemy;
            }

            return null;
        }

        public static int Alive
        {
            get
            {
                int count = 0;
                foreach (var enemy in All)
                {
                    if (!enemy.dead && enemy.kind != EnemyKind.Dummy && enemy.state != EnemyState.Hide)
                        count++;
                }

                return count;
            }
        }

        /// <summary>Host only: puts a monster into the room.</summary>
        public static int Spawn(EnemyKind kind, Vector3 point, float yaw, EliteKind eliteKind, float hpMul, float dmgMul, float scale = 1,
            EnemyState first = EnemyState.Spawn)
        {
            int id = nextId++;
            scale *= EnemyType.BossSize(kind);
            if (eliteKind == EliteKind.Giant)
            {
                hpMul *= 1.9f;
                scale *= 1.4f;
                dmgMul *= 1.25f;
            }
            else if (eliteKind != EliteKind.None)
            {
                hpMul *= 1.7f;
                scale *= 1.18f;
                dmgMul *= 1.1f;
            }

            MultiplayerManager.SendToAll(MultiplayerManager.Begin(GameEvent.Spawn).Int(id).Byte((int)kind).Vector(point).Short((int)yaw)
                .Byte((int)eliteKind).Float(EnemyType.All[(int)kind].health * hpMul).Float(dmgMul).Float(scale)
                .Float(MultiplayerManager.Clock).Byte((int)first));
            return id;
        }

        public static void ReadSpawn(MessageBuffer message)
        {
            int id = message.Int();
            var enemyKind = (EnemyKind)message.Byte();
            if (Get(id) != null)
                return;
            Enemy enemy = enemyKind switch
            {
                EnemyKind.Gloop => new GloopSlime(),
                EnemyKind.Rattler => new RattlerSkeleton(),
                EnemyKind.Flapjaw => new FlapjawBat(),
                EnemyKind.Sporeling => new SporelingMushroom(),
                EnemyKind.Shellback => new ShellbackCharger(),
                EnemyKind.Fuseling => new FuselingBomb(),
                EnemyKind.Hexer => new HexerWitch(),
                EnemyKind.Skitter => new SkitterSpider(),
                EnemyKind.Mimic => new MimicChest(),
                EnemyKind.Mossjaw => new MossjawBoss(),
                EnemyKind.Magmaw => new MagmawBoss(),
                EnemyKind.King => new MandrillKingBoss(),
                EnemyKind.Guard => new RoyalGuard(),
                EnemyKind.Wisp => new IceWisp(),
                EnemyKind.Thief => new BananaThief(),
                EnemyKind.Brute => new SwampBrute(),
                EnemyKind.Widow => new VelvetWidowBoss(),
                _ => new PracticeDummy()};
            enemy.id = id;
            enemy.kind = enemyKind;
            enemy.type = EnemyType.All[(int)enemyKind];
            enemy.position = enemy.netPos = message.Vector();
            enemy.yaw = enemy.netYaw = message.Short();
            enemy.elite = (EliteKind)message.Byte();
            enemy.health = enemy.maxHp = enemy.hpShown = message.Float();
            enemy.dmgMul = message.Float();
            enemy.scale = message.Float();
            enemy.stateStart = message.Float();
            enemy.state = (EnemyState)message.Byte();
            if (id >= nextId)
                nextId = id + 1;
            enemy.radius = enemy.type.radius * enemy.scale;
            enemy.phase = Helpers.Rand * 6;
            enemy.cool = Helpers.RandomBetween(.4f, 1.4f);
            enemy.wobble = Helpers.Rand * 9;
            enemy.room = World.RoomAt(enemy.position);
            enemy.Build();
            All.Add(enemy);
            enemy.Setup();
            if (enemy.elite == EliteKind.Shielded)
                enemy.shieldHp = enemy.maxHp * .35f;
            enemy.Entered();
        }

        /// <summary>Describes this monster to a friend who joins later.</summary>
        public void WriteSpawn(MessageBuffer message) => message.Int(id).Byte((int)kind).Vector(position).Short((int)yaw).Byte((int)elite)
            .Float(maxHp).Float(dmgMul).Float(scale).Float(stateStart).Byte((int)state);
        void Build()
        {
            if (!pool.TryGetValue(kind, out var st))
                pool[kind] = st = new Stack<Body>();
            if (st.Count > 0)
            {
                body = st.Pop();
                body.model.SetActive(true);
                foreach (var bone in body.bones.Values)
                    bone.Reset();
            }
            else
            {
                body = NewBody(kind);
            }

            root = body.model.transform;
            material = body.material;
            body.shadow.gameObject.SetActive(true);
            body.healthBar.gameObject.SetActive(false);
            material.SetFloat(ShaderIds.Dis, 0);
            material.SetColor(ShaderIds.Flash, Color.clear);
            material.SetFloat(ShaderIds.TintOn, 0);
            material.SetColor(ShaderIds.Glow, Color.white);
            parts.Clear();
            root.localScale = Vector3.one;
            root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        /// <summary>Gets monsters ready while the screen is black, so nothing stutters in the middle of a fight.</summary>
        public static System.Collections.IEnumerator Warm(List<EnemyKind> kinds)
        {
            foreach (var kind in kinds)
            {
                if (!pool.TryGetValue(kind, out var st))
                    pool[kind] = st = new Stack<Body>();
                if (st.Count > 0)
                    continue;
                var body = NewBody(kind);
                st.Push(body);
                var c = PlayerMovement.Instance.camT;
                body.model.transform.SetPositionAndRotation(c.position + c.forward * 4 + Vector3.down * .6f, Quaternion.identity);
                body.shadow.position = c.position + c.forward * 3;
                body.healthBar.position = c.position + c.forward * 3;
                BaboonModel king = null;
                if (kind == EnemyKind.King)
                {
                    king = new BaboonModel(GameManager.Instance.transform, false, "King", 1);
                    king.root.position = c.position + c.forward * 3;
                }

                yield return null;
                yield return null;
                if (king != null)
                    king.Destroy();
                body.model.SetActive(false);
                body.shadow.gameObject.SetActive(false);
                body.healthBar.gameObject.SetActive(false);
            }
        }

        static Body NewBody(EnemyKind kind)
        {
            var enemyType = EnemyType.All[(int)kind];
            Body body;
            {
                body = new Body();
                body.model = new GameObject(enemyType.name);
                body.model.transform.SetParent(GameManager.Instance.transform, false);
                body.model.transform.localPosition = Vector3.zero;
                if (enemyType.model != null && kind != EnemyKind.King)
                {
                    var created = Object.Instantiate(Resources.Load<GameObject>("Models/" + enemyType.model), body.model.transform);
                    created.name = "model";
                    created.transform.localPosition = Vector3.zero;
                    body.material = AssetLoader.Char(enemyType.model, true);
                    body.material.SetColor(ShaderIds.Rim, Color.Lerp(enemyType.color, Color.white, .3f) * .55f);
                    body.material.SetColor(ShaderIds.Mul, new Color(enemyType.glow, enemyType.glow, enemyType.glow));
                    foreach (var renderer in created.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.sharedMaterial = body.material;
                        Helpers.Plain(renderer);
                        body.rend = renderer;
                        if (renderer is SkinnedMeshRenderer skinnedMeshRenderer)
                        {
                            skinnedMeshRenderer.updateWhenOffscreen = false;
                            skinnedMeshRenderer.quality = SkinQuality.Bone2;
                            skinnedMeshRenderer.localBounds = new Bounds(skinnedMeshRenderer.localBounds.center,
                                skinnedMeshRenderer.localBounds.size * 2);
                        }
                    }

                    foreach (var target in created.GetComponentsInChildren<Transform>(true))
                    {
                        if (target == created.transform || target.GetComponent<Renderer>() || body.bones.ContainsKey(target.name))
                            continue;
                        var pr = Quaternion.Inverse(body.model.transform.rotation) * target.parent.rotation;
                        body.bones[target.name] = new Bone
                        {
                            transform = target,
                            rest = target.localRotation,
                            restP = target.localPosition,
                            restScale = target.localScale,
                            p = pr,
                            pinv = Quaternion.Inverse(pr),
                            ps = Mathf.Max(1e-4f, target.parent.lossyScale.x)
                        };
                    }
                }
                else if (kind == EnemyKind.King)
                {
                    body.material = AssetLoader.Char("King", true);
                }
                else
                {
                    body.material = AssetLoader.Char("Props", true);
                    var created = Helpers.NewObject("model", body.model.transform, AssetLoader.Mesh("dummy"), body.material);
                    body.rend = created.GetComponent<Renderer>();
                    body.bones["Body"] = new Bone
                    {
                        transform = created.transform,
                        rest = Quaternion.identity,
                        p = Quaternion.identity,
                        pinv = Quaternion.identity,
                        restScale = Vector3.one
                    };
                }

                body.shadow = Helpers.NewObject("shadow", GameManager.Instance.transform, MeshShapes.Disc, Player.Blob).transform;
                body.healthBar = Helpers.NewObject("bar", GameManager.Instance.transform, MeshShapes.Quad, BarBack).transform;
                body.barMat = new Material(AssetLoader.EffectMaterial("", false));
                body.barFill = Helpers.NewObject("fill", body.healthBar, MeshShapes.Quad, body.barMat).transform;
            }

            return body;
        }

        static Material BarBack
        {
            get
            {
                if (!barBack)
                {
                    barBack = new Material(AssetLoader.EffectMaterial("", false));
                    barBack.SetColor(ShaderIds.Color, new Color(.06f, .04f, .05f, .8f));
                }

                return barBack;
            }
        }

        protected Bone FindBone(string name) => body.bones[name];
        /// <summary>Adds a hittable ball, given where it sits on the unposed model.</summary>
        protected BodyPart Ball(string bone, Vector3 place, float range, float mul = 1, bool weak = false, string tag = null)
        {
            var target = bone == null ? root : FindBone(bone).transform;
            var bodyPart = new BodyPart
            {
                bone = target,
                offset = target.InverseTransformPoint(root.TransformPoint(place)),
                radius = range,
                damageFactor = mul,
                weak = weak,
                label = tag
            };
            parts.Add(bodyPart);
            return bodyPart;
        }

        protected virtual void Setup()
        {
            Ball(null, Vector3.up * type.height * .5f, type.radius + .05f);
        }

        protected virtual void Entered()
        {
            if (state == EnemyState.Spawn && !Boss && kind != EnemyKind.Dummy)
            {
                VisualEffects.Warn(position.WithY(type.flies ? .02f : position.y), radius * 1.6f, SpawnCol, .75f);
                SoundPlayer.Play("spawn", position, .7f);
            }
        }

        protected Color SpawnCol => elite != EliteKind.None ? EliteCol(elite) : new Color(.75f, .35f, 1);

        public static Color EliteCol(EliteKind eliteKind) => eliteKind switch
        {
            EliteKind.Giant => new Color(1, .3f, .25f),
            EliteKind.Blazing => new Color(1, .5f, .1f),
            EliteKind.Frosty => new Color(.4f, .85f, 1),
            EliteKind.Shielded => new Color(1, .85f, .3f),
            EliteKind.Vampiric => new Color(.9f, .1f, .35f),
            EliteKind.Splitter => new Color(.5f, 1, .3f),
            _ => Color.white
        };
    }
}
