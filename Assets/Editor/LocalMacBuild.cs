using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class LocalMacBuild
{
    public static void Build()
    {
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var output = Environment.GetEnvironmentVariable("PIGS_MAC_OUTPUT");
        if (scenes.Length == 0 || String.IsNullOrEmpty(output)) throw new Exception("Missing build scene or explicit output path.");
        Debug.Log("PIGS_LOCAL_BUILD starts: " + String.Join(", ", scenes));
        var result = BuildPipeline.BuildPlayer(scenes, output, BuildTarget.StandaloneOSX, BuildOptions.None);
        Debug.Log("PIGS_LOCAL_BUILD result: " + result.summary.result + " size=" + result.summary.totalSize);
        if (result.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
