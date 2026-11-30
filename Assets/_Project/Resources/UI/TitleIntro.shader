Shader "BoosterHero/UI/Title Intro"
{
    Properties
    {
        _MainTex ("Logo", 2D) = "white" {}
        _Effect ("Progress, time or logo fit, intensity", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        CGINCLUDE
        #include "UnityCG.cginc"
        float4 _Effect;
        sampler2D _MainTex;
        ENDCG

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            fixed4 frag(v2f_img input) : SV_Target
            {
                float t = saturate(_Effect.x);
                float2 p = (input.uv - 0.5) * 2.0;
                float radius = length(p * float2(0.92, 1.22));
                float ringRadius = lerp(0.22, 1.02, 1.0 - (1.0 - t) * (1.0 - t));
                float distanceToRing = abs(radius - ringRadius);
                float ring = 0.58 * (1.0 - smoothstep(0.009, 0.043, distanceToRing));
                ring += 0.20 * (1.0 - smoothstep(0.015, 0.11, distanceToRing));

                float angle = atan2(p.y * 1.22, p.x * 0.92 + 0.00001);
                float sector = (angle + UNITY_PI) * (16.0 / UNITY_TWO_PI);
                float seed = frac(floor(sector) * 0.618034);
                float direction = abs(frac(sector) - lerp(0.23, 0.77, seed));
                float reach = lerp(0.38, 0.58, seed) + t * lerp(0.31, 0.53, seed);
                float spark = (1.0 - smoothstep(0.026, 0.091, direction))
                            * (1.0 - smoothstep(0.02, 0.105, abs(radius - reach)));
                float flash = (1.0 - smoothstep(0.20, 1.0, radius)) * (1.0 - smoothstep(0.0, 0.26, t));
                float edge = 1.0 - smoothstep(0.75, 1.0, max(abs(p.x), abs(p.y)));
                float fade = (1.0 - t) * (1.0 - t);
                float alpha = (ring + spark * 0.95 + flash * 0.57) * fade * edge;
                return fixed4(1.0, 0.73 + spark * 0.21, 0.26 + spark * 0.44, saturate(alpha * _Effect.z));
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag

            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 uv = input.uv;
                float logoY = (uv.y - 0.5) / max(0.01, _Effect.y) + 0.5;
                fixed4 logo = tex2D(_MainTex, float2(uv.x, logoY));
                float mask = logo.a * step(0.0, logoY) * step(logoY, 1.0);
                float luminance = max(logo.r, max(logo.g, logo.b));
                float sweep = lerp(-0.27, 1.27, _Effect.x);
                float distanceToSweep = abs(uv.x - (uv.y - 0.5) * 0.31 - sweep);
                float shine = 0.65 * (1.0 - smoothstep(0.004, 0.022, distanceToSweep));
                shine += 0.33 * (1.0 - smoothstep(0.018, 0.13, distanceToSweep));
                return fixed4(1.0, 0.95, 0.72, saturate(shine * mask * luminance * _Effect.z));
            }
            ENDCG
        }
    }
}
