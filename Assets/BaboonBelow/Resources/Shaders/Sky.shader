Shader "BB/Sky"
{
    Properties { _Top ("Top", Color) = (.05,.07,.18,1) _Mid ("Middle", Color) = (.25,.16,.32,1) _Low ("Horizon", Color) = (.95,.48,.28,1) _Moon ("Moon direction", Vector) = (.3,.5,.8,0) _NoiseTex ("Noise", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType"="Background" "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "BB.hlsl"
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
            half4 _Top, _Mid, _Low; float4 _Moon;
            CBUFFER_END
            struct A { float4 p : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 p : SV_POSITION; float3 d : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.d = i.p.xyz; o.p = TransformWorldToHClip(i.p.xyz + _WorldSpaceCameraPos); return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float3 d = normalize(i.d); half h = d.y; half3 c = lerp(_Low.rgb, _Mid.rgb, smoothstep(-.02, .22, h)); c = lerp(c, _Top.rgb, smoothstep(.15, .75, h));
                float2 u = d.xz / (abs(h) + .35); half2 n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, u * .23 + _Time.x * .02).ba; c += _Low.rgb * smoothstep(.52, .8, n.x) * .28 * smoothstep(0, .2, h) * smoothstep(.9, .3, h);
                float2 g = u * 42; float2 id = floor(g); half s = Hash(id); float2 f = frac(g) - .5; half star = step(.965, s) * saturate(1 - length(f) * 3.4) * smoothstep(.12, .5, h) * (.6 + .4 * sin(_Time.y * (1 + s * 3) + s * 90)); c += star * star * 1.4;
                float m = dot(d, normalize(_Moon.xyz)); c += half3(1, .93, .8) * (smoothstep(.9965, .9972, m) * (.8 + .2 * n.y) + pow(saturate(m), 160) * .30 + pow(saturate(m), 14) * .045); return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
