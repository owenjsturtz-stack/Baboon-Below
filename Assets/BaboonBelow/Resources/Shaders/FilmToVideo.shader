Shader "BB/FilmToVideo"
{
    // Writes a picture the way video files store it (NV12, BT.709): first all the brightness from top to bottom,
    // then the colour in half size, blue and red by turns. The target is one and a half times as high as the picture.
    Properties { _MainTex ("Picture", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); float4 _MainTex_TexelSize;
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.p = float4(i.uv * 2 - 1, 0, 1); o.uv = i.uv; return o; }
            half3 Film(float2 uv)
            {
                half3 c = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToSRGB(c);
                #endif
                return saturate(c);
            }
            half4 frag(V i) : SV_Target
            {
                // SV_POSITION counts the bytes of the sheet, starting with the first one in memory
                float2 size = _MainTex_TexelSize.zw, at = floor(i.p.xy); half v;
                if (at.y < size.y) { half3 c = Film(float2((at.x + .5) / size.x, 1 - (at.y + .5) / size.y)); v = (16 + 219 * dot(c, half3(.2126, .7152, .0722))) / 255; }
                else
                {
                    float pair = floor(at.x * .5), row = at.y - size.y; half3 c = Film(float2((pair * 2 + 1) / size.x, 1 - (row * 2 + 1) / size.y)); half y = dot(c, half3(.2126, .7152, .0722));
                    v = (128 + 224 * (at.x - pair * 2 < .5 ? (c.b - y) / 1.8556 : (c.r - y) / 1.5748)) / 255;
                }
                return half4(v, 0, 0, 1);
            }
            ENDHLSL
        }
    }
}
