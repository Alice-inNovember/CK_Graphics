Shader "Custom/PhongTexture"
{
	Properties
	{
		[MainTexture] _BaseMap("Base Map", 2D) = "white" {}
		_DetailMap("Detail Map", 2D) = "white" {}
		[MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
		_AmbientColor("Ambient Color", Color) = (0.1, 0.1, 0.1, 1)
		_AmbientStrength("Ambient Strength", Range(0, 1)) = 1
		_SpecularColor("Specular Color", Color) = (1, 1, 1, 1)
		_SpecularStrength("Specular Strength", Range(0, 1)) = 0.5
		_TextBland("Text Bland", Range(0, 1)) = 0.5
		_Shininess("Shininess", Range(1, 256)) = 32
	}

	SubShader
	{
		Tags
		{
			"RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry"
		}

		Pass
		{
			Name "PhongForward"
			Tags
			{
				"LightMode" = "UniversalForwardOnly"
			}

			HLSLPROGRAM
			#pragma vertex Vert
			#pragma fragment Frag
			// Forward / Forward+ 각각의 광원 전달 방식에 맞는 변형.
			#pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
			#pragma multi_compile _ _CLUSTER_LIGHT_LOOP
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

			TEXTURE2D(_BaseMap);
			TEXTURE2D(_DetailMap);
			SAMPLER(sampler_BaseMap);
			SAMPLER(sampler_DetailMap);

			CBUFFER_START(UnityPerMaterial)
				float4 _BaseMap_ST;
				float4 _DetailMap_ST;
				half4 _BaseColor;
				half4 _AmbientColor;
				half4 _SpecularColor;
				half _AmbientStrength;
				half _SpecularStrength;
				half _TextBland;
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
				output.uv = input.uv;
				return output;
			}

			// 모든 광원에 동일한 퐁 계산을 적용한다.
			// Ambient/림/발광은 여기 넣지 않는다. 광원 수만큼 중복되지 않도록 한다.
			half3 EvaluateLight(Light light, half3 albedo, float3 N, float3 V)
			{
				float3 L = light.direction;
				float NdotL = saturate(dot(N, L));
				float diffuseFactor = NdotL;
				float3 R = reflect(-L, N); // reflect 입력은 광원 -> 표면 방향.
				float specularFactor = pow(saturate(dot(R, V)), max(_Shininess, 1));
				specularFactor *= NdotL > 0 ? 1 : 0; // 뒷면 하이라이트 방지.
				half3 diffuse = albedo * light.color * diffuseFactor;
				half3 specular = _SpecularColor.rgb * light.color * specularFactor * _SpecularStrength;
				// URP가 Point의 거리/범위와 Spot의 원뿔 감쇠까지 계산해 준다.
				return (diffuse + specular) * light.distanceAttenuation * light.shadowAttenuation;
			}

			half4 Frag(Varyings input) : SV_Target
			{
				float3 N = normalize(input.normalWS); // Normal: 표면에 수직인 월드 공간의 단위 법선 벡터.
				float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS); // View: 표면에서 카메라 쪽을 향하는 월드 공간의 단위 벡터.
				half3 _BaseMapColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv * _BaseMap_ST.xy + _BaseMap_ST.zw).rgb;
				half3 _DetailMapColor = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, input.uv * _DetailMap_ST.xy + _DetailMap_ST.zw).rgb;
				half3 baseColor = (_BaseMapColor * (1 - _TextBland) + _DetailMapColor * _TextBland) * _BaseColor.rgb;

				// [D/E: Unity 광원 합산] 주 광원 1개 + URP가 전달한 추가 광원.
				half3 color = baseColor * _AmbientColor.rgb * _AmbientStrength;
				color += EvaluateLight(GetMainLight(), baseColor, N, V);

				// LIGHT_LOOP_BEGIN은 Forward+에서 이 이름의 InputData를 참조한다.
				InputData inputData = (InputData)0;
				inputData.positionWS = input.positionWS;
				inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);

				#if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX) || USE_CLUSTER_LIGHT_LOOP
				// Forward+의 추가 Directional은 Point/Spot 클러스터와 별도로 합산.
				#if USE_CLUSTER_LIGHT_LOOP
				UNITY_LOOP for (uint lightIndex = 0;
					lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); ++lightIndex)
				{
					CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
					color += EvaluateLight(GetAdditionalLight(lightIndex, input.positionWS), baseColor, N, V);
				}
				#endif
				uint pixelLightCount = GetAdditionalLightsCount();
				LIGHT_LOOP_BEGIN(pixelLightCount)
					Light light = GetAdditionalLight(lightIndex, input.positionWS);
					color += EvaluateLight(light, baseColor, N, V);
				LIGHT_LOOP_END
				#endif
				return half4(color, 1);
			}
			ENDHLSL
		}
	}
	FallBack Off
}