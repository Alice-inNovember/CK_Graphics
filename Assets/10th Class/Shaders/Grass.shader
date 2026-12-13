// 10강 실습 3 | XZ 격자의 삼각형마다 풀잎 한 장. Grass.mat의 세 노이즈는 높이·방향·바람을 조절한다.
// VS에는 픽셀 미분이 없어 SAMPLE_TEXTURE2D_LOD로 밉 레벨을 지정한다. GS에서 세 정점의 값을 평균 낸다.
// 평지의 옆 방향은 (cosθ,0,sinθ). 경사면에서는 법선 N과 나란하지 않은 기준축 A를 골라
// X=normalize(cross(A,N)), Z=cross(N,X), side=X*cosθ+Z*sinθ로 바꾸고 높이를 N 방향에 더한다.
// heights는 높이와 색, widths는 좌우 폭, bends는 휘어짐이다. 뿌리는 고정하고 끝으로 갈수록 많이 흔든다.
// 정점 7개를 끊지 않고 보내면 5삼각형. _WindSpeed=0은 정지, _WindStrength=0은 굽힘 제거.
Shader "10th Class/Grass"
{
	Properties
	{
		_Height("Height",Range(0.05,3))=0.7
		_Width("Half Width",Range(0.005,0.3))=0.045
		_WindStrength("Wind Strength",Range(0,1.5))=0.25
		_WindSpeed("Wind Speed",Range(0,8))=2.5
		_BottomColor("Bottom",Color)=(0.025,0.17,0.045,1)
		_TopColor("Top",Color)=(0.4,0.9,0.18,1)
		_HeightMap("Height Noise",2D)="gray" {}
		_RotationMap("Direction Noise",2D)="gray" {}
		_WindMap("Wind Noise",2D)="gray" {}
	}
	SubShader
	{
		Tags
		{
			"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"
		}
		Pass
		{
			Cull Off
			HLSLPROGRAM
			#pragma target 4.0
			#pragma vertex vert
			#pragma geometry geom
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			TEXTURE2D(_HeightMap);
			SAMPLER(sampler_HeightMap);
			TEXTURE2D(_RotationMap);
			SAMPLER(sampler_RotationMap);
			TEXTURE2D(_WindMap);
			SAMPLER(sampler_WindMap);
			CBUFFER_START(UnityPerMaterial)
				float _Height, _Width, _WindStrength, _WindSpeed;
				float4 _BottomColor, _TopColor;
			CBUFFER_END

			struct A
			{
				float4 p:POSITION;
				float2 uv:TEXCOORD0;
			};

			struct V
			{
				float4 clip:SV_POSITION;
				float3 p:TEXCOORD0;
				float3 noise:TEXCOORD1;
			};

			struct F
			{
				float4 p:SV_POSITION;
				half4 color:COLOR0;
			};

			V vert(A a)
			{
				V o;
				o.p = a.p.xyz;
				o.clip = TransformObjectToHClip(o.p);
				o.noise = float3(
					SAMPLE_TEXTURE2D_LOD(_HeightMap, sampler_HeightMap, a.uv, 0).r,
					SAMPLE_TEXTURE2D_LOD(_RotationMap, sampler_RotationMap, a.uv, 0).r,
					SAMPLE_TEXTURE2D_LOD(_WindMap, sampler_WindMap, a.uv, 0).r);
				return o;
			}

			[maxvertexcount(7)]
			void geom(triangle V v[3], inout TriangleStream<F> s)
			{
				float3 c = (v[0].p + v[1].p + v[2].p) / 3;
				float3 n = (v[0].noise + v[1].noise + v[2].noise) / 3;
				float angle = n.y * 6.283185;
				float3 side = float3(cos(angle), 0, sin(angle));
				float h = _Height * lerp(0.55, 1.45, n.x);
				float3 bend = normalize(float3(1, 0, 0.33)) * sin(_Time.y * _WindSpeed + c.x * 1.71 + c.z * 1.27) *
					_WindStrength * lerp(0.4, 1.2, n.z);
				float heights[7] = {0, 0, 0.35, 0.35, 0.72, 0.72, 1};
				float widths[7] = {-1, 1, -0.72, 0.72, -0.35, 0.35, 0};
				float bends[7] = {0, 0, 0.25, 0.25, 0.7, 0.7, 1};
				for (int j = 0; j < 7; j++)
				{
					F o;
					float3 p = c + float3(0, h * heights[j], 0) + side * _Width * widths[j] + bend * bends[j];
					o.p = TransformObjectToHClip(p);
					o.color = lerp(_BottomColor, _TopColor, heights[j]);
					s.Append(o);
				}
				s.RestartStrip();
			}

			half4 frag(F i):SV_Target { return i.color; }
			ENDHLSL
		}
	}
}