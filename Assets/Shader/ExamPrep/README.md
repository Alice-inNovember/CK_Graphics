# 오픈북 시험용 Lit 셰이더

Unity 6000.3 / URP 17용 ShaderLab + HLSL이다. 실제 출제 문제를 아는 것은 아니며, 강의의 실습과 교수님이 언급하신 퐁·텍스처·노말 변형에 맞춘 연습 답안이다.

## 먼저 열 파일

- `01_Phong.shader`: 가장 짧은 출발점. Ambient + Lambert Diffuse + Phong Specular.
- `02_TextureBlend.shader`: 01 + 텍스처 두 장 + 독립 Tiling/Offset + 혼합 + 색/강도.
- `03_NormalMap.shader`: 02 + 탄젠트 공간 노말맵 + 강도 조절 + TBN 변환.
- `05_AllUnityLights.shader`: Unity의 Directional·Point·Spot을 동시에 합산. 04의 텍스처·노말·효과 기능도 포함.
- `04_LitVariants.shader`: 03 + 마스크/스크롤/Blinn-Phong/툰/림/발광/클리핑/점광/스폿/디버그.

각 파일은 완성된 독립 셰이더다. 다른 시험용 파일이나 `ManualPhongLight.cs`가 필요 없다. Unity의 Material Shader 메뉴에서는 `ExamPrep/...`로 선택한다. 기존 수업 셰이더 두 개도 Unity 다중 광원에 연결했다. `SimplePhongShader`는 `Custom/Shader`, `SimplePhongTextureShader`는 `Custom/PhongTexture`로 구분한다. 기존 Material의 shader GUID 참조는 유지된다. 기존 씬은 수정하지 않았다.

## 시험장 사용 순서

1. 아래 예상 문제에서 가장 가까운 파일을 복사한다. `.shader` 파일명뿐 아니라 첫 줄의 `Shader "ExamPrep/..."` 이름도 고유하게 바꾼다.
2. Material을 만들고 해당 Shader를 선택한다. Sphere에 적용하고 Directional Light와 카메라를 배치한다.
3. 기본 퐁이라면 01, 텍스처라면 02, 노말맵이면 03을 쓴다. 여러 효과를 요구하면 04에서 필요한 구역을 고른다.
4. 04의 `[A] 표면색 → [B] 법선 → [C] 클리핑 → [D] 광원 → [E] 조명 → [F] 효과` 순서를 유지한다.
5. Inspector에서 값을 먼저 바꿔 요구 결과를 확인한다. 제출 시 불필요한 분기·속성을 제거해도 된다. 속성 제거는 Properties, CBUFFER, 실제 사용부를 함께 처리한다.

## 강의와 연결

- 5장 p.49~56: ShaderLab 구조, Attributes/Varyings, 좌표 변환, UV와 fragment 출력.
- 6장 p.13~24: Lambert, Ambient, `reflect`, Phong 합성. p.25는 `GetMainLight()` 실습.
- 6장 p.29~37: 점광 방향, 다항식 거리 감쇠, Range, 스폿 원뿔과 지수 감쇠.
- 7장 p.18, 47~52, 59~61: `_ST`, 리소스 선언, 각 텍스처의 독립 UV와 `lerp`.
- 7장 p.71: 텍스처와 확산광 결합.
- 노말맵은 7장 p.7, 9, 13에서 용도와 임포트 설정을 소개한다. TBN 구현, 림·툰·발광·클리핑·마스크·스크롤은 확장 예상 문제다. Blinn-Phong은 6장 p.7에 모델 이름이 등장하며 여기에 비교 구현을 추가했다.

## 예상 문제와 완성본 사용법

### 1. 주변광·확산광·반사광을 사용해 퐁 조명을 구현하라

01 그대로 사용한다. N, L, V는 단위 벡터이며 모두 월드 공간이다.

