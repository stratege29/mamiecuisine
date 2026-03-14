Shader "MamieCuisine/WaxPattern"
{
    // Procedural Ivorian wax-print geometric pattern for scene transition overlays.
    // Generates an alternating diamond/triangle grid using UV math.
    // _Progress controls reveal: 0 = fully transparent, 1 = fully opaque pattern.
    // Fullscreen quad usage: assign to a UI Image set to stretch full canvas.
    // URP 17, SRP Batcher.
    Properties
    {
        _Color1        ("Pattern Color 1",    Color)          = (1.0,  0.55, 0.0,  1)
        _Color2        ("Pattern Color 2",    Color)          = (0.15, 0.05, 0.4,  1)
        _PatternScale  ("Pattern Scale",      Range(1, 20))   = 8.0
        _Progress      ("Reveal Progress",    Range(0, 1))    = 0.0
        _AspectRatio   ("Aspect Ratio (W/H)", Float)          = 0.5625   // 1080/1920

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
            "Queue"           = "Overlay"
            "IgnoreProjector" = "True"
            "RenderType"      = "Transparent"
            "PreviewType"     = "Plane"
            "RenderPipeline"  = "UniversalPipeline"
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
        ZTest   Always
        Blend   SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "WaxPattern"

            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma target   2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #ifndef PI
            #define PI 3.14159265359
            #endif

            CBUFFER_START(UnityPerMaterial)
                half4  _Color1;
                half4  _Color2;
                half   _PatternScale;
                half   _Progress;
                half   _AspectRatio;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
            };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv          = IN.uv;
                return OUT;
            }

            // ------------------------------------------------------------------
            // Wax pattern kernel: produces a value in [0,1] that alternates
            // between two colours in a diamond/triangle tessellation pattern
            // inspired by Ivorian kente and wax-print textiles.
            // ------------------------------------------------------------------
            half WaxCell(float2 uv)
            {
                // Correct for portrait aspect ratio so diamonds are square
                uv.x *= _AspectRatio;

                float2 scaled  = uv * _PatternScale;

                // Rotate coordinate space 45 degrees to create diamonds
                float2 rotated;
                rotated.x = scaled.x + scaled.y;
                rotated.y = scaled.x - scaled.y;

                float2 cell    = floor(rotated);
                float2 fCell   = frac(rotated);

                // Alternating checkerboard cell parity
                half parity    = frac((cell.x + cell.y) * 0.5) > 0.25 ? 1.0 : 0.0;

                // Within each diamond cell add a triangle subdivision for wax-print detail:
                // compare the two halves of the frac coordinates
                half triSplit  = step(fCell.x, fCell.y);
                half subParity = frac((cell.x * 0.5 + cell.y * 0.333)) > 0.5 ? 1.0 : 0.0;

                return saturate(parity + triSplit * subParity * 0.5);
            }

            // ------------------------------------------------------------------
            // Reveal strategy: the pattern appears tile-by-tile in a radial
            // wave from the centre. _Progress drives how far from centre the
            // reveal front has reached.
            // Tiles with a "birth time" <= _Progress are visible.
            // ------------------------------------------------------------------
            half TileBirthTime(float2 uv)
            {
                // Distance from centre [0..~0.7] normalised to [0..1]
                float2 centred   = uv - float2(0.5, 0.5);
                centred.x       *= _AspectRatio;
                float  dist      = length(centred) * 1.4142; // normalise diagonal
                return saturate(dist);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half wax        = WaxCell(IN.uv);
                half3 patColor  = lerp(_Color1.rgb, _Color2.rgb, wax);

                // Reveal: pixels whose birth time > _Progress are transparent
                half birthTime  = TileBirthTime(IN.uv);

                // Add a soft ~0.05 feather at the reveal front
                half revealMask = saturate((_Progress - birthTime) * 20.0);

                // Pulse alpha at the reveal front for a glowing wave
                half frontGlow  = saturate(1.0 - abs(birthTime - _Progress) * 15.0);
                patColor       += frontGlow * 0.4;

                half finalAlpha = revealMask * lerp(_Color1.a, _Color2.a, wax);

                return half4(patColor, finalAlpha);
            }
            ENDHLSL
        }
    }

    FallBack "UI/Default"
}
