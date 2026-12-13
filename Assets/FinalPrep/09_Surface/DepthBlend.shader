// 9강. 불투명 벽과 일부만 겹치는 Quad에 적용한다. 기본은 반투명.
// LEqual은 보이는 부분, Greater는 벽 뒤에 있는 부분, Always는 깊이와 관계없이 통과.
// ZWrite는 통과한 조각의 깊이를 기록한다. Off여도 앞선 물체의 깊이와 비교한다.
// 반투명은 보통 뒤에서 앞으로 그린다. 출력 RGB = 원본 RGB*α + 배경 RGB*(1-α).
// 불투명 실습은 Alpha=1, Write=On, 재질 Render Queue=2000. 겹친 면의 깜박임은 간격을 벌려 확인한다.
// 원근 깊이는 비선형이다. Near를 키우고 Far를 줄이거나 데칼에 Offset을 적용해 충돌을 줄인다.
Shader "FinalPrep/09/DepthBlend"
{
    Properties
    {
        _Color("Color and opacity", Color) = (0.1,0.8,1,0.5)
        [Enum(UnityEngine.Rendering.CompareFunction)] _Test("ZTest", Float) = 4
        [Enum(Off,0,On,1)] _Write("ZWrite", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Cull Off
            ZTest [_Test]
            ZWrite [_Write]
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            float4 vert(float3 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS);
            }
            half4 frag() : SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
