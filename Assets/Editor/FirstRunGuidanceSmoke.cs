using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// Run via -executeMethod FirstRunGuidanceSmoke.Run without -quit.
public static class FirstRunGuidanceSmoke
{
    const string Pending = "FirstRunGuidanceSmoke.Pending";
    static Keyboard keyboard;
    static IEnumerator<(Func<bool> ready, string description)> steps;
    static double deadline;

    public static void Run()
    {
        var scene = Array.Find(EditorBuildSettings.scenes, entry => entry.enabled);
        if (scene == null || scene.path != "Assets/Scenes/FinalScene.unity")
        {
            throw new InvalidOperationException("FinalScene must be the game's build entry point.");
        }

        EditorSceneManager.OpenScene(scene.path);
        SessionState.SetBool(Pending, true);
        if (!Application.isBatchMode && Environment.GetEnvironmentVariable("PIGS_GUIDANCE_CAPTURE") != null)
        {
            EditorApplication.ExecuteMenuItem("Window/General/Game");
        }
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void ResumeAfterReload()
    {
        if (!SessionState.GetBool(Pending, false))
        {
            return;
        }
        EditorApplication.playModeStateChanged += Begin;
    }

    static void Begin(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode)
        {
            return;
        }

        SessionState.EraseBool(Pending);
        EditorApplication.playModeStateChanged -= Begin;
        keyboard = InputSystem.AddDevice<Keyboard>();
        steps = CheckGuidance().GetEnumerator();
        EditorApplication.update += Advance;
    }

    static void Advance()
    {
        try
        {
            if (deadline != 0 && !steps.Current.ready())
            {
                if (EditorApplication.timeSinceStartup > deadline)
                {
                    throw new TimeoutException(steps.Current.description);
                }
                return;
            }
            if (deadline != 0)
            {
                Debug.Log("PIGS_GUIDANCE PASS " + steps.Current.description);
            }
            if (steps.MoveNext())
            {
                deadline = EditorApplication.timeSinceStartup + 20;
                return;
            }
            Finish(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            Finish(1);
        }
    }

    static void Finish(int code)
    {
        EditorApplication.update -= Advance;
        InputSystem.RemoveDevice(keyboard);
        Debug.Log("PIGS_GUIDANCE " + (code == 0 ? "PASSED" : "FAILED"));
        EditorApplication.Exit(code);
    }

    static IEnumerable<(Func<bool>, string)> CheckGuidance()
    {
        var hud = UnityEngine.Object.FindFirstObjectByType<ControlUI>().transform;
        var session = UnityEngine.Object.FindFirstObjectByType<Variables>();
        yield return (() => hud.Find("First Run Cue") != null, "runtime HUD created");
        var cue = hud.Find("First Run Cue").gameObject;
        var controls = hud.Find("ControlsMenu").gameObject;
        var title = hud.Find("TitleScreenAnim").gameObject;
        var next = cue.transform.Find("Next Action").GetComponent<Text>();
        Require(title.activeSelf && !cue.activeSelf && !controls.activeSelf, "Title should open without overlapping help.");
        yield return (() => cue.activeSelf && next.text.Contains("WASD"), "movement cue appears after the title");
        Require(cue.transform.Find("Objective").GetComponent<Text>().text.Contains("Cross the forest"), "Objective is missing.");
        Require(!next.raycastTarget && !cue.GetComponent<Image>().raycastTarget, "Cue must leave gameplay input available.");

        var capture = Environment.GetEnvironmentVariable("PIGS_GUIDANCE_CAPTURE");
        if (!string.IsNullOrEmpty(capture))
        {
            float captureTime = Time.time + 0.7f;
            yield return (() => Time.time >= captureTime, "opening camera settles");
            var previousWrite = File.GetLastWriteTimeUtc(capture);
            ScreenCapture.CaptureScreenshot(capture);
            yield return (() => File.GetLastWriteTimeUtc(capture) > previousWrite, "rendered opening cue captured");
        }

        Press(Key.H);
        yield return (() => controls.activeSelf && !cue.activeSelf, "hold H opens only the controls menu");
        Press();
        yield return (() => cue.activeSelf && !controls.activeSelf, "release H restores the cue");

        var player = session.PLAYER;
        var movement = player.GetComponent<newMovement>();
        var spawn = player.position;
        Press(Key.D);
        yield return (() => player.position.x > spawn.x + 0.1f && next.text.Contains("pick it up"), "movement advances to pig pickup");
        Press(Key.Space);
        var missedGrab = Time.fixedTime + 0.1f;
        yield return (() => Time.fixedTime > missedGrab, "out-of-range Space processed");
        Require(next.text.Contains("pick it up"), "An unsuccessful grab advanced the cue.");

        Press();
        var released = Time.fixedTime + 0.1f;
        yield return (() => Time.fixedTime > released, "Space released before pickup");

        // Stage the short interactions near their objects. Input and collisions still use the scene's normal paths.
        var pig = session.pigs.GetChild(0);
        player.position = pig.position + Vector3.left * (session.PL_PIG_GRAB_DIST * 0.7f);
        movement.finalVelocity = Vector3.zero;
        Press(Key.Space);
        yield return (() => pig.parent == player && next.text.Contains("toss your pig"), "successful Space pickup shows the toss cue");
        Press();
        released = Time.fixedTime + 0.1f;
        yield return (() => Time.fixedTime > released, "Space released before toss");
        Press(Key.Space);
        yield return (() => pig.parent != player && next.text.Contains("pick it up"), "Space toss returns to pickup while pads are empty");
        Press();
        yield return (() => pig.parent == session.pigs, "tossed pig lands");

        var catapult = session.catapults.GetChild(0).GetComponent<launcher>();
        pig.GetComponent<pigController>().claimScale(catapult.rScale);
        yield return (() => next.text.Contains("before climbing on"), "a weighted pad prompts carrying a pig");
        var secondPig = session.pigs.GetChild(0);
        player.position = secondPig.position + Vector3.left * (session.PL_PIG_GRAB_DIST * 0.7f);
        Press(Key.Space);
        yield return (() => secondPig.parent == player && next.text.Contains("press E"), "carrying a pig to the lowered pad prompts E");
        player.position = Vector3.ProjectOnPlane(catapult.rScale.transform.position, Vector3.up);
        Press(Key.E);
        yield return (() => player.parent == catapult.rScale.transform && next.text.Contains("opposite pad"), "E boards the pad and shows launch guidance");

        // Arrange the counterweight directly to exercise the actual catapult launch independent of aim.
        Press();
        var counterweight = session.pigs.GetChild(0);
        counterweight.GetComponent<pigController>().claimScale(catapult.lScale);
        yield return (() => catapult.launching == player.gameObject && !cue.activeSelf, "first actual player launch dismisses the cue");
    }

    static void Press(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

    static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }
}
