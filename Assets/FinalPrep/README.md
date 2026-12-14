# 게임그래픽 프로그래밍 심화 · 9~14강 오픈북 코드 색인

## Geometry Shader 한 문제 모의고사

[Geometry Shader 기말 실기 · 무인 관측소](10_Geometry/한문제_모의고사.md)를 연다. 10강의 Quad 정육면체, 삼각뿔, 풀밭을 한 씬에서 구현한다. **Tools > 기말고사 > 한 문제 모의고사**에서 문제 씬과 모범 답안 씬을 각각 만들 수 있다. 문제지에는 60분 배분, 출력 정점 수 검산, 두 가지 변형과 풀이가 들어 있다.

## 실습 자동 생성과 60분 연습

1. Unity에서 **Tools > 기말고사 > 심화 20문제와 60분 시험 열기**를 선택한다. 브라우저에서 [연습 페이지](Training/Practice.html)를 직접 열어도 된다.
2. 시간 제한 없이 풀려면 **자율 연습 20문제**를 선택한다. 시험 모드에서는 A~D 중 한 회를 골라 **60분 시험 시작**을 누른다. 회차마다 풀이 55분, 검산 5분, 자가 채점 100점이다.
3. 문제 상단의 메뉴를 Unity **Tools > 기말고사** 아래에서 선택한다. 예를 들어 **10강 > 풀밭**은 카메라와 격자, 셰이더와 재질을 준비한다. Play를 눌러 확인한다. 정수 버퍼 결과는 Console에 표시된다.
4. 생성한 씬은 `Assets/ExamPractice`의 새 폴더에 저장된다. 같은 메뉴를 다시 실행하면 번호가 붙은 새 폴더가 생긴다. 실습용 재질과 직접 수정할 셰이더, Compute 파일은 해당 폴더에서 편집한다. 입력 메시, 텍스처, 프리팹과 C# 클래스는 원본을 공유한다.
5. 답안 메모와 완료 표시가 같은 브라우저와 파일 경로에 저장된다. 탭을 닫아도 시간은 계속 간다. 남은 시간이 0이 되거나 시험을 종료하면 답안이 잠기고 풀이가 열린다. 기준별로 체크하고 **기록 저장**을 눌러 점수와 메모를 내려받는다. Unity 씬과 캡처 파일은 별도로 저장한다.

메뉴는 [FinalPractice.cs](Editor/FinalPractice.cs)가 제공한다. 실습 ZIP의 `Assets` 폴더 구조를 유지해야 참조와 메뉴 경로가 맞는다.

## 기본 모의고사

**모의고사** · [문제지](Mock/Questions.md) · [정답과 실행 화면](Mock/Answers.md) · [실습 씬 9개](Mock/Scenes)  
Unity Project 창에서 `Assets/FinalPrep/Mock/Scenes`의 원하는 씬을 열고 Play를 누른다. 5·6·8번은 Console도 함께 확인한다.

Unity 6000.3.25f1 · URP 17.3 · Linear · Windows D3D11에서 연습한다. **Ctrl+F로 문제의 단어를 찾고 파일을 연다.** 각 파일 첫 주석에 연결 방법, 본문 주석에 수식과 수정 지점이 있다. 강의 번호와 프로젝트 폴더 번호가 다른 부분은 아래 링크를 따른다.

새 URP 프로젝트로 옮길 때는 모의고사 ZIP의 `Assets` 아래 폴더와 .meta 파일을 함께 복사한다. 모의고사 ZIP에는 실습 코드도 포함되어 있다. 아래의 기존 강의 씬과 재질 경로는 CK_Graphics 프로젝트 기준이다.

## 10강 · Quad를 정육면체로 만들기 · PDF 54쪽 Quiz 1

1. 기본 Quad를 원점에 놓고 Rotation을 (20, 30, 0), Scale을 (1, 1, 1)로 둔다. 카메라는 (0, 0, -4)에서 +Z를 본다.
2. [QuadCube.shader](10_Geometry/QuadCube.shader)의 `10th Class/Quad Cube` 재질을 지정한다. 기존 `Assets/10th Class/Cube.mat`도 쓸 수 있다.
3. Depth를 0 → 1로 바꿔 원본과 입체를 캡처한다. 뷰를 돌려 윗면과 옆면을 확인한다. 화면 가장자리에서 사라지면 [GeometryBounds.cs](10_Geometry/GeometryBounds.cs)를 추가하고 Padding Z를 최대 Depth로 맞춘다.
4. **계산 답안**은 입력 삼각형 2개 → GS 2회 → 호출당 앞뒤 2개와 외곽 사각형 2개를 4개 스트립으로 출력 → 14정점, 6삼각형 → 전체 28회 Append, 12삼각형이다. 직사각형의 최장 변은 내부 대각선이라 양쪽 모두에서 생략한다.

