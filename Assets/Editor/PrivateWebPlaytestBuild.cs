#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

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
        var unlit = Shader.Find("Unlit/Color");
        if (fallback == null || unlit == null)
            throw new InvalidOperationException("Built-in playtest shaders are unavailable.");

        int converted = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
        {
            var assetPath = AssetDatabase.GUIDToAssetPath(guid);
            var source = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (source == null || source.shader == null)
                continue;
            if (AssetDatabase.GetAssetPath(source.shader) == "Assets/Simple Toon Shader/Cirlce Shader.shadergraph")
            {
                // The HDRP-only pulse graph otherwise displays Unity's pink error material.
                var marker = Shader.Find("Legacy Shaders/Transparent/Diffuse");
                if (marker == null) throw new InvalidOperationException("Missing transparent marker shader.");
                var tint = source.GetColor("Color_4fd44b23355e42d694be9ee0b81a7de7");
                ReplaceMaterial(source, marker, null, tint, Vector2.one, Vector2.zero);
            }
            else if (source.shader.name.StartsWith("HDRP/", StringComparison.Ordinal))
            {
                bool isUnlit = source.shader.name == "HDRP/Unlit";
                string map = isUnlit ? "_UnlitColorMap" : "_BaseColorMap";
                string color = isUnlit ? "_UnlitColor" : "_BaseColor";
                var texture = source.HasProperty(map) ? source.GetTexture(map) : null;
                var tint = source.HasProperty(color) ? source.GetColor(color) : Color.white;
                var scale = source.HasProperty(map) ? source.GetTextureScale(map) : Vector2.one;
                var offset = source.HasProperty(map) ? source.GetTextureOffset(map) : Vector2.zero;
                ReplaceMaterial(source, isUnlit && texture == null ? unlit : fallback,
                    texture, tint, scale, offset);
            }
            else
            {
                continue;
            }
            ++converted;
        }

        int textures = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Texture2D" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer) || importer.textureShape != TextureImporterShape.Texture2D)
                continue;
            // Explicit RGBA8 keeps the recovered ground and sprite alpha usable on
            // browsers with different compressed-texture extensions.
            var settings = importer.GetPlatformTextureSettings("WebGL");
            settings.overridden = true;
            settings.format = TextureImporterFormat.RGBA32;
            settings.textureCompression = TextureImporterCompression.Uncompressed;
            settings.crunchedCompression = false;
            importer.SetPlatformTextureSettings(settings);
            importer.SaveAndReimport();
            ++textures;
        }
        AssetDatabase.SaveAssets();

        PlayerSettings.WebGL.template = "PROJECT:MobilePlaytest";
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        var scenes = Array.ConvertAll(
            Array.FindAll(EditorBuildSettings.scenes, scene => scene.enabled), scene => scene.path);
        if (scenes.Length == 0) throw new InvalidOperationException("No enabled browser scenes.");
        foreach (var path in scenes)
        {
            var scene = EditorSceneManager.OpenScene(path);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.60f, 0.63f, 0.68f);
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var scaler in root.GetComponentsInChildren<CanvasScaler>(true))
                {
                    // The ControlsMenu is 1920x1080 and the native canvas uses constant pixels.
                    // Scale that layout down with the Web canvas so the HUD and help fit.
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1920, 1080);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                }
                foreach (var light in root.GetComponentsInChildren<Light>(true))
                {
                    // The source directional light is in HDRP lux, not Built-in intensity.
                    if (light.type == LightType.Directional && light.intensity > 8f)
                        light.intensity /= 100000f;
                }
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            target = BuildTarget.WebGL, scenes = scenes, locationPathName = output,
            options = BuildOptions.StrictMode
        });
        Debug.Log($"[WPF_WEB] result={report.summary.result} bytes={report.summary.totalSize} convertedMaterials={converted} rgbaTextures={textures}");
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Web build failed: {report.summary.result}");
    }

    private static void ReplaceMaterial(Material source, Shader shader, Texture texture, Color color,
        Vector2 scale, Vector2 offset)
    {
        var replacement = new Material(shader) { name = source.name, color = color };
        if (replacement.HasProperty("_MainTex"))
        {
            replacement.mainTexture = texture;
            replacement.mainTextureScale = scale;
            replacement.mainTextureOffset = offset;
        }
        if (replacement.HasProperty("_Glossiness"))
        {
            replacement.SetFloat("_Glossiness", source.HasProperty("_Smoothness") ? source.GetFloat("_Smoothness") : 0.2f);
            if (source.HasProperty("_Metallic"))
                replacement.SetFloat("_Metallic", source.GetFloat("_Metallic"));
            if (source.HasProperty("_NormalMap") && source.GetTexture("_NormalMap") != null)
            {
                replacement.SetTexture("_BumpMap", source.GetTexture("_NormalMap"));
                replacement.SetFloat("_BumpScale", source.HasProperty("_NormalScale") ? source.GetFloat("_NormalScale") : 1f);
                replacement.EnableKeyword("_NORMALMAP");
            }
        }
        EditorUtility.CopySerialized(replacement, source);
        UnityEngine.Object.DestroyImmediate(replacement);
        EditorUtility.SetDirty(source);
    }

}
#endif
