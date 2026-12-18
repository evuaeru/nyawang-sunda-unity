Shader "Nyawang/TutorialSpotlightOverlay"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _DimColor ("Dim Color", Color) = (0, 0, 0, 0.72)
        _RimColor ("Rim Glow Color", Color) = (1, 0.96, 0.80, 0.48)
        _ViewportSizePx ("Viewport Size Px", Vector) = (412, 917, 0, 0)
        _HoleCenterPx ("Hole Center Px", Vector) = (206, 458.5, 0, 0)
        _HoleHalfSizePx ("Hole Half Size Px", Vector) = (40, 40, 0, 0)
        _HoleCornerRadiusPx ("Hole Corner Radius Px", Float) = 40
        _EdgeFeatherPx ("Edge Feather Px", Float) = 5.5
        _RimWidthPx ("Rim Glow Width Px", Float) = 18.0
        _HasHole ("Has Hole", Range(0, 1)) = 0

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
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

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
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;

            fixed4 _DimColor;
            fixed4 _RimColor;
            float4 _ViewportSizePx;
            float4 _HoleCenterPx;
            float4 _HoleHalfSizePx;
            float _HoleCornerRadiusPx;
            float _EdgeFeatherPx;
            float _RimWidthPx;
            float _HasHole;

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

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 viewSize = max(_ViewportSizePx.xy, float2(1.0, 1.0));
                float2 posPx = IN.texcoord * viewSize;

                float2 halfSize = max(_HoleHalfSizePx.xy, float2(1.0, 1.0));
                float radius = clamp(_HoleCornerRadiusPx, 0.0, min(halfSize.x, halfSize.y));

                float2 d = abs(posPx - _HoleCenterPx.xy) - (halfSize - radius);
                float sd = length(max(d, 0.0)) + min(max(d.x, d.y), 0.0) - radius;

                float feather = max(_EdgeFeatherPx, 0.5);
                float cutoutDim = smoothstep(-feather * 0.45, feather * 0.85, sd);
                float finalDimAlpha = lerp(1.0, cutoutDim, _HasHole) * _DimColor.a;

                // Soft silky exponential outer halo around the spotlight aperture (no hard cube border)
                float rimDist = max(sd + 0.5, 0.0);
                float rimWidth = max(_RimWidthPx, 1.0);
                float outerNorm = rimDist / rimWidth;
                float halo = exp(-3.4 * outerNorm * outerNorm) * saturate(1.0 - outerNorm * 0.85) * smoothstep(-feather * 0.65, feather * 0.25, sd);
                float haloAlpha = halo * _RimColor.a * _HasHole;

                fixed3 colRgb = lerp(_DimColor.rgb, _RimColor.rgb, saturate(haloAlpha / max(finalDimAlpha + haloAlpha, 0.001)));
                float colA = saturate(finalDimAlpha + haloAlpha * 0.55) * IN.color.a;

                fixed4 color = fixed4(colRgb * IN.color.rgb, colA);

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}
