Shader "BratAndronik/Winter Fjord"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [HideInInspector] _MoonUV ("Moon UV transform", Vector) = (0,0,1,1)
        [NoScaleOffset] _Skyline ("Opaque mountains and castle", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [KeywordEnum(Fjord,Island,Beach,Cloud,Moon,Sky)] _Layer ("Artwork",Float) = 0
        [Toggle] _East ("Continuation", Float) = 0
        _Swell ("Swell",Range(0,2)) = 1
        _Foam ("Shore foam",Range(0,1)) = .68
        [HideInInspector] _PreviewSeconds ("Preview clock",Float) = -1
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
            #pragma vertex SpriteVert
            #pragma fragment WinterFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #pragma shader_feature_local _LAYER_FJORD _LAYER_ISLAND _LAYER_BEACH _LAYER_CLOUD _LAYER_MOON _LAYER_SKY
            #include "UnitySprites.cginc"
            sampler2D _Skyline;
            float4 _MoonUV;
            float _East, _Swell, _Foam, _PreviewSeconds;

            float hash(float2 p)
            {
                float3 v = frac(p.xyx * float3(.1031,.1030,.0973));
                v += dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }

            float swellNoise(float2 p)
            {
                float2 q = floor(p), f = frac(p);
                f = f*f*(3-2*f);
                return lerp(lerp(hash(q),hash(q+float2(1,0)),f.x),
                            lerp(hash(q+float2(0,1)),hash(q+1),f.x),f.y);
            }

            // Each bank follows its own parallax plane. The offshore islands end
            // at the waterline while the beach starts at its irregular alpha edge.
            half surface(float2 uv, float dy)
            {
                return tex2Dlod(_MainTex,float4(uv.x,uv.y+dy,0,0)).a;
            }

            half4 WinterFrag(v2f i) : SV_Target
            {
                float t = _PreviewSeconds < 0 ? _Time.y : _PreviewSeconds;
                half4 art = SampleSpriteTexture(i.texcoord);
                float2 p = float2(i.texcoord.x,1-i.texcoord.y);
                #if defined(_LAYER_MOON)
                    // Fade the atlas cutout before its edges, keeping the lunar surface sharp.
                    float2 q = (i.texcoord-_MoonUV.xy)*_MoonUV.zw - .5;
                    art.a *= 1-smoothstep(.30,.49,length(q));
                #elif defined(_LAYER_SKY)
                    // Cold horizon light behind the silhouettes, on the fixed sky plane.
                    float2 q = (i.texcoord-_MoonUV.xy)*_MoonUV.zw;
                    half silver = exp2(-dot(q,q));
                    half horizon = 1-smoothstep(.18,.53,i.texcoord.y);
                    art.rgb += half3(.054,.115,.187)*silver + half3(.033,.068,.119)*horizon;
                #elif defined(_LAYER_CLOUD)
                    // Remap the painted mask after tinting so a dense moving cloud
                    // can fully occlude the moon while the feathered margins stay thin.
                    half density = 1-smoothstep(.016h,.052h,art.b);
                    half mask = art.a*i.color.a*smoothstep(.04,.46,i.texcoord.y);
                    half wisps = mask*lerp(1.42h,2.72h,density);
                    half core = smoothstep(.078h,.188h,mask*(.90h+.14h*density));
                    // Shape the opaque lobes in sprite space so they travel with the cloud.
                    float fold = p.x + .14*p.y + .047*density;
                    float bank = cos(18.85*fold - .59);
                    art.a = lerp(wisps,1.0h,core*smoothstep(-.64,-.015,bank));
                    art.rgb *= lerp(.75h,2.45h,smoothstep(.007h,.039h,art.b));
                    art.rgb *= i.color.rgb*art.a;
                    return art;
                #endif
                art *= i.color;
                art.rgb *= art.a;

                #if defined(_LAYER_FJORD)
                    // The east plate is flipped and overlaps the west plate by 304px.
                    float x = lerp(p.x*1672,1368+(1-p.x)*1672,_East);
                    float y = p.y*941-610;
                    // The 02 plates repeat after 1365 px. Use the same silhouette
                    // throughout their 304 px overlap, including the open archways.
                    UNITY_BRANCH if (y < -79)
                    {
                        float column = x > 1672 ? x - 1365 : x;
                        float2 uvSky = float2(column/1672, 1-(y+367)/288);
                        half cover = tex2Dlod(_Skyline,float4(uvSky,0,0)).r;
                        // Keep the east tile's overlap fade, not the old fade at the spires.
                        half overlap = _East > .5 ? smoothstep(1368,1411,x) : 1;
                        art.a = cover * overlap * i.color.a;
                        art.rgb = SampleSpriteTexture(i.texcoord).rgb * i.color.rgb * art.a;
                    }
                    UNITY_BRANCH if (y > -1 && y < 100)
                    {
                        float depth = smoothstep(-1,11,y);
                        float sw = sin(.023*x+.21*y-1.36*t) + .62*sin(.051*x-.34*y+.96*t);
                        float2 uv = i.texcoord;
                        uv.y += depth*sw*_Swell*(1.12/941);
                        half3 lake = SampleSpriteTexture(uv).rgb*i.color.rgb;
                        float2 q = float2(x*.041-t*.35,y*.72+sw*.56-t*1.64);
                        float ripples = swellNoise(q)+.48*swellNoise(q*float2(1.86,1.49)+float2(t*.6,0));
                        half crest = smoothstep(.83,1.29,ripples);
                        lake *= 1+depth*_Swell*(ripples-.72)*.44;
                        lake += half3(.035,.068,.117)*crest*depth*_Swell;
                        art.rgb = lake*art.a;
                    }
                #elif defined(_LAYER_ISLAND) || defined(_LAYER_BEACH)
                    #if defined(_LAYER_ISLAND)
                        float x = p.x*1672+_East*1670;
                        float y = p.y*941-lerp(804,806,_East);
                        bool shore = y > -4 && y < 12;
                    #else
                        float x = p.x*1672;
                        float y = p.y*500-216;
                        bool shore = y > -17 && y < 13;
                    #endif
                    UNITY_BRANCH if (shore)
                    {
                        float chop = swellNoise(float2(x*.075-t*.41,t*.44));
                        float surge = .5+.5*sin(t*1.67+x*.014+1.85*sin(x*.026-t*.54)+chop);
                        float grain = swellNoise(float2(x*.34-t*.76,y*.52-t*.44));
                        float reach = 1.15+surge*3.4+(chop-.5)*3+grain;
                        #if defined(_LAYER_ISLAND)
                            half contact = surface(i.texcoord,(y+1.8)/941);
                            float d = y-reach*.69;
                            half rim = (1-smoothstep(.32,1.62,abs(d)))*contact;
                            half foam = .72*rim + contact*(1-smoothstep(0,3,y))*.32;
                        #else
                            // A broken breaker runs behind the rocks, not up the posts or ropes.
                            float front = -.8 + 5.0*sin(x*.0075-t*1.45) + 2.3*(chop-.5)*2.0+grain;
                            float d = y-front;
                            half rim = 1-smoothstep(.4,2.1,abs(d));
                            half wash = smoothstep(-4,0,d)*(1-smoothstep(0,6,d));
                            half wet = surface(i.texcoord,-reach/500);
                            half foam = saturate(.84*rim+.43*wash+.22*wet*smoothstep(-5,1,y));
                        #endif
                        float bubbles = smoothstep(.31,.85,.68*grain+.57*chop+.10*surge);
                        half a = saturate(foam)*_Foam*(.035+.965*bubbles)*(.15+.85*surge);
                        a *= 1-art.a;
                        art.rgb += half3(.68,.86,1)*a;
                        art.a += a;
                    }
                #endif
                return art;
            }
            ENDCG
        }
    }
}
