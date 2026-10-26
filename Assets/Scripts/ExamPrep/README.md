# 시험용 절차적 모델 생성 예제

강의 3~4장의 메시 생성과 L-System을 바탕으로 만든 예제다. 기존 수업 스크립트와 별도로 사용한다. 모든 예제는 위치·법선·UV·tangent를 생성하므로 텍스처와 tangent-space 노말맵을 적용할 수 있다.

## 사용 방법

각 도형은 다른 예제 파일에 의존하지 않는 독립 컴포넌트다. 시험에서는 필요한 `.cs` 파일 하나만 복사해 사용할 수 있다.

- `ExamTriangle.cs`: 삼각형
- `ExamQuad.cs`: 사각형
- `ExamGrid.cs`: 분할 평면
- `ExamNoiseTerrain.cs`: 노이즈 지형
- `ExamCylinder.cs`: 원기둥
- `ExamCube.cs`: 직육면체

1. 빈 GameObject를 만들고 원하는 도형의 컴포넌트를 추가한다. 예를 들어 원기둥은 `ExamCylinder`를 사용한다.
2. Material을 만들고 텍스처를 연결한 다음 컴포넌트의 Material 슬롯에 지정한다.
3. 크기·분할 수를 설정하고 컴포넌트 메뉴의 **Generate Mesh**를 실행한다. Play 시에도 생성된다.
4. 도형을 각각 보고 싶으면 빈 GameObject 여섯 개에 서로 다른 컴포넌트를 붙이고 Transform 위치를 옮겨 배치한다.
5. 값을 수정하면 Generate Mesh를 다시 실행한다. 한 GameObject에는 생성 컴포넌트 하나만 사용한다.

기존 선택형 `ExamProceduralMesh`는 이전 사용을 위해 유지한다. 새 독립 예제에는 Shape 선택이 없고 해당 도형에 필요한 값만 표시된다.

생성 메시의 좌표는 로컬 공간이다. 위치·회전·크기는 GameObject의 Transform으로 조절한다. 텍스처 반복은 UV Tiling 또는 Material Tiling으로 조절하며, 둘 다 설정하면 효과가 곱해진다. 반복하려면 텍스처 Import Settings의 Wrap Mode를 Repeat로 설정한다. Normal Map은 Texture Type을 Normal map으로 지정한다.

## 예제별 의미

### Triangle

XZ 평면에서 +Y를 향하는 삼각형 하나다. 정점 3개에 UV `(0,0)`, `(0.5,1)`, `(1,0)`을 부여한다. Width와 Depth로 크기를 바꾼다. 위에서 내려다보면 보이며 아래쪽에서는 기본 Cull Back 설정으로 보이지 않는다.

### Quad

XZ 평면의 사각형이다. 정점 4개·삼각형 2개·인덱스 6개다. UV는 사각형 전체에 0~1로 펼쳐진다. Grid의 분할 수를 1로 만든 구조이므로 같은 인덱스 계산을 연습할 수 있다.

### Grid

Width와 Depth를 X Segments와 Z Segments만큼 나눈 평면이다.

```text
정점 수    (xSegments+1)*(zSegments+1)
삼각형 수  2*xSegments*zSegments
인덱스 수  6*xSegments*zSegments
정점 번호  z*(xSegments+1)+x
```

UV는 `u=x/xSegments`, `v=z/zSegments`다. 정점 생성은 `<=`로 마지막 행과 열까지 만들고, 셀 연결은 `<`로 반복한다. 모든 셀을 +Y로 향하게 연결한다. 큰 격자는 정점 수에 따라 32비트 인덱스로 전환한다.

### NoiseTerrain

Grid와 같은 정점 연결·UV를 사용하며 Y 높이만 Perlin Noise로 바꾼다. Height Scale은 높낮이, Frequency는 굴곡의 간격, Noise Offset은 샘플 영역을 바꾼다. Frequency가 커져도 분할 수가 너무 작으면 세밀한 높이를 표현할 수 없다.

정점 변경 후 법선을 다시 계산한다. UV를 평면 기준으로 유지하므로 경사가 가파르면 실제 표면 길이에 비해 텍스처가 늘어나 보일 수 있다. 높이가 바뀌어도 원래 Plane의 UV를 재사용하는 강의 실습 방식이다.

### Cylinder

Radius·Height·Radial Segments로 원기둥을 만든다. 측면은 원주 U=0~1, 높이 V=0~1로 펼친다. 위·아래 뚜껑은 원판을 UV 정사각형 안에 배치한다.

같은 공간 위치여도 다음 두 경우는 정점을 분리한다.

- 원주 시작과 끝은 U=0과 U=1을 각각 가져야 한다.
- 측면과 뚜껑은 법선이 다르다. 측면은 바깥쪽, 뚜껑은 위·아래쪽이다.

