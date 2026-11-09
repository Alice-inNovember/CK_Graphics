Shader "Custom/NormalMap"
{
	Properties
	{
		[MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
		[MainTexture] _BaseMap("Base Map", 2D) = "white" {}
		[Normal] _NormalMap("Normal Map", 2D) = "bump" {}
	}
	
	SubShader
	{
		Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }

		Pass
		{
			HLSLPROGRAM

			#pragma vertex vert
			#pragma fragment frag

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

			struct Attributes
			{
				float4 positionOS : POSITION;
				float3 normalOS : NORMAL;
				float4 tangentOS : TANGENT;
				float2 uv : TEXCOORD0;
			};

			struct Varyings
			{
				float4 positionHCS : SV_POSITION;
				float3 normalWS : TEXCOORD1;
				float4 tangentWS : TEXCOORD2;
				float2 uv : TEXCOORD0;
			};

			TEXTURE2D(_BaseMap);
			SAMPLER(sampler_BaseMap);
			TEXTURE2D(_NormalMap);
			SAMPLER(sampler_NormalMap);
			

			CBUFFER_START(UnityPerMaterial)
				half4 _BaseColor;
				float4 _BaseMap_ST;
			CBUFFER_END

			Varyings vert(Attributes IN)
			{
				Varyings OUT;
				VertexNormalInputs tbn = GetVertexNormalInputs(IN.normalOS, IN.tangentOS);
				OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
				OUT.normalWS = tbn.normalWS;
				OUT.tangentWS = float4(tbn.tangentWS, IN.tangentOS.w * GetOddNegativeScale());
				OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
				return OUT;
			}

			half4 frag(Varyings IN) : SV_Target
			{
				float3 N = normalize(IN.normalWS);
				float3 T = normalize(IN.tangentWS.xyz);
				float3 B = normalize(cross(N, T)) * IN.tangentWS.w;
				
				half3 nTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, IN.uv));
				float3 nWS = normalize(TransformTangentToWorld(nTS, float3x3(T,B,N)));
			   
				Light mainLight = GetMainLight();
				
				half NdotL = saturate(dot(nWS, mainLight.direction));
				half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
				half3 diffuse = color.rgb * mainLight.color * NdotL;
				return half4(diffuse, color.a);
			}
			ENDHLSL
		}
	}
}
