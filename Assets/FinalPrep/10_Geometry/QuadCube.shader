// 10강 Quiz 1. 기본 Quad(로컬 XY, 한 변 1)에 적용. Scale=(1,1,1), Rotation=(20,30,0).
// Depth=0이면 원본, 1이면 정육면체. 두 삼각형의 가장 긴 변이 공유 대각선인 직사각형 전용.
// VS는 정점, GS는 기본 도형, 래스터화 뒤 FS는 픽셀 후보를 처리한다.
Shader "10th Class/Quad Cube"
{
    Properties
    {
        _Depth("Depth", Range(0, 2)) = 1
        _Color("Tint", Color) = (0.25,0.8,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma geometry geom
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Depth;
                half4 _Color;
            CBUFFER_END

            struct Vertex
            {
                float4 clipPos : SV_POSITION;
                float3 pos : TEXCOORD0;
            };
            struct Pixel
            {
                float4 clipPos : SV_POSITION;
                half3 color : COLOR0;
            };

            Vertex vert(float3 pos : POSITION)
            {
                Vertex v;
                v.pos = pos;
                v.clipPos = TransformObjectToHClip(pos);
                return v;
            }

            Pixel MakeVertex(float3 pos, half shade)
            {
                Pixel p;
                p.clipPos = TransformObjectToHClip(pos);
                p.color = _Color.rgb * shade;
                return p;
            }

            // 점/선/삼각형 입력은 각각 정점 1/2/3개. 삼각형 목록인 Quad 한 장에서 두 번 호출.
            // D3D11 출력은 호출당 최대 1024개의 32비트 성분. 정점당 8개라면 최대 128정점.
            // 한 번에 앞뒤 3+3, 외곽 두 변 4+4 = 14정점.
            // 스트립별 삼각형은 1+1+2+2 = 6개. 두 호출을 합치면 12개다.
            [maxvertexcount(14)]
            void geom(triangle Vertex input[3], inout TriangleStream<Pixel> stream)
            {
                // 강의 QuadInput의 경계가 z=0~1이므로 앞면은 z=0에 두고 +Z로 늘린다.
                float3 centerOffset = float3(0, 0, _Depth * 0.5);
                float3 a = input[0].pos + centerOffset;
                float3 b = input[1].pos + centerOffset;
                float3 c = input[2].pos + centerOffset;
                float3 normal = cross(b - a, c - a);
                if (dot(normal, normal) < 1e-10) return;
                float3 offset = normalize(normal) * _Depth * 0.5;

                // 원본이 자동으로 출력되지 않으므로 직접 Append한다. 반대편은 감는 순서를 뒤집는다.
                stream.Append(MakeVertex(a + offset, 1));
                stream.Append(MakeVertex(b + offset, 1));
                stream.Append(MakeVertex(c + offset, 1));
                stream.RestartStrip();
                if (_Depth <= 0) return;
                stream.Append(MakeVertex(a - offset, 1));
                stream.Append(MakeVertex(c - offset, 1));
                stream.Append(MakeVertex(b - offset, 1));
                stream.RestartStrip();

                float ab = dot(b-a, b-a);
                float bc = dot(c-b, c-b);
                float ca = dot(a-c, a-c);
                uint diagonal = ab >= bc && ab >= ca ? 0u : (bc >= ca ? 1u : 2u);
                float3 corners[3] = {a, b, c};
                [unroll]
                for (uint i = 0; i < 3u; i++)
                {
                    if (i == diagonal) continue;
                    float3 start = corners[i];
                    float3 end = corners[(i + 1u) % 3u];
                    // 수평 변과 수직 변의 명도를 달리해 조명 없이도 면을 구별한다.
                    half shade = abs(end.x - start.x) > abs(end.y - start.y) ? 0.72 : 0.4;
                    stream.Append(MakeVertex(start + offset, shade));
                    stream.Append(MakeVertex(start - offset, shade));
                    stream.Append(MakeVertex(end + offset, shade));
                    stream.Append(MakeVertex(end - offset, shade));
                    stream.RestartStrip(); // 다음 면까지 이어지는 삼각형 방지
                }
            }

            half4 frag(Pixel input) : SV_Target { return half4(input.color, 1); }
            ENDHLSL
        }
    }
}
