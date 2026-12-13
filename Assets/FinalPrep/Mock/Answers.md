# 실기 모의고사 · 실행 결과와 채점표

[문제지](Questions.md) · [강의별 코드 색인](../README.md)

Unity Project 창의 `Assets/FinalPrep/Mock/Scenes`에서 해당 번호를 더블클릭하고 **Play**를 누른다. Game 뷰는 가로 16:9로 맞춘다. 5·6·8번의 수치는 Console에서도 볼 수 있다. 아래 그림은 Unity 6.3 D3D11에서 각 씬의 카메라로 렌더링한 결과다.

## 1. Quad 한 장에서 정육면체 하나 · 16점

[01_QuadCube 씬](Scenes/01_QuadCube.unity) · [PrimitiveCube.shader](PrimitiveCube.shader) · [GeometryBounds.cs](../10_Geometry/GeometryBounds.cs)

![왼쪽 입력 면, 오른쪽 정육면체](Previews~/01.png)

- **4점** · Quad는 삼각형 2개라 GS가 두 번 호출된다. 한 장짜리 기본 Quad에서 `primitiveID != 0`이면 즉시 반환해 중복 출력을 막는다.
- **6점** · 첫 삼각형의 XY 최소·최대에서 사각형 꼭짓점 네 개를 복원한다. 같은 네 점을 한 변 길이만큼 +Z로 밀어 반대 면을 만든다. 면별로 네 정점을 출력하고 RestartStrip을 호출한다.
- **4점** · 6스트립 × 4정점 = 24정점, 6 × (4−2) = 12삼각형. 실제 두 호출의 출력량은 각각 24와 0이다.
- **2점** · CPU가 입력 메시의 경계로 컬링하므로 Renderer의 로컬 경계를 확장한다. Inspector에서 오른쪽 재질의 Depth를 0으로 내리면 앞면만 남는다.

[기존 QuadCube 풀이](../10_Geometry/QuadCube.shader)는 각 입력에서 대각선을 제외한 외곽 두 변만 압출한다. 이 구현을 택하면 호출당 14정점, 전체 28정점과 12삼각형이다. 선택한 코드에 맞춰 호출별 정점 수를 쓴다.

## 2. 해상도가 달라도 8×8칸 · 16점

[02_Checker 씬](Scenes/02_Checker.unity) · [Patterns.compute](../11_Compute/Patterns.compute) · [TextureLab.cs](../11_Compute/TextureLab.cs)

![가로, 세로, 512 정사각형 체커, 500×501 체커 순서](Previews~/02.png)

- **4점** · 오른쪽 두 Quad는 모두 Checker다. 한 픽셀은 전역 스레드 하나가 담당한다. `uint2 cell = id.xy * 8u / uint2(width,height);`로 칸 번호를 구한다.
- **4점** · `(cell.x + cell.y) % 2`가 0이면 검정, 1이면 흰색이다. 512에서는 x=63과 64 사이에서 색이 바뀐다.
- **4점** · 그룹당 8×8스레드다. 512²는 (64,64,1), 500×501은 (63,63,1)로 Dispatch한다. 후자는 504²−500×501=3,516개의 초과 스레드를 범위 검사로 종료한다.
- **4점** · Create 전에 enableRandomWrite를 켜고 커널별 SetTexture를 호출한다. 결과를 _BaseMap에 연결하고 비활성화 시 Release와 Destroy를 호출한다.

## 3. 창 안과 창 밖, 가림과 혼합 · 14점

[03_StencilAlpha 씬](Scenes/03_StencilAlpha.unity) · [Writer](../09_Surface/StencilWriter.shader) · [Reader](../09_Surface/StencilReader.shader) · [알파 혼합](../09_Surface/DepthBlend.shader)

![왼쪽 Equal, 오른쪽 NotEqual, 아래 파랑과 빨강의 혼합](Previews~/03.png)

