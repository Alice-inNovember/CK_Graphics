using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PyramidAssignmentBuilder
{
    public static void Build()
    {
        const string root = "Assets/10th Class/";
        var scene = EditorSceneManager.OpenScene(root + "10th Class.unity");
        var old = GameObject.Find("Assignment 1 - Quad to Cube (GPU)");
        if (old != null) Object.DestroyImmediate(old);
        var previous = GameObject.Find("Assignment 1 - Single Triangle Pyramid");
        if (previous != null) Object.DestroyImmediate(previous);
        var mesh = new Mesh
        {
            name = "Single Triangle Input",
            vertices = new[] { new Vector3(-1, 0, -0.65f), new Vector3(0, 0, 1.08f), new Vector3(1, 0, -0.65f) },
            triangles = new[] { 0, 1, 2 },
            bounds = new Bounds(new Vector3(0, 0.75f, 0), new Vector3(2.2f, 2, 2.2f))
        };
        AssetDatabase.CreateAsset(mesh, root + "TriangleInput.asset");
        var material = new Material(Shader.Find("10th Class/Triangle Pyramid"));
        AssetDatabase.CreateAsset(material, root + "Pyramid.mat");
        var pyramid = new GameObject("Assignment 1 - Single Triangle Pyramid", typeof(MeshFilter), typeof(MeshRenderer));
        pyramid.transform.position = new Vector3(-2.6f, 0, 0);
        pyramid.GetComponent<MeshFilter>().sharedMesh = mesh;
        pyramid.GetComponent<Renderer>().sharedMaterial = material;
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        if (ShaderUtil.ShaderHasError(material.shader)) throw new System.Exception("Pyramid shader compilation failed");
        var camera = Camera.main;
        var position = camera.transform.position;
        var rotation = camera.transform.rotation;
        camera.transform.position = pyramid.transform.position + new Vector3(3, 2.3f, -4);
        camera.transform.LookAt(pyramid.transform.position + Vector3.up * 0.65f);
        var grass = GameObject.Find("Assignment 2 - Wind Grass (GPU)");
        grass.SetActive(false);
        var rt = new RenderTexture(1280, 720, 24);
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        image.Apply();
        System.IO.Directory.CreateDirectory(root + "Submission");
        System.IO.File.WriteAllBytes(root + "Submission/Assignment1-Pyramid.png", image.EncodeToPNG());
        System.IO.File.Copy(root + "Shaders/TrianglePyramid.shader", root + "Submission/TrianglePyramid.shader.txt", true);
        camera.targetTexture = null;
        RenderTexture.active = null;
        camera.transform.SetPositionAndRotation(position, rotation);
        grass.SetActive(true);
        Object.DestroyImmediate(image);
        Object.DestroyImmediate(rt);
        Debug.Log("Pyramid assignment verified: input triangles=" + mesh.triangles.Length / 3 + "; GS supported=" + SystemInfo.supportsGeometryShaders);
    }
}
