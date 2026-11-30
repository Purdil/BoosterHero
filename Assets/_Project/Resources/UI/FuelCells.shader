Shader "BoosterHero/UI/Fuel Cells"
{
    Properties { _Effect ("Fuel, time, intensity", Vector) = (1,0,1,0) }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Effect;

            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 uv = input.uv;
                float segments = frac(uv.y * 10.0);
                float cell = smoothstep(0.02, 0.06, segments) * (1.0 - smoothstep(0.91, 0.96, segments));
                float inside = smoothstep(0.02, 0.09, uv.x) * (1.0 - smoothstep(0.91, 0.98, uv.x));
                float fill = (1.0 - smoothstep(-0.006, 0.006, uv.y - _Effect.x)) * step(0.001, _Effect.x);
                float flow = 1.0 - smoothstep(0.03, 0.20, abs(frac(uv.y * 2.0 - _Effect.y * 1.6) - 0.5));
                float low = 1.0 - step(0.25, _Effect.x);
                float alarm = low * (0.5 + 0.5 * sin(_Effect.y * 17.0));
                float3 fuel = lerp(float3(0.95, 0.58, 0.20), float3(0.89, 0.15, 0.08), low);
                fuel = lerp(fuel, float3(1.0, 0.93, 0.58), flow * 0.47 + alarm * 0.28);
                float head = 1.0 - smoothstep(0.0, 0.018, abs(uv.y - _Effect.x));
                fuel = lerp(fuel, float3(1.0, 0.97, 0.78), head * 0.73);
                float3 empty = lerp(float3(0.13, 0.16, 0.19), float3(0.33, 0.08, 0.06), low * (0.4 + alarm * 0.6));
                return fixed4(lerp(empty * (0.66 + 0.34 * cell), fuel, cell * fill), inside);
            }
            ENDCG
        }
    }
}
