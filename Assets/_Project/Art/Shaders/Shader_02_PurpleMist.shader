// REROOT 세계수 둘레의 짙은 보라 안개 덩어리. 빛을 받지 않는 반투명 셰이더.
// 알파 = 색 알파 × 가장자리 부드럽게(시선과 면이 비스듬할수록 옅게) × 위로 갈수록 옅게(오브젝트 Y 0 → 0.5).
// 멀리서도 보이게 안개는 _FogScale만큼만 받는다. 그림자는 없다.
Shader "REROOT/PurpleMist"
{
    Properties
    {
        _Color("Color", Color) = (0.45, 0.2, 0.65, 0.55)
        _EdgeSoftness("Edge Softness", Range(0.1, 4)) = 1.5
        _FogScale("Fog Scale", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "Mist"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex MistVertex
            #pragma fragment MistFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _EdgeSoftness;
                half _FogScale;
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
                float heightOS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings MistVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs _position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = _position.positionCS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.viewDirWS = GetWorldSpaceViewDir(_position.positionWS);
                output.heightOS = input.positionOS.y;
                output.fogFactor = ComputeFogFactor(_position.positionCS.z);
                return output;
            }

            half4 MistFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 _normal = normalize(input.normalWS);
                float3 _view = normalize(input.viewDirWS);
                half _edge = pow(saturate(dot(_normal, _view)), _EdgeSoftness);
                half _top = 1 - saturate(input.heightOS / 0.5);
                half4 _color = half4(_Color.rgb, _Color.a * _edge * _top);
                _color.rgb = lerp(_color.rgb, MixFog(_color.rgb, input.fogFactor), _FogScale);
                return _color;
            }
            ENDHLSL
        }
    }
}
