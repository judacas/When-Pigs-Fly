using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneIntegrityTests
{
    private const string ScenePath = "Assets/Scenes/FinalScene.unity";

    [Test]
    public void GameSceneHasRequiredStartupObjects()
    {
        Assert.That(EditorBuildSettings.scenes.Any(scene => scene.enabled && scene.path == ScenePath));
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool openedForTest = !scene.isLoaded;
        if (openedForTest)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

        try
        {
            Transform[] objects = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            foreach (string name in new[] { "Player", "UIController", "Predictors" })
            {
                Transform item = objects.SingleOrDefault(candidate => candidate.name == name);
                Assert.That(item, Is.Not.Null, name);
                Assert.That(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(item.gameObject),
                    Is.Zero, name);
            }
            Assert.That(objects.Any(item => item.CompareTag("MainCamera") && item.GetComponent<Camera>()),
                "Bind the game camera to the MainCamera tag.");
        }
        finally
        {
            if (openedForTest)
                EditorSceneManager.CloseScene(scene, true);
        }
    }
}
