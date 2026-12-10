Shader "Custom/StickmanWaterDome"
{
    Properties
    {
        _MainTex("Caustic Texture", 2D) = "white" {}
        [HDR] _BaseColor("Body Tint", Color) = (0.18, 0.66, 1.0, 1)
        [HDR] _RimColor("Fresnel Rim Color", Color) = (0.65, 0.94, 1.0, 1)
        _CenterAlpha("Center Alpha", Range(0.0, 0.6)) = 0.14
        _FresnelPower("Fresnel Power", Range(0.5, 6.0)) = 2.4
        _CausticSpeed("Caustic Scroll XY", Vector) = (0.18, 0.24, 0, 0)
        _AlphaMult("Global Alpha Mult", Range(0, 2)) = 1.0
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "WaterDome"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
                float localY      : TEXCOORD3;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _BaseColor;
                float4 _RimColor;
                float _CenterAlpha;
                float _FresnelPower;
                float4 _CausticSpeed;
                float _AlphaMult;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                output.localY = input.positionOS.y;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 normalWS = normalize(input.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float fresnel = pow(saturate(1.0 - abs(dot(normalWS, viewDirWS))), _FresnelPower);

                float2 uv1 = input.uv * 2.0 + _CausticSpeed.xy * _Time.y;
                float2 uv2 = input.uv * 2.5 - float2(_CausticSpeed.y, -_CausticSpeed.x) * _Time.y * 0.7;
                half c1 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv1).r;
                half c2 = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv2).r;
                half caustic = saturate(c1 * 0.6h + c2 * 0.6h);

                float baseFoam = 1.0 - smoothstep(0.0, 0.18, input.localY);
                half3 col = lerp(_BaseColor.rgb, _RimColor.rgb, saturate(fresnel + caustic * 0.35h + baseFoam * 0.75h));
                col += _RimColor.rgb * (caustic * 0.45h + baseFoam * 0.55h);

                float alpha = saturate((_CenterAlpha + fresnel * 0.72 + caustic * 0.16 + baseFoam * 0.65) * _AlphaMult);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
