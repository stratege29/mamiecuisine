Shader "MamieCuisine/OutlinePulse"
{
    // Animated pulsing outline for tile selection and hint suggestions.
    // Detects alpha edges by sampling 4 neighbours, then pulses the outline width.
    // Sprite-compatible, URP 17, SRP Batcher.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D)            = "white" {}
        _OutlineColor              ("Outline Color",  Color)         = (1, 0.84, 0, 1)
        _OutlineWidth              ("Outline Width",  Range(0, 0.05))= 0.02
        _PulseSpeed                ("Pulse Speed",    Range(0, 5))   = 2.0
        _Color                     ("Tint",           Color)         = (1, 1, 1, 1)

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
            Name "OutlinePulse"

            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma target   2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MainTex_TexelSize;
                half4  _OutlineColor;
                half4  _Color;
                half   _OutlineWidth;
                half   _PulseSpeed;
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

            half SampleAlpha(float2 uv)
            {
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).a;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                texColor *= IN.color;

                // Animate outline width with a sin-based pulse
                // _Time.y is seconds elapsed; use a smooth 0..1..0 oscillation
                half pulse        = (sin(_Time.y * _PulseSpeed * TWO_PI) * 0.5 + 0.5);
                half dynWidth     = _OutlineWidth * (0.5 + 0.5 * pulse);

                // Sample 4-tap neighbourhood at the dynamic offset to detect edges
                float2 texelSize = _MainTex_TexelSize.xy;
                // Scale offset in texel space — clamp minimum to avoid zero on tiny textures
                float2 offset    = max(float2(dynWidth, dynWidth), texelSize * 1.5);

                half alphaUp    = SampleAlpha(IN.uv + float2( 0,        offset.y));
                half alphaDown  = SampleAlpha(IN.uv + float2( 0,       -offset.y));
                half alphaRight = SampleAlpha(IN.uv + float2( offset.x,  0));
                half alphaLeft  = SampleAlpha(IN.uv + float2(-offset.x,  0));

                half maxNeighbour = max(max(alphaUp, alphaDown), max(alphaRight, alphaLeft));

                // A pixel is part of the outline if it is transparent but a neighbour is opaque
                half outlineMask = (1.0 - texColor.a) * maxNeighbour;

                // Build final colour: sprite pixels are unchanged; outline pixels get _OutlineColor
                half4 finalColor;
                finalColor.rgb = lerp(_OutlineColor.rgb, texColor.rgb, texColor.a);
                finalColor.a   = saturate(texColor.a + outlineMask * _OutlineColor.a * pulse);

                return finalColor;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/2D/Sprite-Unlit-Default"
}
