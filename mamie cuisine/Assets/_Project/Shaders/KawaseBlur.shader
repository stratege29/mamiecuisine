Shader "MamieCuisine/KawaseBlur"
{
    // Single-pass Kawase blur approximation for popup frosted-glass backgrounds.
    // Intended to be applied to a downsampled RenderTexture (factor 4) for Mali-G52 perf.
    // Samples 4 diagonal neighbours at _BlurOffset distance, averages them.
    // URP 17, SRP Batcher, transparent compatible.
    Properties
    {
        [PerRendererData] _MainTex ("Source Texture",  2D)           = "white" {}
        _BlurOffset                ("Blur Offset",     Range(0, 5))  = 1.5
        _Tint                      ("Tint / Darken",   Color)        = (0.85, 0.82, 0.78, 0.9)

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
            Name "KawaseBlur"

            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma target   2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MainTex_TexelSize;   // (1/w, 1/h, w, h)
                half4  _Tint;
                half   _BlurOffset;
            CBUFFER_END

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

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
                OUT.uv          = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Kawase kernel: sample at (±offset + 0.5) in each diagonal direction.
                // The half-texel offset is the defining characteristic of Kawase blur;
                // it avoids the centre-sample bias of a simple box blur.
                float2 texel  = _MainTex_TexelSize.xy;
                float2 offset = (float(_BlurOffset) + 0.5) * texel;

                half4 sum = half4(0, 0, 0, 0);
                sum += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv + float2( offset.x,  offset.y));
                sum += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv + float2(-offset.x,  offset.y));
                sum += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv + float2( offset.x, -offset.y));
                sum += SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv + float2(-offset.x, -offset.y));
                sum *= 0.25;

                // Apply tint (frosted glass warm colour cast + alpha control)
                sum.rgb *= _Tint.rgb;
                sum.a    = saturate(sum.a * _Tint.a);

                return sum;
            }
            ENDHLSL
        }
    }

    FallBack "UI/Default"
}