| 배점 | 순서 | 상태와 이유 |
|---|---|---|
| 3 | 기둥 2000 | 불투명 기둥이 깊이를 기록한다. 씬에서 기둥과 Writer는 같은 큐다. 기둥을 먼저 그리려면 Writer 재질의 Render Queue를 2010으로 지정한다. |
| 4 | Writer 기본 2000 | ColorMask 0, ZWrite Off, ZTest LEqual, Ref 1, Comp Always, Pass Replace, ZFail Keep. 기둥의 깊이가 먼저 기록된 픽셀에서는 ZFail로 기존 값을 보존한다. |
| 4 | Reader 2200 | Ref 1, Comp Equal, Pass Keep, ZTest LEqual, ZWrite On. 오른쪽은 Comp NotEqual이다. 양쪽 모두 기둥이 앞에 보인다. |
| 3 | 반투명 3000 | SrcAlpha와 OneMinusSrcAlpha로 빨강×0.25 + 파랑×0.75 = 선형 RGB (0.25,0,0.75)다. 화면의 sRGB 숫자와 구분한다. |

## 4. 음수 스케일과 환경 반사 · 12점

[04_TBN 씬](Scenes/04_TBN.unity) · [NormalReflection.shader](../09_Surface/NormalReflection.shader)

![왼쪽 기하 법선, 가운데 Y− 입력, 오른쪽 Y 보정](Previews~/04.png)

- **4점** · 세 구 모두 X 스케일이 음수다. 정점에서 `sign = tangentOS.w * GetOddNegativeScale()`을 넘긴다. 픽셀에서 `B = normalize(cross(N,T)) * sign`으로 복원한다.
- **4점** · UnpackNormal로 디코딩한다. Y− 입력은 녹색 채널을 한 번 반전하고 TBN으로 월드 법선 nWS를 만든다. 가운데와 오른쪽의 반사 무늬를 비교한다.
- **2점** · 표면에서 카메라로 향하는 V의 부호를 반대로 해 `reflect(-V,nWS)`로 큐브맵을 읽는다.
- **2점** · 정점과 삼각형의 위치가 같아 외곽선은 유지된다. 평면도 같은 원리다.

## 5. 시스템 값 계산 · 10점