| 변형 문제 | 파일과 수정 위치 |
|---|---|
| 입력 그대로 출력 | QuadCube의 첫 RestartStrip 직후 Depth=0 분기. Append 세 번으로 원본 삼각형을 보낸다. |
| 삼각뿔 | [TrianglePyramid.shader](<../10th Class/Shaders/TrianglePyramid.shader>)에서 center, normal, apex를 찾는다. 밑면 제거 시 첫 3개 Append와 해당 RestartStrip을 뺀다. |
| 풀밭·바람·노이즈 | [Grass.shader](<../10th Class/Shaders/Grass.shader>)와 [ExamGrid.cs](../Scripts/ExamPrep/ExamGrid.cs). 빈 오브젝트에 Grid를 붙이고 분할 48×48, Material에 Grass 재질, GeometryBounds에 (2.2, 4.5, 2.2)를 준다. 48²×2=4,608장, 23,040삼각형이다. 세 노이즈 맵은 sRGB를 끈다. |

## 11강 · Compute Shader · PDF 32~63쪽, 마지막 장 Quiz 1

**텍스처**는 [TextureLab.cs](11_Compute/TextureLab.cs)와 [Patterns.compute](11_Compute/Patterns.compute)를 함께 쓴다. Quad 3장을 x = -1.1, 0, 1.1에 두고 흰 URP/Unlit 재질을 공유한다. 각 Quad에 TextureLab을 붙이고 Program에 Patterns를 넣는다. Pattern을 Horizontal, Vertical, Checker 순으로 설정하고 Play한다.

| 문제 단서 | 코드와 검산 |
|---|---|
| 512×512, 8×8칸 | KernelFunction_C. 한 칸 64px, 그룹당 8×8스레드, Dispatch(64,64,1). (63,0)은 검정, (64,0)은 흰색, (64,64)는 검정이다. |
| 500×501로 변경 | Dispatch(63,63,1). 504²개 중 바깥 3,516개는 return한다. 칸 번호는 정수식 `id.xy * cells / uint2(width,height)`이다. |
| 밝기·파동 | Horizontal에서 Match Screen Gray를 바꾼다. 끝점보다 가운데 회색을 비교한다. Rings는 seconds가 위상을 바꾼다. |
| 버퍼·그룹 인덱스 | 빈 오브젝트에 [BufferLab.cs](11_Compute/BufferLab.cs), Program에 [Numbers.compute](11_Compute/Numbers.compute). count=4, multiplier=1이면 Console에서 0,1,2,3 → 1,2,3,4가 보인다. |
| 수치 계산 | 그룹 크기 (10,8,3), 그룹 (2,1,0), 로컬 (7,5,0)이면 전역 (27,13,0), 로컬 선형 번호 7+10×5=57이다. |

검은 화면이면 Console의 첫 오류 → Program과 커널 이름 → 커널별 SetTexture → enableRandomWrite와 Create 순서 → URP/Unlit의 _BaseMap을 확인한다. 분홍색이면 셰이더 컴파일 오류와 파이프라인 호환성을 먼저 본다.

## 9강 · 반사, 노말, 깊이, 스텐실 · PDF 8~23, 33~47쪽

| 만들 결과 | 적용과 확인 |
|---|---|
| 요철에 따라 바뀌는 반사 | [NormalReflection.shader](09_Surface/NormalReflection.shader)를 Sphere에 적용한다. 주 방향광과 Cubemap을 넣고 Strength 0/1, Reflection 0/1을 각각 비교한다. Y− 입력의 녹색 채널은 임포터 또는 Flip Green 한 곳에서만 반전한다. |
| 벽 뒤 실루엣·반투명 | [DepthBlend.shader](09_Surface/DepthBlend.shader)를 벽보다 큰 Quad에 적용한다. 벽은 불투명, Quad는 그 뒤에 둔다. Write Off에서 LEqual → Greater로 바꾸면 보이는 부분과 가려진 부분이 교대한다. 빨강 α=0.25를 파랑 위에 합성하면 선형 RGB는 (0.25,0,0.75)다. |
| 창문·역마스크 | 카메라가 +Z를 볼 때 z=0의 작은 Quad에 [Writer](09_Surface/StencilWriter.shader), z=1의 큰 Cube에 [Reader](09_Surface/StencilReader.shader)를 붙인다. Queue 2000 → 2200, Ref 1. Reader의 Equal → NotEqual만 바꿔 캡처한다. 스텐실을 지원하는 깊이 버퍼가 필요하다. |

## 12강 · Boids · PDF 7~12, 25~40쪽

기존 `Assets/11/Lab04Flock.unity`를 열고 Hierarchy의 **Controller 인스턴스**를 선택한다. 새 프로젝트라면 루트에 SphereCollider, Rigidbody, [Boid](../11/Scripts/Boid.cs)를 둔 프리팹을 만들고 Boid 레이어를 지정한다. 자식에는 시각용 메시를 둔다. 빈 오브젝트의 [FlockMgr](../11/Scripts/FlockMgr.cs)에 프리팹, 레이어, [Controller](../11/Scripts/Behaviors/BoidBehaviorController.cs)를 연결한다.

