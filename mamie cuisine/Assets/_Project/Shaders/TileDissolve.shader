Shader "MamieCuisine/TileDissolve"
{
    // Noise-based dissolution for tile destruction animations.
    // Falls back to procedural UV noise when no _NoiseTex is supplied.
    // Sprite-compatible, alpha-blended, URP 17 SRP Batcher.
    Properties
    {
        [PerRendererData] _MainTex    ("Sprite Texture",    2D)             = "white" {}
        _NoiseTex                     ("Noise Texture",     2D)             = "white" {}
        _DissolveAmount               ("Dissolve Amount",   Range(0, 1))    = 0.0
        _EdgeColor                    ("Edge Color",        Color)          = (1, 0.5, 0.0, 1)
        _EdgeWidth                    ("Edge Width",        Range(0, 0.1))  = 0.04
        _Color                        ("Tint",              Color)          = (1, 1, 1, 1)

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
            Name "TileDissolve"

            HLSLPROGRAM
            #pragma vertex   vert
            #pragma fragment frag
            #pragma target   2.0

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _NoiseTex_ST;
                half4  _EdgeColor;
                half4  _Color;
                half   _DissolveAmount;
                half   _EdgeWidth;
            CBUFFER_END

            TEXTURE2D(_MainTex);  SAMPLER(sampler_MainTex);
            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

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
                float2 uvNoise     : TEXCOORD1;
                half4  color       : COLOR;
            };

            // Lightweight procedural value noise using a frac(sin) hash.
            // Used when _NoiseTex is the default white texture.
            half ProcNoise(float2 uv)
            {
                float2 i = floor(uv * 8.0);
                float2 f = frac( uv * 8.0);
                // Smooth step interpolation
                float2 u = f * f * (3.0 - 2.0 * f);

                half a = frac(sin(dot(i,              float2(127.1, 311.7))) * 43758.5);
                half b = frac(sin(dot(i + float2(1,0),float2(127.1, 311.7))) * 43758.5);
                half c = frac(sin(dot(i + float2(0,1),float2(127.1, 311.7))) * 43758.5);
                half d = frac(sin(dot(i + float2(1,1),float2(127.1, 311.7))) * 43758.5);

                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv          = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.uvNoise     = TRANSFORM_TEX(IN.uv, _NoiseTex);
                OUT.color       = IN.color * _Color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 texColor = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                texColor *= IN.color;

                // Combine sampled noise with procedural noise for variety
                half noiseTexVal = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, IN.uvNoise).r;
                half procNoise   = ProcNoise(IN.uv);
                // Blend: 60% texture noise, 40% procedural (fallback gracefully if NoiseTex = white)
                half noiseVal = lerp(procNoise, noiseTexVal, 0.6);

                // Dissolve: discard pixels whose noise value is below the threshold
                half dissolveThresh = _DissolveAmount;
                clip(noiseVal - dissolveThresh);

                // Edge glow: pixels just above the dissolve threshold
                half edgeFactor = saturate((noiseVal - dissolveThresh) / max(_EdgeWidth, 0.001));
                // Additive edge color
                half4 finalColor = texColor;
                finalColor.rgb   = lerp(_EdgeColor.rgb * _EdgeColor.a * 2.0, texColor.rgb, edgeFactor);
                finalColor.a     = texColor.a * edgeFactor;

                return finalColor;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/2D/Sprite-Unlit-Default"
}
