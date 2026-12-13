using UnityEngine;

// 13강 실습 1. Animator와 SkinnedMeshRenderer가 있는 프리팹을 지정한다.
// 애니메이션과 스키닝 비용이 포함된 기준 장면이다. 먼저 100개로 확인하고 1600개로 늘린다.
// SkinnedMeshRenderer는 일반 MeshRenderer 인스턴싱 경로를 쓰지 않는다.
// 정지 메시만 비교할 때는 InstancingLab을 쓴다. 대규모 애니메이션은 정점 애니메이션 텍스처로 확장할 수 있다.
public sealed class AnimatorArmy : MonoBehaviour
{
    public GameObject prefab;
    [Range(1, 2000)] public int count = 100;
    [Min(0.1f)] public float spacing = 2;
    public AnimatorCullingMode cullingMode = AnimatorCullingMode.CullUpdateTransforms;
    [Tooltip("예시 Base Layer.Idle. 비워 두면 기본 상태를 사용한다.")]
    public string state;
    GameObject group;

    void Start()
    {
        if (!prefab || !prefab.GetComponentInChildren<Animator>() ||
            !prefab.GetComponentInChildren<SkinnedMeshRenderer>())
        {
            Debug.LogError("활성 Animator와 SkinnedMeshRenderer가 있는 프리팹을 연결하세요.", this);
            return;
        }

        group = new GameObject("Animated Grid");
        group.transform.SetParent(transform, false);
        int columns = Mathf.CeilToInt(Mathf.Sqrt(count));
        int rows = Mathf.CeilToInt(count / (float)columns);
        var block = new MaterialPropertyBlock();
        for (int i = 0; i < count; i++)
        {
            GameObject item = Instantiate(prefab, group.transform);
            int column = i % columns;
            int row = i / columns;
            item.transform.localPosition = spacing * new Vector3(column - (columns - 1) * 0.5f, 0, row - (rows - 1) * 0.5f);
            Animator animator = item.GetComponentInChildren<Animator>();
            animator.cullingMode = cullingMode;
            // normalizedTime은 클립 길이에 대한 비율. 0.5는 절반 지점부터 재생한다.
            if (!string.IsNullOrEmpty(state))
                animator.Play(state, 0, Mathf.Repeat(i * 0.618f, 1f));

            // 열 위치에 따라 네 팀으로 나눈다. 셰이더에 _BaseColor가 있어야 색이 보인다.
            int team = 4 * column / columns;
            block.SetColor("_BaseColor", Color.HSVToRGB(team * 0.25f, 0.7f, 1));
            item.GetComponentInChildren<SkinnedMeshRenderer>().SetPropertyBlock(block);
        }
    }

    void OnDestroy()
    {
        if (group) Destroy(group);
    }
}
