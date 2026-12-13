// 1번. XY 평면의 기본 Quad 전용. Depth 0은 입력 면, 1은 정육면체. GeometryBounds로 Z 경계를 확장한다.
Shader "FinalPrep/Mock/Primitive Cube"
{
	Properties
	{
		_Depth("Depth", Range(0, 2)) = 1
		_BottomColor("Bottom Color", Color) = (0.05, 0.25, 0.85, 1)
		_TopColor("Top Color", Color) = (1, 0.2, 0.08, 1)
	}
	SubShader
	{
		Tags
		{
			"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"
		}
		Pass
		{
			Tags
			{
				"LightMode"="SRPDefaultUnlit"
			}
			Cull Off
			ZWrite On
			HLSLPROGRAM
			#pragma target 4.0
			#pragma vertex vert
			#pragma geometry geom
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			CBUFFER_START(UnityPerMaterial)
				float _Depth;
				half4 _BottomColor;
				half4 _TopColor;
			CBUFFER_END

			struct Attributes
			{
				float4 positionOS : POSITION;
			};

			struct V2G
			{
				float4 positionCS : SV_POSITION;
				float3 positionOS : TEXCOORD0;
			};

			struct G2F
			{
				float4 positionCS : SV_POSITION;
				half4 color : COLOR0;
			};

			V2G vert(Attributes input)
			{
				V2G output;
				output.positionOS = input.positionOS.xyz;
				output.positionCS = TransformObjectToHClip(output.positionOS);
				return output;
			}

			G2F MakeVertex(float3 positionOS, half4 color)
			{
				G2F output;
				output.positionCS = TransformObjectToHClip(positionOS);
				output.color = color;
				return output;
			}

			[maxvertexcount(24)]
			void geom(triangle V2G input[3], uint primitiveID : SV_PrimitiveID,
			          inout TriangleStream<G2F> stream)
			{
				// 입력 삼각형은 두 개지만 0번만 큐브 전체를 출력한다.
				if (primitiveID != 0)
					return;

				float2 a = input[0].positionOS.xy;
				float2 b = input[1].positionOS.xy;
				float2 c = input[2].positionOS.xy;
				float2 lo = min(a, min(b, c));
				float2 hi = max(a, max(b, c));
				float baseZ = input[0].positionOS.z;
				float endZ = baseZ + (hi.x - lo.x) * _Depth;

				float3 corners[8] = {
					float3(lo.x, lo.y, baseZ), float3(hi.x, lo.y, baseZ),
					float3(lo.x, hi.y, baseZ), float3(hi.x, hi.y, baseZ),
					float3(lo.x, lo.y, endZ), float3(hi.x, lo.y, endZ),
					float3(lo.x, hi.y, endZ), float3(hi.x, hi.y, endZ)
				};
				// 한 행은 사각형 한 면이다. 4정점 스트립은 2삼각형을 만든다.
				int4 faces[6] = {
					int4(0, 2, 1, 3), int4(4, 5, 6, 7),
					int4(0, 1, 4, 5), int4(2, 6, 3, 7),
					int4(0, 4, 2, 6), int4(1, 3, 5, 7)
				};

				[unroll]
				for (int face = 0; face < 6; face++)
				{
					if (_Depth == 0 && face > 0) break;
					half4 color = lerp(_BottomColor, _TopColor, face / 5.0);
					[unroll]
					for (int vertex = 0; vertex < 4; vertex++)
						stream.Append(MakeVertex(corners[faces[face][vertex]], color));
					stream.RestartStrip();
				}
			}

			half4 frag(G2F input) : SV_Target { return input.color; }
			ENDHLSL
		}
	}
}
