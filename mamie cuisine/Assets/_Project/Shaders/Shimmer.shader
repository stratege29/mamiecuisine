Shader "MamieCuisine/Shimmer"
{
    // Animated diagonal light-streak effect for special tiles (Elan, Tornade, Explosion).
    // A bright band sweeps across the sprite at a configurable angle and speed.
    // Additive blend of shimmer on top of the base texture.
    // Sprite-compatible, URP 17, SRP Batcher.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture",   2D)             = "white" {}
        _ShimmerColor              ("Shimmer Color",    Color)          = (1, 1, 0.8, 1)
        _ShimmerSpeed              ("Shimmer Speed",    Range(0, 5))    = 1.5
        _ShimmerAngle              ("Shimmer Angle",    Range(0, 360))  = 45.0
        _ShimmerWidth              ("Shimmer Width",    Range(0, 0.3))  = 0.08
        _Color                     ("Tint",             Color)          = (1, 1, 1, 1)

        [HideInInspector] _StencilComp     ("Stencil Comparison",  Float) = 8
        [HideInInspector] _Stencil         ("Stencil ID",          Float) = 0
        [HideInInspector] _StencilOp       ("Stencil Operation",   Float) = 0
        [HideInInspector] _StencilWriteMask("Stencil Write Mask",  Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask",   Float) = 255
        [HideInInspector] _ColorMask       ("Color Mask",          Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"             = "Transparent"
            "IgnoreProjector"   = "True"
            "RenderType"        = "Transparent"
            "PreviewType"       = "Plane"
            "CanUseSpriteAtlas" = "True"
            "RenderPipeline"    = "UniversalPipeline"
        }

        Stencil
        {
            Ref       [_Stencil]
            Comp      [_StencilComp]
            Pass      [_StencilOp]
            ReadMask  [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull    Off
        Lighting Off
        ZWrite  Off
        ZTest   [unity_GUIZTestMode]
        Blend   SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Shimmer"

            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma target   2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #ifndef PI
            #define PI 3.14159265359
            #endif

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _ShimmerColor;
                half4  _Color;
                half   _ShimmerSpeed;
                half   _ShimmerAngle;
                half   _ShimmerWidth;
            CBUFFER_END

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                half4  color       : COLOR;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv          = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.color       = IN.color * _Color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                texColor *= IN.color;

                // Project UV onto the shimmer direction axis
                // Angle 0 = left-to-right, 45 = diagonal, 90 = bottom-to-top
                float angleRad    = _ShimmerAngle * (PI / 180.0);
                float2 shimDir    = float2(cos(angleRad), sin(angleRad));
                // Centre UV at (0.5, 0.5) before projection
                float2 centeredUV = IN.uv - float2(0.5, 0.5);
                float  projection = dot(centeredUV, shimDir);

                // The band scrolls along the projection axis
                // Range extends by sqrt(2)*0.5 ≈ 0.707 to cover all corners
                float bandPos = frac(projection + _Time.y * _ShimmerSpeed * 0.3 + 0.707);
                bandPos       = bandPos * 2.0 - 1.0; // remap to [-1, 1]

                // Smooth band using a tight Gaussian-like falloff
                half halfW    = _ShimmerWidth * 0.5;
                half bandMask = saturate(1.0 - abs(bandPos) / max(halfW, 0.001));
                bandMask      = bandMask * bandMask; // sharpen

                // Apply shimmer only where the sprite is opaque
                half shimmerAlpha = bandMask * texColor.a * _ShimmerColor.a;

                half4 finalColor = texColor;
                // Additive shimmer blend on top of sprite colour
                finalColor.rgb = texColor.rgb + _ShimmerColor.rgb * shimmerAlpha;
                finalColor.rgb = min(finalColor.rgb, half3(2.0, 2.0, 2.0)); // HDR clamp for LDR targets
                finalColor.a   = texColor.a;

                return finalColor;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/2D/Sprite-Unlit-Default"
}
