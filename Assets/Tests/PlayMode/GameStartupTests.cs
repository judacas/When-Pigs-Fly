using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

public class GameStartupTests
{
    private const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;

    [UnityTest]
    public IEnumerator GameSceneStartsAndSupportsHelpAndRestart()
    {
        SceneManager.sceneLoaded += InitializeGamePhysics;
        try
        {
            yield return SceneManager.LoadSceneAsync("FinalScene");
        }
        finally
        {
            SceneManager.sceneLoaded -= InitializeGamePhysics;
        }
        yield return null;

        GameObject player = GameObject.Find("Player");
        Assert.That(player, Is.Not.Null);
        Assert.That(Camera.main, Is.Not.Null);
        Assert.That(GameObject.Find("UIController"), Is.Not.Null);

        // A named test assembly cannot reference the legacy Assembly-CSharp.
        MonoBehaviour settings = FindSettings();
        var level = (Transform)settings.GetType().GetField("currentController").GetValue(settings);
        Assert.That(level, Is.Not.Null);
        Assert.That(level.gameObject.activeInHierarchy, Is.True);
        Assert.That(player.transform.IsChildOf(level), Is.True);
        Assert.That(level.Find("Pigs"), Is.Not.Null);
        Assert.That(level.Find("Catapults"), Is.Not.Null);

        CheckHelpBindings(settings);
        CheckRestart(settings);
    }

    private static void CheckHelpBindings(MonoBehaviour settings)
    {
        var help = (InputAction)settings.GetType()
            .GetField("help", InstancePrivate).GetValue(settings);
        Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
        var updateMode = InputSystem.settings.updateMode;
        try
        {
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            foreach (Key key in new[] { Key.H, Key.F1 })
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                InputSystem.Update();
                Assert.That(help.ReadValue<float>(), Is.EqualTo(1), key.ToString());
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                Assert.That(help.ReadValue<float>(), Is.Zero, key.ToString());
            }
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.updateMode = updateMode;
        }
    }

    private static void CheckRestart(MonoBehaviour settings)
    {
        var settingsType = settings.GetType();
        var player = (Transform)settingsType.GetField("PLAYER").GetValue(settings);
        Component movement = player.GetComponent("newMovement");
        var velocity = movement.GetType().GetField("finalVelocity");
        velocity.SetValue(movement, new Vector3(2, 0, 3));

        int level = (int)settingsType.GetField("currentLvl").GetValue(settings);
        int lives = (int)settingsType.GetField("lives").GetValue(settings);
        ExpectLifecycle("life_lost", level, lives - 1);
        settingsType.GetMethod("Restart", InstancePrivate).Invoke(settings, null);
        Assert.That((Vector3)velocity.GetValue(movement), Is.EqualTo(Vector3.zero));

        int startLevel = (int)settingsType.GetField("START_ON_LVL").GetValue(settings);
        ExpectLifecycle("level_loaded", startLevel, lives - 1);
        ExpectLifecycle("run_reset", startLevel, 3);
        settingsType.GetMethod("FullRestart", InstancePrivate).Invoke(settings, null);
    }

    private static void InitializeGamePhysics(Scene scene, LoadSceneMode mode)
    {
        // The test runner loads the game scene after the player-start callback.
        // Run that initialization for the real game objects before their first frame.
        var physics = FindSettings().GetType().Assembly.GetType("Physics");
        physics.GetMethod("initialize", BindingFlags.Static | BindingFlags.NonPublic)
            .Invoke(null, null);
    }

    private static MonoBehaviour FindSettings()
    {
        return Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)
            .Single(component => component && component.GetType().Name == "Variables");
    }

    private static void ExpectLifecycle(string eventName, int level, int lives)
    {
        LogAssert.Expect(LogType.Log,
            $@"[WPF] {{""version"":1,""eventName"":""{eventName}"",""level"":{level},""lives"":{lives}}}");
    }
}
