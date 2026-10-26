using System;
using System.IO;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;

// 메뉴와 batchmode에서 동일한 검사를 실행한다. 기존 씬/재질은 수정하지 않는다.
public static class ExamShaderValidation
{
    [MenuItem("Tools/Exam Prep/Validate shaders")]
    public static void Validate()
    {
        int errors = 0;
        int checkedCount = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Shader", new[] { "Assets/Shader/ExamPrep" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader == null) throw new Exception("Shader import failed: " + path);
            // 현재 그래픽 API에서 실제 패스를 요청하여 지연 컴파일 오류도 확인한다.
            var material = new Material(shader);
            bool pass = material.SetPass(0);
            UnityEngine.Object.DestroyImmediate(material);
            if (!pass || !shader.isSupported)
            {
                Debug.LogError("EXAM_SHADER_UNSUPPORTED " + path);
                errors++;
            }
            foreach (var message in ShaderUtil.GetShaderMessages(shader))
            {
                if (message.severity != ShaderCompilerMessageSeverity.Error) continue;
                Debug.LogError($"EXAM_SHADER_ERROR {path}:{message.line} {message.message}");
                errors++;
            }
            checkedCount++;
            Debug.Log("EXAM_SHADER_CHECKED " + shader.name);
        }
        if (checkedCount != 5) throw new Exception("Expected 5 exam shaders, found " + checkedCount);
        string result = $"Checked {checkedCount} shaders; errors={errors}; API={SystemInfo.graphicsDeviceType}";
        Directory.CreateDirectory("Library");
        File.WriteAllText("Library/ExamShaderValidation.txt", result);
        Debug.Log("EXAM_SHADER_RESULT " + result);
        if (errors != 0) throw new Exception(result);
    }
}
