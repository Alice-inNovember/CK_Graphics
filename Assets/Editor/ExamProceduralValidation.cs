using System;
using UnityEditor;
using UnityEngine;

public static class ExamProceduralValidation
{
    [MenuItem("Tools/Exam Prep/Validate procedural meshes")]
    public static void Validate()
    {
        var go = new GameObject("Temporary mesh validation");
        try
        {
            var generator = go.AddComponent<ExamProceduralMesh>();
            generator.xSegments = 3; generator.zSegments = 2; generator.radialSegments = 8;
            // 정해진 입력에 대한 리터럴 개수로 확인한다.
            var vertexCounts = new[] { 3, 4, 12, 12, 38, 24 };
            var indexCounts = new[] { 3, 6, 36, 36, 96, 36 };
            int i = 0;
            foreach (ExamProceduralMesh.Shape shape in Enum.GetValues(typeof(ExamProceduralMesh.Shape)))
            {
                generator.shape = shape;
                Mesh mesh = generator.BuildMesh();
                try
                {
                    Check(mesh, vertexCounts[i], indexCounts[i]);
                    if (shape == ExamProceduralMesh.Shape.Cylinder)
                    {
                        Require(Vector3.Distance(mesh.vertices[0], mesh.vertices[16]) < 0.0001f, "Cylinder seam position");
                        Require(mesh.uv[0] == new Vector2(0,0) && mesh.uv[16] == new Vector2(1,0), "Cylinder seam UV");
                    }
                    if (shape == ExamProceduralMesh.Shape.NoiseTerrain)
                    {
                        Mesh again = generator.BuildMesh();
                        try { Require(mesh.vertices[0] == again.vertices[0], "Noise must repeat"); }
                        finally { UnityEngine.Object.DestroyImmediate(again); }
                    }
                    Debug.Log("EXAM_MESH_PASS " + shape);
                }
                finally { UnityEngine.Object.DestroyImmediate(mesh); }
                i++;
            }
            generator.shape = ExamProceduralMesh.Shape.Grid;
            generator.xSegments = 256; generator.zSegments = 256;
            Mesh large = generator.BuildMesh();
            try
            {
                Check(large, 66049, 393216);
                Require(large.indexFormat == UnityEngine.Rendering.IndexFormat.UInt32, "Large mesh index format");
            }
            finally { UnityEngine.Object.DestroyImmediate(large); }
            // 독립 파일도 실제 컴포넌트로 생성하여 같은 결과 조건을 검사한다.
            var triangle = go.AddComponent<ExamTriangle>();
            var quad = go.AddComponent<ExamQuad>();
            var grid = go.AddComponent<ExamGrid>();
            grid.xSegments = 3; grid.zSegments = 2;
            var terrain = go.AddComponent<ExamNoiseTerrain>();
            terrain.xSegments = 3; terrain.zSegments = 2;
            var cylinder = go.AddComponent<ExamCylinder>();
            cylinder.radialSegments = 8;
            var cube = go.AddComponent<ExamCube>();
            Func<Mesh>[] builders = { triangle.BuildMesh, quad.BuildMesh, grid.BuildMesh,
                terrain.BuildMesh, cylinder.BuildMesh, cube.BuildMesh };
            for (int standalone = 0; standalone < builders.Length; standalone++)
            {
                Mesh mesh = builders[standalone]();
                try
                {
                    Check(mesh, vertexCounts[standalone], indexCounts[standalone]);
                    if (standalone == 4)
                    {
                        Require(Vector3.Distance(mesh.vertices[0], mesh.vertices[16]) < 0.0001f, "Standalone cylinder seam position");
                        Require(mesh.uv[0] == new Vector2(0,0) && mesh.uv[16] == new Vector2(1,0), "Standalone cylinder seam UV");
                    }
                    Debug.Log("EXAM_STANDALONE_PASS " + mesh.name);
                }
                finally { UnityEngine.Object.DestroyImmediate(mesh); }
            }
            var tree = go.AddComponent<ExamLSystemTree>();
            Require(ExamLSystemTree.Expand(0) == "X", "L-System axiom");
            Require(ExamLSystemTree.Expand(1) == "F+[[X]-X]-F[-FX]+X", "L-System first generation");
            tree.iterations = 1; tree.radialSegments = 6;
            Mesh branches = tree.BuildMesh();
            try { Check(branches, 42, 108); }
            finally { UnityEngine.Object.DestroyImmediate(branches); }
            Debug.Log("EXAM_PROCEDURAL_RESULT All 6 shapes, large grid, UV seams and L-System passed");
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
    private static void Check(Mesh mesh, int vertices, int indices)
    {
        Require(mesh.vertexCount == vertices, mesh.name + " vertex count");
        var p = mesh.vertices; var n = mesh.normals; var uv = mesh.uv; var t = mesh.tangents;
        var triangles = mesh.triangles;
        Require(triangles.Length == indices, mesh.name + " index count");
        Require(n.Length == vertices && uv.Length == vertices && t.Length == vertices, mesh.name + " attributes");
        for (int i = 0; i < vertices; i++)
        {
            Require(float.IsFinite(uv[i].x) && float.IsFinite(uv[i].y), "UV finite");
            Require(Mathf.Abs(n[i].magnitude - 1) < 0.001f, "Unit normal");
            Require(Mathf.Abs(new Vector3(t[i].x,t[i].y,t[i].z).magnitude - 1) < 0.001f, "Unit tangent");
            Require(Mathf.Abs(Vector3.Dot(n[i], new Vector3(t[i].x,t[i].y,t[i].z))) < 0.001f, "Normal/tangent orthogonal");
        }
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = triangles[i], b = triangles[i+1], c = triangles[i+2];
            Require(a >= 0 && a < vertices && b >= 0 && b < vertices && c >= 0 && c < vertices, "Index bounds");
            Vector3 face = Vector3.Cross(p[b]-p[a],p[c]-p[a]);
            Require(face.sqrMagnitude > 0.0000000001f, "Nondegenerate face");
            Require(Vector3.Dot(face,n[a]+n[b]+n[c]) > 0, "Winding agrees with normals");
        }
    }
}
