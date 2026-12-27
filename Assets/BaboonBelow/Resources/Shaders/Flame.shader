Shader "BB/Flame"
{
    Properties { _NoiseTex ("Noise", 2D) = "gray" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" }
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
            // position = centre, uv = corner, uv1 = size, kind (0 flame, 1 halo), phase
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; float4 k : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 p : SV_POSITION; half4 c : COLOR; float4 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); float3 c = TransformObjectToWorld(i.p.xyz), v = normalize(_WorldSpaceCameraPos - c), r = normalize(cross(float3(0, 1, 0), v) + float3(1e-5, 0, 0)), u = i.k.y > .5 ? cross(v, r) : float3(0, 1, 0);
                float s = i.k.x * (1 + .06 * sin(_Time.y * 11 + i.k.z * 20)); float3 wp = c + (r * i.uv.x + u * (i.k.y > .5 ? i.uv.y : i.uv.y * 1.55 + .95)) * s + v * (i.k.y > .5 ? .12 : 0); o.p = TransformWorldToHClip(wp); o.c = i.c * (1 - FogAmt(wp)); o.uv = float4(i.uv, i.k.yz); return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); float2 q = i.uv.xy; half h = q.y * .5 + .5;
                half2 n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, float2(q.x * .32 + i.uv.w, h * .55 - _Time.y * .95 + i.uv.w * 3)).rg;
                half x = abs(q.x + (n.x - .5) * 1.1 * h) / (.62 * sqrt(saturate(h * 5)) * (1.05 - h) + .04), f = saturate(1.25 - x) * saturate((1.12 - h) * 2.2) + (n.y - .55) * .7 * h; f = smoothstep(.12, .62, f);
                half3 fire = i.c.rgb * f * 1.25 + half3(.9, .75, .5) * smoothstep(.55, 1.05, f * (1.25 - h)) * i.c.a; half g = saturate(1 - length(q)); half3 halo = i.c.rgb * g * g * .55; return half4(i.uv.z > .5 ? halo : fire, 0);
            }
            ENDHLSL
        }
    }
}
