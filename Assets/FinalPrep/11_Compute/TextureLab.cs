using UnityEngine;
using UnityEngine.Experimental.Rendering;

// Quad마다 이 컴포넌트와 흰 URP/Unlit 머티리얼을 붙이고 Patterns.compute를 넣는다.
// 가로, 세로, 체커를 나란히 두려면 Quad를 두 번 복제하고 Pattern만 바꾼다.
// 실행 중 Inspector에서 값 변경 가능. 일반 패턴은 바뀔 때만, 파동은 매 프레임 계산한다.
[RequireComponent(typeof(MeshRenderer))]
public sealed class TextureLab : MonoBehaviour
{
    public enum Pattern { Horizontal, Vertical, Checker, Rings }
    public ComputeShader program;
    public Pattern pattern = Pattern.Checker;
    [Range(8, 2048)] public int width = 512;
    [Range(8, 2048)] public int height = 512;
    [Range(1, 128)] public int cells = 8;
    public bool matchScreenGray = true;

    static readonly string[] Kernels = { "KernelFunction_A", "KernelFunction_B", "KernelFunction_C", "Rings" };
    RenderTexture output;
    MeshRenderer screen;
    MaterialPropertyBlock original;
    bool dirty;

    void OnEnable()
    {
        screen = GetComponent<MeshRenderer>();
        original = new MaterialPropertyBlock();
        screen.GetPropertyBlock(original);
        dirty = true;
    }

    void OnValidate() => dirty = true;

    void Update()
    {
        if (!dirty && pattern != Pattern.Rings) return;
        if (!SystemInfo.supportsComputeShaders || !program || !screen.sharedMaterial ||
            !screen.sharedMaterial.HasProperty("_BaseMap"))
        {
            Debug.LogError("Compute 지원 여부, Patterns.compute와 URP/Unlit 재질을 확인하세요.", this);
            enabled = false;
            return;
        }

        if (!output || output.width != width || output.height != height)
        {
            ReleaseOutput();
            // 선형 16비트 부동소수점으로 어두운 그라데이션의 계단 현상을 줄인다.
            output = new RenderTexture(width, height, 0, GraphicsFormat.R16G16B16A16_SFloat)
            {
                enableRandomWrite = true, // GPU 쓰기를 허용한 뒤 Create
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            if (!output.Create())
            {
                Debug.LogError("RenderTexture 생성 실패. GPU의 쓰기 지원 포맷을 확인하세요.", this);
                enabled = false;
                return;
            }
            var properties = new MaterialPropertyBlock();
            screen.GetPropertyBlock(properties);
            properties.SetTexture("_BaseMap", output);
            screen.SetPropertyBlock(properties);
        }

        // 같은 compute 에셋을 여러 Quad가 공유하므로 실행 직전에 상수와 자원을 다시 지정한다.
        int kernel = program.FindKernel(Kernels[(int)pattern]);
        program.GetKernelThreadGroupSizes(kernel, out uint tx, out uint ty, out _);
        program.SetTexture(kernel, "textureBuffer", output);
        program.SetInt("cells", cells);
        program.SetInt("convertSRGB", matchScreenGray && QualitySettings.activeColorSpace == ColorSpace.Linear ? 1 : 0);
        program.SetFloat("seconds", Time.time);
        int gx = Mathf.CeilToInt(width / (float)tx);
        int gy = Mathf.CeilToInt(height / (float)ty);
        program.Dispatch(kernel, gx, gy, 1);
        dirty = false;
    }

    void OnDisable()
    {
        if (screen) screen.SetPropertyBlock(original.isEmpty ? null : original);
        ReleaseOutput();
    }

    void ReleaseOutput()
    {
        if (!output) return;
        output.Release();
        Destroy(output);
        output = null;
    }
}
