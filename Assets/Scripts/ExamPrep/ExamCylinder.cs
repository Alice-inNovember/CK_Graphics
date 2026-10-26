using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Cylinder 독립 예제. 이 파일만 복사해 사용할 수 있다.
/// 빈 GameObject에 추가하고 Material을 지정한 뒤 메뉴 Generate Mesh 실행.
/// 정점은 로컬 공간이며 UV와 노말맵용 tangent를 포함한다.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ExamCylinder : MonoBehaviour
{
    [Min(0.01f)] public float height = 3;
    [Min(0.01f)] public float radius = 1;
    [Range(3, 256)] public int radialSegments = 24;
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
        float h = Mathf.Max(height, 0.01f);
        float r = Mathf.Max(radius, 0.01f);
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

            int n = Mathf.Clamp(radialSegments, 3, 256);
            // 시작과 끝은 위치가 같지만 U=0/1이 달라야 하므로 n+1쌍을 생성.
            for (int i = 0; i <= n; i++)
            {
                float u = (float)i / n;
                float angle = u * Mathf.PI * 2;
                Vector3 normal = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Add(normal * r + Vector3.down * h/2, normal, new Vector2(u, 0));
                Add(normal * r + Vector3.up * h/2, normal, new Vector2(u, 1));
            }
            // 정점은 n+1쌍이지만 연결할 구간은 n개. i<=n이면 배열 범위를 넘는다.
            for (int i = 0; i < n; i++)
            {
                int a = i * 2;
                Tri(a, a + 1, a + 2); Tri(a + 2, a + 1, a + 3);
            }
            for (int cap = 0; cap < 2; cap++)
            {
                bool top = cap == 1;
                Vector3 normal = top ? Vector3.up : Vector3.down;
                float y = top ? h/2 : -h/2;
                int center = vertices.Count;
                Add(new Vector3(0, y, 0), normal, new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= n; i++)
                {
                    float angle = (float)i / n * Mathf.PI * 2;
                    float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                    // 원판을 UV의 0~1 정사각형 안에 배치한다.
                    Add(new Vector3(r*c, y, r*s), normal, new Vector2(c, s)*0.5f + Vector2.one*0.5f);
                }
                for (int i = 0; i < n; i++)
                {
                    int a = center + 1 + i;
                    if (top) Tri(center, a + 1, a);
                    else Tri(center, a, a + 1);
                }
            }
                var mesh = new Mesh { name = "Exam Cylinder" };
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
