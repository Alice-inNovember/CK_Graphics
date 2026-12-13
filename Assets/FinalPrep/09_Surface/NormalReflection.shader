// 9강. Sphere에 적용하고 주 방향광, Base Map, Normal map, Cubemap을 연결한다.
// 모델에 UV와 Tangents(MikkTSpace)가 필요하다. 노말맵은 Texture Type=Normal map.
// Reflection=0은 확산광, 1은 환경 반사. Strength=0이면 기하 법선만 사용한다.
Shader "FinalPrep/09/NormalReflection"
{
    Properties
    {
        _BaseMap("Base Map", 2D) = "white" {}
        [Normal] _NormalMap("Normal Map", 2D) = "bump" {}
        _EnvCube("Cubemap", Cube) = "" {}
        _Strength("Normal Strength", Range(0,2)) = 1
        [Toggle] _FlipY("Flip Green", Float) = 0
        _Reflection("Reflection", Range(0,1)) = 0.4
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_NormalMap);
            SAMPLER(sampler_NormalMap);
            TEXTURECUBE(_EnvCube);
            SAMPLER(sampler_EnvCube);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Strength, _FlipY, _Reflection;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexNormalInputs basis = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = basis.normalWS;
                // 미러 UV와 음수 스케일에서 B축의 부호가 바뀐다.
                output.tangentWS = float4(basis.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 N = normalize(input.normalWS);
                float3 T = normalize(input.tangentWS.xyz - N * dot(input.tangentWS.xyz, N));
                float3 B = cross(N, T) * input.tangentWS.w;
                // 평탄한 노말은 접공간 (0,0,1). Y- 텍스처는 임포터 또는 여기서 한 번만 뒤집는다.
                float3 nTS = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, input.uv));
                if (_FlipY > 0.5) nTS.y = -nTS.y;
                nTS.xy *= _Strength;
                nTS.z = max(nTS.z, 0.0001);
                float3 nWS = normalize(TransformTangentToWorld(nTS, float3x3(T,B,N)));

                // V는 표면→카메라. 입사 방향 -V를 반사해 큐브맵의 여섯 면 중 해당 방향을 읽는다.
                float3 V = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float3 R = reflect(-V, nWS);
                half3 env = SAMPLE_TEXTURECUBE(_EnvCube, sampler_EnvCube, R).rgb;
                Light sun = GetMainLight();
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb;
                half3 diffuse = albedo * sun.color * saturate(dot(nWS, sun.direction));
                return half4(lerp(diffuse, env, _Reflection), 1);
            }
            ENDHLSL
        }
    }
}
