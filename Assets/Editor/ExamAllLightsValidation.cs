using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// 광원을 하나씩 켠 결과와 동시에 켠 결과를 실제 렌더링하여 비교한다.
public static class ExamAllLightsValidation
{
    [MenuItem("Tools/Exam Prep/Validate Unity light accumulation")]
    public static void Validate()
    {
        var scene = EditorSceneManager.NewPreviewScene();
        var oldQuality = QualitySettings.renderPipeline;
        var oldDefault = GraphicsSettings.defaultRenderPipeline;
        var previousRT = RenderTexture.active;
        Material material = null;
        RenderTexture target = null;
        Texture2D pixels = null;
        try
        {
            GameObject Create(string name)
            {
                var go = new GameObject(name);
                SceneManager.MoveGameObjectToScene(go, scene);
                return go;
            }
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            SceneManager.MoveGameObjectToScene(sphere, scene);
            material = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shader/ExamPrep/05_AllUnityLights.shader"));
            material.SetFloat("_AmbientStrength", 0);
            material.SetFloat("_SpecularStrength", 0);
            material.SetFloat("_NormalStrength", 0);
            sphere.GetComponent<Renderer>().sharedMaterial = material;
            var camera = Create("Validation Camera").AddComponent<Camera>();
            camera.scene = scene;
            camera.transform.position = new Vector3(0, 0, -3);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.allowHDR = true;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            target = new RenderTexture(128, 128, 24, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            target.Create();
            camera.targetTexture = target;
            pixels = new Texture2D(128, 128, TextureFormat.RGBAFloat, false, true);
            Light MakeLight(string name, LightType type, Color color, Vector3 position)
            {
                var light = Create(name).AddComponent<Light>();
                light.type = type;
                light.color = color;
                light.intensity = 1;
                light.range = 10;
                light.spotAngle = 65;
                light.innerSpotAngle = 45;
                light.shadows = LightShadows.None;
                light.transform.position = position;
                light.transform.LookAt(Vector3.zero);
                return light;
            }
            var lights = new[] {
                MakeLight("Red Directional", LightType.Directional, Color.red, new Vector3(0, 0, -3)),
                MakeLight("Green Point", LightType.Point, Color.green, new Vector3(-1, 0, -2)),
                MakeLight("Blue Spot", LightType.Spot, Color.blue, new Vector3(1, 0, -2)),
                MakeLight("Extra Directional", LightType.Directional, Color.white * 0.25f, new Vector3(0, 1, -3))
            };
            Vector3 Render(int mask)
            {
                for (int i = 0; i < lights.Length; i++) lights[i].enabled = (mask & (1 << i)) != 0;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, 128, 128), 0, 0);
                pixels.Apply();
                Vector3 sum = Vector3.zero;
                // 배경 대신 구 중심 영역을 측정한다.
                for (int y = 48; y < 80; y++)
                    for (int x = 48; x < 80; x++)
                    {
                        Color c = pixels.GetPixel(x, y);
                        sum += new Vector3(c.r, c.g, c.b);
                    }
                return sum / 1024;
            }
            Directory.CreateDirectory("Library/ExamLightsValidation");
            string report = "";
            foreach (string shaderPath in new[] {
                "Assets/Shader/ExamPrep/01_Phong.shader",
                "Assets/Shader/ExamPrep/02_TextureBlend.shader",
                "Assets/Shader/ExamPrep/03_NormalMap.shader",
                "Assets/Shader/ExamPrep/04_LitVariants.shader",
                "Assets/Shader/ExamPrep/05_AllUnityLights.shader",
                "Assets/Shader/SimplePhongShader.shader",
                "Assets/Shader/SimplePhongTextureShader.shader" })
            {
                material.shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
                material.SetFloat("_AmbientStrength", 0);
                material.SetFloat("_SpecularStrength", 0);
                if (material.HasProperty("_NormalStrength")) material.SetFloat("_NormalStrength", 0);
                if (material.HasProperty("_LightMode")) material.SetFloat("_LightMode", 0);
                foreach (string assetName in new[] { "Mobile", "PC" })
                {
                    report += $"Shader={material.shader.name}\n";
                    var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/" + assetName + "_RPAsset.asset");
                    if (pipeline == null) throw new Exception("Missing validation pipeline: " + assetName);
                    QualitySettings.renderPipeline = pipeline;
                    GraphicsSettings.defaultRenderPipeline = pipeline;
                    Render(0); // 파이프라인 초기화.
                    Vector3 baseline = Render(0);
                    if (baseline.magnitude > 0.001f) throw new Exception("Nonzero no-light baseline: " + baseline);
                    Vector3 sum = Vector3.zero;
                    for (int i = 0; i < lights.Length; i++)
                    {
                        Vector3 single = Render(1 << i);
                        if (single.magnitude < 0.005f) throw new Exception(assetName + " light did not illuminate: " + lights[i].name + " " + single);
                        sum += single;
                        report += $"{assetName} {lights[i].name}: {single.ToString("F5")}\n";
                    }
                    Vector3 combined = Render(15);
                    float relativeError = (combined - sum).magnitude / Mathf.Max(sum.magnitude, 0.001f);
                    if (relativeError > 0.02f) throw new Exception($"{assetName} accumulation error {relativeError}: {combined} vs {sum}");
                    // 범위 밖 Point와 반대 방향 Spot은 표면을 비추지 않아야 한다.
                    float oldRange = lights[1].range;
                    lights[1].range = 0.1f;
                    if (Render(2).magnitude > 0.001f) throw new Exception("Point range attenuation failed");
                    lights[1].range = oldRange;
                    Quaternion oldRotation = lights[2].transform.rotation;
                    lights[2].transform.forward = lights[2].transform.position.normalized;
                    if (Render(4).magnitude > 0.001f) throw new Exception("Spot cone attenuation failed");
                    lights[2].transform.rotation = oldRotation;
                    Render(15);
                    File.WriteAllBytes("Library/ExamLightsValidation/" + material.shader.name.Replace("/", "_") + "_" + assetName + ".png", pixels.EncodeToPNG());
                    report += $"{assetName} combined={combined.ToString("F5")} sum={sum.ToString("F5")} relativeError={relativeError:F6}\n";
                }
            }
            File.WriteAllText("Library/ExamLightsValidation/result.txt", report);
            Debug.Log("EXAM_LIGHT_RENDER_PASS\n" + report);
            ExamShaderValidation.Validate();
        }
        finally
        {
            QualitySettings.renderPipeline = oldQuality;
            GraphicsSettings.defaultRenderPipeline = oldDefault;
            RenderTexture.active = previousRT;
            if (material != null) UnityEngine.Object.DestroyImmediate(material);
            if (pixels != null) UnityEngine.Object.DestroyImmediate(pixels);
            if (target != null) { target.Release(); UnityEngine.Object.DestroyImmediate(target); }
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }
}
