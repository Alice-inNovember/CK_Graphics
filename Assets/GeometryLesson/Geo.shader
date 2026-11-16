Shader "Custom/Geo"
{
    Properties
    {
        _Height("Height", Range(0,2.5)) = 0.65
        _TopColor("Top Color", Color) = (1, 0.24, 0.32, 1)
        _BottomColor("Bottom Color", Color) = (0.1, 0.5, 0.95, 1)
        [Toggle] _ShowBase("Show Base", Float) = 1
    }

    SubShader
    {
        Tags {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            HLSLPROGRAM

            #pragma vertex vert
            #pragma fragment frag
            #pragma geometry geom

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct V2G
            {
                float4 positionHCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
            };

            struct G2F
            {
                float4 positionHCS : SV_POSITION;
                half4 color : COLOR0;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BottomColor;
                half4 _TopColor;
                float _ShowBase;
                float _Height;
            CBUFFER_END

            V2G vert(Attributes IN)
            {
                V2G OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.positionOS = IN.positionOS.xyz;
                return OUT;
            }
            
            G2F MakeVertex(float3 positionOS, half4 color)
            {
                G2F OUT;
                OUT.positionHCS = TransformObjectToHClip(positionOS);
                OUT.color = color;
                return OUT;
            }
            
            [maxvertexcount(12)]
            void geom(triangle V2G IN[3], inout TriangleStream<G2F> stream)
            {
                float3 p0 = IN[0].positionOS;
                float3 p1 = IN[1].positionOS;
                float3 p2 = IN[2].positionOS;
                
                float3 centerOS = (p0+p1+p2) / 3.0;
                float3 faceNormal = cross(p1 - p0, p2 - p0);
                float lenSq = dot(faceNormal, faceNormal);
                
                if (lenSq < 1e-10) return;
                faceNormal *= rsqrt(lenSq);
                
                float3 apexOS = centerOS + faceNormal * _Height;
                
                if (_ShowBase >= 0.5)
                {
                    stream.Append(MakeVertex(p0, _BottomColor));
                    stream.Append(MakeVertex(p2, _BottomColor));
                    stream.Append(MakeVertex(p1, _BottomColor));
                    stream.RestartStrip();
                }
                stream.Append(MakeVertex(p0, _BottomColor));
                stream.Append(MakeVertex(p1, _BottomColor));
                stream.Append(MakeVertex(apexOS, _TopColor));
                stream.RestartStrip();
                
                stream.Append(MakeVertex(p1, _BottomColor));
                stream.Append(MakeVertex(p2, _BottomColor));
                stream.Append(MakeVertex(apexOS, _TopColor));
                stream.RestartStrip();
                
                stream.Append(MakeVertex(p2, _BottomColor));
                stream.Append(MakeVertex(p0, _BottomColor));
                stream.Append(MakeVertex(apexOS, _TopColor));
                stream.RestartStrip();
            }

            half4 frag(G2F IN) : SV_Target
            {
                return IN.color;
            }

            ENDHLSL
        }
    }
}
