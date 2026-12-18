Shader "BratAndronik/Marsh Willow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("Renderer Color", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
        [NoScaleOffset] _SwayMask ("Hanging foliage (RGB groups)", 2D) = "black" {}
        _Amplitude ("Sway (texture pixels)", Range(0,28)) = 19
        _Period ("Cycle (seconds)", Range(2,12)) = 4.25
        _Phase ("Phase (cycles)", Range(0,1)) = 0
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
            #pragma vertex WillowVert
            #pragma fragment WillowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"

            sampler2D _SwayMask;
            float4 _MainTex_TexelSize;
            float _Amplitude, _Period, _Phase;

            struct WillowVaryings
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 offsets : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            WillowVaryings WillowVert(appdata_t input)
            {
                v2f sprite = SpriteVert(input);
                WillowVaryings o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = sprite.vertex;
                o.color = sprite.color;
                o.uv = sprite.texcoord;

                // Compute three slightly delayed responses to the same breeze per vertex.
                float t = 6.2831853 * (_Time.y / max(_Period, 0.1) + _Phase);
                float3 phase = t + float3(0.0, 0.96, -0.94);
                o.offsets = _Amplitude * (0.84 * sin(phase) + 0.16 * sin(phase * 2.23 + 0.6));
                return o;
            }

            fixed4 WillowFrag(WillowVaryings i) : SV_Target
            {
                // Mask weights increase from the stem to the tip. Black keeps the sprite fixed.
                half3 weights = tex2D(_SwayMask, i.uv).rgb;
                float drift = dot(weights, i.offsets);
                float lift = dot(weights, i.offsets * i.offsets) * 0.0035;
                float2 uv = i.uv - float2(drift, lift) * _MainTex_TexelSize.xy;
                fixed4 color = SampleSpriteTexture(uv) * i.color;
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
}
