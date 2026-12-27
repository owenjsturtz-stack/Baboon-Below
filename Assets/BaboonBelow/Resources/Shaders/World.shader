Shader "BB/World"
{
    Properties
    {
        _MainTex ("Colour (height in alpha)", 2D) = "white" {}
        _PackTex ("Normal RG, glow B, gloss A", 2D) = "gray" {}
        _LayTex ("Moss layer", 2D) = "black" {}
        _DetTex ("Close-up detail: normal RG, shade B", 2D) = "linearGrey" {}
        _DetS ("Close-up detail repeats", Float) = 1
        _Tint ("Tint", Color) = (1,1,1,1)
        _Glow ("Glow colour", Color) = (1,1,1,1)
        _Lay ("Layer strength", Float) = 1
        _Spec ("Shine", Float) = 1
        _Bump ("Bump", Float) = 1
        _Facet ("Shape glowing parts", Float) = 0
        _Stone ("Turned to stone", Float) = 0
        [NoScaleOffset] _EnvTex ("Picture of the room for shiny floors", Cube) = "black" {}
        [NoScaleOffset] _WetTex ("Puddles", 2D) = "black" {}
        _EnvC ("Room centre, strength", Vector) = (0,0,0,0)
        _EnvH ("Room half size, puddles", Vector) = (1,1,1,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_local _ _ENV
            #include "BB.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_PackTex); SAMPLER(sampler_PackTex); TEXTURE2D(_LayTex); SAMPLER(sampler_LayTex); TEXTURE2D(_DetTex); SAMPLER(sampler_DetTex);
            #if _ENV
            TEXTURECUBE(_EnvTex); SAMPLER(sampler_EnvTex); TEXTURE2D(_WetTex); SAMPLER(sampler_WetTex);
            #endif
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; half4 _Tint; half4 _Glow; half _Lay; half _Spec; half _Bump; half _Facet; half _Stone; float _DetS; float4 _EnvC; float4 _EnvH;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; half4 c : COLOR; float2 uv : TEXCOORD0; float4 l : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half4 light : TEXCOORD1; half4 lts : TEXCOORD2; half4 vts : TEXCOORD3; half3 dyn : TEXCOORD4;
            #if _ENV
                float3 wp : TEXCOORD5;
            #endif
                UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 wp = TransformObjectToWorld(i.p.xyz); half3 n = normalize(TransformObjectToWorldDir(i.n)); half3 t = normalize(TransformObjectToWorldDir(i.t.xyz)); half3 b = cross(n, t) * i.t.w;
                o.p = TransformWorldToHClip(wp); o.uv = i.uv;
                half fl = 1 + .05 * sin(_Time.y * 9 + wp.x * 1.7) * sin(_Time.y * 5.3 + wp.z * 1.3);
                o.light = half4(Dec(i.c.rgb) * fl * _BBFog2.w, i.c.a); o.lts = half4(dot(i.l.xyz, t), dot(i.l.xyz, b), dot(i.l.xyz, n), i.l.w);
                float3 v = normalize(_WorldSpaceCameraPos - wp); o.vts = half4(dot(v, t), dot(v, b), dot(v, n), FogAmt(wp)); o.dyn = DynLight(wp, n, .25);
            #if _ENV
                o.wp = wp;
            #endif
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv), p = SAMPLE_TEXTURE2D(_PackTex, sampler_PackTex, i.uv), l = SAMPLE_TEXTURE2D(_LayTex, sampler_LayTex, i.uv * 1.37); half3 dt = (SAMPLE_TEXTURE2D(_DetTex, sampler_DetTex, i.uv * _DetS).rgb * 2 - 1) * (1 - p.b); a.rgb *= (1 + dt.b * .42) * (1 - p.b * .74 * (1 - saturate(i.lts.w)));
                half m = saturate((i.light.a * 2.1 * _Lay + l.a * .55 - a.a * .75 - .35) * 4.5); half2 nx = (p.rg * 2 - 1 + dt.rg * .6) * (1 - m * .7) * _Bump; half3 col = lerp(lerp(a.rgb * _Tint.rgb, half3(.34, .325, .30) + dot(a.rgb, half3(.3, .5, .2)) * .42, _Stone), l.rgb, m); half gl = p.a * (1 - m * .8) * (1 - _Stone * .8);
            #if _ENV
                half pud = saturate((SAMPLE_TEXTURE2D(_WetTex, sampler_WetTex, i.wp.xz * .083).r * 1.5 + (.5 - a.a) * .55 - .86) * 6) * _EnvH.w; nx *= 1 - pud * .93; col *= 1 - pud * .52; gl = lerp(gl, .95, pud);
            #endif
                half3 L = i.lts.xyz; half d = max(.12, 1 + dot(nx, L.xy) * 1.5 - dot(nx, nx) * .25); half3 light = i.light.rgb * d + i.dyn * (1 + dot(nx, i.vts.xy) * .8);
                half3 h = normalize(normalize(i.vts.xyz) + L + half3(0, 0, .15)); half s = pow(saturate(dot(normalize(half3(nx * 1.2, 1)), h)), 26) * gl * _Spec;
                half3 r = col * light + light * s * .9 + a.rgb * _Glow.rgb * (p.b * (1 - m) * i.lts.w) * lerp(1, .22 + 1.05 * pow(saturate(dot(normalize(half3(nx, 1)), normalize(i.vts.xyz))), 1.5), _Facet);
            #if _ENV
                half3 vt = normalize(i.vts.xyz), nt = normalize(half3(nx * .55, 1)), rt = 2 * dot(nt, vt) * nt - vt; float3 rw = float3(rt.x, abs(rt.z) + .01, rt.y) + 1e-4; float3 mid = float3(_EnvC.x, _EnvH.y, _EnvC.z); float3 ia = (mid + _EnvH.xyz - i.wp) / rw, ib = (mid - _EnvH.xyz - i.wp) / rw, im = max(ia, ib);
                half f1 = 1 - saturate(vt.z), f2 = f1 * f1; half3 env = SAMPLE_TEXTURECUBE_LOD(_EnvTex, sampler_EnvTex, i.wp + rw * min(min(im.x, im.y), im.z) - _EnvC.xyz, (1 - gl) * 4.5).rgb; r += env * (gl * gl * _EnvC.w * (.07 + .90 * f2 * f2)) * _BBFog2.w;
            #endif
                return half4(lerp(r, _BBFog.rgb, i.vts.w), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "BB.hlsl"
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformObjectToHClip(i.p.xyz); return o; }
            half4 frag(V i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
