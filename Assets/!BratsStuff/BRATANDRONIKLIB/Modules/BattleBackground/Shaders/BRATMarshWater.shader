Shader "BratAndronik/Marsh Water"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [NoScaleOffset] _Lurkers ("Submerged heads", 2D) = "black" {}
        _Seed ("River section", Float) = 0
        _Interval ("Surfacing interval (s)", Range(8,30)) = 8
        _Visibility ("Lurker visibility", Range(0,1)) = 0.98
        _Ripple ("Ripple contrast", Range(0,1)) = 0.72
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex RiverVert
            #pragma fragment RiverFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            sampler2D _Lurkers;
            float _Seed, _Interval, _Visibility, _Ripple;

            struct RiverData
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float4 drop : TEXCOORD1;
                float4 beast : TEXCOORD2;
                float2 rise : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            // One event per time slot. All positions are in the original river painting.
            float4 Event(float clock, float period, float jitter, float seed)
            {
                float slot = floor(clock / period);
                float4 rnd = frac(sin((slot + seed) * float4(7.31, 17.73, 37.1, 12.13)) * 3153.17);
                float age = clock - slot * period - jitter * rnd.z;
                float2 pool = _Seed > .5 ? float2(1204,1334) : float2(670,935);
                return float4(lerp(pool.x,pool.y,rnd.x),lerp(578,607,rnd.y),age,rnd.w);
            }

            RiverData RiverVert(appdata_t input)
            {
                v2f vertex = SpriteVert(input);
                RiverData o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = vertex.vertex;
                o.color = vertex.color;
                o.uv = vertex.texcoord;
                float clock = _Time.y + _Seed * 4.0;
                o.drop = Event(clock, 3.15, 1.1, 4.23 + _Seed);
                o.beast = Event(clock, _Interval, _Interval * .18, 8.12 + _Seed);
                float t = o.beast.z;
                float lift = smoothstep(.45,1.52,t) * (1.0-smoothstep(3.0,4.05,t));
                o.rise = float2(lift*(.985+.013*sin(5*t)),fmod(floor(clock/_Interval)+_Seed,2.0));
                return o;
            }

            // A shallow ellipse with a bright crest, dark trough and a delayed inner ring.
            float rings(float2 p, float t, float size)
            {
                float age = saturate(t/1.95);
                float radial = length(p * float2(1,4.85));
                float d = radial - size * (1.55*age - .55*age*age);
                float2 sides = abs(float2(d,d+13));
                float2 crests = saturate(1.0 - sides*.24);
                float2 troughs = saturate(1.0 - abs(float2(d+4.4,d+17.4))*.32);
                float arc = .74 + .26 * sin(p.x*.36 + p.y*.31 + 2*t);
                return dot(crests-.46*troughs, float2(1,.73)) * arc
                       * smoothstep(.01,.16,age) * (1.0-smoothstep(.42,1.0,age));
            }

            fixed4 RiverFrag(RiverData i) : SV_Target
            {
                fixed4 col = SampleSpriteTexture(i.uv);
                float2 pos = float2(i.uv.x,1-i.uv.y) * float2(1672,941);
                float2 p = pos-i.beast.xy;
                float2 q = pos-i.drop.xy;
                float wave = 0;
                UNITY_BRANCH if (abs(q.x)<50 && abs(q.y)<11 && i.drop.z>0 && i.drop.z<1.95)
                    wave = .72*rings(q, i.drop.z, 32+17*i.drop.w);

                float t = i.beast.z;
                UNITY_BRANCH if (abs(p.x)<86 && abs(p.y)<42 && t>0 && t<5.35)
                {
                    float width = 63+16*frac(i.beast.w*2);
                    float2 local = float2(p.x/width+.5,-p.y/(width*.5)+1-i.rise.x);
                    // Clip at the surface, with a broken, subdued reflection underneath.
                    if (p.y>0)
                    {
                        local.y = 1-i.rise.x + p.y*3/width;
                        local.x += .048*sin(3*p.y+4*t);
                    }
                    float2 uv = float2((clamp(local.x,.004,.996)+i.rise.y)*.5,saturate(local.y));
                    fixed4 head = tex2Dlod(_Lurkers,float4(uv,0,0));
                    float3 eyes = lerp(float3(.390,.681,.232),float3(.434,.595,.191),i.rise.y);
                    float dx = min(abs(local.x-eyes.x),abs(local.x-eyes.y));
                    float2 glint = float2(dx, (local.y-eyes.z)*.5)*width;
                    head.rgb += half3(.70,.83,.46)*saturate(1.0-dot(glint,glint)*.39);
                    float mask = head.a * _Visibility * smoothstep(0,.11,i.rise.x)
                               * (1-smoothstep(.47,.50,abs(local.x-.5)));
                    mask *= p.y>0 ? .29*saturate(1-p.y/10) : 1;
                    col.rgb = lerp(col.rgb,head.rgb*half3(1.10,1.26,1.16),mask);
                    float wake = rings(p,t,79) + rings(p,t-3.35,75);
                    float rim = saturate(1-abs(p.y)*1.5) * saturate(1.4-abs(p.x)/width*2);
                    // Keep a soft wake around the head while it watches from the surface.
                    float idle = rings(p,t-1.66,width*.85);
                    wave += (wake + .52*idle)*(p.y<0 ? 1-mask : 1) + rim*i.rise.x*.76;
                }
                #ifdef UNITY_COLORSPACE_GAMMA
                    col.rgb += wave * _Ripple * 1.32 * half3(.32,.55,.47);
                #else
                    col.rgb += wave * _Ripple * 1.32 * half3(.076,.15,.12);
                #endif
                col *= i.color;
                col.rgb = max(0,col.rgb) * col.a;
                return col;
            }
            ENDCG
        }
    }
}
