// 14강. 검은 배경에서 겹친 SpriteRenderer에 같은 재질을 배정한다. 밝을수록 많이 그린 영역이다.
// 투명한 텍셀도 메시 안이라면 셰이딩 비용이 발생하므로 여기서는 알파를 버리지 않는다.
// Sprite Mesh Type을 Full Rect와 Tight로 바꿔 외곽 빈 공간을 비교한다. 이 재질을 붙인 대상만 센다.
// Sprite Atlas는 텍스처 교체를 줄인다. Sorting Layer와 Order 때문에 A-B-A 순서라면 배치가 나뉠 수 있다.
// Game Stats의 Batches와 Frame Debugger의 Batch cause로 확인한다. 실제 2D 재질 측정은 원래 재질로 복귀한다.
Shader "FinalPrep/14/Overdraw"
{
    Properties
    {
        [PerRendererData] _MainTex("Sprite Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "CanUseSpriteAtlas"="True" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend One One
            ColorMask RGB
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 vert(float3 pos : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(pos);
            }

            half4 frag() : SV_Target
            {
                // 선형 버퍼에서 1회당 같은 양을 더한다. 화면의 sRGB 밝기는 비례하지 않는다.
                return half4(0.1, 0.035, 0.01, 0);
            }
            ENDHLSL
        }
    }
}
