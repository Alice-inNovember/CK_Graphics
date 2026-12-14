using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// 완성 씬에서 시작할 때도 재질, 실습용 셰이더와 Compute 커널은 회차별로 복제한다.
// 같은 C# 형식을 두 번 선언할 수 없으므로 컴포넌트 스크립트는 공통으로 사용한다.
public static partial class FinalPractice
{
    const string Menu = "Tools/기말고사/";
    const string Root = "Assets/FinalPrep/";
    const string Output = "Assets/ExamPractice";

    [MenuItem(Menu + "심화 20문제와 60분 시험 열기", false, 1)]
    static void OpenExam()
    {
        string path = Path.GetFullPath(Root + "Training/Practice.html");
        if (File.Exists(path))
            Application.OpenURL(new Uri(path).AbsoluteUri);
        else
            Debug.LogError($"연습 파일을 찾지 못했습니다. {path}");
    }

    [MenuItem(Menu + "09강/노말맵과 환경 반사")]
    static void Reflection() => Create("04_TBN");

    [MenuItem(Menu + "09강/스텐실과 알파 혼합")]
    static void Stencil() => Create("03_StencilAlpha");

    [MenuItem(Menu + "09강/벽 뒤 실루엣")]
    static void Depth() => Create("Depth", MakeDepth);

    [MenuItem(Menu + "10강/Quad 정육면체")]
    static void Cube() => Create("01_QuadCube");

    [MenuItem(Menu + "10강/삼각뿔")]
    static void Pyramid() => Create("Pyramid", MakePyramid);

    [MenuItem(Menu + "10강/풀밭")]
    static void Grass() => Create("Grass", MakeGrass);

    [MenuItem(Menu + "11강/체커보드와 그라데이션")]
    static void Patterns() => Create("02_Checker");

    [MenuItem(Menu + "11강/스레드 좌표")]
    static void Threads() => Create("05_ThreadID");

    [MenuItem(Menu + "11강/정수 버퍼")]
    static void Buffer() => Create("Buffer", MakeBuffer);

    [MenuItem(Menu + "12강/이웃과 행동 벡터")]
    static void Neighbors() => Create("06_Neighbors");

    [MenuItem(Menu + "12강/군집 추적과 회피")]
    static void Flock() => Create("06B_SeekAvoid");

    [MenuItem(Menu + "13강/기사 1600명 인스턴싱")]
    static void Army() => Create("07_Instancing");

    [MenuItem(Menu + "14강/채널과 메모리")]
    static void Budget() => Create("08_Budget");

    [MenuItem(Menu + "14강/오버드로")]
    static void Overdraw() => Create("Overdraw", MakeOverdraw);

    static void Create(string topic, Action<PracticeAssets> build = null)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
        {
            Debug.LogWarning("Play를 정지하고 컴파일이 끝난 뒤 실습을 생성하세요.");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (!AssetDatabase.IsValidFolder(Output))
            AssetDatabase.CreateFolder("Assets", "ExamPractice");

        string folder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder(Output, topic));
        if (string.IsNullOrEmpty(folder)) throw new IOException("실습 폴더 생성 실패");
        string destination = $"{folder}/{topic}.unity";
        var previous = SceneManager.GetActiveScene();
        Scene work = default;
        bool saved = false;
        try
        {
            var assets = new PracticeAssets(folder);
            if (build == null)
            {
                string source = $"{Root}Mock/Scenes/{topic}.unity";
                if (!AssetDatabase.CopyAsset(source, destination))
                    throw new IOException($"실습 원본을 확인하세요. {source}");
                work = EditorSceneManager.OpenScene(destination, OpenSceneMode.Additive);
                assets.Localize(work);
            }
            else
            {
                work = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(work);
                build(assets);
            }

            EditorSceneManager.MarkSceneDirty(work);
            if (!EditorSceneManager.SaveScene(work, destination))
                throw new IOException($"실습 씬 저장 실패. {destination}");
            saved = true;
        }
        finally
        {
            if (work.IsValid() && work.isLoaded) EditorSceneManager.CloseScene(work, true);
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            // 이번 호출에서 생성한 고유 폴더만 정리한다.
            if (!saved && folder.StartsWith(Output + "/", StringComparison.Ordinal))
                AssetDatabase.DeleteAsset(folder);
        }