원주 분할 수 n일 때 정점은 `4*n+6`, 삼각형은 `4*n`이다. 측면 생성은 n+1쌍, 연결은 n구간이다. 마지막 중복 쌍에서 다음 쌍으로 연결하지 않는다.

### Cube

Width·Height·Depth로 직육면체를 만든다. 면별 4정점을 사용해 총 24정점·12삼각형이다. 각 면의 UV는 텍스처 전체를 0~1로 사용하며 면별 법선으로 모서리가 날카롭게 표현된다. 단일 텍스처를 여섯 면에 반복하는 방식이며 텍스처 아틀라스 배치는 별도 수정이 필요하다.

## L-System 가지 메시

다른 빈 GameObject에 `ExamLSystemTree`를 추가하고 Material을 연결한 후 메뉴에서 **Generate Tree**를 실행한다.

강의의 초기 문자열 X와 `X→F+[[X]-X]-F[-FX]+X`, `F→FF` 규칙을 사용한다. F는 가지 생성·전진, +/-는 Z축 기준 회전, 대괄호는 위치·회전·누적 길이의 저장과 복원이다. 결과는 XY 평면에 펼쳐지므로 Z축 방향에서 바라본다.

Iteration 1부터 시작하면 가지 3개가 생성된다. Iteration 0은 X만 있어 빈 메시다. 반복 수는 계산량이 빠르게 늘어나므로 최대 5로 제한했다. 각 가지는 열린 원통이며 가지 끝의 뚜껑, 잎과 접합부 봉합은 생략했다. 외부에서 보이는 학습용 가지 구조다.

가지의 U는 원주를 한 바퀴, V는 뿌리부터 누적된 길이다. 기본 설정에서 길이 1마다 텍스처가 한 번 반복된다. 분기에서 원래 누적 길이를 복원하므로 가지를 그린 순서에 따라 UV가 불필요하게 누적되지 않는다. 밑동과 다음 가지 사이의 꺾임에서는 프레임 방향에 따라 텍스처 이음매가 보일 수 있다.

## 예상 변형과 수정 위치

- 파도 평면은 NoiseTerrain의 `py` 계산을 `Mathf.Sin(px*frequency)*heightScale`로 바꾼다. 시간 변화를 원하면 sin 입력에 `Time.time`을 더하고 필요 시 메시를 갱신한다.
- 원뿔대는 Cylinder의 위·아래 반지름을 분리한다. 반지름만 바꾸지 말고 기울어진 측면의 normal도 수정해야 한다.
- 텍스처 상하 반전은 UV의 `v`를 `1-v`로 바꾼다. 정점 높이·인덱스는 바꾸지 않는다.
- 타일 반복은 UV Tiling을 `(4,4)`로 바꾼다. Repeat와 Clamp를 비교할 수 있다.
- 양면을 요구하면 Material의 Cull 설정을 바꾸거나 뒷면 정점·법선을 별도로 만든다. 인덱스만 뒤집으면 앞면과 뒷면이 교체된다.
- 나무 모양은 `Expand`의 치환 규칙과 Angle을 수정한다. 새로운 규칙에서는 대괄호가 균형을 이루어야 한다.
- 3D 나무는 +/-의 회전축 외에 추가 회전 명령을 정의해 Turtle의 Quaternion을 바꾼다.

## 중요한 코드 읽기 순서

`BuildMesh`에서 정점 → UV·법선 → 삼각형 인덱스 → Mesh에 데이터 설정 → tangent·bounds 순서로 읽는다. `GenerateMesh`는 생성 결과를 MeshFilter에 연결하고, 자신이 이전에 생성한 메시만 정리한다. 외부 메시 에셋이나 공유 Material은 삭제하지 않는다.

`BuildMesh()`를 직접 호출한 경우 반환 메시의 수명은 호출자가 관리한다. UV Tiling을 0으로 설정하면 UV 면적이 사라져 노말맵에 사용할 유효한 tangent를 얻기 어려우므로 노말맵 실습에서는 각 성분을 0 이외의 값으로 둔다.

## 검사

Unity 메뉴 `Tools > Exam Prep > Validate procedural meshes`로 다음을 검사한다.

- 선택형 및 독립 컴포넌트 여섯 도형의 정점·인덱스 수와 배열 범위
- 법선·tangent의 길이 및 직교 관계
- 삼각형의 면 방향과 법선의 일치, 퇴화 삼각형 여부
- 원기둥 이음새의 동일 위치와 서로 다른 U값
- 노이즈 높이의 재현성
- 256×256 격자의 32비트 인덱스
- L-System 초기 상태·1세대 문자열·생성 가지 수

이는 구조 검사이며 모든 텍스처 방향의 시각 검사를 대신하지 않는다. 글자·체커 텍스처를 연결하면 반복·뒤집힘·늘어남을 확인하기 쉽다.
