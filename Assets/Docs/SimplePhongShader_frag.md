# SimplePhongShader의 frag 함수 설명

대상 코드: [SimplePhongShader.shader](../Assets/Shader/SimplePhongShader.shader)

`frag`는 화면에 그려질 표면 조각마다 최종 색상을 계산하는 함수입니다. PDF의 24~25쪽에서 설명하는 Phong 조명 모델에 따라 세 조명 성분을 더합니다.

```text
최종 색상 = 주변광 + 확산광 + 반사광
LitColor = A + Cd + Cs
```

## 1. 함수의 입력과 출력

```hlsl
half4 frag(Varyings IN) : SV_Target
```

- `IN`: `vert`에서 전달한 UV, 월드 위치, 법선을 받습니다. 삼각형 내부에서는 정점 사이의 값이 보간됩니다.
- `half4`: 네 개의 수를 담는 타입입니다. 반환할 때는 RGBA 색상으로 사용합니다.
- `SV_Target`: 반환값을 렌더 타깃의 색상으로 기록한다는 뜻입니다.

`float3`와 `half3`는 수 세 개를 담습니다. 여기서는 방향의 XYZ 또는 색상의 RGB로 사용합니다. `half`는 `float`보다 낮은 정밀도를 의도하는 타입이며, 실제 정밀도는 플랫폼에 따라 달라집니다.

## 2. 기본 표면 색상

```hlsl
half4 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv) * _BaseColor;
```

`IN.uv` 위치에서 텍스처 색상을 읽고, 머티리얼의 `Base Color`를 곱합니다.

| 요소 | 역할 |
|---|---|
| `_BaseMap` | 사용할 텍스처 |
| `sampler_BaseMap` | 텍스처의 필터링과 반복 방식 등을 적용하는 샘플러 |
| `IN.uv` | 텍스처에서 읽을 위치 |
| `_BaseColor` | 텍스처에 곱할 색상 |

곱셈은 RGBA 각 성분끼리 이루어집니다. `_BaseColor`가 흰색이면 원래 텍스처 색상이 유지됩니다.

이후 `baseColor.rgb`는 색상 세 성분을, `baseColor.a`는 알파 성분을 꺼냅니다.

## 3. 법선, 시선, 광원 방향

```hlsl
float3 normalWS = normalize(IN.normalWS);
float3 viewDirectionWS = GetWorldSpaceNormalizeViewDir(IN.positionWS);
Light mainLight = GetMainLight();
float3 lightDirectionWS = normalize(mainLight.direction);
```

조명 계산에 필요한 방향을 준비합니다. `WS`는 World Space, 즉 월드 공간이라는 뜻입니다.

| 변수 | 수식 기호 | 방향 |
|---|---|---|
| `normalWS` | N | 표면 바깥쪽을 향하는 법선 |
| `viewDirectionWS` | V | 표면에서 카메라로 |
| `lightDirectionWS` | L | 표면에서 광원으로 |

`normalize()`는 방향을 유지하면서 벡터 길이를 1로 만듭니다. 법선은 정점 사이에서 보간되면서 길이가 달라질 수 있으므로 `frag`에서 다시 정규화합니다.

`GetWorldSpaceNormalizeViewDir()`는 월드 위치를 받아 정규화된 시선 방향을 구합니다. `GetMainLight()`는 URP의 주 광원 정보를 가져옵니다.

모든 방향을 같은 좌표 공간에서 계산해야 내적과 반사 계산이 올바르게 나옵니다.

## 4. 확산광의 세기

```hlsl
float diffuseFactor = saturate(dot(normalWS, lightDirectionWS));
```

PDF의 다음 식에 해당합니다.

```text
Kd = max(N · L, 0)
```

단위 벡터끼리의 내적 `dot(N, L)`은 두 방향 사이 각도의 코사인입니다.

| N과 L의 관계 | 내적 | 의미 |
|---|---:|---|
| 같은 방향 | 1 | 빛을 정면으로 받음 |
| 직각 | 0 | 빛이 표면과 나란히 진행 |
| 반대 방향 | -1 | 빛이 표면 뒤쪽에서 옴 |

`saturate(x)`는 값을 `0~1`로 제한합니다. 뒤쪽에서 들어오는 빛의 음수 값을 0으로 만듭니다. 이것이 Lambert 확산광 계산입니다.

