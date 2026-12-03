Shader "BRAT/Particles/Amulet Light"
{
    Properties
    {
        _MainTex ("Ground Ring", 2D) = "white" {}
        [Enum(Amber,0,Thread,1,Ring,2,Mote,3)] _Style ("Light Shape", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Style;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float3 uv : TEXCOORD0; };
            struct varyings { float4 pos : SV_POSITION; fixed4 color : COLOR; float3 uv : TEXCOORD0; };
            varyings vert(appdata v)
            {
                varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            float gaussian(float x) { return exp2(-1.4427 * x * x); }
            fixed4 frag(varyings i) : SV_Target
            {
                float2 uv = i.uv.xy;
                if (_Style > 2.5)
                {
                    float d = length(uv * 2 - 1);
                    return fixed4(.86,.93,1,i.color.a * (gaussian(d*3.8)+.15*gaussian(d*1.9)) * (1-smoothstep(.6,1,d)));
                }
                if (_Style > 1.5) return fixed4(.77,.85,.94,tex2D(_MainTex,uv).a*i.color.a*.81);
                float y = saturate(uv.y);
                float x = uv.x * 2 - 1;
                // AgePercent is packed behind UV.xy by the ParticleSystemRenderer.
                float phase = 6.2831853 * (i.uv.z * 1.60 + i.color.b);
                float rise = 9.5*y - phase;
                float bend = (.09+.18*y)*sin(6*y-phase) + .10*sin(11*y+phase*.71);
                float base = (1-exp(-y*47))*exp(-2.38*y)*(1-smoothstep(.40,1,y));
                float pulse = .5+.5*sin(rise+i.color.b*4);
                float3 color;
                float alpha;
                if (_Style < .5)
                {
                    float d=x-bend;
                    float shaft = gaussian(d/(.23+.18*y));
                    float gleam = gaussian((d-.09*sin(rise))/.105);
                    float window = .23+.77*smoothstep(.06,.91,pulse);
                    alpha = base * (.17*gaussian(d/.58) + window*(.58*shaft+.52*gleam));
                    color = lerp(float3(.94,.67,.39),float3(1,.89,.64),pulse*.79);
                }
                else
                {
                    float thread = x-(.24+.27*y)*sin(10*y-phase)-.11*sin(17*y+phase*.50);
                    float width = max(.025, fwidth(thread)*.53);
                    float core = gaussian(thread/width);
                    alpha = base * (.15+.85*smoothstep(.04,.85,pulse))*(core+.33*gaussian(thread/.105)+.075*gaussian(thread/.29));
                    color = lerp(float3(.76,.83,.89),float3(.97,.985,1),.42+.55*pulse);
                }
                return fixed4(color, saturate(alpha*i.color.a));
            }
            ENDCG
        }
    }
}

