using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class LabSceneEvidence
{
    [Serializable] public class Node {
        public string path;
        public bool active;
        public Vector3 worldPosition;
        public string[] components;
        public string binding;
    }
    [Serializable] public class Evidence {
        public string scene;
        public string editor;
        public int objectCount;
        public Node[] objects;
    }

    public static void Export() {
        var output = Environment.GetEnvironmentVariable("PIGS_SCENE_EVIDENCE");
        if (String.IsNullOrWhiteSpace(output))
            throw new InvalidOperationException("Set an explicit output file for the scene evidence.");
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/FinalScene.unity");
        var all = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).ToArray();
        var result = new Evidence {
            editor = Application.unityVersion, scene = scene.path, objectCount = all.Length,
            objects = all.Take(1800).Select(t => new Node {
                path = FullPath(t), active = t.gameObject.activeInHierarchy,
                worldPosition = t.position,
                components = t.GetComponents<Component>().Select(c => c ? c.GetType().Name : "[missing]").ToArray(),
                binding = SelectedBinding(t)
            }).ToArray()
        };
        File.WriteAllText(output, JsonUtility.ToJson(result, true) + "\n");
        Debug.Log($"PIGS_SCENE_EVIDENCE captured {result.objects.Length}/{result.objectCount} scene objects");
    }
    static string FullPath(Transform t) => t.parent ? FullPath(t.parent) + "/" + t.name : t.name;
    static string SelectedBinding(Transform t) {
        var c = t.GetComponent<Variables>();
        if (c) return $"CAM_DIST={c.CAM_DIST}; CAM={c.CAM?.name}; PLAYER={c.PLAYER?.name}; CAM_ANGLE={c.CAM_ANGLE}";
        var rig = t.GetComponent<CamTarg>();
        if (rig) return $"currentDist={rig.currentDist}; targetDist={rig.targetDist}; lookAhead={rig.lookAhead}; dampening={rig.dampening}";
        var lives = t.GetComponent<UILives>();
        if (lives) return "heart frame counts=" + String.Join(",", Enumerable.Range(0,t.childCount).Select(i => t.GetChild(i).childCount));
        return "";
    }
}
