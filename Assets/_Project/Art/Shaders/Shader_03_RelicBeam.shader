// REROOT 유물 나무 빛기둥. 빛을 받지 않고 더해지는(Additive) 셰이더라 안개 너머에서도 보인다.
// 세기 = 색 × 아래에서 위로 옅어짐(오브젝트 Y -1 → 1, 원기둥 메시 기준) × 가장자리 부드럽게 × 거리(가까이 가면 은은하게, RelicGlowDistance.hlsl). 안개는 받지 않는다. 그림자는 없다.
Shader "REROOT/RelicBeam"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (1.6, 1.4, 0.5, 1)
        _FadePower("Fade Power", Range(0.2, 4)) = 1.5
        _EdgeSoftness("Edge Softness", Range(0.1, 4)) = 1.2
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Beam"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex BeamVertex
            #pragma fragment BeamFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "RelicGlowDistance.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _FadePower;
                half _EdgeSoftness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                float height01 : TEXCOORD2;
                float3 positionWS : TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings BeamVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.positionWS = positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(positionWS);
                output.height01 = saturate(input.positionOS.y * 0.5 + 0.5);
                return output;
            }

            half4 BeamFragment(Varyings input) : SV_Target
            {
                half fade = pow(1.0 - input.height01, _FadePower);
                half facing = saturate(abs(dot(normalize(input.normalWS), normalize(input.viewDirWS))));
                half edge = pow(facing, _EdgeSoftness);
                return half4(_Color.rgb * (fade * edge * RelicGlowStrength(input.positionWS)), 1.0);
            }
            ENDHLSL
        }
    }
}