```hlsl
float3 N = normalize(IN.normalWS);
float3 V = GetWorldSpaceNormalizeViewDir(IN.positionWS);
// 한 광원의 계산. 실제 파일에서는 EvaluateLight를 모든 광원에 호출한다.
Light mainLight = GetMainLight();
float3 L = mainLight.direction;
float kd = saturate(dot(N, L));
float3 R = reflect(-L, N);
float ks = pow(saturate(dot(R, V)), max(_Shininess, 1));
ks *= kd > 0 ? 1 : 0;
half3 A = albedo * _AmbientColor.rgb * _AmbientStrength;
half3 D = albedo * mainLight.color * kd;
half3 S = _SpecularColor.rgb * mainLight.color * ks * _SpecularStrength;
return half4(A + D + S, 1);
```

`_Shininess`가 커지면 하이라이트가 좁아진다. `_SpecularStrength`는 밝기를 바꾼다. 강의의 A+D+S에 맞춰 S에 albedo를 곱하지 않았다. 만약 문제에서 텍스처가 반사광까지 착색하도록 요구하면 S에 `albedo`를 추가로 곱한다.

### 2. 텍스처를 사용하는 Lambert 셰이더를 구현하라

02에서 `_Blend=0`, `_SpecularStrength=0`. 텍스처를 Base Map에 넣는다. 최종식은 `albedo * ambientColor + albedo * lightColor * kd`가 된다. 코드 제출 시 specular 계산을 삭제해도 된다.

### 3. 두 텍스처를 비율에 따라 혼합하고 색상·강도를 적용하라

02에서 Base/Detail Map을 지정하고 `_Blend`를 0, 0.5, 1로 비교한다. 각 텍스처의 Tiling/Offset을 서로 다르게 설정해 확인한다.

```hlsl
// a, b는 샘플 결과. 혼합 후 조명 계산에 사용한다.
half3 albedo = lerp(a.rgb, b.rgb, saturate(_Blend)) * _BaseColor.rgb * _Intensity;
```

단순 곱셈 디테일을 요구하면 `lerp(a.rgb, b.rgb, blend)`를 `a.rgb * b.rgb`로 바꾼다. 강도 조절이 최종 출력 전체에 적용되어야 하면 `_Intensity`를 albedo에서 빼고 최종 color에 곱한다. 현재 코드는 재질색 강도만 조절하므로 반사광 밝기는 유지된다.

### 4. 마스크의 R 채널로 두 텍스처를 혼합하라

04에서 `_Blend=1`, Mask Map에 흑백 마스크를 넣는다. 검정은 Base, 흰색은 Detail이다. `_Blend`는 마스크 효과의 최대량이다. Mask는 sRGB를 끈다.

```hlsl
blend = saturate(_Blend) * mask;
half3 albedo = lerp(baseSample.rgb, detailSample.rgb, blend) * _BaseColor.rgb * _Intensity;
```

문제가 G 또는 A 채널을 지정하면 마스크 샘플의 `.r`을 `.g` 또는 `.a`로 바꾼다. 정반사 마스크라면 혼합에 적용하는 대신 `specular *= mask;`로 옮긴다. 주변광 차폐라면 `ambient *= mask;`로 옮긴다.

### 5. UV를 시간에 따라 이동시켜라

04의 `_Scroll` XY를 `(0.1,0)`으로 설정한다. `_Time.y`는 초 단위 시간이다. Wrap Mode는 Repeat를 사용한다. 현재는 모든 텍스처가 같은 원본 UV 이동을 공유한다.

Base만 이동하려면 `IN.uv += ...` 줄을 제거하고 다음처럼 Base UV 계산에만 추가한다.

```hlsl
float2 uvBase = IN.uv * _BaseMap_ST.xy + _BaseMap_ST.zw + _Time.y * _Scroll.xy;
```

이 경우 속도는 Tiling 적용 후 UV 기준이다. UV 회전 문제면 같은 위치에서 다음을 사용한다. `_Scroll.x`를 초당 라디안 값으로 해석한다.