| 검색어 | 읽을 코드와 비교 방법 |
|---|---|
| 자유 비행·FOV·이웃 | [Lab01FreeFlight](../11/Scripts/Lab01FreeFlight.cs)로 개별 배회를 확인한다. FlockMgr의 FindNeighbors에서 반경과 각도를 바꾼다. 이웃 후보 배열이 가득 차면 뒤의 후보가 빠질 수 있다. |
| 세 규칙 | [분리](../11/Scripts/Behaviors/BoidSeparation.cs)는 가까운 이웃에서 멀어지고, [정렬](../11/Scripts/Behaviors/BoidAlignment.cs)은 방향을 맞추고, [결합](../11/Scripts/Behaviors/BoidCohesion.cs)은 중심으로 간다. Weight를 한 번에 하나만 0으로 낮춘다. |
| 확장 | [부드러운 결합](../11/Scripts/Behaviors/BoidSteeredCohesion.cs)의 개체별 감쇠와 [영역 유지](../11/Scripts/Behaviors/BoidStayInSphere.cs)의 90% 경계를 확인한다. |
| 타깃 추적·장애물 회피 연습 | [공통 규약](../11/Scripts/Behaviors/BoidBehavior.cs)을 상속한 [SeekTarget](12_Boids/BoidSeekTarget.cs) 또는 [AvoidObstacles](12_Boids/BoidAvoidObstacles.cs)를 Controller에 붙인다. Behaviors와 Weights를 함께 한 칸 늘려 컴포넌트와 가중치를 넣는다. Target은 움직일 빈 물체, Obstacles는 기둥의 전용 레이어로 지정한다. |

## 13~14강 · 인스턴싱과 최적화 · 13강 PDF 18~29쪽, 14강 PDF 8~29쪽

[AnimatorArmy.cs](13_Instancing/AnimatorArmy.cs)는 Animator가 있는 캐릭터 프리팹을 쓴다. 정지 메시 비교는 빈 오브젝트에 [InstancingLab.cs](13_Instancing/InstancingLab.cs)를 붙인다. Mesh는 단일 서브메시인 Cube, Batcher는 [Obj_UnLit](../12/Obj_UnLit.shader), Instanced는 [Obj_UnLit_Instanced](../12/Obj_UnLit_Instanced.shader)로 만든 재질을 연결한다. Count 1600, Spacing 2에서 카메라는 (0,90,0), Rotation (90,0,0), Orthographic Size 43, 가로 화면으로 둔다.

| Game 창 숫자키 또는 Mode | 관찰할 차이 |
|---|---|
| 1 · SRPBatcher | MPB 해제. Frame Debugger에서 SRP Batch와 내부 draw 수를 함께 본다. |
| 2 · GPUInstancing | 공유 재질과 개별 _BaseColor. Draw Mesh Instanced와 인스턴스 수를 확인한다. |
| 3 · InstancingOff | 2와 같은 색으로 인스턴싱을 끈다. 같은 구도에서 Batches와 SetPass를 기록한다. |

**측정**은 [FrameSample.cs](14_Optimization/FrameSample.cs)의 Mode Label을 바꾸고 Play 중 컴포넌트 메뉴에서 Sample Frames를 실행한다. 프레임 시간은 Frame Debugger를 끄고 측정한다. CPU·GPU 구분은 Profiler에서 확인하고, 배치 원인은 Frame Debugger를 켜서 확인한다. 정적 배칭은 결합 메시 메모리, 동적 배칭은 CPU 정점 처리 비용이 든다. URP의 GPU Resident Drawer가 켜진 경우 자동 배치 여부도 기록한다.

- **sRGB·채널 패킹**은 [ChannelView.shader](14_Optimization/ChannelView.shader)에서 R/G/A를 하나씩 표시한다. 마스크의 sRGB를 잘못 켜면 중간값이 달라진다.
- **텍스처 메모리**는 [TextureBudget.cs](14_Optimization/TextureBudget.cs) 메뉴의 Compare Texture Memory로 계산한다. 2048² RGBA32는 밉 제외 16 MiB, BC7은 4 MiB다. Max Size를 절반으로 줄이면 면적은 1/4이 된다. 축소 표시되는 3D에는 밉맵을 사용하고 고정 크기 UI는 필요성을 따져 끈다.
- **2D 오버드로**는 [Overdraw.shader](14_Optimization/Overdraw.shader)로 겹친 영역을 보고 Full Rect와 Tight를 비교한다. Sprite Atlas와 정렬 순서, Tilemap의 SRP Batch 모드는 원래 재질에서 비교한다.

**제출 전 확인** · 결과와 바꾼 Inspector 값이 함께 보이는지, 비교 장면의 카메라가 같은지, C#과 연결한 셰이더가 모두 포함됐는지 확인한다. 최적화 문제에는 실제 측정값과 해당 프레임의 배치 근거를 남긴다.
