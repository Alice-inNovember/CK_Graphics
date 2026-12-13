// 13강 모드 2·3 | InstancingLab의 Instanced 슬롯에 연결한다. MPB 속성 이름은 _BaseColor다.
// ① multi_compile_instancing으로 변형 생성 ② 재질 공통값과 인스턴스별 색 배열 분리
// ③ 입력과 출력에 ID 선언 ④ 정점 변환 전에 ID 설정 후 전달 ⑤ 프래그먼트에서 ID 복구 후 색 조회.
// 같은 메시와 재질을 공유해도 정점 색 알파가 0.5 이하인 영역은 색상 변경에서 제외된다.
Shader "Custom/Obj_UnLit_Instanced"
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
            #pragma multi_compile_instancing                 // ① 인스턴싱 변형 생성 (머티리얼에 Enable GPU Instancing 표시)
            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            // ② 인스턴스마다 다른 값은 인스턴싱 버퍼에 선언
            UNITY_INSTANCING_BUFFER_START(KnightProps)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
            UNITY_INSTANCING_BUFFER_END(KnightProps)

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID   // ③ 인스턴스 번호 입력
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

     

            CBUFFER_START(UnityPerMaterial)
                //half4 _BaseColor;
                float4 _BaseMap_ST;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);                 // ④ 이 정점이 몇 번째 인스턴스인지 설정 (행렬도 인스턴스별로 바뀜)
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half3 tint = UNITY_ACCESS_INSTANCED_PROP(KnightProps, _BaseColor).rgb;   // ⑤ 인스턴스 값 읽기

                half3 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;
                half3 c = baseMap * IN.color.rgb;
                half3 returnColor = IN.color.a > 0.5h ? c * tint.rgb : c;
                return half4(returnColor,1);
            }
            ENDHLSL
        }
    }
}
