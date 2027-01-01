using System.Collections.Generic;
using UnityEngine;

namespace BB
{
    /// <summary>Mood of the current place: fog, light on characters, and short light flashes.</summary>
    public static class Atmosphere
    {
        public static Biome biome = Biome.Camp;
        public static readonly List<LightSource> lights = new List<LightSource>();
        struct Flash
        {
            public Vector3 position;
            public Color color;
            public float radius, time, life;
            public Transform follow;
        }

        static readonly List<Flash> flashes = new List<Flash>();
        static readonly Vector4[] lightPositions = new Vector4[6];
        static readonly Vector4[] lightColors = new Vector4[6];
        static float bright = 1;
        static float brightTo = 1;
        static Color fog;
        static float fogD;
        public static float gloom;
        public static float dim;
        public static float lantern = 1;
        public static Color haze = Color.black;
        public static void Use(Biome b, bool now = true)
        {
            biome = b;
            SoundPlayer.Echo(b);
            if (now)
            {
                fog = b.fog;
                fogD = b.fogD;
            }

            if (PlayerMovement.Instance != null)
                PlayerMovement.Instance.camera.backgroundColor = b.fog;
        }

        public static void Clear()
        {
            lights.Clear();
            flashes.Clear();
        }

        public static void AddFlash(Vector3 point, Color tint, float range, float life, Transform follow = null)
        {
            if (flashes.Count > 14)
                flashes.RemoveAt(0);
            flashes.Add(new Flash { position = point, color = tint, radius = range, time = 0, life = life, follow = follow });
        }

        public static void Tick(float deltaTime)
        {
            fog = Color.Lerp(fog, biome.fog, Helpers.Damp(2, deltaTime));
            fogD = Mathf.Lerp(fogD, biome.fogD, Helpers.Damp(2, deltaTime));
            bright = Mathf.MoveTowards(bright, 1 - Mathf.Max(gloom, dim), deltaTime);
            Shader.SetGlobalVector(ShaderIds.Fog, new Vector4(fog.r + haze.r, fog.g + haze.g, fog.b + haze.b, fogD));
            Shader.SetGlobalVector(ShaderIds.Fog2,
                new Vector4(biome.IsCamp ? 12 : 5, biome.IsCamp ? -5 : .35f, .5f, bright * biome.bright));
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                var flash = flashes[i];
                flash.time += deltaTime;
                if (flash.follow)
                    flash.position = flash.follow.position;
                if (flash.time >= flash.life)
                {
                    flashes.RemoveAt(i);
                    continue;
                }

                flashes[i] = flash;
            }

            for (int i = 0; i < 6; i++)
            {
                lightPositions[i] = new Vector4(0, -500, 0, 1);
                lightColors[i] = Vector4.zero;
            }

            if (PlayerMovement.Instance != null && !biome.IsCamp)
            {
                lightPositions[0] = WithW(PlayerMovement.Instance.head + Vector3.up * .3f, 1 / 5.5f);
                lightColors[0] = new Vector4(.24f, .22f, .20f, 0) * lantern;
            }

            int k = 1;
            for (int i = flashes.Count - 1; i >= 0 && k < 6; i--, k++)
            {
                var flash = flashes[i];
                float a = 1 - flash.time / flash.life;
                lightPositions[k] = WithW(flash.position, 1 / flash.radius);
                lightColors[k] = new Vector4(flash.color.r, flash.color.g, flash.color.b, 0) * a;
            }

            Shader.SetGlobalVectorArray(ShaderIds.DynP, lightPositions);
            Shader.SetGlobalVectorArray(ShaderIds.DynC, lightColors);
        }

        static Vector4 WithW(Vector3 point, float width) => new Vector4(point.x, point.y, point.z, width);
        /// <summary>Lights a moving object from the two strongest nearby torches.</summary>
        static Color Softer(Color light)
        {
            float gray = (light.r + light.g + light.b) / 3;
            return Color.Lerp(light, new Color(gray, gray, gray, light.a), .30f);
        }

        public static void Probe(Vector3 point, Material material)
        {
            Vector3 d0 = new Vector3(.3f, .8f, .4f);
            Vector3 d1 = new Vector3(-.5f, .3f, -.6f);
            Color c0 = Color.black;
            Color c1 = Color.black;
            Color rest = Color.black;
            float b0 = 0;
            float b1 = 0;
            for (int i = 0; i < lights.Count; i++)
            {
                var light = lights[i];
                var delta = light.position - point;
                float squaredLength = delta.sqrMagnitude;
                if (squaredLength > light.range * light.range)
                    continue;
                float radius = Mathf.Sqrt(squaredLength);
                float a = 1 - radius / light.range;
                a = a * a * 1.5f / (1 + squaredLength * .10f);
                float width = a * (light.color.r + light.color.g + light.color.b);
                delta /= Mathf.Max(radius, .01f);
                delta.y = Mathf.Max(delta.y, .12f);
                if (width > b0)
                {
                    rest += c1 * .5f;
                    b1 = b0;
                    c1 = c0;
                    d1 = d0;
                    b0 = width;
                    c0 = light.color * a;
                    d0 = delta;
                }
                else if (width > b1)
                {
                    rest += c1 * .5f;
                    b1 = width;
                    c1 = light.color * a;
                    d1 = delta;
                }
                else
                {
                    rest += light.color * (a * .5f);
                }
            }

            if (biome.IsCamp)
            {
                c0 += new Color(.20f, .17f, .18f);
                if (b0 < .05f)
                    d0 = new Vector3(.3f, .75f, .55f);
            }

            var moon = World.Moonlight;
            if (moon.g > 0)
            {
                rest += c1 * .5f + moon * .16f;
                c1 = moon;
                d1 = World.MoonDirection;
            }

            // full torchlight would turn brown wood orange
            c0 = Softer(c0);
            c1 = Softer(c1);
            rest = Softer(rest);
            material.SetVector(ShaderIds.D0, d0.normalized);
            material.SetVector(ShaderIds.D1, d1.normalized);
            material.SetColor(ShaderIds.C0, c0 * bright);
            material.SetColor(ShaderIds.C1, c1 * bright);
            material.SetColor(ShaderIds.Amb, (biome.sky * 1.15f + rest) * bright);
            material.SetColor(ShaderIds.AmbG, (biome.ground * 1.1f + rest * .7f) * bright);
        }
    }
}
