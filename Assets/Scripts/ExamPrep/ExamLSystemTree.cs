using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 강의의 X/F 치환과 push/pop을 실제 원통형 가지 메시로 표현한다.
/// 빈 GameObject → 이 컴포넌트 → Material 연결 → Generate Tree.
/// 가지 끝은 열린 원통이며 잎/뚜껑/접합부 봉합은 생략한 학습용 모델이다.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ExamLSystemTree : MonoBehaviour
{
    [Range(0, 5)] public int iterations = 3;
    [Range(1, 80)] public float angle = 25;
    [Min(0.01f)] public float branchLength = 0.5f;
    [Min(0.001f)] public float branchRadius = 0.04f;
    [Range(3, 16)] public int radialSegments = 6;
    public Vector2 uvTiling = Vector2.one;
    public Material material;
    private Mesh ownedMesh;

    // 분기에서 위치·회전·UV용 누적 길이를 함께 복원한다.
    private struct Turtle
    {
        public Vector3 position;
        public Quaternion rotation;
        public float distance;
    }

    public static string Expand(int generations)
    {
        string current = "X";
        for (int generation = 0; generation < Mathf.Clamp(generations, 0, 5); generation++)
        {
            var next = new StringBuilder();
            // 이전 세대 전체를 읽은 뒤 새 세대로 교체. 같은 세대에서 재치환하지 않는다.
            foreach (char symbol in current)
            {
                if (symbol == 'X') next.Append("F+[[X]-X]-F[-FX]+X");
                else if (symbol == 'F') next.Append("FF");
                else next.Append(symbol);
            }
            current = next.ToString();
        }
        return current;
    }

    private void Start() { GenerateTree(); }
    [ContextMenu("Generate Tree")]
    public void GenerateTree()
    {
        Mesh next = BuildMesh();
        GetComponent<MeshFilter>().sharedMesh = next;
        if (material != null) GetComponent<MeshRenderer>().sharedMaterial = material;
        ReleaseMesh(); ownedMesh = next;
    }

    public Mesh BuildMesh()
    {
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var indices = new List<int>();
        var stack = new Stack<Turtle>();
        var turtle = new Turtle { rotation = Quaternion.identity };
        float length = Mathf.Max(branchLength, 0.01f);
        float radius = Mathf.Max(branchRadius, 0.001f);
        int n = Mathf.Clamp(radialSegments, 3, 16);
        foreach (char symbol in Expand(iterations))
        {
            if (symbol == 'F')
            {
                Vector3 end = turtle.position + turtle.rotation * Vector3.up * length;
                int start = vertices.Count;
                // 원주 U와 길이 V. U=0/1 seam을 위해 마지막 정점쌍 중복.
                for (int i = 0; i <= n; i++)
                {
                    float u = (float)i/n, theta = u * 2 * Mathf.PI;
                    Vector3 normal = turtle.rotation * new Vector3(Mathf.Cos(theta), 0, Mathf.Sin(theta));
                    vertices.Add(turtle.position + normal * radius);
                    vertices.Add(end + normal * radius);
                    normals.Add(normal); normals.Add(normal);
                    // V는 로컬 길이 1당 텍스처 한 번. 긴 가지에서도 무늬 밀도 유지.
                    uv.Add(Vector2.Scale(new Vector2(u, turtle.distance), uvTiling));
                    uv.Add(Vector2.Scale(new Vector2(u, turtle.distance + length), uvTiling));
                }
                for (int i = 0; i < n; i++)
                {
                    int a = start + i*2;
                    indices.Add(a); indices.Add(a+1); indices.Add(a+2);
                    indices.Add(a+2); indices.Add(a+1); indices.Add(a+3);
                }
                turtle.position = end;
                turtle.distance += length;
            }
            // XY 평면의 나무. Z축 회전 부호를 바꾸면 좌우 형태가 뒤집힌다.
            else if (symbol == '+') turtle.rotation *= Quaternion.AngleAxis(-angle, Vector3.forward);
            else if (symbol == '-') turtle.rotation *= Quaternion.AngleAxis(angle, Vector3.forward);
            else if (symbol == '[') stack.Push(turtle);
            else if (symbol == ']') turtle = stack.Pop();
            // X는 생성 규칙의 기호이며 그리기 명령이 아니다.
        }
        var mesh = new Mesh { name = "Exam L-System Tree" };
        mesh.indexFormat = vertices.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uv);
        mesh.SetTriangles(indices, 0);
        // iteration=0은 X만 있으므로 가지가 없는 정상적인 빈 메시다.
        if (vertices.Count > 0) mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        return mesh;
    }
    private void OnDestroy() { ReleaseMesh(); }
    private void ReleaseMesh()
    {
        if (ownedMesh == null) return;
        if (Application.isPlaying) Destroy(ownedMesh);
        else DestroyImmediate(ownedMesh);
        ownedMesh = null;
    }
}