```hlsl
half3 lightColor = mainLight.color * mainLight.distanceAttenuation;
half3 diffuse = diffuseFactor * lightColor * baseColor.rgb;
```

최종 확산광은 다음과 같습니다.

```text
확산광 = 입사 각도에 따른 세기 × 광원 색상 × 표면 색상
Cd = Kd × Ld × Md
```

`mainLight.color`에는 광원의 색상과 세기가 반영됩니다. `distanceAttenuation`은 URP가 제공하는 감쇠 값입니다. 주 방향광에서는 물체와 광원 사이의 거리에 따라 어두워지는 역제곱 감쇠를 뜻하지 않습니다.

## 5. 반사 방향

```hlsl
float3 reflectionWS = reflect(-lightDirectionWS, normalWS);
```

표면에 들어온 빛이 어느 방향으로 반사되는지 계산합니다. 결과는 PDF의 반사 벡터 R입니다.

`reflect()`는 표면으로 들어오는 방향을 입력받습니다. `lightDirectionWS`는 표면에서 광원으로 향하므로 부호를 뒤집은 `-lightDirectionWS`를 사용합니다.

```text
입사 방향 I = -L
반사 방향 R = I - 2 × dot(N, I) × N
```

## 6. 반사광의 세기와 광택도

```hlsl
float specularFactor = 0.0;
if (diffuseFactor > 0.0)
{
	specularFactor = pow(saturate(dot(viewDirectionWS, reflectionWS)), _Shininess);
}
```

PDF의 다음 식에 해당합니다.

```text
N · L > 0이면 Ks = max(V · R, 0)^p
N · L ≤ 0이면 Ks = 0
```

`dot(V, R)`은 카메라 방향과 반사 방향이 얼마나 일치하는지 나타냅니다. 두 방향이 일치하면 1이므로 가장 밝은 하이라이트가 생깁니다.

`pow(x, _Shininess)`는 `x`를 광택도만큼 거듭제곱합니다.

- `Shininess`가 작으면 하이라이트가 넓어집니다.
- `Shininess`가 크면 두 방향이 거의 일치하는 부분만 밝아져 하이라이트가 좁아집니다.

예를 들어 `V · R = 0.8`일 때 다음과 같이 달라집니다.

```text
0.8²  = 0.64
0.8³² ≈ 0.00079
```

광택도가 크면 하이라이트 중심에서 조금만 벗어나도 밝기가 빠르게 줄어듭니다.

`if (diffuseFactor > 0.0)`는 빛을 직접 받는 면에서만 반사광을 계산하게 합니다. 조건을 만족하지 않으면 처음 값인 0을 유지합니다. 이 조건은 광원 방향에 따른 판정이며, 카메라 기준의 뒷면 판정과는 다릅니다.

```hlsl
half3 specular = specularFactor * lightColor * _SpecularColor.rgb;
```

반사광 세기에 광원 색상과 재질의 반사광 색상을 곱합니다.

```text
반사광 = 반사 방향과 시선의 일치 정도 × 광원 색상 × 재질의 반사광 색상
Cs = Ks × Ls × Ms
```

기본 텍스처 색상을 곱하지 않으므로 붉은 물체에도 흰색 하이라이트를 표현할 수 있습니다.

## 7. 주변광

```hlsl
half3 ambient = _AmbientColor.rgb * baseColor.rgb;
```

주변광은 표면 방향이나 카메라 방향과 관계없이 기본 밝기를 제공합니다. 직접광을 받지 않는 면이 완전히 검게 되는 것을 줄여 줍니다.

```text
주변광 = 주변광 색상 × 표면의 주변광 재질 색상
A = La × Ma
```

이 구현에서는 `baseColor.rgb`를 주변광 재질 색상으로도 사용합니다. `_AmbientColor`는 머티리얼에서 직접 설정하는 값이며, Unity 씬의 환경광을 자동으로 읽지는 않습니다.

## 8. 최종 출력

```hlsl
return half4(ambient + diffuse + specular, baseColor.a);
```

주변광, 확산광, 반사광을 더해 RGB를 만들고 기본 색상의 알파를 붙여 반환합니다.

현재 셰이더는 `Opaque`이고 알파 블렌딩 설정이 없으므로 알파를 낮추는 것만으로 투명해지지는 않습니다.
