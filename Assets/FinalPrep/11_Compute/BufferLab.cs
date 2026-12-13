using UnityEngine;

// 빈 오브젝트에 추가하고 Numbers.compute 연결 후 Play. count=4, multiplier=1이면
// Console에 [0, 1, 2, 3] → [1, 2, 3, 4]. count=7로 여러 그룹과 경계 검사를 확인한다.
public sealed class BufferLab : MonoBehaviour
{
    public ComputeShader program;
    [Range(1, 256)] public int count = 4;
    public int multiplier = 1;

    void Start()
    {
        if (!program || !SystemInfo.supportsComputeShaders)
        {
            Debug.LogError("Numbers.compute 연결과 Compute 지원 여부를 확인하세요.", this);
            return;
        }

        // stride는 HLSL int 하나와 같은 4바이트. using은 함수가 끝날 때 GPU 버퍼도 해제한다.
        using var buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, count, sizeof(int));
        var result = new int[count];
        program.SetInt("count", count);
        program.SetInt("multiplier", multiplier);
        foreach (string name in new[] { "Fill", "Increment" })
        {
            int kernel = program.FindKernel(name);
            program.SetBuffer(kernel, "values", buffer);
            // 두 커널 모두 그룹당 4개 처리. 그룹을 X축에 일렬로 배치한다.
            program.Dispatch(kernel, (count + 3) / 4, 1, 1);
            // GetData는 CPU가 GPU를 기다린다. 실습에서는 중간값을 보려고 한 번씩 읽는다.
            buffer.GetData(result);
            Debug.Log($"{name} [{string.Join(", ", result)}]", this);
        }
    }
}
