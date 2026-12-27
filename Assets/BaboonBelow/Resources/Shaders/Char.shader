Shader "BB/Char"
{
    Properties
    {
        _MainTex ("Colour (tint mask in alpha)", 2D) = "white" {}
        _PackTex ("Normal RG, glow B, gloss A", 2D) = "gray" {}
        _DetTex ("Close-up detail: normal RG, shade B", 2D) = "linearGrey" {}
        _DetS ("Close-up detail repeats", Float) = 1
        _Tint ("Tint", Color) = (1,1,1,1)
        _TintOn ("Tint amount", Float) = 0
        _Glow ("Glow colour", Color) = (1,1,1,1)
        _Flash ("Hit flash", Color) = (1,1,1,0)
        _Rim ("Rim colour", Color) = (.35,.4,.5,1)
        _Dis ("Dissolve", Float) = 0
        _DisCol ("Dissolve edge", Color) = (1,.6,.2,1)
        _Bump ("Bump", Float) = 1
        _Mul ("Darken", Color) = (1,1,1,1)
        _Amb ("Sky light", Color) = (.35,.35,.4,1)
        _AmbG ("Ground light", Color) = (.15,.13,.12,1)
        _D0 ("Light 1 direction", Vector) = (.4,.7,.5,0)
        _C0 ("Light 1 colour", Color) = (1,.9,.75,1)
        _D1 ("Light 2 direction", Vector) = (-.5,.3,-.6,0)
        _C1 ("Light 2 colour", Color) = (.2,.25,.35,1)
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Cull [_Cull]
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "BB.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_PackTex); SAMPLER(sampler_PackTex); TEXTURE2D(_DetTex); SAMPLER(sampler_DetTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; half4 _Tint, _Glow, _Flash, _Rim, _DisCol, _Amb, _AmbG, _C0, _C1, _Mul; float4 _D0, _D1; float _DetS; half _TintOn, _Dis, _Bump, _Cull;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half3 n : TEXCOORD1; half4 t : TEXCOORD2; half4 v : TEXCOORD3; half3 dyn : TEXCOORD4; float3 op : TEXCOORD5; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 wp = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(wp); o.uv = i.uv; o.n = TransformObjectToWorldNormal(i.n); o.t = half4(TransformObjectToWorldDir(i.t.xyz), i.t.w * GetOddNegativeScale());
                o.v = half4(normalize(_WorldSpaceCameraPos - wp), FogAmt(wp)); o.dyn = DynLight(wp, o.n, .35); o.op = i.p.xyz; return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv), p = SAMPLE_TEXTURE2D(_PackTex, sampler_PackTex, i.uv); half3 dt = (SAMPLE_TEXTURE2D(_DetTex, sampler_DetTex, i.uv * _DetS).rgb * 2 - 1) * (1 - p.b); a.rgb *= 1 + dt.b * .42;
                half3 edge = 0;
                if (_Dis > .001)
                {
                    float3 q = floor(i.op * 26); half h = frac(sin(dot(q, float3(12.99, 78.23, 37.7))) * 43758.5) * .45 + frac(sin(dot(floor(i.op * 11), float3(39.3, 11.1, 83.1))) * 24634.6) * .55;
                    clip(h - _Dis); edge = _DisCol.rgb * saturate(1 - (h - _Dis) * 7) * 2;
                }
                half3 col = lerp(a.rgb, dot(a.rgb, half3(.4, .45, .15)) * _Tint.rgb * 2.1, a.a * _TintOn) * _Mul.rgb;
                half3 gn = normalize(i.n); gn *= _Cull < .5 && dot(gn, i.v.xyz) < 0 ? -1 : 1; half3 t = normalize(i.t.xyz), b = cross(gn, t) * i.t.w; half2 nx = (p.rg * 2 - 1 + dt.rg * .6) * _Bump; half3 n = normalize(t * nx.x + b * nx.y + gn * sqrt(saturate(1 - dot(nx, nx)) + .05)); half3 v = normalize(i.v.xyz);
                half d0 = saturate(dot(n, _D0.xyz) * .7 + .3), d1 = saturate(dot(n, _D1.xyz) * .7 + .3); half3 light = lerp(_AmbG.rgb, _Amb.rgb, n.y * .5 + .5) + _C0.rgb * d0 * d0 + _C1.rgb * d1 * d1 + i.dyn;
                half g = p.a, sp = pow(saturate(dot(n, normalize(v + _D0.xyz))), 6 + 60 * g) * g * 1.1, rim = pow(1 - saturate(dot(n, v)), 3);
                half3 r = col * light + _C0.rgb * sp + rim * _Rim.rgb * (light * .6 + .25) + a.rgb * _Glow.rgb * p.b * (.42 + 1.3 * pow(saturate(dot(n, v)), 1.5)) + edge;
                r = lerp(r, _Flash.rgb, _Flash.a * (.55 + .45 * rim)); return half4(lerp(r, _BBFog.rgb, i.v.w * .85), 1);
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
