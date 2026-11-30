Shader "BoosterHero/UI/Launch Shine"
{
    Properties { _Effect ("Sweep, time, intensity", Vector) = (0,0,1,0) }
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
                float sweep = lerp(-0.35, 1.35, _Effect.x);
                float distance = abs(uv.x + (uv.y - 0.5) * 0.24 - sweep);
                float streak = 0.34 * (1.0 - smoothstep(0.005, 0.024, distance));
                streak += 0.22 * (1.0 - smoothstep(0.01, 0.12, distance));
                float sparks = step(0.83, frac(uv.y * 7.0 + uv.x * 14.0));
                streak += 0.15 * sparks * (1.0 - smoothstep(0.002, 0.023, abs(distance - 0.085)));
                float2 edge = min(uv, 1.0 - uv);
                float mask = smoothstep(0.0, 0.09, edge.x) * smoothstep(0.0, 0.20, edge.y);
                return fixed4(1.0, 0.90, 0.54, saturate(streak * mask * _Effect.z));
            }
            ENDCG
        }
    }
}
