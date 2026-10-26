// 시험 대비 독립 완성본. 다른 ExamPrep 파일을 include하지 않아 이 파일만 복사 가능.
Shader "ExamPrep/04_LitVariants"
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
        _MaskMap("Blend Mask (R)", 2D) = "white" {}
        [Enum(Phong,0,BlinnPhong,1)] _SpecularMode("Specular Model", Float) = 0
        [Toggle] _Toon("Toon Diffuse", Float) = 0
        _ToonSteps("Toon Bands", Range(2,8)) = 3
        _RimColor("Rim Color", Color) = (0.3,0.5,1,1)
        _RimStrength("Rim Strength", Range(0,2)) = 0
        _RimPower("Rim Power", Range(1,8)) = 3
        _EmissionMap("Emission Map", 2D) = "white" {}
        [HDR] _EmissionColor("Emission Color", Color) = (0,0,0,1)
        [Toggle] _AlphaClip("Alpha Clip", Float) = 0
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
        _Scroll("UV Scroll Speed (XY)", Vector) = (0,0,0,0)
        [Enum(MainDirectional,0,Point,1,Spot,2)] _LightMode("Light Source", Float) = 0
        _LightPosition("Manual Light World Position", Vector) = (0,3,0,1)
        _LightForward("Manual Light Forward", Vector) = (0,-1,0,0)
        _LightColor("Manual Light Color", Color) = (1,1,1,1)
        _LightIntensity("Manual Light Intensity", Range(0,10)) = 1
        _LightRange("Manual Light Range", Float) = 10
        _Attenuation("Attenuation (constant,linear,quadratic)", Vector) = (1,0.1,0.01,0)
        _SpotAngle("Spot Half Angle Degrees", Range(1,89)) = 30
        _SpotPower("Spot Exponent", Range(1,32)) = 4
        [Toggle] _SpotAffectsAmbient("Lecture Spot Also Attenuates Ambient", Float) = 0
        [Enum(Off,0,WorldNormal,1,TangentNormal,2,UV,3,Mask,4)] _DebugMode("Debug View", Float) = 0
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
        TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);
        TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor, _AmbientColor, _SpecularColor;
        float _AmbientStrength, _SpecularStrength, _Shininess;
        float4 _BaseMap_ST, _DetailMap_ST;
        float _Blend, _Intensity;
        float4 _NormalMap_ST;
        float _NormalStrength;
        float4 _MaskMap_ST, _EmissionMap_ST, _Scroll;
        half4 _RimColor, _EmissionColor, _LightColor;
        float4 _LightPosition, _LightForward, _Attenuation;
        float _SpecularMode, _Toon, _ToonSteps, _RimStrength, _RimPower;
        float _AlphaClip, _Cutoff, _LightMode, _LightIntensity, _LightRange;
        float _SpotAngle, _SpotPower, _SpotAffectsAmbient, _DebugMode;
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
        IN.uv += _Time.y * _Scroll.xy; // 초당 UV 이동량.
        // [A: 표면색] 각 텍스처의 Tiling / Offset과 sampler를 각각 사용.
        float2 uvBase = IN.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
        float2 uvDetail = IN.uv * _DetailMap_ST.xy + _DetailMap_ST.zw;
        half4 baseSample = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uvBase);
        half4 detailSample = SAMPLE_TEXTURE2D(_DetailMap, sampler_DetailMap, uvDetail);
        float blend = saturate(_Blend);
        // 마스크 R이 0이면 Base, 1이면 Detail. Blend와 곱해 최대 혼합량 제어.
        float2 uvMask = IN.uv * _MaskMap_ST.xy + _MaskMap_ST.zw;
        half mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, uvMask).r;
        blend *= mask;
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
        // [C: 디버그/잘라내기] 투명 블렌딩이 아니라 불투명 알파 테스트.
        half alpha = lerp(baseSample.a, detailSample.a, blend) * _BaseColor.a;
        if (_AlphaClip > 0.5) clip(alpha - _Cutoff);
        if (_DebugMode == 1) return half4(N * 0.5 + 0.5, 1);
        if (_DebugMode == 2) return half4(normalize(normalTS) * 0.5 + 0.5, 1);
        if (_DebugMode == 3) return half4(frac(IN.uv), 0, 1);
        if (_DebugMode == 4) return half4(mask, mask, mask, 1);
        float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
        Light mainLight = GetMainLight(); // 강의 6장 p.25: Unity 주 방향광.
        float3 L = mainLight.direction; // 표면 -> 광원. 부호를 뒤집지 않는다.
        half3 lightColor = mainLight.color;
        float attenuation = 1;
        float spotFactor = 1;
        if (_LightMode > 0.5)
        {
            // [D: 광원 교체] Q-P. Unity Point/Spot 컴포넌트와 자동 연동되지 않는다.
            float3 toLight = _LightPosition.xyz - IN.positionWS;
            float dist = length(toLight);
            L = toLight / max(dist, 0.0001);
            lightColor = _LightColor.rgb * _LightIntensity;
            float denominator = dot(max(_Attenuation.xyz, 0), float3(1, dist, dist * dist));
            attenuation = dist < max(_LightRange, 0) ? rcp(max(denominator, 0.0001)) : 0;
            if (_LightMode > 1.5)
            {
                float3 forward = _LightForward.xyz / max(length(_LightForward.xyz), 0.0001);
                float cosAngle = dot(-L, forward);
                // 강의 6장 p.37: 원뿔 밖 0, 안에서는 cos(theta)^s.
                spotFactor = cosAngle > cos(radians(_SpotAngle))
                    ? pow(saturate(cosAngle), max(_SpotPower, 1)) : 0;
                attenuation *= spotFactor;
            }
        }
        // [E: 조명식] A + (D + S) * 감쇠. Ambient는 한 번만 계산.
        float NdotL = saturate(dot(N, L));
        float diffuseFactor = NdotL;
        if (_Toon > 0.5)
        {
            float bands = max(floor(_ToonSteps), 2);
            diffuseFactor = floor(NdotL * (bands - 1) + 0.0001) / (bands - 1);
        }
        float3 R = reflect(-L, N); // reflect 입력은 광원 -> 표면 방향.
        float specularFactor = pow(saturate(dot(R, V)), max(_Shininess, 1));
        if (_SpecularMode > 0.5)
        {
            float3 sumLV = L + V;
            float3 H = sumLV / max(length(sumLV), 0.0001);
            specularFactor = pow(saturate(dot(N, H)), max(_Shininess, 1));
        }
        specularFactor *= NdotL > 0 ? 1 : 0; // 뒷면 하이라이트 방지.
        half3 ambient = albedo * _AmbientColor.rgb * _AmbientStrength;
        half3 diffuse = albedo * lightColor * diffuseFactor;
        // 재질 색은 diffuse에, 별도 Specular Color는 specular에 적용.
        half3 specular = _SpecularColor.rgb * lightColor * specularFactor * _SpecularStrength;
        if (_SpotAffectsAmbient > 0.5) ambient *= spotFactor;
        half3 color = ambient + (diffuse + specular) * attenuation;
        // [F: 추가 효과] 림과 발광은 직접광 감쇠 밖에 더한다.
        float rim = pow(1 - saturate(dot(N, V)), max(_RimPower, 1));
        float2 uvEmission = IN.uv * _EmissionMap_ST.xy + _EmissionMap_ST.zw;
        half3 emission = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, uvEmission).rgb * _EmissionColor.rgb;
        color += _RimColor.rgb * rim * _RimStrength + emission;
        return half4(color, 1); // Opaque. HDR 값을 보존하므로 saturate(color) 하지 않음.
        }
            ENDHLSL
        }
    }
    FallBack Off
}