        EditorSceneManager.OpenScene(destination, OpenSceneMode.Single);
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(destination));
        Debug.Log($"실습 생성 완료. {destination}  |  Play로 확인하세요.");
    }

    sealed class PracticeAssets
    {
        readonly string folder;
        readonly Dictionary<Object, Object> copies = new();

        public PracticeAssets(string path) => folder = path;

        // 참조가 같았던 개체는 사본에서도 한 재질 또는 커널을 공유한다.
        public void Localize(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                        materials[i] = CopyMaterial(materials[i]);
                    renderer.sharedMaterials = materials;
                }
                foreach (var lab in root.GetComponentsInChildren<InstancingLab>(true))
                {
                    lab.batcher = CopyMaterial(lab.batcher);
                    lab.instanced = CopyMaterial(lab.instanced);
                }
                foreach (var lab in root.GetComponentsInChildren<TextureLab>(true))
                    lab.program = CopyProgram(lab.program);
                foreach (var probe in root.GetComponentsInChildren<ThreadProbe>(true))
                    probe.program = CopyProgram(probe.program);
            }
        }

        Shader LocalShader(Shader source, bool checkCompilation = true)
        {
            if (!source) throw new InvalidOperationException("셰이더를 찾지 못했습니다.");
            string path = AssetDatabase.GetAssetPath(source);
            if (!path.StartsWith("Assets/", StringComparison.Ordinal)) return source;
            if (copies.TryGetValue(source, out var cached)) return (Shader)cached;

            string destination = folder + "/" + Path.GetFileName(path);
            string code = File.ReadAllText(path);
            string declaration = $"Shader \"{source.name}\"";
            if (!code.Contains(declaration)) throw new InvalidDataException(path);
            string name = $"Practice/{Path.GetFileName(folder)}/{source.name}";
            File.WriteAllText(destination, code.Replace(declaration, $"Shader \"{name}\""));
            AssetDatabase.ImportAsset(destination, ImportAssetOptions.ForceSynchronousImport);
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(destination);
            if (!shader || (checkCompilation && ShaderUtil.ShaderHasError(shader)))
                throw new InvalidOperationException($"실습 셰이더 컴파일 실패. {path}");
            copies.Add(source, shader);
            return shader;
        }

        Material CopyMaterial(Material source)
        {
            if (!source) throw new InvalidDataException("원본 재질이 비어 있습니다.");
            if (copies.TryGetValue(source, out var cached)) return (Material)cached;
            var material = new Material(source) { name = source.name, shader = LocalShader(source.shader) };
            material.renderQueue = source.rawRenderQueue;
            AssetDatabase.CreateAsset(material, $"{folder}/{source.name}.mat");
            copies.Add(source, material);
            return material;
        }

        public Material MakeMaterial(string name, string shaderName, bool checkCompilation = true)
        {
            var material = new Material(LocalShader(Shader.Find(shaderName), checkCompilation)) { name = name };
            AssetDatabase.CreateAsset(material, $"{folder}/{name}.mat");
            return material;
        }

        public void SaveMesh(Mesh mesh, string name)
        {
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, $"{folder}/{name}.asset");
        }

        public ComputeShader CopyProgram(ComputeShader source)
        {
            if (!source) throw new InvalidDataException("Compute Shader가 연결되지 않았습니다.");
            if (copies.TryGetValue(source, out var cached)) return (ComputeShader)cached;
            string original = AssetDatabase.GetAssetPath(source);
            string path = folder + "/" + Path.GetFileName(original);
            if (!AssetDatabase.CopyAsset(original, path)) throw new IOException(original);
            var program = AssetDatabase.LoadAssetAtPath<ComputeShader>(path);
            if (!program) throw new InvalidDataException(path);
            copies.Add(source, program);
            return program;
        }
    }

    static Camera CameraAt(Vector3 position, float pitch, float size)
    {
        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.SetPositionAndRotation(position, Quaternion.Euler(pitch, 0, 0));
        camera.orthographic = true;
        camera.orthographicSize = size;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.04f, 0.07f, 0.12f);
        camera.allowHDR = false;
        return camera;
    }

    static GameObject Quad(string name, Material material, Vector3 position, Vector3 scale)
    {
        var item = GameObject.CreatePrimitive(PrimitiveType.Quad);
        item.name = name;
        item.transform.position = position;
        item.transform.localScale = scale;
        item.GetComponent<MeshRenderer>().sharedMaterial = material;
        Object.DestroyImmediate(item.GetComponent<Collider>());
        return item;
    }

    static void MakeDepth(PracticeAssets assets)
    {
        CameraAt(Vector3.back * 5, 0, 1.5f);
        var wall = assets.MakeMaterial("Wall", "Universal Render Pipeline/Unlit");
        wall.SetColor("_BaseColor", new Color(0.15f, 0.35f, 0.8f));
        var behind = assets.MakeMaterial("Silhouette", "FinalPrep/09/DepthBlend");
        behind.SetColor("_Color", new Color(1, 0.35f, 0.12f, 1));
        behind.SetInt("_Test", (int)CompareFunction.Greater);
        foreach (var material in new[] { wall, behind })
        {
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
        }
        Quad("Wall", wall, new Vector3(-0.45f, 0, -1), new Vector3(1, 1.6f, 1));
        Quad("Behind", behind, Vector3.zero, new Vector3(2, 1, 1));
    }

    static void MakePyramid(PracticeAssets assets)
    {
        CameraAt(new Vector3(0, 2, -5), 15, 2.5f);
        var item = new GameObject("Triangle");
        var triangle = item.AddComponent<ExamTriangle>();
        triangle.material = assets.MakeMaterial("Pyramid", "10th Class/Triangle Pyramid");
        item.AddComponent<GeometryBounds>().padding = Vector3.one * 3;
    }

    static void MakeGrass(PracticeAssets assets)
    {
        CameraAt(new Vector3(0, 3, -6), 24, 3);
        var item = new GameObject("Grass Grid");
        var grid = item.AddComponent<ExamGrid>();
        grid.width = 5;
        grid.depth = 4;
        grid.xSegments = 48;
        grid.zSegments = 48;
        grid.material = assets.MakeMaterial("Grass", "10th Class/Grass");
        string[] slots = { "_HeightMap", "_RotationMap", "_WindMap" };
        foreach (string slot in slots)
        {
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/10th Class/{slot}.asset");
            if (map) grid.material.SetTexture(slot, map);
        }
        EditorUtility.SetDirty(grid.material);
        AssetDatabase.SaveAssetIfDirty(grid.material);
        item.AddComponent<GeometryBounds>().padding = new Vector3(2.2f, 4.5f, 2.2f);
    }

    static void MakeBuffer(PracticeAssets assets)
    {
        CameraAt(Vector3.back * 5, 0, 2);
        var lab = new GameObject("Buffer Results - Console").AddComponent<BufferLab>();
        lab.program = assets.CopyProgram(AssetDatabase.LoadAssetAtPath<ComputeShader>(Root + "11_Compute/Numbers.compute"));
    }

    static void MakeOverdraw(PracticeAssets assets)
    {
        CameraAt(Vector3.back * 5, 0, 1.6f).backgroundColor = Color.black;
        var material = assets.MakeMaterial("Overdraw", "FinalPrep/14/Overdraw");
        for (int i = 0; i < 4; i++)
            Quad($"Layer {i + 1}", material, new Vector3((i - 1.5f) * 0.55f, 0, i * 0.1f), Vector3.one * 2);
    }
}
