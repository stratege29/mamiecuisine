Shader "MamieCuisine/UIGlow"
{
    // Adds an outer glow halo around UI Images and Sprites.
    // Compatible with URP 17 SRP Batcher.
    // One draw call, alpha-blended transparent.
    Properties
    {
        [PerRendererData] _MainTex     ("Sprite Texture",  2D)            = "white" {}
        _GlowColor                     ("Glow Color",      Color)         = (1, 0.6, 0.1, 1)
        _GlowIntensity                 ("Glow Intensity",  Range(0, 5))   = 1.5
        _GlowRadius                    ("Glow Radius",     Range(0, 0.1)) = 0.03
        _Color                         ("Tint",            Color)         = (1, 1, 1, 1)

        // Unity UI stencil properties
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil     ("Stencil ID",          Float) = 0
        [HideInInspector] _StencilOp   ("Stencil Operation",   Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask  ("Stencil Read Mask",  Float) = 255
        [HideInInspector] _ColorMask   ("Color Mask",          Float) = 15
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
            Ref   [_Stencil]
            Comp  [_StencilComp]
            Pass  [_StencilOp]
            ReadMask  [_StencilReadMask]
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
            Name "UIGlow"

            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma target   2.0

            // SRP Batcher compatibility: all per-material uniforms in one CBUFFER
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MainTex_TexelSize;
                half4  _GlowColor;
                half   _GlowIntensity;
                half   _GlowRadius;
                half4  _Color;
            CBUFFER_END

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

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

            // Sample the alpha at an offset UV to accumulate glow contribution.
            // 8-tap circular pattern balances quality vs. Mali-G52 ALU cost.
            half SampleAlphaAt(float2 uv, float2 offset)
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv + offset).a;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                texColor *= IN.color;

                // Accumulate neighbour alpha with 8-tap pattern on glow radius
                half glowAccum = 0.0;
                float r = _GlowRadius;

                // Axis-aligned taps
                glowAccum += SampleAlphaAt(IN.uv, float2( r,  0));
                glowAccum += SampleAlphaAt(IN.uv, float2(-r,  0));
                glowAccum += SampleAlphaAt(IN.uv, float2( 0,  r));
                glowAccum += SampleAlphaAt(IN.uv, float2( 0, -r));
                // Diagonal taps (0.707 * r)
                float d = r * 0.707;
                glowAccum += SampleAlphaAt(IN.uv, float2( d,  d));
                glowAccum += SampleAlphaAt(IN.uv, float2(-d,  d));
                glowAccum += SampleAlphaAt(IN.uv, float2( d, -d));
                glowAccum += SampleAlphaAt(IN.uv, float2(-d, -d));

                glowAccum /= 8.0;
                glowAccum  = saturate(glowAccum * _GlowIntensity);

                // Glow contributes only where the original pixel is transparent
                half glowMask  = (1.0 - texColor.a) * glowAccum;
                half4 glowContrib = half4(_GlowColor.rgb * _GlowColor.a, glowMask);

                // Composite: glow behind sprite
                half4 finalColor;
                finalColor.rgb = lerp(glowContrib.rgb, texColor.rgb, texColor.a);
                finalColor.a   = saturate(texColor.a + glowContrib.a);

                return finalColor;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/2D/Sprite-Unlit-Default"
}
