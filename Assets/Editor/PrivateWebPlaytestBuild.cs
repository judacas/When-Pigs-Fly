#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class PrivateWebPlaytestBuild
{
    public static void Run()
    {
        if (!Application.isBatchMode)
            throw new InvalidOperationException("Run this preview build in batch mode from an isolated checkout.");
        var output = Environment.GetEnvironmentVariable("WPF_WEB_OUTPUT");
        if (string.IsNullOrWhiteSpace(output) || !Path.IsPathFullyQualified(output) ||
            Directory.Exists(output) || File.Exists(output))
            throw new InvalidOperationException("Set WPF_WEB_OUTPUT to an absolute new directory.");
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            throw new InvalidOperationException("This Unity Editor does not have Web Build Support.");

        // HDRP assets remain intact in native branches. Convert project-owned materials only.
        GraphicsSettings.defaultRenderPipeline = null;
        int oldQuality = QualitySettings.GetQualityLevel();
        for (int i = 0; i < QualitySettings.names.Length; ++i)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = null;
        }
        QualitySettings.SetQualityLevel(oldQuality, false);
        var fallback = Shader.Find("Standard");
        if (fallback == null)
            throw new InvalidOperationException("Built-in Standard shader is unavailable.");

        int converted = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            var assetPath = AssetDatabase.GUIDToAssetPath(guid);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null || mat.shader == null || !mat.shader.name.StartsWith("HDRP/", StringComparison.Ordinal))
                continue;
            var texture = mat.HasProperty("_BaseColorMap") ? mat.GetTexture("_BaseColorMap") : null;
            var tint = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
            var scale = mat.HasProperty("_BaseColorMap") ? mat.GetTextureScale("_BaseColorMap") : Vector2.one;
            var offset = mat.HasProperty("_BaseColorMap") ? mat.GetTextureOffset("_BaseColorMap") : Vector2.zero;
            mat.shader = fallback;
            mat.mainTexture = texture;
            mat.color = tint;
            mat.mainTextureScale = scale;
            mat.mainTextureOffset = offset;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.2f);
            EditorUtility.SetDirty(mat);
            ++converted;
        }
        AssetDatabase.SaveAssets();
        PlayerSettings.WebGL.template = "PROJECT:MobilePlaytest";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        var scenes = Array.ConvertAll(
            Array.FindAll(EditorBuildSettings.scenes, scene => scene.enabled), scene => scene.path);
        if (scenes.Length == 0) throw new InvalidOperationException("No enabled browser scenes.");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            target = BuildTarget.WebGL, scenes = scenes, locationPathName = output,
            options = BuildOptions.StrictMode
        });
        Debug.Log($"[WPF_WEB] result={report.summary.result} bytes={report.summary.totalSize} convertedHDRPMaterials={converted}");
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Web build failed: {report.summary.result}");
    }
}
#endif