```hlsl
float angle = _Time.y * _Scroll.x;
float s = sin(angle), c = cos(angle);
float2 p = IN.uv - 0.5;
float2 rotatedUV = float2(c*p.x - s*p.y, s*p.x + c*p.y) + 0.5;
// uvBase 계산에서 IN.uv 대신 rotatedUV 사용
```

### 6. 노말맵으로 퐁 조명을 변형하고 강도를 조절하라

03 사용. 이미지 Import Settings의 Texture Type을 **Normal map**으로 지정하고 Normal Map 슬롯에 넣는다. `_NormalStrength=0`이면 메시 법선, 1이면 원래 노말맵이다. 색상 텍스처를 그대로 normal로 사용하지 않는다.

구현 순서는 노말 샘플 디코딩 → TBN으로 월드 변환 → normalize → 같은 N으로 diffuse와 specular 계산이다.

```hlsl
half3 normalTS = UnpackNormalScale(normalSample, _NormalStrength);
float3 normalWS = normalize(T * normalTS.x + B * normalTS.y + N * normalTS.z);
```

메시에 NORMAL, TANGENT, UV가 모두 있어야 한다. Unity 기본 Sphere/Cube로 먼저 확인한다. 직접 생성한 메시라면 UV와 normal을 구성한 후 `mesh.RecalculateTangents()`를 호출한다. 기존 수업의 절차 생성 메시에는 tangent가 없을 수 있다. 노말맵을 반대로 보이게 하라는 문제는 디코딩 뒤 `normalTS.y *= -1;`로 Y 방향을 뒤집을 수 있다.

### 7. Phong을 Blinn-Phong으로 바꿔라

04에서 Specular Model을 BlinnPhong으로 선택한다. 코드에서는 R·V 계산을 H·N으로 교체한다.

```hlsl
float3 H = normalize(L + V);
float ks = pow(saturate(dot(N, H)), _Shininess);
ks *= NdotL > 0 ? 1 : 0;
```

종합본은 `L+V=0`인 경우도 처리한다. 동일한 지수를 사용해도 두 모델의 하이라이트 폭은 같지 않다.

### 8. 외곽에 림 조명을 추가하라

04에서 `_RimStrength=1`, `_RimPower=3`부터 시작한다. N·V가 작은 외곽이 밝아진다.

```hlsl
float rim = pow(1 - saturate(dot(N, V)), _RimPower);
color += _RimColor.rgb * rim * _RimStrength;
```

현재 림은 광원 없이도 보인다. 밝은 면에만 림을 요구하면 `rim *= NdotL;`을 추가한다. 기하학적 외곽선을 두껍게 그리는 outline과는 다른 효과다.

### 9. 확산광을 여러 단계로 나누어 툰 조명을 구현하라

04에서 Toon Diffuse를 켜고 Toon Bands를 3으로 한다. diffuse만 0, 0.5, 1로 바꾸며 specular는 퐁을 유지한다.

```hlsl
float bands = max(floor(_ToonSteps), 2);
float diffuseFactor = floor(NdotL * (bands - 1) + 0.0001) / (bands - 1);
```

밝음/어두움의 임계값 문제라면 이 식을 `step(0.5, NdotL)`로 교체한다. 하이라이트도 계단화하려면 specular 계산 뒤 `specularFactor = step(0.5, specularFactor);`를 추가한다.

### 10. 발광 또는 알파 클리핑을 추가하라

04에서 Emission Color를 검정 이외로 설정하면 조명과 무관하게 emission이 더해진다. Emission Map의 각 픽셀로 발광 영역을 지정한다. 밝은 발광의 번짐은 셰이더의 덧셈만으로 생기지 않으며 카메라 후처리 Bloom이 필요하다.

Alpha Clip을 켜면 혼합된 텍스처 알파 × Base Color 알파가 Cutoff보다 작은 픽셀을 버린다. 알파가 없는 이미지로는 잘리지 않는다. 반투명 페이드가 아니다. 반투명을 요구하면 Transparent Queue/RenderType, `Blend SrcAlpha OneMinusSrcAlpha`, `ZWrite Off` 및 출력 alpha까지 별도로 바꿔야 한다.

