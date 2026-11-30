Shader "BoosterHero/PixelBoost"
{
    Properties
    {
        _Power ("Ignition", Range(0,1)) = 1
        _Seed ("Jet Variation", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                float _Power;
                float _Seed;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }
            float Hash(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            half4 Frag(Varyings input) : SV_Target
            {
                // Hard grid and 12fps silhouettes keep the exhaust close to pixel animation.
                float2 pixel = (floor(input.uv * float2(14,28)) + 0.5) / float2(14,28);
                float t = 1 - pixel.y;
                float frame = floor(_Time.y * 12);
                float row = floor(t * 9);
                float noise = Hash(row + frame * 3.7 + _Seed);
                float sway = (Hash(row + frame + _Seed) - 0.5) * t * 0.20;
                float x = abs(pixel.x - 0.5 - sway);
                float width = lerp(0.43, 0.035, pow(saturate(t),0.8)) + (noise-0.45)*0.11;
                width = floor(max(0.035,width) * 14) / 14;
                clip(width-x);
                clip(0.96-t);
                float core = step(x, width * 0.44) * (1-step(0.64,t));
                float hot = step(x, width * 0.76) * (1-step(0.84,t));
                half3 color = lerp(half3(0.94,0.27,0.07), half3(1,0.66,0.12), hot);
                color = lerp(color,half3(1,0.95,0.68),core);
                return half4(color, _Power * lerp(1,0.65,t));
            }
            ENDHLSL
        }
    }
}
