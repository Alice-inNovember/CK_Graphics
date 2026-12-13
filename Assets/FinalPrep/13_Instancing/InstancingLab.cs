using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// 13강. 빈 오브젝트에 추가. 단일 서브메시의 정지 Mesh와 Assets/12의 두 셰이더로 만든 재질을 연결한다.
// Batcher = Custom/Obj_UnLit, Instanced = Custom/Obj_UnLit_Instanced. Game 창에서 1,2,3 또는 Inspector.
// 동일한 카메라에서 전체 격자가 보이게 한 뒤 Stats와 Frame Debugger의 해당 패스를 비교한다.
public sealed class InstancingLab : MonoBehaviour
{
    public enum Mode { SRPBatcher = 1, GPUInstancing, InstancingOff }
    public Mesh mesh;
    public Material batcher;
    public Material instanced;
    [Range(1, 10000)] public int count = 1600;
    [Min(0.01f)] public float spacing = 2;
    public Mode mode = Mode.GPUInstancing;

    MeshRenderer[] objects;
    Material instancingOn;
    Material instancingOff;
    Mode applied;

    void Start()
    {
        if (!mesh || !batcher || !instanced || mesh.subMeshCount != 1)
        {
            Debug.LogError("서브메시 1개인 Mesh와 두 재질을 연결하세요.", this);
            enabled = false;
            return;
        }
        // 재질 복제는 모드당 한 번. renderer.material을 개체마다 읽으면 개별 복사본이 생긴다.
        instancingOn = new Material(instanced) { enableInstancing = true };
        instancingOff = new Material(instanced) { enableInstancing = false };

        int columns = Mathf.CeilToInt(Mathf.Sqrt(count));
        int rows = Mathf.CeilToInt(count / (float)columns);
        objects = new MeshRenderer[count];
        for (int i = 0; i < count; i++)
        {
            var item = new GameObject($"Instance {i}");
            item.transform.SetParent(transform, false);
            float x = i % columns - (columns - 1) * 0.5f;
            float z = i / columns - (rows - 1) * 0.5f;
            item.transform.localPosition = new Vector3(x, 0, z) * spacing;
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            objects[i] = renderer;
        }
        ApplyMode();
    }

    void Update()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard keys = Keyboard.current;
        if (keys != null)
        {
            if (keys.digit1Key.wasPressedThisFrame) mode = Mode.SRPBatcher;
            if (keys.digit2Key.wasPressedThisFrame) mode = Mode.GPUInstancing;
            if (keys.digit3Key.wasPressedThisFrame) mode = Mode.InstancingOff;
        }
#endif
        if (applied != mode) ApplyMode();
    }

    void ApplyMode()
    {
        // Draw Call은 그리기 명령, SetPass는 패스 상태 설정이다. SRP는 상태 준비 비용을 줄인다.
        // 인스턴싱은 같은 메시와 재질의 행렬과 색을 묶어 그린다. 패스와 배치 크기에 따라 여러 번 나뉜다.
        var properties = new MaterialPropertyBlock();
        for (int i = 0; i < objects.Length; i++)
        {
            MeshRenderer item = objects[i];
            if (mode == Mode.SRPBatcher)
            {
                item.sharedMaterial = batcher;
                item.SetPropertyBlock(null); // 이전 MPB를 제거해야 SRP Batcher 호환 가능
                continue;
            }
            // 2와 3의 색은 같다. 인스턴싱 여부만 바꿔서 원인을 분리한다.
            item.sharedMaterial = mode == Mode.GPUInstancing ? instancingOn : instancingOff;
            properties.SetColor("_BaseColor", Color.HSVToRGB((i % 17) / 17f, 0.8f, 1));
            item.SetPropertyBlock(properties); // 값이 복사되므로 한 블록을 재사용한다.
        }
        applied = mode;
    }

    void OnDestroy()
    {
        if (objects != null)
            foreach (MeshRenderer item in objects)
                if (item) Destroy(item.gameObject);
        if (instancingOn) Destroy(instancingOn);
        if (instancingOff) Destroy(instancingOff);
    }
}