### 11. 점광의 위치·거리·범위에 따라 퐁 조명을 계산하라

04에서 Light Source를 ManualPoint로 선택한다. Manual Light World Position은 월드 위치, Range는 최대 거리다. Attenuation XYZ는 강의의 a0,a1,a2다.

```hlsl
float3 toLight = Q - P;
float dist = length(toLight);
float3 L = toLight / max(dist, 0.0001);
float att = 1 / max(a0 + a1*dist + a2*dist*dist, 0.0001);
att *= dist < range ? 1 : 0;
color = ambient + (diffuse + specular) * att;
```

현재 범위 경계는 강의대로 명시적으로 끊긴다. 부드러운 범위를 요구하면 `att *= pow(saturate(1-dist/range),2);`를 추가한다. Unity Light 컴포넌트의 위치를 자동으로 읽지 않으며 Material의 Manual Light 값을 바꿔야 한다. 기존 ManualPhongLight의 전역 배열도 사용하지 않는다.

### 12. 스폿광을 구현하라

04에서 Light Source를 ManualSpot으로 선택한다. Forward는 **광원에서 빛이 진행하는 방향**, Spot Half Angle은 원뿔의 반각이다. 예를 들어 `(0,3,0)`에서 아래를 비추면 Forward `(0,-1,0)`을 쓴다.

```hlsl
float cosAngle = dot(-L, normalize(forward));
float spot = cosAngle > cos(radians(halfAngle))
    ? pow(saturate(cosAngle), spotPower) : 0;
```

6장 p.37은 `spot * (A + (D+S)*거리감쇠)`로 제시되어 있다. 그 식을 그대로 요구하면 **Lecture Spot Also Attenuates Ambient**를 켠다. 기본값은 ambient를 유지하고 직접광에만 spot을 적용한다. 시험 문제의 수식을 우선한다. Forward `(0,0,0)`은 유효한 방향이 아니므로 사용하지 않는다.

## 자주 섞는 조합

- 텍스처 + 노말 + 림: 04, Normal Strength=1, Rim Strength=1.
- 마스크 혼합 + 노말: 04, Blend=1, Mask 지정, Normal Map 지정.
- 툰 + 림: 04, Toon 켜기, Specular Strength=0 또는 하이라이트 step 추가, Rim Strength 조절.
- 점광 + 노말 + 반사광: 04, Light Source=ManualPoint. N 계산 이후 L 계산, 이후 공통 조명식을 유지.
- 스크롤하는 발광: Emission의 UV에만 시간 이동을 추가. 표면색/노말 UV는 고정.

## 고장났을 때 확인 순서

1. 분홍색이면 Console의 첫 shader error부터 확인한다. Built-in용 CGPROGRAM 코드를 URP 코드와 혼용하지 않는다.
2. 어두우면 Directional Light, Base Color, Ambient Strength를 확인한다. 04의 Light Source가 Point/Spot이면 Manual Light 위치·범위·방향을 확인한다.
3. 노말이 이상하면 04의 Debug View를 WorldNormal 또는 TangentNormal로 바꾼다. 평평한 탄젠트 노말은 대략 `(0.5,0.5,1)` 색이다. 디버그는 최종 조명 대신 출력되므로 확인 후 Off로 돌린다.
4. Tiling이 안 먹으면 각 텍스처의 `_..._ST`와 UV 계산을 확인한다. 서로 다른 텍스처에 동일한 Base UV나 sampler를 실수로 재사용하지 않는다.
5. 비균일 스케일에서도 normal은 `TransformObjectToWorldNormal`을 쓴다. position 변환 함수를 normal에 쓰면 안 된다.
6. `NdotL<=0`일 때 specular를 끈다. `reflect(L,N)`이 아니라 `reflect(-L,N)`이다.
7. `Properties` 이름, CBUFFER 이름, C# `SetFloat`의 문자열을 정확히 맞춘다.

