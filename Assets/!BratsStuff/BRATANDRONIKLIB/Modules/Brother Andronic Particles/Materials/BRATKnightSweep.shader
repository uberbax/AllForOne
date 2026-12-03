Shader "BRAT/Particles/Knight Sweep"
{
    Properties
    {
        _Grain ("Slash grain", 2D) = "gray" {}
        _SweepSeconds ("Sweep duration at one-second lifetime", Range(.05,.35)) = .16
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Grain;
            float _SweepSeconds;
            struct Input { float4 position : POSITION; float3 uvAge : TEXCOORD0; };
            struct Output { float4 position : SV_POSITION; float3 uvAge : TEXCOORD0; };
            Output vert(Input v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.position);
                o.uvAge = v.uvAge;
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                float along = saturate(i.uvAge.x);
                float across = abs(i.uvAge.y * 2 - 1);
                float age = saturate(i.uvAge.z);
                float front = (age - .012) / _SweepSeconds;
                float aa = clamp(fwidth(across), .012, .20);
                float edge = 1 - smoothstep(.83 - aa, .83 + aa, across);
                float head = smoothstep(0, max(.006, fwidth(along)), front - along - .007*across*across);
                float tail = 1 - smoothstep(.21 + .14*along, .40 + .18*along, age);
                // Grain affects the light inside the blade. The two margins share a single profile.
                float grain = tex2D(_Grain, float2(along * 2.3, across * .53)).r;
                float flash = exp2(-pow((age-.105)/.036, 2));
                float leading = saturate(1-abs(front-along)*4);
                float core = 1 - smoothstep(.36,.86,across);
                float3 col = lerp(float3(.69,.014,.033), float3(1,.077,.054), .17+.83*core);
                col += float3(.14,.32,.075)*flash*(.38+.62*leading);
                col *= .88 + .16*grain;
                float halo = .17*(1-smoothstep(.84,1,across));
                return fixed4(col, head*tail*max(edge,halo));
            }
            ENDCG
        }
    }
}
