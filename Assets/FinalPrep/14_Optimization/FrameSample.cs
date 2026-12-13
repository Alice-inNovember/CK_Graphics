using UnityEngine;

// 14강. Play 중 원하는 모드를 고른 뒤 이 컴포넌트의 메뉴에서 Sample Frames를 누른다.
// 같은 해상도·시야·개체 수에서 워밍업 후 비교한다. 60fps 예산은 16.67ms, 30fps는 33.33ms.
// ① Game Stats의 Batches, SetPass, Tris 기록 ② Profiler Highlights의 CPU/GPU 시간 확인
// ③ CPU Timeline에서 Update와 렌더 스레드 확인 ④ Frame Debugger에서 Draw와 Batch cause 확인.
// Gfx.WaitForPresent는 VSync 대기도 포함할 수 있다. 해상도를 낮춰 GPU 시간 변화도 확인한다.
// Rendering Debugger는 Overdraw, Render Graph Viewer는 패스와 리소스 의존 관계 확인에 쓴다.
// 아래 값은 실제 경과 시간 기준이다. CPU/GPU 별도 시간은 Profiler에서 측정한다.
public sealed class FrameSample : MonoBehaviour
{
    [Min(0.5f)] public float duration = 3f;
    public string modeLabel = "SRP";
    double started;
    int startFrame;

    bool sampling;

    [ContextMenu("Sample Frames")]
    void Sample()
    {
        if (!Application.isPlaying) return;
        started = Time.realtimeSinceStartupAsDouble;
        startFrame = Time.frameCount;
        sampling = true;
    }

    void Update()
    {
        if (!sampling) return;
        double elapsed = Time.realtimeSinceStartupAsDouble - started;
        int frames = Time.frameCount - startFrame;
        if (elapsed < duration || frames < 1) return;
        Debug.Log($"{modeLabel} | {frames} frames | {frames / elapsed:F1} fps | {1000 * elapsed / frames:F2} ms/frame", this);
        sampling = false;
    }
}
