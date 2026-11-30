Shader "UI/ChromaKey"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        
        // Chroma Key Properties
        _KeyColor ("Key Color", Color) = (0,1,0,1) // Default Green
        _Cutoff ("Cutoff Tolerance", Range(0, 1)) = 0.3
        _Feather ("Feather Smoothing", Range(0, 1)) = 0.1
        _OutlineColor ("Outline Color", Color) = (0,0,0,1)
        _OutlineWidth ("Outline Width (video pixels)", Range(0, 8)) = 0
        _Despill ("Green Edge Suppression", Range(0, 1)) = 0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma shader_feature_local_fragment UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;

            // Key adjustments
            fixed4 _KeyColor;
            float _Cutoff;
            float _Feather;
            fixed4 _OutlineColor;
            float _OutlineWidth;
            float _Despill;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            float KeyAlpha(half4 pixel)
            {
                float distanceToKey = distance(pixel.rgb, _KeyColor.rgb);
                return pixel.a * smoothstep(_Cutoff, _Cutoff + _Feather, distanceToKey);
            }

            float NeighborAlpha(float2 uv, fixed3 tint)
            {
                half4 pixel = tex2D(_MainTex, saturate(uv)) + _TextureSampleAdd;
                pixel.rgb *= tint;
                return KeyAlpha(pixel);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 color = tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd;
                color.rgb *= IN.color.rgb;
                float foreground = KeyAlpha(color);
                color.a = foreground;

                UNITY_BRANCH
                if (_OutlineWidth > 0 && _OutlineColor.a > 0)
                {
                    float2 uv = IN.texcoord;
                    float2 radius = abs(_MainTex_TexelSize.xy) * _OutlineWidth;
                    float2 diagonal = radius * 0.70710678;
                    fixed3 tint = IN.color.rgb;
                    float expanded = foreground;
                    expanded = max(expanded, NeighborAlpha(uv + float2(radius.x, 0), tint));
                    expanded = max(expanded, NeighborAlpha(uv - float2(radius.x, 0), tint));
                    expanded = max(expanded, NeighborAlpha(uv + float2(0, radius.y), tint));
                    expanded = max(expanded, NeighborAlpha(uv - float2(0, radius.y), tint));
                    expanded = max(expanded, NeighborAlpha(uv + diagonal, tint));
                    expanded = max(expanded, NeighborAlpha(uv - diagonal, tint));
                    expanded = max(expanded, NeighborAlpha(uv + float2(diagonal.x, -diagonal.y), tint));
                    expanded = max(expanded, NeighborAlpha(uv + float2(-diagonal.x, diagonal.y), tint));
                    float outline = expanded * _OutlineColor.a * (1 - foreground);
                    color.a += outline;
                    float greenSpill = (color.g - max(color.r, color.b)) / max(color.g, 0.0001);
                    color.rgb *= 1 - _Despill * smoothstep(0.12, 0.5, greenSpill);
                    color.rgb = (color.rgb * foreground + _OutlineColor.rgb * outline) / max(color.a, 0.0001);
                }
                color.a *= IN.color.a;

                #ifdef UNITY_UI_ALPHACLIP
                clip (color.a - 0.001);
                #endif

                return color;
            }
        ENDCG
        }
    }
}