Shader "BoosterHero/ShieldBubble"
{
    Properties
    {
        _BaseColor ("Bubble Tint", Color) = (0.16, 0.85, 0.85, 1)
        _FillAlpha ("Fill Opacity", Range(0,1)) = 0.18
        _Icon ("Collectible Emblem", Float) = 0
        _BlockShape ("Rounded Block Shape", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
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
                half4 _BaseColor;
                half _FillAlpha;
                half _Icon;
                half _BlockShape;
            CBUFFER_END
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2 - 1;
                float circleDistance = length(p) - 0.985;
                // Broad flat sides with compact rounded corners match the block character.
                float2 q = abs(p) - 0.74;
                float blockDistance = length(max(q, 0)) + min(max(q.x, q.y), 0) - 0.20;
                float distance = lerp(circleDistance, blockDistance, _BlockShape);
                float aa = max(fwidth(distance), 0.003);
                float disc = 1 - smoothstep(-aa, aa, distance);
                float rim = smoothstep(-0.125, -0.055, distance) * disc;
                float innerLine = (1-smoothstep(0.007, 0.018, abs(distance+0.165))) * 0.28;
                float2 glintCenter = lerp(float2(-0.36,0.48), float2(-0.62,0.65), _BlockShape);
                float highlight = exp(-dot(p-glintCenter,p-glintCenter)*55);
                float pulse = 0.94 + 0.06*sin(_Time.y*2.5);
                // Small white diamond identifies the collectible at a distance.
                float emblem = (1-smoothstep(0.27,0.29,abs(p.x)+abs(p.y))) * _Icon;
                float alpha = saturate((_FillAlpha + rim*0.78 + innerLine + highlight*0.7 + emblem*0.85)*disc*pulse);
                half3 tint = lerp(_BaseColor.rgb, half3(0.89,1,0.93), saturate(rim*0.7+highlight+emblem));
                return half4(tint, alpha);
            }
            ENDHLSL
        }
    }
}
