Shader "BB/Film"
{
    // the live picture on the film camera and in the game window of a PC
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
        _Mirror ("1 = like a mirror", Float) = 0
        _Flash ("White flash", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "BB.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; half _Mirror, _Flash;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.p = TransformWorldToHClip(TransformObjectToWorld(i.p.xyz)); o.uv = i.uv; if (_Mirror > .5) o.uv.x = 1 - o.uv.x; return o; }
            half4 frag(V i) : SV_Target { UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb; return half4(lerp(c, 1, _Flash), 1); }
            ENDHLSL
        }
    }
}
