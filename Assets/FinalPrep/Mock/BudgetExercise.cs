using UnityEngine;

// 8번. Inspector의 시간은 문제에서 제시한 가상 측정치. 실측할 때는 Profiler의 같은 프레임 값을 입력한다.
[RequireComponent(typeof(TextureBudget))]
public sealed class BudgetExercise : MonoBehaviour
{
    [Min(1)] public int fps = 60;
    [Min(0)] public float cpuMilliseconds = 21.4f;
    [Min(0)] public float gpuMilliseconds = 9.8f;

    void Start() => Calculate();

    [ContextMenu("Calculate Budget")]
    public void Calculate()
    {
        float budget = 1000f / fps;
        Debug.Log($"예산 {budget:F2} ms | CPU {cpuMilliseconds:F2} ms | GPU {gpuMilliseconds:F2} ms", this);
        if (cpuMilliseconds > budget)
            Debug.Log("CPU 초과. CPU Timeline에서 Main Thread와 Render Thread의 긴 작업을 찾는다.", this);
        if (gpuMilliseconds > budget)
            Debug.Log("GPU 초과. GPU Usage와 Overdraw를 보고 해상도를 낮춰 같은 장면을 비교한다.", this);
        var memory = GetComponent<TextureBudget>();
        long bytes = (long)memory.width * memory.height * 4;
        Debug.Log($"RGBA32 기본 레벨 {bytes:N0} B ({bytes / 1048576.0:F2} MiB)", this);
        memory.Compare();
    }
}
