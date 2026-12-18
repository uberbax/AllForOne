Shader "BratAndronik/Cathedral Light"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [KeywordEnum(Nave, Floor, Brass, Gate)] _Surface ("Surface", Float) = 0
        _Stone ("Ambient exposure", Range(0,1.5)) = 0.43
        _Glass ("Blue glass exposure", Range(0,1.5)) = 0.6
        _Power ("Light intensity", Range(0,2)) = 1
        _Phase ("Light phase", Range(0,6.283)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex CathedralVert
            #pragma fragment CathedralFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #pragma shader_feature_local _SURFACE_NAVE _SURFACE_FLOOR _SURFACE_BRASS _SURFACE_GATE
            #include "UnitySprites.cginc"

            half _Stone, _Glass, _Power;
            float _Phase;

            struct LightData
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                half3 pulses : TEXCOORD1;
                half2 shimmer : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            LightData CathedralVert(appdata_t v)
            {
                v2f sprite = SpriteVert(v);
                LightData o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = sprite.vertex;
                o.color = sprite.color;
                o.uv = sprite.texcoord;
                float t = _Time.y;
                float3 phase = t*float3(.85,.67,1.09) + float3(.9,3.5,5.1) + _Phase;
                float3 light = .75*sin(phase) + .25*sin(phase*1.71+1.9);
                #if defined(_SURFACE_GATE)
                    o.pulses = smoothstep(-.46,.82,light);
                #else
                    o.pulses = .84 + .13*light;
                #endif
                o.shimmer = sin(t*float2(.98,1.21)+float2(.3,2.6)+_Phase);
                return o;
            }

            // The cone starts inside the painted glass. Only its irradiance varies.
            half windowLight(float2 p, float2 source, float slope, float aperture, half shimmer)
            {
                float depth = p.y-source.y;
                float u = (p.x-source.x-depth*slope)/(aperture+.045*max(depth,0));
                float3 lane = u + float3(1.04,.06,-.87);
                half3 rays = exp2(-lane*lane*float3(8.8,5.8,12.0));
                half core = dot(rays, half3(.32,.60,.24)+shimmer*half3(.048,-.034,.038));
                half veil = .215*exp2(-u*u*.5);
                half reach = smoothstep(-.075,.135,depth)*(1-smoothstep(.17,.77,depth));
                return (core+veil)*reach;
            }

            half4 CathedralFrag(LightData i) : SV_Target
            {
                half4 art = SampleSpriteTexture(i.uv);
                half3 c = art.rgb;
                float2 p = float2(i.uv.x,1-i.uv.y);
                half3 light = i.pulses * _Power;
                #if defined(_SURFACE_NAVE) || defined(_SURFACE_GATE)
                    half glass = smoothstep(.018,.21,c.b-c.r);
                    half3 stone = c * half3(.85,.92,1) * _Stone;
                    half3 blue = c * half3(.88,.82,1) * _Glass;
                    #if defined(_SURFACE_NAVE)
                        // Rose and two lancet windows, in nave sprite UVs.
                        half rose = windowLight(p,float2(.209,.207),.365,.032,i.shimmer.x);
                        half lancet = windowLight(p,float2(.494,.252),.272,.020,i.shimmer.y);
                        half arch = windowLight(p,float2(.637,.226),.277,.019,-i.shimmer.x);
                        half beam = rose*light.x + .66*lancet*light.y + .42*arch*light.z;
                        half glow = lerp(light.x,light.y,smoothstep(.35,.52,p.x));
                        glow = lerp(glow,light.z,smoothstep(.56,.66,p.x));
                        half3 wall = lerp(stone,blue*(.72+.25*glow),glass);
                        art.rgb = wall*(1-.58*smoothstep(.65,.995,p.y))
                                + beam*1.2h*half3(.076,.164,.281);
                    #else
                        art.rgb = lerp(stone,blue*(.88+.3*light.z),glass);
                    #endif
                #elif defined(_SURFACE_FLOOR)
                    // The upper strip is the walkable surface. Estimate the baked lighting
                    // from a coarse mip, retaining the original full-resolution stone detail.
                    UNITY_BRANCH if (p.y < .143)
                    {
                        half ambient = .006h + .125h*p.y;
                        half local = tex2Dlod(_MainTex,float4(i.uv,0,4.4)).g;
                        half value = c.g * saturate(ambient/max(local,.001h));

                        // Charcoal in shadow, warmer limestone on the worn faces.
                        // Roll off the bright bevels without softening the joints.
                        half3 tint = lerp(half3(.92h,.98h,1.12h),half3(1.38h,1,.75h),
                                          smoothstep(.002h,.028h,value));
                        half matte = (1.38h*value)/(1 + 12*value);
                        c = lerp(matte*tint,c,smoothstep(.138,.143,p.y));
                    }
                    art.rgb = c * _Stone;
                #else
                    half flame = smoothstep(.48,.96,c.r)*smoothstep(.14,.55,c.g);
                    art.rgb = c*lerp(_Stone,1.03,flame);
                #endif
                art *= i.color;
                art.rgb *= art.a;
                return art;
            }
            ENDCG
        }
    }
}



