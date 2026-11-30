Shader "BoosterHero/UI/Revive Dial"
{
    Properties { _Effect ("Remaining, time, warning", Vector) = (1,0,0,0) }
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
                float2 uv = input.uv * 2.0 - 1.0;
                float radius = length(uv);
                float angle = frac(atan2(uv.x, uv.y + 0.00001) * 0.15915494 + 1.0);
                float ring = 1.0 - smoothstep(0.052, 0.066, abs(radius - 0.84));
                float tick = abs(frac(angle * 60.0 + 0.5) - 0.5);
                float major = 1.0 - smoothstep(0.016, 0.036, abs(frac(angle * 12.0 + 0.5) - 0.5));
                float ticks = (1.0 - smoothstep(0.10, 0.24, tick))
                            * (1.0 - smoothstep(0.012, 0.023 + major * 0.018, abs(radius - 0.96)));
                float warning = saturate(_Effect.z);
                float pulse = 0.5 + 0.5 * sin(_Effect.y * 16.0);
                float arc = (1.0 - smoothstep(_Effect.x - 0.004, _Effect.x + 0.001, angle))
                          * step(0.001, _Effect.x);
                float distanceToHead = abs(angle - frac(_Effect.x));
                distanceToHead = min(distanceToHead, 1.0 - distanceToHead);
                float head = (1.0 - smoothstep(0.002, 0.034, distanceToHead)) * step(0.001, _Effect.x);
                float3 active = lerp(float3(0.32, 0.52, 0.14), float3(0.87, 0.20, 0.08), warning);
                active = lerp(active, float3(1.0, 0.72, 0.29), saturate(head * 0.83 + pulse * warning * 0.30));
                float3 ink = lerp(float3(0.52, 0.31, 0.16), active, max(arc, head));
                return fixed4(ink, max(ring * lerp(0.42, 1.0, max(arc, head)), ticks * 0.5));
            }
            ENDCG
        }
    }
}
