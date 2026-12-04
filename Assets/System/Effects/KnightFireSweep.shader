Shader "AllForOne/Effects/Knight Fire Sweep"
{
    Properties { _Sweep ("Sweep", Vector) = (0, 0, 0, 0) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Sweep;

            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 samplePosition = (input.uv * 2.0 - 1.0) / float2(.79, .84);
                float radius = length(samplePosition);
                float angle = degrees(atan2(samplePosition.y, samplePosition.x));
                float along = (98.0 - angle) / 166.0;
                float behind = _Sweep.x - along;
                float reach = smoothstep(0.0, .04, along) *
                    smoothstep(0.0, .045, behind) * (1.0 - smoothstep(.96, 1.0, along));
                float taper = pow(max(0.0, sin(UNITY_PI * saturate(along))), .78);
                float ripple = sin(along * 57.0 - _Sweep.z * 36.0) *
                    sin(along * 29.0 - _Sweep.z * 22.0);
                float thickness = lerp(.018, .46, taper) * (1.0 + .07 * ripple);
                float outerEdge = 1.025 + .008 * ripple * taper;
                float innerEdge = outerEdge - thickness;
                float across = saturate((radius - innerEdge) / thickness);
                float coverage = smoothstep(innerEdge - .025, innerEdge + .022, radius) *
                    (1.0 - smoothstep(outerEdge - .012, outerEdge + .026, radius));

                // Shade across the full ribbon to keep the middle solid while the rim catches the light.
                float bodyLight = smoothstep(.02, .72, across);
                float rim = smoothstep(.68, .95, across);
                float3 flame = lerp(float3(.67, .105, .018), float3(1.0, .47, .085), bodyLight);
                flame = lerp(flame, float3(1.0, .94, .64), rim);
                flame *= 1.0 + .07 * ripple;
                float opacity = reach * coverage * (1.0 - smoothstep(0.0, 1.0, _Sweep.y));
                return fixed4(flame, opacity);
            }
            ENDCG
        }
    }
}