## 범위와 검증

01~05와 기존 수업 셰이더 두 개는 Unity 실시간 Directional·Point·Spot을 합산하는 교육용 단일 Forward 패스다. Forward / Forward+를 지원한다. PBR Lit, 그림자 생성/수신, 라이트맵, Fog, GPU Instancing은 구현하지 않았다. 04의 기본 UnityAllLights 모드는 전체 광원을 합산하고, ManualPoint/ManualSpot 선택 시 수업 수식의 수동 광원 하나로 대체한다.

Unity 메뉴 `Tools > Exam Prep > Validate shaders`는 수업용 두 개와 예상문제 다섯 개, 총 7개 셰이더를 임포트하고 현재 그래픽 API에서 `Material.SetPass(0)` 및 ShaderUtil 오류를 확인한다. 결과는 `Library/ExamShaderValidation.txt`에 남는다. 다른 프로젝트로 가져갈 때는 다섯 `.shader`만 복사해도 되며 검증 메뉴를 원하면 `Assets/Editor/ExamShaderValidation.cs`도 가져간다.

명령행 재검증은 프로젝트를 Unity에서 닫은 상태로 실행한다.

```sh
/Applications/Unity/Hub/Editor/6000.3.25f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -projectPath "$PWD" \
  -executeMethod ExamShaderValidation.Validate -quit \
  -logFile /tmp/ck-exam-unity.log
```

컴파일 성공은 모든 조합의 시각 결과를 보증하지 않는다. 시험 전 Sphere에서 광원 회전, 카메라 이동, Blend=0/1, Normal Strength=0/1을 직접 비교하며 연습한다.


## Unity의 모든 실시간 광원을 함께 받기: 05_AllUnityLights

Unity Material에서 `ExamPrep/05_AllUnityLights`를 선택한다. 씬에 실제 Directional Light, Point Light, Spot Light를 배치하면 동시에 반응한다. 별도 광원 전달 스크립트나 Manual Light 속성은 필요 없다. 01~05 모두 엔진이 전달하는 여러 광원을 합산한다. 04는 추가로 수업 수식을 직접 구현하는 수동 광원 모드가 있다. 05는 Unity 광원 합산만 남긴 종합본이다.

### 설정과 조합

1. 현재 Quality/Graphics에서 사용하는 URP Asset의 Lighting > Additional Lights를 **Per Pixel**로 설정한다. 이 프로젝트의 Mobile/PC Asset은 이미 이 설정이다.
2. 모바일 Forward에서는 Per Object Limit에 따라 오브젝트별 추가 광원 수가 제한된다. 기본 설정은 4다. 광원을 더 배치하면 제한을 올리거나 Forward+를 사용한다.
3. PC Renderer는 Forward+다. 이 셰이더는 Forward와 Forward+ 모두 지원하며 Forward+의 추가 Directional도 별도 루프로 합산한다.
4. 각 Light의 Color, Intensity, Range, Spot Angle, Culling Mask로 조절한다. 베이크 전용 광원은 실시간 합산 대상이 아니므로 Realtime으로 시험한다.
5. 텍스처·노말·림·발광·마스크·툰 설정은 04와 동일하다. 여러 광원의 툰 값은 광원별로 계산하여 더한다.

기본식은 `albedo * ambient + Σ((diffuse + specular) * attenuation)`이다. Ambient, 림, 발광은 광원 수와 무관하게 한 번만 더한다. 같은 퐁 함수 `EvaluateLight`를 주 광원과 모든 추가 광원에 사용한다.

```hlsl
half3 color = albedo * _AmbientColor.rgb * _AmbientStrength;
color += EvaluateLight(GetMainLight(), albedo, N, V);
// Forward 기본 구조. 실제 파일에는 Forward+용 처리도 있다.
uint count = GetAdditionalLightsCount();
LIGHT_LOOP_BEGIN(count)
    Light light = GetAdditionalLight(lightIndex, IN.positionWS);
    color += EvaluateLight(light, albedo, N, V);
LIGHT_LOOP_END
```

