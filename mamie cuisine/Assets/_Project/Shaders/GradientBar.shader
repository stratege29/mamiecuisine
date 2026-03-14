Shader "MamieCuisine/GradientBar"
{
    // Multi-stop gradient fill bar for the fire gauge.
    // UV.x controls the fill; four colour stops map green -> yellow -> orange -> red.
    // Optional additive glow pulse at high fill values.
    // UI Image compatible, URP 17, SRP Batcher.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture",  2D)           = "white" {}
        _FillAmount                ("Fill Amount",     Range(0, 1))  = 0.5
        _Color1                    ("Color 1 (low)",   Color)        = (0.2, 0.85, 0.2, 1)
        _Color2                    ("Color 2",         Color)        = (0.9, 0.9,  0.1, 1)
        _Color3                    ("Color 3",         Color)        = (1.0, 0.5,  0.0, 1)
        _Color4                    ("Color 4 (high)",  Color)        = (0.8, 0.05, 0.05, 1)
        _Threshold1                ("Threshold 1-2",   Range(0, 1))  = 0.33
        _Threshold2                ("Threshold 2-3",   Range(0, 1))  = 0.66
        _Threshold3                ("Threshold 3-4",   Range(0, 1))  = 0.88
        _GlowPulse                 ("Glow Pulse",      Range(0, 1))  = 0.0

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
            "Queue"           = "Transparent"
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
        ZTest   [unity_GUIZTestMode]
        Blend   SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "GradientBar"

            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma target   2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4  _Color1;
                half4  _Color2;
                half4  _Color3;
                half4  _Color4;
                half   _FillAmount;
                half   _Threshold1;
                half   _Threshold2;
                half   _Threshold3;
                half   _GlowPulse;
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
                OUT.color       = IN.color;
                return OUT;
            }

            // Evaluate the 4-stop gradient at position t in [0,1].
            half3 EvalGradient(half t)
            {
                half3 col;
                if (t < _Threshold1)
                {
                    half localT = t / max(_Threshold1, 0.001);
                    col = lerp(_Color1.rgb, _Color2.rgb, localT);
                }
                else if (t < _Threshold2)
                {
                    half localT = (t - _Threshold1) / max(_Threshold2 - _Threshold1, 0.001);
                    col = lerp(_Color2.rgb, _Color3.rgb, localT);
                }
                else
                {
                    half localT = (t - _Threshold2) / max(_Threshold3 - _Threshold2, 0.001);
                    localT = saturate(localT);
                    col = lerp(_Color3.rgb, _Color4.rgb, localT);
                }
                return col;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                mask *= IN.color;

                // Discard pixels beyond the fill boundary (hard cutoff for crisp bar edge)
                // A small anti-alias softening keeps it smooth on retina screens
                half fillEdge = _FillAmount;
                half fillMask = saturate((fillEdge - IN.uv.x) * 80.0);

                // Sample gradient colour at this pixel's horizontal position,
                // normalised to the filled region so colour always progresses 0..fill
                half gradientT  = (IN.uv.x / max(_FillAmount, 0.001));
                gradientT       = saturate(gradientT);
                half3 gradColor = EvalGradient(gradientT);

                // Glow pulse: additive brightness ripple at the leading edge, scaled by _GlowPulse
                half glowSin  = sin(_Time.y * 6.0) * 0.5 + 0.5;
                half edgeProx = saturate(1.0 - abs(IN.uv.x - fillEdge) * 20.0);
                gradColor    += gradColor * edgeProx * _GlowPulse * glowSin * 1.5;

                half4 finalColor;
                finalColor.rgb = gradColor;
                finalColor.a   = fillMask * mask.a;

                return finalColor;
            }
            ENDHLSL
        }
    }

    FallBack "UI/Default"
}
