Shader "BB/Fx"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Color ("Colour", Color) = (1,1,1,1)
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Destination blend (1 = glow, 10 = normal)", Float) = 1
        _Add ("1 = glow, 0 = normal", Float) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZT ("Depth test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha [_Dst], Zero One ZWrite Off ZTest [_ZT] Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "BB.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; half4 _Color; half _Add, _Dst, _ZT;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float3 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 wp = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(wp); o.c = i.c * _Color; o.uv = float3(TRANSFORM_TEX(i.uv, _MainTex), FogAmt(wp)); return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half4 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy) * i.c;
                c.rgb = lerp(c.rgb, _BBFog.rgb, i.uv.z * (1 - _Add)); c.a *= 1 - i.uv.z * _Add; return c;
            }
            ENDHLSL
        }
    }
}
