using UnityEngine;

// 5번. Play 후 Inspector에서 그룹과 로컬 좌표를 바꿔 식과 GPU 값을 대조한다.
public sealed class ThreadProbe : MonoBehaviour
{
    public ComputeShader program;
    public Vector3Int group = new(3, 2, 1);
    public Vector3Int local = new(5, 1, 1);
    static readonly Vector3Int Groups = new(10, 8, 4);
    bool dirty;
    string report;

    void OnEnable() => dirty = true;
    void OnValidate() => dirty = true;

    void Update()
    {
        if (!dirty) return;
        dirty = false;
        if (!program || !SystemInfo.supportsComputeShaders)
        {
            report = "Check ThreadProbe.compute and GPU support.";
            return;
        }
        int kernel = program.FindKernel("Inspect");
        program.GetKernelThreadGroupSizes(kernel, out uint x, out uint y, out uint z);
        var size = new Vector3Int((int)x, (int)y, (int)z);
        var extent = Vector3Int.Scale(Groups, size);
        if (!InRange(group, Groups) || !InRange(local, size))
        {
            report = $"Group range  0 .. {Groups - Vector3Int.one}\nLocal range  0 .. {size - Vector3Int.one}";
            return;
        }

        // Dispatch 좌표는 그룹 시작점 + 로컬 좌표, GroupIndex는 그룹 안에서 x부터 펼친 번호.
        Vector3Int global = Vector3Int.Scale(group, size) + local;
        int index = local.x + size.x * (local.y + size.y * local.z);
        int total = extent.x * extent.y * extent.z;
        using var buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, 1, 4 * sizeof(float));
        program.SetBuffer(kernel, "result", buffer);
        program.SetInts("selectedGroup", group.x, group.y, group.z);
        program.SetInts("selectedLocal", local.x, local.y, local.z);
        program.Dispatch(kernel, Groups.x, Groups.y, Groups.z);
        var data = new Vector4[1];
        buffer.GetData(data);
        var gpu = data[0];
        bool match = gpu.x == global.x && gpu.y == global.y && gpu.z == global.z && gpu.w == index;
        report = $"Dispatch   {Groups}        numthreads   {size}\nGroup   {group}        Local   {local}\n" +
                 $"CPU   {global}     index   {index}\nGPU   ({gpu.x}, {gpu.y}, {gpu.z})     index   {gpu.w}\n" +
                 $"Total   {total:N0}        Max   {extent - Vector3Int.one}        {(match ? "PASS" : "FAIL")}";
        Debug.Log(report, this);
    }

    static bool InRange(Vector3Int value, Vector3Int limit)
    {
        return value.x >= 0 && value.x < limit.x && value.y >= 0 && value.y < limit.y &&
               value.z >= 0 && value.z < limit.z;
    }

    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Clamp(Screen.width / 32, 11, 32) };
        GUI.Label(new Rect(Screen.width * 0.06f, Screen.height * 0.26f, Screen.width * 0.93f, Screen.height * 0.74f), report, style);
    }
}