`GetAdditionalLight()`가 광원 종류에 맞는 방향과 거리·스폿 감쇠를 반환한다. 04의 사용자 정의 다항식 감쇠와 Unity 감쇠 곡선은 다르다. 시험에서 감쇠 공식을 직접 쓰라고 하면 04를 참고한다.

여기서 모든 광원은 **URP가 해당 픽셀/오브젝트에 전달하는 실시간 Directional·Point·Spot**을 뜻한다. Area Light, 베이크된 GI/라이트맵, Light Layers, Cookie, 실시간 그림자 생성/수신은 포함하지 않는다. `light.shadowAttenuation`을 곱하는 자리는 있으나 현재 호출은 그림자 샘플을 요청하지 않으므로 기본값 1이다.

### 실제 합산 검증

`Tools > Exam Prep > Validate Unity light accumulation`은 임시 preview scene에서 빨강 Directional, 초록 Point, 파랑 Spot, 추가 Directional을 하나씩 켰을 때와 모두 켰을 때를 렌더링한다. 7개 셰이더 모두 Mobile Forward와 PC Forward+ 각각에서 각 광원이 실제로 밝히는지, 선형 색상 합의 오차가 2% 이하인지 확인한다. 기존 씬은 저장하거나 바꾸지 않으며 임시 파이프라인 선택은 검사 후 복원한다. 결과와 렌더 이미지는 `Library/ExamLightsValidation/`에 저장한다.


## 시험 당일 수정할 위치

모든 파일은 자체 완결형이다. include를 추가로 복사할 필요 없이 원하는 `.shader` 하나를 복사한다.

- 표면색 문제는 Frag의 `[A]`에서 `albedo`를 수정한다. 두 텍스처 혼합, 곱셈, 마스크, UV 효과를 여기서 조합한다.
- 노말 문제는 `[B]`에서 `N`을 수정한다. 이후 모든 광원의 diffuse와 specular가 같은 N을 사용한다.
- 반사 모델 문제는 `EvaluateLight`를 수정한다. Lambert는 specular를 0으로, Blinn은 R·V 대신 H·N으로 바꾼다.
- 다중 광원은 `[D/E]`를 그대로 둔다. `GetMainLight` 한 번만 계산하면 Point/Spot을 놓친다. Forward+는 추가 Directional 루프와 `LIGHT_LOOP_BEGIN`이 모두 필요하다.
- 림·발광은 `[F]`에서 더한다. 광원 루프 안에 넣으면 광원이 많을수록 중복해서 밝아진다.

확인 순서는 Ambient Strength=0, Specular Strength=0으로 설정하고 빨강 Directional, 초록 Point, 파랑 Spot을 하나씩 켠 뒤 함께 켜는 것이다. Point의 Range를 줄이거나 Spot을 반대로 회전했을 때 해당 색이 사라지는지도 확인한다. 모든 Light는 Realtime으로 설정한다. 일반 Unity Light 컴포넌트를 쓰며 `ManualPhongLight` 컴포넌트는 필요 없다.

주의: 기존 수업 셰이더의 specular도 예상문제와 같이 albedo와 별도로 더한다. 이전처럼 텍스처색으로 반사광까지 착색하는 문제가 나오면 `EvaluateLight`의 specular에 `albedo`를 곱한다.


2026-10-26 검증: Unity 6000.3.25f1 / Metal에서 7개 셰이더의 컴파일 오류 0개. 각 셰이더를 Mobile Forward와 PC Forward+로 렌더링한 총 14개 경우에서 개별 광원 합과 동시 점등 결과의 상대 오차는 약 0.000001이었다. Point 범위 밖과 Spot 원뿔 밖의 소등 검사도 통과했다. 이 검사는 기본 diffuse의 광원 전달·합산을 검증하며 텍스처/노말/효과의 모든 속성 조합을 검증하지는 않는다.
