// 9강. 큰 Cube에 적용한다. Equal은 창 안쪽, NotEqual은 바깥쪽, Always는 전체를 표시한다.
// (Ref & ReadMask) Comp (저장값 & ReadMask). 스텐실 성공 후에도 깊이 검사를 통과해야 보인다.
// Fail은 스텐실 실패, ZFail은 깊이만 실패, Pass는 둘 다 통과한 경우다.
// Keep 유지, Zero 초기화, Replace 대입, Invert 반전. Incr/Decr의 Sat는 경계 고정, Wrap은 순환.
Shader "FinalPrep/09/StencilReader"
{
    Properties
    {
        _Color("Color", Color) = (1,0.32,0.08,1)
        [Enum(UnityEngine.Rendering.CompareFunction)] _Compare("Inside Equal / Outside NotEqual", Float) = 3
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+200" }
        Pass
        {
            Cull Off
            ZTest LEqual
            ZWrite On
            Stencil
            {
                Ref 1
                ReadMask 1
                WriteMask 0
                Comp [_Compare]
                Pass Keep
                Fail Keep
                ZFail Keep
            }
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
