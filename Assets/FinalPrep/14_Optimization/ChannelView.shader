// 14강. Quad에 적용. 패킹한 마스크 한 장(sRGB Off)의 채널을 선택해 회색으로 확인한다.
// R=Metallic, G=Occlusion, A=Smoothness 규약. 알파가 없는 포맷을 쓰면 Smoothness가 흰색으로 보인다.
// Base Map처럼 색을 표현하는 텍스처는 sRGB On. Linear 작업 공간에서 0.5는 약 0.214로 디코딩된다.
// 조명과 블렌딩은 선형 공간에서 계산한다. 수치 데이터인 노말, 높이, 마스크에는 이 변환을 피한다.
Shader "FinalPrep/14/ChannelView"
{
    Properties
    {
        _Packed("Packed Mask", 2D) = "white" {}
        [Enum(Metallic,0,Occlusion,1,Smoothness,2,LinearGray,3,SRGBGray,4)] _View("View", Float) = 0
        _Gray("Gray", Range(0,1)) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_Packed);
            SAMPLER(sampler_Packed);
            // SRP Batcher는 재질 상수를 유지한다. 숫자 프로퍼티는 같은 UnityPerMaterial 레이아웃에 둔다.
            CBUFFER_START(UnityPerMaterial)
                float4 _Packed_ST;
                float _View, _Gray;
            CBUFFER_END

            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(float3 pos : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.clipPos = TransformObjectToHClip(pos);
                output.uv = TRANSFORM_TEX(uv, _Packed);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half4 mask = SAMPLE_TEXTURE2D(_Packed, sampler_Packed, input.uv);
                half v = mask.r;
                if (_View == 1) v = mask.g;
                if (_View == 2) v = mask.a;
                // Linear 프로젝트에서 화면 중간 회색 비교. 후처리를 끄고 같은 노출에서 관찰한다.
                if (_View == 3) v = _Gray;
                if (_View == 4) v = SRGBToLinear(_Gray.xxx).r;
                return half4(v, v, v, 1);
            }
            ENDHLSL
        }
    }
}
