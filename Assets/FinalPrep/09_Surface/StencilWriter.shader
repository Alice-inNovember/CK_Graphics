// 9강. 작은 Quad를 큰 Cube 앞에 둔다. 마스크는 색과 깊이를 남기지 않고 스텐실의 하위 1비트만 쓴다.
// Queue 2000 → Reader 2200 순서. 앞서 그려진 벽에 가려지면 ZFail로 기존 값을 보존한다.
// 스텐실은 보통 8비트. WriteMask는 바꿀 비트, ReadMask는 비교할 비트다.
Shader "FinalPrep/09/StencilWriter"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            ColorMask 0
            ZWrite Off
            ZTest LEqual
            Stencil
            {
                Ref 1
                WriteMask 1
                Comp Always
                Pass Replace
                Fail Keep
                ZFail Keep
            }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 vert(float3 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS);
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
