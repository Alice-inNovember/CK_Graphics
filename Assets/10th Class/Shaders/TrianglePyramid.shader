// 10강 실습 2 | 입력 삼각형의 중심에서 외적 법선 방향으로 Height만큼 꼭짓점을 올린다.
// 외적 순서를 바꾸면 솟는 방향이 뒤집힌다. 이 예제는 면적이 있는 삼각형을 입력으로 사용한다.
// 밑면 1개와 측면 3개를 독립 스트립으로 보낸다. 호출당 4×3=12정점. Quad에 적용하면 삼각뿔 2개.
Shader "10th Class/Triangle Pyramid"
{
	Properties
	{
		_Height("Pyramid Height", Range(0.1, 3)) = 1.5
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
				float _Height;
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

			// One input triangle becomes a base and three independent side faces.
			[maxvertexcount(12)]
			void geom(triangle V2G input[3], inout TriangleStream<G2F> stream)
			{
				float3 p0 = input[0].positionOS;
				float3 p1 = input[1].positionOS;
				float3 p2 = input[2].positionOS;
				float3 center = (p0 + p1 + p2) / 3.0;
				float3 normal = normalize(cross(p1 - p0, p2 - p0));
				float3 apex = center + normal * _Height;

				stream.Append(MakeVertex(p0, _BottomColor));
				stream.Append(MakeVertex(p2, _BottomColor));
				stream.Append(MakeVertex(p1, _BottomColor));
				stream.RestartStrip();

				float3 points[3] = {p0, p1, p2};
				[unroll]
				for (int i = 0; i < 3; ++i)
				{
					half shade = 0.65h + 0.175h * i;
					stream.Append(MakeVertex(points[i], half4(_BottomColor.rgb * shade, 1)));
					stream.Append(MakeVertex(points[(i + 1) % 3], half4(_BottomColor.rgb * shade, 1)));
					stream.Append(MakeVertex(apex, half4(_TopColor.rgb * shade, 1)));
					stream.RestartStrip();
				}
			}

			half4 frag(G2F input) : SV_Target { return input.color; }
			ENDHLSL
		}
	}
}
