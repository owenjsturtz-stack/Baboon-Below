using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Loads models, textures, sounds and shaders once and keeps them.</summary>
    public static class AssetLoader
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        static readonly Dictionary<string, string> kits = new Dictionary<string, string>();
        /// <summary>The set of models one belongs to, for example Props or Hall.</summary>
        public static string KitOf(string name) => kits.TryGetValue(name, out var key) ? key : "";
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static readonly Dictionary<string, Shader> shaders = new Dictionary<string, Shader>();
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        public static TMPro.TMP_FontAsset font;
        public static Material fontOut, fontOver;
        public static void Init()
        {
            meshes.Clear();
            textures.Clear();
            clips.Clear();
            shaders.Clear();
            mats.Clear();
            foreach (var kit in new[] { "Items", "Props", "Hall", "Gear", "Machine", "Owner", "Decor", "Staff", "Camera", "Ruins", "Camp" })
            {
                foreach (var mesh in Resources.LoadAll<Mesh>("Models/" + kit))
                {
                    meshes[mesh.name] = mesh;
                    kits[mesh.name] = kit;
                }
            }

            foreach (var clip in Resources.LoadAll<AudioClip>("Audio"))
                clips[clip.name] = clip;
            font = Resources.Load<TMPro.TMP_FontAsset>("Fonts/Bangers");
            if (!font)
            {
                font = TMPro.TMP_Settings.defaultFontAsset;
            }
            else
            {
                fontOut = Resources.Load<Material>("Fonts/Bangers Outline");
                fontOver = Resources.Load<Material>("Fonts/Bangers Over");
            }
        }

        /// <summary>Whether a model or a texture is there at all.</summary>
        public static bool Exists(string name) => meshes.ContainsKey(name);
        public static bool HasTex(string name)
        {
            if (!textures.TryGetValue(name, out var texture))
            {
                texture = Resources.Load<Texture2D>("Tex/" + name);
                if (!texture)
                    return false;
                textures[name] = texture;
            }

            return texture;
        }

        /// <summary>False only in tests without a graphics chip.</summary>
        public static readonly bool Draws = SystemInfo.supportsInstancing;
        public static Mesh Mesh(string name)
        {
            if (!meshes.TryGetValue(name, out var mesh))
            {
                Debug.LogError("Missing model " + name);
                meshes[name] = mesh = MeshShapes.Cube;
            }

            return mesh;
        }

        public static Texture2D Texture(string name)
        {
            if (!textures.TryGetValue(name, out var texture))
            {
                texture = Resources.Load<Texture2D>("Tex/" + name);
                if (!texture)
                    Debug.LogError("Missing texture " + name);
                textures[name] = texture;
            }

            return texture;
        }

        public static AudioClip Clip(string name)
        {
            if (!clips.TryGetValue(name, out var clip))
            {
                clip = Resources.Load<AudioClip>("Audio/" + name);
                if (!clip)
                    Debug.LogError("Missing sound " + name);
                clips[name] = clip;
            }

            return clip;
        }

        public static Shader Shader(string name)
        {
            if (!shaders.TryGetValue(name, out var shader))
            {
                shader = Resources.Load<Shader>("Shaders/" + name);
                if (!shader)
                    Debug.LogError("Missing shader " + name);
                shaders[name] = shader;
            }

            return shader;
        }

        /// <summary>Fine grit that shows up close, for big things that share one picture.</summary>
        public static void Detail(Material material)
        {
            material.SetTexture(ShaderIds.Det, Texture("detail_n"));
            material.SetFloat(ShaderIds.DetS, 40);
        }

        /// <summary>A shared lit material for a model made with the art kit.</summary>
        public static Material Char(string set, bool unique = false)
        {
            string key = "char/" + set;
            if (!unique && mats.TryGetValue(key, out var material))
                return material;
            material = new Material(Shader("Char"))
            {
                name = set,
                enableInstancing = true
            };
            material.SetTexture(ShaderIds.Main, Texture(set + "_a"));
            material.SetTexture(ShaderIds.Pack, Texture(set + "_n"));
            if (set == "Props" || set == "Hall" || set == "Decor")
                Detail(material);
            if (!unique)
                mats[key] = material;
            return material;
        }

        public static Material Flat(Color color, float glow = 0)
        {
            string key = "flat/" + ColorUtility.ToHtmlStringRGBA(color) + glow;
            if (mats.TryGetValue(key, out var material))
                return material;
            material = new Material(Shader("Char"))
            {
                name = "flat",
                enableInstancing = true
            };
            material.SetTexture(ShaderIds.Main, Texture2D.whiteTexture);
            material.SetTexture(ShaderIds.Pack, FlatPack);
            material.SetColor(ShaderIds.Tint, color.Brighter(1 / 2.1f));
            material.SetFloat(ShaderIds.TintOn, 1);
            material.SetFloat(ShaderIds.Bump, 0);
            Even(material);
            if (glow > 0)
                material.SetColor(ShaderIds.Amb, color.Brighter(glow));
            mats[key] = material;
            return material;
        }

        /// <summary>Soft, even light, so signs and buttons are always easy to read.</summary>
        /// <summary>One colour in the even light of the signs, for cloth and paper.</summary>
        public static Material Cloth(Color color)
        {
            string key = "cloth/" + ColorUtility.ToHtmlStringRGBA(color);
            if (mats.TryGetValue(key, out var material))
                return material;
            material = new Material(Flat(color));
            Even(material);
            return mats[key] = material;
        }

        static void Even(Material material)
        {
            material.SetColor(ShaderIds.Amb, new Color(.86f, .84f, .82f));
            material.SetColor(ShaderIds.AmbG, new Color(.62f, .58f, .56f));
            material.SetVector(ShaderIds.D0, new Vector4(-.35f, .8f, -.48f, 0));
            material.SetColor(ShaderIds.C0, new Color(.42f, .38f, .32f));
            material.SetColor(ShaderIds.C1, Color.black);
            material.SetColor(ShaderIds.Rim, new Color(.10f, .10f, .10f));
        }

        /// <summary>Painted wooden planks for signs.</summary>
        public static Material Wood(Color color)
        {
            string key = "wood/" + ColorUtility.ToHtmlStringRGBA(color);
            if (mats.TryGetValue(key, out var material))
                return material;
            material = Char("wood", true);
            Even(material);
            material.SetColor(ShaderIds.Mul, color);
            mats[key] = material;
            return material;
        }

        /// <summary>Wood with a coat of paint. The grain still shows through.</summary>
        public static Material Painted(Color color)
        {
            string key = "painted/" + ColorUtility.ToHtmlStringRGBA(color);
            if (mats.TryGetValue(key, out var material))
                return material;
            material = Char("wood", true);
            Even(material);
            material.SetColor(ShaderIds.Tint, color);
            material.SetFloat(ShaderIds.TintOn, 1.15f);
            // bare wood is dark, so paint on it needs more light
            material.SetColor(ShaderIds.Mul, new Color(1.6f, 1.6f, 1.6f));
            mats[key] = material;
            return material;
        }

        /// <summary>A box of carved models in even light, for boards and menus that have to be easy to read everywhere.</summary>
        public static Material Carved(string kit, float bright = 1)
        {
            string key = "carved/" + kit + bright;
            if (mats.TryGetValue(key, out var material))
                return material;
            material = Char(kit, true);
            Even(material);
            // a little warmer than daylight, like everything that stands near a lantern
            material.SetColor(ShaderIds.Mul, new Color(bright * 1.04f, bright * .95f, bright * .84f));
            mats[key] = material;
            return material;
        }

        static Texture2D flatPack;
        public static Texture2D FlatPack
        {
            get
            {
                if (!flatPack)
                {
                    flatPack = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                    var color = new Color(.5f, .5f, 0, .25f);
                    flatPack.SetPixels(new[] { color, color, color, color });
                    flatPack.Apply();
                }

                return flatPack;
            }
        }

        /// <summary>Glow (additive) or normal see-through material.</summary>
        public static Material EffectMaterial(string text, bool add = true, int zt = 4)
        {
            string key = "fx/" + text + add + zt;
            if (mats.TryGetValue(key, out var material))
                return material;
            material = new Material(Shader("Fx"))
            {
                name = "fx " + text
            };
            material.SetTexture(ShaderIds.Main, text == "" ? Texture2D.whiteTexture : Texture(text));
            material.SetFloat(ShaderIds.Dst, add ? 1 : 10);
            material.SetFloat(ShaderIds.Add, add ? 1 : 0);
            material.SetFloat(ShaderIds.ZT, zt);
            mats[key] = material;
            return material;
        }

        public static Material Make(string shader, string key = null)
        {
            if (key != null && mats.TryGetValue(key, out var material))
                return material;
            material = new Material(Shader(shader))
            {
                name = key ?? shader
            };
            if (material.HasProperty(ShaderIds.Noise))
                material.SetTexture(ShaderIds.Noise, Texture("fx_noise"));
            if (key != null)
                mats[key] = material;
            return material;
        }
    }
}
