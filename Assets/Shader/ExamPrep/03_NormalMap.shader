// 시험 대비 독립 완성본. 다른 ExamPrep 파일을 include하지 않아 이 파일만 복사 가능.
Shader "ExamPrep/03_NormalMap"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (1,1,1,1)
        _AmbientColor("Ambient Color", Color) = (0.1,0.1,0.1,1)
        _AmbientStrength("Ambient Strength", Range(0,2)) = 1
        _SpecularColor("Specular Color", Color) = (1,1,1,1)
        _SpecularStrength("Specular Strength (0 = Lambert)", Range(0,2)) = 0.5
        _Shininess("Shininess", Range(1,256)) = 32
        [MainTexture] _BaseMap("Base Map", 2D) = "white" {}
        _DetailMap("Detail Map", 2D) = "white" {}
        _Blend("Texture Blend", Range(0,1)) = 0
        _Intensity("Albedo Intensity", Range(0,2)) = 1
        [Normal] _NormalMap("Normal Map", 2D) = "bump" {}
        _NormalStrength("Normal Strength (0 = mesh normal)", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_DetailMap); SAMPLER(sampler_DetailMap);
        TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor, _AmbientColor, _SpecularColor;
        float _AmbientStrength, _SpecularStrength, _Shininess;
        float4 _BaseMap_ST, _DetailMap_ST;
        float _Blend, _Intensity;
        float4 _NormalMap_ST;
        float _NormalStrength;
        CBUFFER_END
        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            float4 tangentOS : TANGENT;
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            float3 normalWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
            float4 tangentWS : TEXCOORD3;
        };
        Varyings Vert(Attributes IN)
        {
            Varyings OUT;
            OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
            OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
            OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
            OUT.uv = IN.uv; // 원본 UV 전달. 텍스처마다 독립적으로 ST 적용.
            // w: UV 뒤집힘과 음수 오브젝트 스케일에 따른 손잡이 방향.
            OUT.tangentWS = float4(TransformObjectToWorldDir(IN.tangentOS.xyz),
                IN.tangentOS.w * GetOddNegativeScale());
            return OUT;
        }
        half4 Frag(Varyings IN) : SV_Target
        {
        // [A: 표면색] 각 텍스처의 Tiling / Offset과 sampler를 각각 사용.
        float2 uvBase = IN.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
        float2 uvDetail = IN.uv * _DetailMap_ST.xy + _DetailMap_ST.zw;
        half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvBase);
        half4 detailSample = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uvDetail);
        float blend = saturate(_Blend);
        half3 albedo = lerp(baseSample.rgb, detailSample.rgb, blend) * _BaseColor.rgb * _Intensity;
        // [B: 법선] N, L, V를 모두 월드 공간에서 계산.
        float3 N = normalize(IN.normalWS);
        // 보간된 T를 N에 직교화한 뒤 B를 복원한다. 메시 tangent가 필요하다.
        float3 T = normalize(IN.tangentWS.xyz - N * dot(N, IN.tangentWS.xyz));
        float3 B = cross(N, T) * IN.tangentWS.w;
        float2 uvNormal = IN.uv * _NormalMap_ST.xy + _NormalMap_ST.zw;
        half3 normalTS = UnpackNormalScale(
            SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uvNormal), _NormalStrength);
        N = normalize(T * normalTS.x + B * normalTS.y + N * normalTS.z);
        float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
        Light mainLight = GetMainLight(); // 강의 6장 p.25: Unity 주 방향광.
        float3 L = mainLight.direction; // 표면 -> 광원. 부호를 뒤집지 않는다.
        half3 lightColor = mainLight.color;
        float attenuation = 1;
        // [E: 조명식] A + (D + S) * 감쇠. Ambient는 한 번만 계산.
        float NdotL = saturate(dot(N, L));
        float diffuseFactor = NdotL;
        float3 R = reflect(-L, N); // reflect 입력은 광원 -> 표면 방향.
        float specularFactor = pow(saturate(dot(R, V)), max(_Shininess, 1));
        specularFactor *= NdotL > 0 ? 1 : 0; // 뒷면 하이라이트 방지.
        half3 ambient = albedo * _AmbientColor.rgb * _AmbientStrength;
        half3 diffuse = albedo * lightColor * diffuseFactor;
        // 재질 색은 diffuse에, 별도 Specular Color는 specular에 적용.
        half3 specular = _SpecularColor.rgb * lightColor * specularFactor * _SpecularStrength;
        half3 color = ambient + (diffuse + specular) * attenuation;
        return half4(color, 1); // Opaque. HDR 값을 보존하므로 saturate(color) 하지 않음.
        }
            ENDHLSL
        }
    }
    FallBack Off
}
