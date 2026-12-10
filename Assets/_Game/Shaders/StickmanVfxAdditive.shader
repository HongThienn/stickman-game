Shader "Custom/StickmanVfxAdditive"
{
    Properties
    {
        _MainTex("Main Texture", 2D) = "white" {}
        [HDR] _BaseColor("Base Color (HDR)", Color) = (1, 1, 1, 1)
        _ScrollSpeed("Scroll XY / Spin Z", Vector) = (0, 0, 0, 0)
        _AlphaMult("Alpha Multiplier", Range(0, 4)) = 1.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "VfxAdditive"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float4 color      : COLOR;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _BaseColor;
                float4 _ScrollSpeed;
                float _AlphaMult;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                float2 uv = TRANSFORM_TEX(input.uv, _MainTex);

                float spin = _ScrollSpeed.z * _Time.y;
                if (abs(spin) > 0.0001)
                {
                    float s = sin(spin);
                    float c = cos(spin);
                    float2 centered = uv - float2(0.5, 0.5);
                    uv = float2(centered.x * c - centered.y * s, centered.x * s + centered.y * c) + float2(0.5, 0.5);
                }

                uv += _ScrollSpeed.xy * _Time.y;
                output.uv = uv;
                output.color = input.color;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv);
                half4 col = tex * _BaseColor * input.color;
                col.a = saturate(tex.a * _BaseColor.a * input.color.a * _AlphaMult);
                return col;
            }
            ENDHLSL
        }
    }
}
