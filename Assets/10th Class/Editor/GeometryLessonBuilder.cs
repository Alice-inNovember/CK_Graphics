using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GeometryLessonBuilder
{
    const string Root = "Assets/10th Class/";

    [MenuItem("Tools/10th Class/Rebuild Lesson Scene")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cubeMaterial = Material("Cube", "10th Class/Quad Cube");
        var grassMaterial = Material("Grass", "10th Class/Grass");
        string[] maps = { "_HeightMap", "_RotationMap", "_WindMap" };
        for (int k = 0; k < maps.Length; k++)
        {
            var texture = new Texture2D(128, 128, TextureFormat.RGBA32, false, true);
            texture.name = maps[k]; texture.wrapMode = TextureWrapMode.Repeat;
            for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.14f + k * 37.1f, y * 0.14f + k * 19.3f);
                texture.SetPixel(x, y, new Color(n, n, n, 1));
            }
            texture.Apply();
            AssetDatabase.CreateAsset(texture, Root + maps[k] + ".asset");
            grassMaterial.SetTexture(maps[k], texture);
        }
        var cube = GameObject.CreatePrimitive(PrimitiveType.Quad);
        cube.name = "Assignment 1 - Quad to Cube (GPU)";
        cube.transform.position = new Vector3(-2.6f, 1, 0);
        cube.transform.rotation = Quaternion.Euler(0, -25, 0);
        Object.DestroyImmediate(cube.GetComponent<Collider>());
        // Retain the Quad topology, expanding only its CPU culling bounds.
        var quad = Object.Instantiate(cube.GetComponent<MeshFilter>().sharedMesh);
        quad.name = "Quad Input - 2 Triangles";
        quad.bounds = new Bounds(new Vector3(0, 0, 0.5f), new Vector3(1, 1, 1));
        AssetDatabase.CreateAsset(quad, Root + "QuadInput.asset");
        cube.GetComponent<MeshFilter>().sharedMesh = quad;
        cube.GetComponent<Renderer>().sharedMaterial = cubeMaterial;

        const int cells = 48;
        var vertices = new Vector3[(cells + 1) * (cells + 1)];
        var uv = new Vector2[vertices.Length];
        var indices = new int[cells * cells * 6];
        for (int z = 0; z <= cells; z++)
        for (int x = 0; x <= cells; x++)
        {
            int i = z * (cells + 1) + x;
            uv[i] = new Vector2((float)x / cells, (float)z / cells);
            vertices[i] = new Vector3((uv[i].x - 0.5f) * 4, 0, (uv[i].y - 0.5f) * 4);
        }
        int t = 0;
        for (int z = 0; z < cells; z++)
        for (int x = 0; x < cells; x++)
        {
            int a = z * (cells + 1) + x, b = a + 1, c = a + cells + 1, d = c + 1;
            indices[t++] = a; indices[t++] = c; indices[t++] = b;
            indices[t++] = b; indices[t++] = c; indices[t++] = d;
        }
        var mesh = new Mesh { name = "Grass Input Grid", vertices = vertices, uv = uv, triangles = indices };
        mesh.RecalculateNormals();
        mesh.bounds = new Bounds(new Vector3(0, 2, 0), new Vector3(9, 8, 9));
        AssetDatabase.CreateAsset(mesh, Root + "GrassInput.asset");
        var grass = new GameObject("Assignment 2 - Wind Grass (GPU)", typeof(MeshFilter), typeof(MeshRenderer));
        grass.transform.position = new Vector3(1.7f, 0, 0);
        grass.GetComponent<MeshFilter>().sharedMesh = mesh;
        grass.GetComponent<Renderer>().sharedMaterial = grassMaterial;
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camera.tag = "MainCamera";
        camera.transform.position = new Vector3(7, 6, -10);
        camera.transform.LookAt(new Vector3(0, 0.6f, 0));
        var cam = camera.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.045f, 0.065f, 0.1f);
        cam.fieldOfView = 42;
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene, Root + "10th Class.unity");
        foreach (var shader in new[] {cubeMaterial.shader, grassMaterial.shader})
            if (UnityEditor.ShaderUtil.ShaderHasError(shader))
                throw new System.Exception("Shader compilation failed: " + shader.name);
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var shot = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); shot.Apply();
        System.IO.File.WriteAllBytes("Logs/10th-Class-preview.png", shot.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
        Object.DestroyImmediate(rt); Object.DestroyImmediate(shot);
        Debug.Log("10th Class built. Geometry shader support: " + SystemInfo.supportsGeometryShaders);
    }

    static Material Material(string name, string shader)
    {
        var material = new Material(Shader.Find(shader)) { name = name };
        AssetDatabase.CreateAsset(material, Root + name + ".mat");
        return material;
    }
}