[05_ThreadID 씬](Scenes/05_ThreadID.unity) · [C# 검산](ThreadProbe.cs) · [GPU 커널](ThreadProbe.compute)

| 항목 | 식 | 정답 | 배점 |
|---|---|---|---|
| 전역 ID | (3,2,1) × (8,4,2) + (5,1,1) | (29,9,3) | 3 |
| 그룹 내 번호 | 5 + 8 × (1 + 4 × 1) | 45 | 3 |
| 전체 수 | 10 × 8 × 4 × 8 × 4 × 2 | 20,480 | 2 |
| 축별 최댓값 | (80,32,8) − (1,1,1) | (79,31,7) | 2 |

Game 창의 PASS는 전역 ID와 그룹 내 번호가 GPU의 두 시스템 값과 일치한다는 뜻이다. GPU coordinates의 Group과 Local을 바꾸면 재계산한다. 최댓값을 확인하려면 각각 (9,7,3)과 (7,3,1)을 넣는다.

## 6. Boids 벡터 · 12점

[06_Neighbors 씬](Scenes/06_Neighbors.unity) · [NeighborExercise.cs](NeighborExercise.cs) · [FlockMgr.cs](../../11/Scripts/FlockMgr.cs)

흰색 Self가 위쪽인 +Z를 바라본다. 초록 A는 +X, 파랑 B와 빨강 C는 +Z 방향이다. Self를 선택하고 Field Of View를 360으로 바꾼 뒤 컴포넌트 메뉴에서 **Calculate Vectors**를 누른다.

| 배점 | 판정·벡터 | 120° | 360° |
|---|---|---|---|
| 3 | 이웃 | A, B. 뒤의 C는 60°를 넘는다. | A, B, C |
| 2 | 분리 | (0,0,−1) | (0,0,0). A와 C가 상쇄된다. |
| 2 | 정렬 | (0.5,0,0.5) | (1/3,0,2/3) |
| 2 | 결합 | (0.5,0,1.5) | (1/3,0,2/3) |

**3점** · 모든 새가 같은 프레임의 위치로 이웃을 찾는다. 행동별 가중치와 크기 제한을 적용해 더하고 driveFactor와 속력 제한을 적용한다. 모든 이동 벡터를 저장한 후 일괄 이동한다.

### 응용 · 타깃 추적과 장애물 회피

[06B_SeekAvoid 씬](Scenes/06B_SeekAvoid.unity) · [목표 추적](../12_Boids/BoidSeekTarget.cs) · [회피](../12_Boids/BoidAvoidObstacles.cs)

![왼쪽 새 떼와 세 기둥, 오른쪽 목표](Previews~/06B.png)

파란 새 70마리가 초록 Target을 향한다. 노란 기둥은 Default 레이어, 새는 레이어 8이다. Flock에서 Behaviors의 순서는 분리·정렬·결합·추적·회피다. 마지막 Weight를 5에서 0으로 바꿔 비교한다. 추적은 목표에서 자기 위치를 뺀 방향이고 회피는 SphereCast의 충돌 법선과 접선으로 정한다. 목표를 옮기면 새로운 진행 방향을 확인할 수 있다.

## 7. 1,600개 기사 비교 · 10점

[07_Instancing 씬](Scenes/07_Instancing.unity) · [InstancingLab.cs](../13_Instancing/InstancingLab.cs) · [인스턴싱 셰이더](../../12/Obj_UnLit_Instanced.shader)

![40×40 격자 배치와 개별 색상](Previews~/07.png)

**3점** · 하나의 정지 기사 메시와 모드별 공유 재질을 사용한다. renderer.material 접근으로 개체별 복사본이 생기면 묶기가 어려워진다.  
**3점** · multi_compile_instancing, 인스턴스별 _BaseColor 선언, 정점 ID 설정과 전달, 픽셀 ID 복구와 속성 조회가 필요하다.  
**2점** · MPB로 색을 전달한다. 1번 모드는 SetPropertyBlock(null)로 기존 값을 해제한다.  
**2점** · Game 뷰에 포커스를 두고 숫자키를 누르거나 Inspector의 Mode를 바꾼다. 같은 구도에서 아래 표를 채운다. 배치 원인은 Frame Debugger에서 확인하고 시간은 디버거를 끈 상태로 측정한다.

| 키 | 모드 | 확인할 내용 | Batches | SetPass | Render Thread ms |
|---|---|---|---|---|---|
| 1 | SRP Batcher | 공통 색, SRP Batch 내부의 draw |  |  |  |
| 2 | GPU Instancing | 개별 색, instanced draw의 인스턴스 수 |  |  |  |
| 3 | Instancing Off | 2와 같은 색, 인스턴싱 해제 |  |  |  |

2와 3은 색을 유지해서 인스턴싱 효과를 비교한다. 1의 효과를 판단할 때는 CPU 상태 설정 비용도 본다. FrameSample의 Mode Label은 측정할 모드명으로 입력한다.

## 8. 병목과 메모리 계산 · 10점

[08_Budget 씬](Scenes/08_Budget.unity) · [BudgetExercise.cs](BudgetExercise.cs) · [TextureBudget.cs](../14_Optimization/TextureBudget.cs) · [ChannelView.shader](../14_Optimization/ChannelView.shader)

![R은 가로, G는 세로, A는 체크 무늬](Previews~/08.png)

- **2점** · 문제에 주어진 60fps 예산은 1,000÷60 ≈ 16.67ms다. CPU 21.4ms가 약 4.73ms 초과한다. GPU 9.8ms는 예산 안이다.
- **3점** · CPU Timeline에서 Main·Render Thread의 긴 구간을 찾는다. 렌더링 제출 비용이 크면 Frame Debugger로 배치가 끊긴 지점을 찾고 같은 카메라에서 변경 전후를 측정한다.
- **3점** · 2048² × 4 = 16,777,216 B = 16 MiB. 1×1까지 합산하면 22,369,620 B ≈ 21.33 MiB다. CPU GPU and Memory에서 Calculate Budget으로 다시 계산한다.
- **2점** · 화면 왼쪽부터 R 금속성, G 차폐, A 매끄러움이다. 수치 맵의 sRGB를 끄고 URP Lit은 Metallic Alpha를 Smoothness Source로 사용한다. 화면 예시는 채널 구분용 128² 맵이고 메모리 문제의 입력은 2048²이다.

## 추가 실습 풀이

- **풀밭** · [ExamGrid](../../Scripts/ExamPrep/ExamGrid.cs)를 8×6으로 설정해 [Grass](<../../10th Class/Shaders/Grass.shader>) 재질을 연결한다. 48칸 × 2 = 96잎, 96 × 7 = 672정점, 96 × 5 = 480삼각형이다. GeometryBounds로 높이와 바람의 최대 변위를 포함한다.
- **세로 그라데이션** · 2번 씬의 B Vertical에서 Width 128, Height 64를 지정한다. v = y/63이고 Dispatch는 (16,8,1)이다. 첫 행 0, 마지막 행 1을 확인한다.
