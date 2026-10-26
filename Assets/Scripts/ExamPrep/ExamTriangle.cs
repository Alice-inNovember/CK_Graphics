using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Triangle 독립 예제. 이 파일만 복사해 사용할 수 있다.
/// 빈 GameObject에 추가하고 Material을 지정한 뒤 메뉴 Generate Mesh 실행.
/// 정점은 로컬 공간이며 UV와 노말맵용 tangent를 포함한다.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ExamTriangle : MonoBehaviour
{
    [Min(0.01f)] public float width = 4;
    [Min(0.01f)] public float depth = 4;
    // (1,1)은 한 번 펼치기, (4,4)는 네 번 반복. Texture Wrap Mode=Repeat 필요.
    public Vector2 uvTiling = Vector2.one;
    public Material material;
    private Mesh ownedMesh;

    private void Start() { GenerateMesh(); }

    [ContextMenu("Generate Mesh")]
    public void GenerateMesh()
    {
        Mesh next = BuildMesh();
        GetComponent<MeshFilter>().sharedMesh = next;
        if (material != null) GetComponent<MeshRenderer>().sharedMaterial = material;
        ReleaseMesh();
        ownedMesh = next;
    }

    // Mesh를 직접 반환하므로 시험의 정점/UV/인덱스 코드를 여기서 수정한다.
    public Mesh BuildMesh()
    {
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();
        float w = Mathf.Max(width, 0.01f), d = Mathf.Max(depth, 0.01f);
        // 하나의 인덱스는 위치/법선/UV를 모두 선택한다.
        // 큐브 모서리나 원기둥 뚜껑처럼 법선이 다르면 같은 위치도 따로 추가한다.
        void Add(Vector3 p, Vector3 n, Vector2 tex)
        {
            vertices.Add(p);
            normals.Add(n);
            uv.Add(Vector2.Scale(tex, uvTiling));
        }
        void Tri(int a, int b, int c)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
        }

            // XZ 평면에서 +Y를 향한다. 삼각형의 UV도 세 꼭짓점에 연결한다.
            Add(new Vector3(-w/2, 0, -d/2), Vector3.up, new Vector2(0, 0));
            Add(new Vector3(0, 0, d/2), Vector3.up, new Vector2(0.5f, 1));
            Add(new Vector3(w/2, 0, -d/2), Vector3.up, new Vector2(1, 0));
            Tri(0, 1, 2);
                var mesh = new Mesh { name = "Exam Triangle" };
        // 256×256 분할 격자는 65535정점을 넘으므로 32비트 인덱스가 필요하다.
        mesh.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(vertices); mesh.SetUVs(0, uv);
        mesh.SetNormals(normals); mesh.SetTriangles(triangles, 0);

        // 노말맵의 TBN 계산에 사용할 tangent. UV가 정의된 뒤 계산해야 한다.
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void OnDestroy() { ReleaseMesh(); }
    private void ReleaseMesh()
    {
        // 외부 Material이나 기존 메시 에셋을 지우지 않고 자신이 만든 메시만 정리한다.
        if (ownedMesh == null) return;
        if (Application.isPlaying) Destroy(ownedMesh);
        else DestroyImmediate(ownedMesh);
        ownedMesh = null;
    }
}
