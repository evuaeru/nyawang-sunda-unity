Shader "Nyawang/TutorialTooltipGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Glow Color", Color) = (1, 0.992, 0.95, 0.78)
        _QuadSizePx ("Quad Size Px", Vector) = (400, 144, 0, 0)
        _InnerSizePx ("Inner Card Size Px", Vector) = (332, 76, 0, 0)
        _CornerRadiusPx ("Corner Radius Px", Float) = 10.0
        _GlowSpreadPx ("Glow Spread Px", Float) = 26.0

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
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

            fixed4 _Color;
            float4 _ClipRect;
            float4 _QuadSizePx;
            float4 _InnerSizePx;
            float _CornerRadiusPx;
            float _GlowSpreadPx;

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
                float2 quadSize = max(_QuadSizePx.xy, float2(1.0, 1.0));
                float2 p = (IN.texcoord - 0.5) * quadSize;

                float2 halfInner = max(_InnerSizePx.xy * 0.5, float2(1.0, 1.0));
                float rad = clamp(_CornerRadiusPx, 0.0, min(halfInner.x, halfInner.y));

                float2 d = abs(p) - (halfInner - rad);
                float sd = length(max(d, 0.0)) + min(max(d.x, d.y), 0.0) - rad;

                float spread = max(_GlowSpreadPx, 1.0);
                float dist = max(sd, 0.0);
                float norm = saturate(dist / spread);
                // Smooth Figma Gaussian-like outer diffusion reaching zero cleanly inside quad bounds
                float alpha = exp(-4.8 * norm * norm) * pow(1.0 - norm, 2.0);
                if (dist >= spread) alpha = 0.0;

                fixed4 col = fixed4(IN.color.rgb, alpha * IN.color.a);

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                return col;
            }
            ENDCG
        }
    }
}
