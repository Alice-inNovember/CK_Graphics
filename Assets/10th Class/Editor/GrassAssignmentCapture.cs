using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GrassAssignmentCapture
{
    [MenuItem("Tools/10th Class/Capture Assignment 2")]
    public static void Capture()
    {
        const string root = "Assets/10th Class/";
        EditorSceneManager.OpenScene(root + "10th Class.unity");
        var grass = GameObject.Find("Assignment 2 - Wind Grass (GPU)");
        var shader = grass.GetComponent<Renderer>().sharedMaterial.shader;
        if (!SystemInfo.supportsGeometryShaders || ShaderUtil.ShaderHasError(shader))
            throw new System.Exception("Grass geometry shader is unsupported or has compilation errors.");
        var pyramid = GameObject.Find("Assignment 1 - Single Triangle Pyramid");
        var camera = Camera.main;
        var position = camera.transform.position;
        var rotation = camera.transform.rotation;
        var target = camera.targetTexture;
        var active = RenderTexture.active;
        var rt = new RenderTexture(1280, 720, 24);
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        bool pyramidActive = pyramid.activeSelf;
        try
        {
            pyramid.SetActive(false);
            camera.transform.position = grass.transform.position + new Vector3(4, 3, -5);
            camera.transform.LookAt(grass.transform.position + Vector3.up * 0.3f);
            camera.targetTexture = rt;
            camera.Render();
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            System.IO.Directory.CreateDirectory(root + "Submission");
            System.IO.File.WriteAllBytes(root + "Submission/Assignment2-Grass.png", image.EncodeToPNG());
            Debug.Log("Assignment 2 grass rendered successfully: " + shader.name);
        }
        finally
        {
            camera.targetTexture = target;
            RenderTexture.active = active;
            camera.transform.SetPositionAndRotation(position, rotation);
            pyramid.SetActive(pyramidActive);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(rt);
        }
    }
}
