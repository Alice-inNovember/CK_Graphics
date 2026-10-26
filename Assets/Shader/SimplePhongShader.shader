Shader "Custom/Shader"
{
    Properties
    {
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        _AmbientColor("Ambient Color", Color) = (0.1, 0.1, 0.1, 1)
        _AmbientStrength("Ambient Strength", Range(0, 1)) = 1
        _SpecularColor("Specular Color", Color) = (1, 1, 1, 1)
        _SpecularStrength("Specular Strength", Range(0, 1)) = 0.5
        _Shininess("Shininess", Range(1, 256)) = 32
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "PhongForward"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            #define MAX_MANUAL_LIGHTS 16
            int _ManualLightCount;
            float4 _ManualLightPositions[MAX_MANUAL_LIGHTS]; // xyz: 광원 위치, w: 유형(0 Directional, 1 Point, 2 Spot).
            float4 _ManualLightDirections[MAX_MANUAL_LIGHTS]; // xyz: 빛의 진행 방향, w: 범위.
            float4 _ManualLightColors[MAX_MANUAL_LIGHTS]; // rgb: 색상 * 세기.
            float4 _ManualLightParameters[MAX_MANUAL_LIGHTS]; // x/y: 내부/외부 원뿔 반각의 코사인.

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _AmbientColor;
                half4 _SpecularColor;
                half _AmbientStrength;
                half _SpecularStrength;
                float _Shininess;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION; // 오브젝트 공간의 정점 위치 (Object Space).
                float3 normalOS : NORMAL; // 오브젝트 공간에서 표면에 수직인 법선 벡터.
                float2 uv : TEXCOORD0; // 텍스처를 읽을 2차원 좌표.
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION; // 정점 출력은 클립 공간 위치. 프래그먼트 입력에서는 화면 픽셀 좌표로 변환된다.
                float3 positionWS : TEXCOORD0; // 조명을 계산할 표면의 월드 공간 위치 (World Space).
                float3 normalWS : TEXCOORD1; // 월드 공간의 법선. 보간 후 프래그먼트에서 다시 정규화한다.
                float2 uv : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }
            
            // N: 월드 공간 단위 법선, V: 표면에서 카메라로 향하는 단위 벡터.
            // L: 표면에서 광원으로 향하는 단위 벡터. 세 종류의 광원이 공통으로 사용한다.
            half3 CalculatePhong(float3 L, half3 lightColor, float attenuation, float3 N, float3 V)
            {
                float NdotL = saturate(dot(N, L)); // 확산 반사: 법선과 광원 방향 사이 각도의 코사인.
                float3 R = reflect(-L, N); // 입사 방향 -L을 법선 N에 대해 반사한 방향.
                float specular = pow(saturate(dot(R, V)), max(_Shininess, 1.0));
                specular *= NdotL > 0.0 ? 1.0 : 0.0;
                return (NdotL + _SpecularColor.rgb * specular * _SpecularStrength)
                    * lightColor * attenuation;
            }

            half3 CalculateManualLight(int index, float3 P, float3 N, float3 V)
            {
                int type = (int)_ManualLightPositions[index].w;
                float3 forward = _ManualLightDirections[index].xyz;
                float3 L;
                float attenuation = 1.0;

                if (type == 0)
                {
                    // [Directional] 위치는 사용하지 않는다. 빛의 진행 방향과 반대가 L이다.
                    // 모든 표면에 동일한 방향을 적용하며 거리 감쇠는 없다.
                    L = -forward;
                }
                else
                {
                    // [Point / Spot] Q: 광원 위치, P: 현재 픽셀의 월드 위치.
                    float3 Q = _ManualLightPositions[index].xyz;
                    float3 toLight = Q - P;
                    float distanceToLight = length(toLight);
                    L = toLight / max(distanceToLight, 0.0001);

                    // [Point] 범위 안에서 (1 - 거리/범위)^2로 감쇠하는 실습용 모델.
                    float range = max(_ManualLightDirections[index].w, 0.01);
                    float distanceAttenuation = saturate(1.0 - distanceToLight / range);
                    attenuation = distanceAttenuation * distanceAttenuation;

                    if (type == 2)
                    {
                        // [Spot] 광원 진행 방향과 광원→표면 방향(-L)의 각도를 비교한다.
                        // 내부 원뿔은 1, 외부는 0, 경계 사이는 부드럽게 보간한다.
                        float cosAngle = dot(forward, -L);
                        float innerCos = _ManualLightParameters[index].x;
                        float outerCos = _ManualLightParameters[index].y;
                        float angleAttenuation = smoothstep(outerCos, innerCos, cosAngle);
                        attenuation *= angleAttenuation;
                    }
                }
                return CalculatePhong(L, _ManualLightColors[index].rgb, attenuation, N, V);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS); // Normal: 표면에 수직인 월드 공간의 단위 법선 벡터.
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS); // View: 표면에서 카메라 쪽을 향하는 월드 공간의 단위 벡터.
                half3 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;

                // Ambient는 광원 개수와 관계없이 한 번만 더한다.
                half3 lighting = _AmbientColor.rgb * _AmbientStrength;
                // Unity Light 대신 ManualPhongLight가 전달한 광원을 합산한다.
                for (int index = 0; index < min(_ManualLightCount, MAX_MANUAL_LIGHTS); index++)
                    lighting += CalculateManualLight(index, input.positionWS, N, V);
                return half4(baseColor * lighting, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
