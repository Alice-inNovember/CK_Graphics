// 13강 모드 1 | InstancingLab의 Batcher 슬롯에 이 셰이더를 쓰는 재질을 연결한다.
// UnityPerMaterial에 재질 상수를 모으고 MPB를 해제한다. CPU의 상태 설정 비용을 줄이는 방식이다.
// 정점 색의 알파가 0.5를 넘는 부분만 _BaseColor를 곱한다. 같은 메시로 모드 2, 3과 비교한다.
Shader "Custom/Obj_UnLit"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1, 1, 1, 1)
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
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

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color      : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                half4 color      : COLOR;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {               
               half3 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;
               half3 c = baseMap * IN.color.rgb;
               half3 returnColor = IN.color.a > 0.5h ? c * _BaseColor.rgb : c;
               return half4(returnColor,1);               
            }
            ENDHLSL
        }
    }
}
