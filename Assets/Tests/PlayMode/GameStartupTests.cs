using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class GameStartupTests
{
    [UnityTest]
    public IEnumerator GameSceneStartsWithPlayerCameraAndActiveLevel()
    {
        yield return SceneManager.LoadSceneAsync("FinalScene");
        yield return null;

        GameObject player = GameObject.Find("Player");
        Assert.That(player, Is.Not.Null);
        Assert.That(Camera.main, Is.Not.Null);
        Assert.That(GameObject.Find("UIController"), Is.Not.Null);

        // A named test assembly cannot reference the legacy Assembly-CSharp.
        MonoBehaviour settings = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .Single(component => component && component.GetType().Name == "Variables");
        var level = (Transform)settings.GetType().GetField("currentController").GetValue(settings);
        Assert.That(level, Is.Not.Null);
        Assert.That(level.gameObject.activeInHierarchy, Is.True);
        Assert.That(player.transform.IsChildOf(level), Is.True);
        Assert.That(level.Find("Pigs"), Is.Not.Null);
        Assert.That(level.Find("Catapults"), Is.Not.Null);
    }
}
