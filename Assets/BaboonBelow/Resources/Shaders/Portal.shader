Shader "BB/Portal"
{
    Properties { _NoiseTex ("Noise", 2D) = "gray" {} _Color ("Colour", Color) = (.3,.9,.6,1) _Core ("Heart", Color) = (.9,1,.9,1) _Amt ("Power", Float) = 1 _Round ("1 = round, 0 = square", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-5" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "BB.hlsl"
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _Color; half4 _Core; half _Amt; half _Round;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; float3 uv : TEXCOORD0; float2 par : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 wp = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(wp); o.uv = float3(i.uv * 2 - 1, 1 - FogAmt(wp));
                float3 v = TransformWorldToObjectDir(_WorldSpaceCameraPos - wp); o.par = -v.xy / max(.35, abs(v.z)); return o;
            }
            // two layers of smoke twisting into the middle, the inner one lies deeper
            half2 Twist(float2 q, float t) { float r = length(q) + .02, a = atan2(q.y, q.x) / 6.28318; half x = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, float2(a * 2 + r * .75 - t * .05, r * .42 + t * .10), 1).r, y = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, float2(a * 3 + r * 1.15 - t * .08, r * .62 + t * .16), 1).g; return half2(saturate(1 - abs(x - y) * 4.2), x); }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float2 q = i.uv.xy; half r = length(q), e = _Round > .5 ? r : max(abs(q.x), abs(q.y)); float t = _Time.y; half2 a = Twist(q, t), b = Twist(q * .8 + i.par * .16, t * .7 + 7);
                half rim = smoothstep(.60, 1.0, e), heart = saturate(1 - r * 1.35); half3 c = _Color.rgb * (a.x * a.x * (.35 + .75 * r) + b.x * b.x * .45 * (1 - r * .5) + rim * rim * 1.3 + .10 + .10 * a.y) + _Core.rgb * (heart * heart * (.55 + .12 * sin(t * 1.7)) + a.x * a.x * a.x * .35);
                half al = saturate((1 - e) * 16); return half4(c * (_Amt * al * i.uv.z), al * .94);
            }
            ENDHLSL
        }
    }
}
