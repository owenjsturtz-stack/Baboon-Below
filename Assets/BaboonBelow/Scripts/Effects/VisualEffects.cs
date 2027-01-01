using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Particles, flying chunks, shockwaves, slashes and damage numbers.</summary>
    public static partial class VisualEffects
    {
        public enum T
        {
            Glow,
            Spark,
            Smoke,
            Star
        }

        static readonly ParticleSystem[] systems = new ParticleSystem[4];
        static Transform root;
        class Chunk
        {
            public Mesh mesh;
            public Material material;
            public readonly List<Bit> bits = new List<Bit>();
            public readonly Matrix4x4[] matrices = new Matrix4x4[128];
        }

        struct Bit
        {
            public Vector3 position, velocity, spin;
            public Quaternion rotation;
            public float size, time;
        }

        static readonly List<Chunk> chunks = new List<Chunk>();
        class Pop
        {
            public GameObject gameObject;
            public Transform transform;
            public Material material;
            public MeshRenderer renderer;
            public float time, life, a, b;
            public Color color;
            public int kind;
            public Vector3 velocity;
            public Transform follow;
        }

        static readonly List<Pop> pops = new List<Pop>();
        static readonly Dictionary<string, Stack<Pop>> free = new Dictionary<string, Stack<Pop>>();
        class DamageNumber
        {
            public TMPro.TextMeshPro label;
            public float time;
            public Vector3 position, velocity;
            public float size;
        }

        static readonly List<DamageNumber> nums = new List<DamageNumber>();
        static readonly Stack<DamageNumber> freeNum = new Stack<DamageNumber>();
        public static void Init(Transform parent)
        {
            root = new GameObject("Effects").transform;
            root.SetParent(parent, false);
            chunks.Clear();
            pops.Clear();
            free.Clear();
            nums.Clear();
            freeNum.Clear();
            systems[0] = Make("glow", AssetLoader.EffectMaterial("fx_glow"), 420, 0, false, 0);
            systems[1] = Make("spark", AssetLoader.EffectMaterial("fx_glow"), 300, 1.1f, true, 0);
            systems[2] = Make("smoke", AssetLoader.EffectMaterial("fx_smoke", false), 220, -.03f, false, 1);
            systems[3] = Make("star", AssetLoader.EffectMaterial("fx_star"), 90, 0, false, 2);
        }

        static ParticleSystem Make(string name, Material material, int max, float grav, bool stretch, int kind)
        {
            var created = new GameObject(name);
            created.transform.SetParent(root, false);
            var particleSystem = created.AddComponent<ParticleSystem>();
            particleSystem.Stop();
            var mainModule = particleSystem.main;
            mainModule.maxParticles = max;
            mainModule.simulationSpace = ParticleSystemSimulationSpace.World;
            mainModule.playOnAwake = false;
            mainModule.loop = true;
            mainModule.gravityModifier = grav;
            mainModule.startSpeed = 0;
            mainModule.startLifetime = 1;
            mainModule.duration = 5;
            var emissionModule = particleSystem.emission;
            emissionModule.enabled = false;
            var shapeModule = particleSystem.shape;
            shapeModule.enabled = false;
            var sizeOverLifetimeModule = particleSystem.sizeOverLifetime;
            sizeOverLifetimeModule.enabled = true;
            sizeOverLifetimeModule.size = new ParticleSystem.MinMaxCurve(1,
                kind == 1 ? new AnimationCurve(new Keyframe(0, .45f), new Keyframe(1, 1.25f))
                : new AnimationCurve(new Keyframe(0, 1), new Keyframe(1, 0)));
            var colorOverLifetimeModule = particleSystem.colorOverLifetime;
            colorOverLifetimeModule.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(kind == 1 ? .7f : 1, 0), new GradientAlphaKey(kind == 1 ? .5f : 1, .35f),
                new GradientAlphaKey(0, 1) });
            colorOverLifetimeModule.color = gradient;
            var limitVelocityOverLifetimeModule = particleSystem.limitVelocityOverLifetime;
            limitVelocityOverLifetimeModule.enabled = true;
            limitVelocityOverLifetimeModule.dampen = kind == 1 ? .12f : .05f;
            limitVelocityOverLifetimeModule.limit = .5f;
            if (kind != 0)
            {
                var rotationOverLifetimeModule = particleSystem.rotationOverLifetime;
                rotationOverLifetimeModule.enabled = true;
                rotationOverLifetimeModule.z = new ParticleSystem.MinMaxCurve(-1.2f, 1.2f);
            }

            var particleSystemRenderer = created.GetComponent<ParticleSystemRenderer>();
            particleSystemRenderer.sharedMaterial = material;
            Helpers.Plain(particleSystemRenderer);
            if (stretch)
            {
                particleSystemRenderer.renderMode = ParticleSystemRenderMode.Stretch;
                particleSystemRenderer.velocityScale = .035f;
                particleSystemRenderer.lengthScale = 1.4f;
            }

            particleSystemRenderer.maxParticleSize = 3;
            particleSystem.Play();
            return particleSystem;
        }

        public static void Emit(T k, Vector3 point, Vector3 vector, float size, float life, Color color)
        {
            var emitParams = new ParticleSystem.EmitParams
            {
                position = point,
                velocity = vector,
                startSize = size,
                startLifetime = life,
                startColor = color,
                rotation = Helpers.RandomBetween(0, 360)
            };
            systems[(int)k].Emit(emitParams, 1);
        }

        public static void Burst(T k, Vector3 point, int count, float speed, float size, float life, Color color,
            Vector3 direction = default, float up = 0)
        {
            for (int i = 0; i < count; i++)
            {
                var vector = UnityEngine.Random.insideUnitSphere * speed + direction * Helpers.RandomBetween(.3f, 1.2f);
                vector.y += up * Helpers.RandomBetween(.4f, 1);
                Emit(k, point + vector * .02f, vector, size * Helpers.RandomBetween(.55f, 1.3f), life * Helpers.RandomBetween(.6f, 1.2f),
                    color);
            }
        }

        public static void Chunks(string mesh, Material mat, Vector3 point, int count, float speed, float size, Vector3 direction = default) =>
            Pieces(AssetLoader.Mesh(mesh), mat, point, count, speed, size, direction);

        static void Pieces(Mesh m, Material mat, Vector3 point, int count, float speed, float size, Vector3 direction)
        {
            Chunk chunk = null;
            foreach (var q in chunks)
            {
                if (q.mesh == m && q.material == mat)
                {
                    chunk = q;
                    break;
                }
            }

            if (chunk == null)
                chunks.Add(chunk = new Chunk { mesh = m, material = mat });
            for (int i = 0; i < count && chunk.bits.Count < 128; i++)
            {
                var vector = UnityEngine.Random.insideUnitSphere * speed + direction;
                vector.y = Mathf.Abs(vector.y) + speed * .5f;
                chunk.bits.Add(new Bit { position = point + UnityEngine.Random.insideUnitSphere * .12f, velocity = vector,
                    spin = UnityEngine.Random.insideUnitSphere * 700, rotation = UnityEngine.Random.rotation,
                    size = size * Helpers.RandomBetween(.5f, 1.2f), time = Helpers.RandomBetween(1.1f, 2.2f) });
            }
        }

        static Pop TakeFromPool(string key, Mesh mesh, System.Func<Material> mk)
        {
            if (!free.TryGetValue(key, out var st))
                free[key] = st = new Stack<Pop>();
            Pop pop;
            if (st.Count > 0)
            {
                pop = st.Pop();
                pop.gameObject.SetActive(true);
            }
            else
            {
                pop = new Pop { material = mk() };
                pop.gameObject = Helpers.NewObject(key, root, mesh, pop.material);
                pop.transform = pop.gameObject.transform;
                pop.renderer = pop.gameObject.GetComponent<MeshRenderer>();
            }

            pop.time = 0;
            pop.follow = null;
            pop.velocity = Vector3.zero;
            pops.Add(pop);
            return pop;
        }

        /// <summary>Expanding ring wall that shows how far a shockwave reaches.</summary>
        public static void Shock(Vector3 point, float radius, Color tint, float life = .45f, float height = .6f)
        {
            var effect = TakeFromPool("ring", MeshShapes.Ring, () => new Material(AssetLoader.EffectMaterial("", true)));
            effect.kind = 0;
            effect.transform.position = point + Vector3.up * .03f;
            effect.transform.rotation = Quaternion.identity;
            effect.a = radius;
            effect.b = height;
            effect.color = tint;
            effect.life = life;
            Place(effect);
            GroundRing(point, radius, tint, life);
        }

        public static void GroundRing(Vector3 point, float radius, Color tint, float life)
        {
            var effect = TakeFromPool("gring", MeshShapes.Disc, () => new Material(AssetLoader.EffectMaterial("fx_ring", true)));
            effect.kind = 1;
            effect.transform.position = point + Vector3.up * .04f;
            effect.transform.rotation = Quaternion.identity;
            effect.a = radius;
            effect.color = tint;
            effect.life = life;
            Place(effect);
        }

        /// <summary>Marks a danger spot on the floor that fills up until the attack lands.</summary>
        public static void Warn(Vector3 point, float radius, Color tint, float life)
        {
            var effect = TakeFromPool("warn", MeshShapes.Disc, () => new Material(AssetLoader.EffectMaterial("fx_ring", true)));
            effect.kind = 2;
            effect.transform.position = point + Vector3.up * .05f;
            effect.transform.rotation = Quaternion.identity;
            effect.a = radius;
            effect.color = tint;
            effect.life = life;
            Place(effect);
            var fromPool = TakeFromPool("warnin", MeshShapes.Disc, () => new Material(AssetLoader.EffectMaterial("fx_blob", true)));
            fromPool.kind = 3;
            fromPool.transform.position = point + Vector3.up * .045f;
            fromPool.transform.rotation = Quaternion.identity;
            fromPool.a = radius;
            fromPool.color = tint.Brighter(.55f);
            fromPool.life = life;
            Place(fromPool);
        }

        public static void Slash(Vector3 point, Quaternion rot, float size, Color tint, float life = .16f)
        {
            var effect = TakeFromPool("slash", MeshShapes.SlashArc, () => new Material(AssetLoader.EffectMaterial("fx_glow", true)));
            effect.kind = 4;
            effect.transform.position = point;
            effect.transform.rotation = rot;
            effect.a = size;
            effect.color = tint;
            effect.life = life;
            Place(effect);
        }

        public static void Ball(Vector3 point, float radius, Color tint, float life)
        {
            var effect = TakeFromPool("ball", MeshShapes.Sphere, () =>
            {
                var material = AssetLoader.Make("Barrier");
                return material;
            });
            effect.kind = 5;
            effect.transform.position = point;
            effect.a = radius;
            effect.color = tint;
            effect.life = life;
            Place(effect);
        }

        /// <summary>Jagged lightning between two points.</summary>
        public static void Bolt(Vector3 start, Vector3 end, Color tint, float width = .05f)
        {
            float length = Vector3.Distance(start, end);
            int count = Mathf.Clamp((int)(length / .35f), 2, 14);
            var startPoint = start;
            for (int i = 1; i <= count; i++)
            {
                var p1 = Vector3.Lerp(start, end, i / (float)count) + (i < count ? UnityEngine.Random.insideUnitSphere * .16f
                    : Vector3.zero);
                var effect = TakeFromPool("bolt", MeshShapes.Cube, () => new Material(AssetLoader.EffectMaterial("", true)));
                effect.kind = 6;
                effect.transform.position = (startPoint + p1) * .5f;
                effect.transform.rotation = Quaternion.LookRotation(p1 - startPoint + Vector3.up * 1e-4f);
                effect.a = (p1 - startPoint).magnitude;
                effect.b = width;
                effect.color = tint;
                effect.life = .16f;
                Place(effect);
                startPoint = p1;
            }

            Burst(T.Spark, end, 6, 2.5f, .05f, .3f, tint);
        }

        static void Place(Pop pop)
        {
            float progress = pop.time / pop.life;
            float e = 1 - (1 - progress) * (1 - progress);
            switch (pop.kind)
            {
                case 0:
                {
                    float radius = Mathf.Max(.05f, pop.a * e);
                    pop.transform.localScale = new Vector3(radius, pop.b * (1 - progress * .6f), radius);
                    pop.material.SetColor(ShaderIds.Color, pop.color.WithAlpha((1 - progress) * .75f));
                    break;
                }

                case 1:
                {
                    float radius = Mathf.Max(.1f, pop.a * 2.4f * e);
                    pop.transform.localScale = new Vector3(radius, 1, radius);
                    pop.material.SetColor(ShaderIds.Color, pop.color.WithAlpha(1 - progress));
                    break;
                }

                case 2:
                {
                    float radius = pop.a * 2.4f;
                    pop.transform.localScale = new Vector3(radius, 1, radius);
                    pop.material.SetColor(ShaderIds.Color, pop.color.WithAlpha(.55f + .45f * Mathf.Sin(pop.time * 22)));
                    break;
                }

                case 3:
                {
                    float radius = pop.a * 2.1f * progress;
                    pop.transform.localScale = new Vector3(radius, 1, radius);
                    pop.material.SetColor(ShaderIds.Color, pop.color.WithAlpha(.85f));
                    break;
                }

                case 4:
                    pop.transform.localScale = Vector3.one * pop.a * (.85f + .25f * e);
                    pop.material.SetColor(ShaderIds.Color, pop.color.WithAlpha(1 - progress));
                    break;
                case 5:
                    pop.transform.localScale = Vector3.one * pop.a * (.3f + .7f * e);
                    pop.material.SetColor(ShaderIds.Color, pop.color);
                    pop.material.SetFloat(ShaderIds.Amt, (1 - progress) * 1.6f);
                    break;
                case 6:
                    pop.transform.localScale = new Vector3(pop.b * (1 - progress), pop.b * (1 - progress), pop.a);
                    pop.material.SetColor(ShaderIds.Color, pop.color.WithAlpha(1));
                    break;
            }
        }

        public static void Number(Vector3 point, string line, Color tint, float size)
        {
            if (!SaveSystem.Data.hitNumbers)
                return;
            DamageNumber damageNumber;
            if (freeNum.Count > 0)
            {
                damageNumber = freeNum.Pop();
            }
            else if (nums.Count > 14)
            {
                damageNumber = nums[0];
                nums.RemoveAt(0);
            }
            else
            {
                var created = new GameObject("num");
                created.transform.SetParent(root, false);
                var textMeshPro = created.AddComponent<TMPro.TextMeshPro>();
                textMeshPro.font = AssetLoader.font;
                textMeshPro.alignment = TMPro.TextAlignmentOptions.Center;
                textMeshPro.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
                textMeshPro.rectTransform.sizeDelta = new Vector2(2, .5f);
                if (AssetLoader.fontOut)
                    textMeshPro.fontSharedMaterial = AssetLoader.fontOut;
                Helpers.Plain(textMeshPro.renderer);
                damageNumber = new DamageNumber { label = textMeshPro };
            }

            damageNumber.label.gameObject.SetActive(true);
            damageNumber.label.text = line;
            damageNumber.label.color = tint;
            damageNumber.label.fontSize = 2.1f;
            damageNumber.time = 0;
            damageNumber.position = point;
            damageNumber.velocity = new Vector3(Helpers.RandomBetween(-.5f, .5f), 1.7f, Helpers.RandomBetween(-.5f, .5f));
            damageNumber.size = size;
            nums.Add(damageNumber);
        }

        public static void Boom(Vector3 point, float radius, Color color)
        {
            Shock(new Vector3(point.x, Mathf.Max(0, point.y - .3f), point.z), radius, color, .4f, .9f);
            Ball(point, radius * .75f, color.Brighter(.8f), .28f);
            Burst(T.Glow, point, 14, 3.5f * radius * .4f, .35f * radius * .4f, .4f, color);
            Burst(T.Smoke, point, 9, 1.8f, .8f, 1f, new Color(.30f, .27f, .26f, .6f), default, 1.2f);
            Burst(T.Spark, point, 16, 6, .08f, .5f, color);
            Atmosphere.AddFlash(point, color.Brighter(3), radius * 2.6f, .35f);
        }

        public static void HitSparks(Vector3 point, Vector3 delta, Color color, float pow)
        {
            Emit(T.Star, point, Vector3.zero, .16f + .16f * pow, .10f, Color.Lerp(color, Color.white, .5f).WithAlpha(.7f));
            Burst(T.Spark, point, 4 + (int)(7 * pow), 2 + 3 * pow, .05f, .32f, color, delta * (2 + 2 * pow));
            Atmosphere.AddFlash(point, color.Brighter(.7f), 2.2f, .12f);
        }

        public static void Dust(Vector3 point, int count, float radius, Color color)
        {
            for (int i = 0; i < count; i++)
            {
                var delta = Helpers.OnCircle(Helpers.RandomBetween(0, 6.28f), 1);
                Emit(T.Smoke, point + delta * radius * .3f,
                    delta * radius * Helpers.RandomBetween(1, 2) + Vector3.up * Helpers.RandomBetween(.1f, .6f),
                    Helpers.RandomBetween(.25f, .55f), Helpers.RandomBetween(.5f, 1), color);
            }
        }

    }
}
