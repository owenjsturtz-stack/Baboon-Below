Shader "BB/Lava"
{
    Properties { _MainTex ("Colour", 2D) = "white" {} _NoiseTex ("Noise", 2D) = "gray" {} _Tint ("Tint", Color) = (1,1,1,1) _Flow ("Speed", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "BB.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; half4 _Tint; half _Flow;
            CBUFFER_END
            struct A { float4 p : POSITION; half4 c : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; float4 uv : TEXCOORD0; half4 c : COLOR; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 wp = TransformObjectToWorld(i.p.xyz); wp.y += sin(_Time.y * 1.3 + wp.x * .9 + wp.z * .7) * .035; o.p = TransformWorldToHClip(wp); o.uv = float4(wp.xz * .22, FogAmt(wp), 0); o.c = i.c; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); half2 n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.uv.xy * .6 + _Time.x * .35 * _Flow).ba; float2 u = i.uv.xy + (n - .5) * .16 + float2(_Time.x * .25, _Time.x * .14) * _Flow;
                half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, u).rgb * _Tint.rgb; c *= .8 + .55 * n.y + i.c.r * 1.1; return half4(lerp(c, _BBFog.rgb, i.uv.z * .7), 1);
            }
            ENDHLSL
        }
    }
}
