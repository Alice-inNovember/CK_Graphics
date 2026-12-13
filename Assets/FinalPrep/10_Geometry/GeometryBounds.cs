using UnityEngine;

// GS는 GPU에서만 정점을 만든다. CPU 컬링은 원본 메시 경계로 이루어져 화면 끝에서 통째로 사라질 수 있다.
// 기본 Quad에 QuadCube를 쓸 때는 Z에 Depth, 삼각뿔은 모든 축에 Height만큼 여유를 준다.
// Grass는 XZ에 Width + 1.2*WindStrength, Y에 1.45*Height 이상을 준다.
// 격자는 기존 ExamGrid로 만든다. 256분할이면 257²정점이라 UInt32 인덱스가 필요하다.
[RequireComponent(typeof(MeshRenderer))]
[DefaultExecutionOrder(100)]
public sealed class GeometryBounds : MonoBehaviour
{
    public Vector3 padding = new Vector3(0, 0, 1);
    MeshRenderer target;

    void Start()
    {
        if (!SystemInfo.supportsGeometryShaders)
            Debug.LogWarning("현재 그래픽 API에서 Geometry Shader를 지원하지 않습니다.", this);
        target = GetComponent<MeshRenderer>();
        Apply();
    }

    void OnEnable()
    {
        if (target) Apply();
    }

    [ContextMenu("Apply Bounds")]
    void Apply()
    {
        if (!target) return;
        // 공유 메시 대신 이 Renderer의 경계만 바꾼다. Expand는 전체 크기에 더하므로 양쪽 여유의 두 배.
        target.ResetLocalBounds();
        Bounds bounds = target.localBounds;
        bounds.Expand(2 * Vector3.Max(padding, Vector3.zero));
        target.localBounds = bounds;
    }

    void OnDisable()
    {
        if (target) target.ResetLocalBounds();
    }
}
