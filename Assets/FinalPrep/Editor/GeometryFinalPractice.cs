using UnityEditor;
using UnityEngine;

public static partial class FinalPractice
{
    const string GeometryFinalMenu = Menu + "한 문제 모의고사/";

    [MenuItem(GeometryFinalMenu + "Geometry 관측소 문제 열기", false, 10)]
    static void OpenGeometryProblem() =>
        Create("GeometryExam_Starter", assets => MakeGeometryExam(assets, false));

    [MenuItem(GeometryFinalMenu + "Geometry 관측소 모범 답안 열기", false, 11)]
    static void OpenGeometryAnswer() =>
        Create("GeometryExam_Answer", assets => MakeGeometryExam(assets, true));

    static void MakeGeometryExam(PracticeAssets assets, bool solved)
    {
        var camera = CameraAt(Vector3.zero, 0, 5.1f);
        camera.gameObject.AddComponent<GeometryExamCamera>().Overview();

        var ground = GeometryExamColor(assets, "Ground", new Color(0.14f, 0.17f, 0.23f));
        var floor = Quad("Ground", ground, Vector3.down * 0.035f, new Vector3(10, 7, 1));
        floor.transform.rotation = Quaternion.Euler(90, 0, 0);

        var soil = GeometryExamColor(assets, "Plant Bed", new Color(0.17f, 0.14f, 0.09f));
        var bed = Quad("Plant Bed", soil, new Vector3(2.15f, 0, 0), new Vector3(4.2f, 4.7f, 1));
        bed.transform.rotation = Quaternion.Euler(90, 0, 0);

        bool checkGeometry = SystemInfo.supportsGeometryShaders;
        if (solved && !checkGeometry)
            Debug.LogWarning("현재 그래픽 API는 Geometry Shader를 지원하지 않습니다. 답안 에셋은 생성되며 결과는 지원하는 시험 환경에서 확인하세요.");

        var cube = solved
            ? assets.MakeMaterial("01 Module", "10th Class/Quad Cube", checkGeometry)
            : GeometryExamColor(assets, "01 Input Quad", new Color(0.20f, 0.56f, 0.80f));
        if (solved)
        {
            cube.SetFloat("_Depth", 1f);
            cube.SetColor("_Color", new Color(0.27f, 0.76f, 1f));
            SaveGeometryExamMaterial(cube);
        }

        var module = Quad("01 Observation Module - XY Quad", cube, new Vector3(-3f, 0.5f, -1f), Vector3.one);
        module.transform.rotation = Quaternion.Euler(0, -20, 0);
        var filter = module.GetComponent<MeshFilter>();
        var quadMesh = Object.Instantiate(filter.sharedMesh);
        if (solved)
        {
            // Depth 범위 0~2에서 출력은 입력의 z에서 +2까지 확장된다.
            var bounds = quadMesh.bounds;
            bounds.Encapsulate(bounds.max + Vector3.forward * 2f);
            quadMesh.bounds = bounds;
        }
        assets.SaveMesh(quadMesh, "01 Input Quad");
        filter.sharedMesh = quadMesh;

        var pyramid = solved
            ? assets.MakeMaterial("02 Beacon", "10th Class/Triangle Pyramid", checkGeometry)
            : GeometryExamColor(assets, "02 Input Triangle", new Color(0.92f, 0.45f, 0.20f));
        if (solved)
        {
            pyramid.SetFloat("_Height", 1.75f);
            pyramid.SetColor("_BottomColor", new Color(0.75f, 0.24f, 0.12f));
            pyramid.SetColor("_TopColor", new Color(1f, 0.80f, 0.32f));
            SaveGeometryExamMaterial(pyramid);
        }
        GeometryExamInput(assets, "02 Beacon - Triangle", new Vector3(-1.35f, 0.01f, 1.15f),
            pyramid, ExamProceduralMesh.Shape.Triangle, 2f, 2.2f, 1, 1,
            solved ? new Vector3(0, 3f, 0) : Vector3.zero);

        var grass = solved
            ? assets.MakeMaterial("03 Grass", "10th Class/Grass", checkGeometry)
            : GeometryExamColor(assets, "03 Input Grid", new Color(0.20f, 0.42f, 0.23f));
        if (solved)
        {
            grass.SetFloat("_Height", 0.65f);
            grass.SetFloat("_Width", 0.065f);
            grass.SetFloat("_WindStrength", 0.30f);
            grass.SetFloat("_WindSpeed", 2.5f);
            foreach (string slot in new[] { "_HeightMap", "_RotationMap", "_WindMap" })
            {
                string path = $"Assets/10th Class/{slot}.asset";
                var map = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (!map) throw new System.IO.FileNotFoundException("강의 노이즈 맵을 찾지 못했습니다.", path);
                grass.SetTexture(slot, map);
            }
            SaveGeometryExamMaterial(grass);
        }
        // 최대 옆 변위 = 0.3 + 1.2 * 1.5. 최대 높이 = 1.45 * 3.
        GeometryExamInput(assets, "03 Grass - 16 by 12 Grid", new Vector3(2.15f, 0.015f, 0),
            grass, ExamProceduralMesh.Shape.Grid, 4.2f, 4.7f, 16, 12,
            solved ? new Vector3(2.1f, 4.35f, 2.1f) : Vector3.zero);
    }

    static Material GeometryExamColor(PracticeAssets assets, string name, Color color)
    {
        var material = assets.MakeMaterial(name, "Universal Render Pipeline/Unlit");
        material.SetColor("_BaseColor", color);
        SaveGeometryExamMaterial(material);
        return material;
    }

    static void SaveGeometryExamMaterial(Material material)
    {
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssetIfDirty(material);
    }

    static void GeometryExamInput(PracticeAssets assets, string name, Vector3 position, Material material,
        ExamProceduralMesh.Shape shape, float width, float depth, int xSegments, int zSegments, Vector3 padding)
    {
        var item = new GameObject(name);
        item.transform.position = position;

        var generator = item.AddComponent<ExamProceduralMesh>();
        generator.shape = shape;
        generator.width = width;
        generator.depth = depth;
        generator.xSegments = xSegments;
        generator.zSegments = zSegments;
        Mesh mesh = generator.BuildMesh();
        Object.DestroyImmediate(generator);

        var bounds = mesh.bounds;
        bounds.Expand(2f * padding);
        mesh.bounds = bounds;
        assets.SaveMesh(mesh, name);
        item.GetComponent<MeshFilter>().sharedMesh = mesh;
        item.GetComponent<MeshRenderer>().sharedMaterial = material;
    }
}
