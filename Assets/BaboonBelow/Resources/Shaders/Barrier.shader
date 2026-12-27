Shader "BB/Barrier"
{
    Properties { _NoiseTex ("Noise", 2D) = "gray" {} _Color ("Colour", Color) = (.4,.8,1,1) _Amt ("Amount", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+2" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "BB.hlsl"
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _Color; half _Amt;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; float3 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 wp = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(wp); o.uv = float3(i.uv, 1 - FogAmt(wp)); return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half2 n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.uv.xy * float2(.9, .7) + float2(_Time.x * .8, -_Time.x * 2.6)).rg, m = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.uv.xy * float2(1.7, 1.1) + float2(-_Time.x * 1.1, _Time.x * 1.9)).gr;
                half v = saturate(1 - abs(n.x - m.x) * 5.5), e = pow(saturate(abs(i.uv.x * 2 - 1)), 6) + pow(saturate(1 - i.uv.y * 3), 2) * .8; half3 c = _Color.rgb * (v * v * .75 + e * .8 + .10) * _Amt * i.uv.z; return half4(c, 0);
            }
            ENDHLSL
        }
    }
}
