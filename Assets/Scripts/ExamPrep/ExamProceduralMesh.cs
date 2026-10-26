using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 빈 GameObject에 추가 → Material 연결 → 컴포넌트 메뉴 Generate Mesh.
/// 한 파일 안에서 정점/UV/삼각형 생성 과정을 볼 수 있는 시험용 예제다.
/// 생성 위치는 로컬 공간이며, 오브젝트 Transform으로 월드에 배치한다.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ExamProceduralMesh : MonoBehaviour
{
    public enum Shape { Triangle, Quad, Grid, NoiseTerrain, Cylinder, Cube }
    public Shape shape = Shape.Grid;
    [Min(0.01f)] public float width = 4;
    [Min(0.01f)] public float depth = 4;
    [Min(0.01f)] public float height = 3;
    [Min(0.01f)] public float radius = 1;
    [Range(1, 256)] public int xSegments = 8;
    [Range(1, 256)] public int zSegments = 8;
    [Range(3, 256)] public int radialSegments = 24;
    [Min(0)] public float frequency = 0.2f;
    public float heightScale = 2;
    public Vector2 noiseOffset;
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

    // 검사 코드도 같은 공개 진입점을 사용한다. 반환 Mesh의 수명은 호출자가 관리한다.
    public Mesh BuildMesh()
    {
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var normals = new List<Vector3>();
        var triangles = new List<int>();
        float w = Mathf.Max(width, 0.01f), d = Mathf.Max(depth, 0.01f);
        float h = Mathf.Max(height, 0.01f), r = Mathf.Max(radius, 0.01f);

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
        // a→b→c→d의 두 삼각형. cross(b-a,c-a)가 바깥쪽 법선이 되도록 배치.
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 e, Vector3 normal)
        {
            int start = vertices.Count;
            Add(a, normal, new Vector2(0, 0));
            Add(b, normal, new Vector2(1, 0));
            Add(c, normal, new Vector2(1, 1));
            Add(e, normal, new Vector2(0, 1));
            Tri(start, start + 1, start + 2);
            Tri(start, start + 2, start + 3);
        }

        if (shape == Shape.Triangle)
        {
            // XZ 평면에서 +Y를 향한다. 삼각형의 UV도 세 꼭짓점에 연결한다.
            Add(new Vector3(-w/2, 0, -d/2), Vector3.up, new Vector2(0, 0));
            Add(new Vector3(0, 0, d/2), Vector3.up, new Vector2(0.5f, 1));
            Add(new Vector3(w/2, 0, -d/2), Vector3.up, new Vector2(1, 0));
            Tri(0, 1, 2);
        }
        else if (shape == Shape.Quad || shape == Shape.Grid || shape == Shape.NoiseTerrain)
        {
            int nx = shape == Shape.Quad ? 1 : Mathf.Clamp(xSegments, 1, 256);
            int nz = shape == Shape.Quad ? 1 : Mathf.Clamp(zSegments, 1, 256);
            // 분할 n개를 만들려면 정점 n+1개가 필요하다. 정점 수=(nx+1)*(nz+1).
            for (int z = 0; z <= nz; z++)
            for (int x = 0; x <= nx; x++)
            {
                float u = (float)x / nx, v = (float)z / nz;
                float px = (u - 0.5f) * w, pz = (v - 0.5f) * d;
                float py = 0;
                // [변형] 이 높이 함수만 바꾸면 파도·계단·다른 노이즈 지형이 된다.
                // 로컬 XZ를 샘플링하므로 분할 수를 바꿔도 같은 위치의 높이는 같다.
                if (shape == Shape.NoiseTerrain)
                    py = Mathf.PerlinNoise((px + noiseOffset.x) * Mathf.Max(frequency, 0),
                        (pz + noiseOffset.y) * Mathf.Max(frequency, 0)) * heightScale;
                Add(new Vector3(px, py, pz), Vector3.up, new Vector2(u, v));
            }
            // 같은 행의 오른쪽은 +1, 다음 행은 +(nx+1).
            for (int z = 0; z < nz; z++)
            for (int x = 0; x < nx; x++)
            {
                int a = z * (nx + 1) + x, b = a + 1;
                int c = a + nx + 1, e = c + 1;
                Tri(a, c, b); Tri(b, c, e); // +Y를 향하는 순서.
            }
        }
        else if (shape == Shape.Cylinder)
        {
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
        }
        else if (shape == Shape.Cube)
        {
            float x = w/2, y = h/2, z = d/2;
            // 면마다 4정점: 총 24정점/12삼각형. 각 면이 텍스처 전체를 사용한다.
            Face(new Vector3(-x,-y,z), new Vector3(x,-y,z), new Vector3(x,y,z), new Vector3(-x,y,z), Vector3.forward);
            Face(new Vector3(x,-y,-z), new Vector3(-x,-y,-z), new Vector3(-x,y,-z), new Vector3(x,y,-z), Vector3.back);
            Face(new Vector3(x,-y,z), new Vector3(x,-y,-z), new Vector3(x,y,-z), new Vector3(x,y,z), Vector3.right);
            Face(new Vector3(-x,-y,-z), new Vector3(-x,-y,z), new Vector3(-x,y,z), new Vector3(-x,y,-z), Vector3.left);
            Face(new Vector3(-x,y,z), new Vector3(x,y,z), new Vector3(x,y,-z), new Vector3(-x,y,-z), Vector3.up);
            Face(new Vector3(-x,-y,-z), new Vector3(x,-y,-z), new Vector3(x,-y,z), new Vector3(-x,-y,z), Vector3.down);
        }
        var mesh = new Mesh { name = "Exam " + shape };
        // 256×256 분할 격자는 65535정점을 넘으므로 32비트 인덱스가 필요하다.
        mesh.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(vertices); mesh.SetUVs(0, uv);
        mesh.SetNormals(normals); mesh.SetTriangles(triangles, 0);
        if (shape == Shape.NoiseTerrain) mesh.RecalculateNormals();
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
