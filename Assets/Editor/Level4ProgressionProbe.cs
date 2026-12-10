using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class Level4ProgressionProbe
{
    const string Pending = "pigs.level4-probe";
    static Keyboard keyboard;
    static IEnumerator<(Func<bool> Ready, string Name)> steps;
    static double deadline;

    public static void Begin()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/FinalScene.unity");
        SessionState.SetBool(Pending, true);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Resume()
    {
        if (!SessionState.GetBool(Pending, false)) return;
        EditorApplication.playModeStateChanged += OnPlayMode;
    }

    static void OnPlayMode(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode) return;
        SessionState.EraseBool(Pending);
        EditorApplication.playModeStateChanged -= OnPlayMode;
        keyboard = InputSystem.AddDevice<Keyboard>();
        steps = Exercise().GetEnumerator();
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        try
        {
            if (deadline != 0)
            {
                if (!steps.Current.Ready())
                {
                    Require(EditorApplication.timeSinceStartup < deadline, "Timed out: " + steps.Current.Name);
                    return;
                }
                Debug.Log("PIGS_STEP " + steps.Current.Name);
            }
            if (steps.MoveNext()) deadline = EditorApplication.timeSinceStartup + 30;
            else { Debug.Log("LEVEL4_PROBE_PASS"); Finish(0); }
        }
        catch (Exception e) { Debug.LogException(e); Finish(1); }
    }

    static IEnumerable<(Func<bool>,string)> Exercise()
    {
        var settings = ObjectByType<Variables>();
        var ui = ObjectByType<ControlUI>();
        var title = Panel(ui,"TitleScreenAnim");
        var won = Panel(ui,"YouWonAnim");
        var timer = typeof(Variables).GetField("timeStarted",BindingFlags.Instance|BindingFlags.NonPublic);
        yield return (() => !title.activeSelf && (float)timer.GetValue(settings) == -1f, "normal boot");
        Require(settings.MAX_LVL==4 && settings.currentLvl==1,"Expected four levels and normal Level 1 start");
        // Stage world X just inside Level 3; the game advances via its own Update.
        settings.PLAYER.position = new Vector3(293,0,0);
        yield return (() => settings.currentLvl==3, "arrived in Level 3 using normal progression");
        Require(!won.activeSelf,"Win shouldn't trigger before 400");
        settings.PLAYER.position = new Vector3(302,0,0);
        yield return (() => settings.currentLvl==4 && settings.catapults.childCount==5 && settings.pigs.childCount==10, "Level 4 populated after crossing x=300");
        var levelHud = ObjectByType<Level>();
        yield return (() => levelHud.transform.Find("Level4").gameObject.activeInHierarchy, "Level 4 HUD visible");
        var prevLives = settings.lives;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));
        yield return (() => settings.lives==prevLives-1 && settings.currentLvl==4 &&
            Mathf.Abs(settings.PLAYER.position.x-325f)<3f && settings.catapults.childCount==5,
            "R spends one life and returns to the Level 4 spawn");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        int release = Time.frameCount + 4;
        yield return (() => Time.frameCount >= release, "R released");
        settings.PLAYER.position = new Vector3(401,0,0);
        yield return (() => won.activeSelf, "actual win screen at x=400");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
        yield return (() => !won.activeSelf && settings.currentLvl==1 && settings.lives==3, "Enter after win returns to Level 1");

    }
    static T ObjectByType<T>() where T:UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
    static GameObject Panel(ControlUI ui,string name) => ui.transform.Find(name).gameObject;
    static void Require(bool ok,string cause) { if (!ok) throw new InvalidOperationException(cause); }
    static void Finish(int code)
    {
        EditorApplication.update -= Tick;
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        EditorApplication.Exit(code);
    }
}
