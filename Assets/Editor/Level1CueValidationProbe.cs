using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Standalone Unity Editor Play Mode validation probe for Level 1 teach-by-doing cues
/// in ControlUI, newMovement, and pigController.
///
/// Off default startup and excluded from shipped runtime (Assets/Editor).
/// Explicit entry points:
///   - Menu: Tools/When Pigs Fly/Validate Level 1 Cues (Play Mode Probe)
///   - CLI:  -executeMethod Level1CueValidationProbe.Run (omit -quit; exits itself in batch mode)
///
/// Uses real InputSystem keyboard events (H, Space) after normal boot finishes and calls out controlled
/// fixture positioning/facing shortcuts used to place the player near a pig, away from
/// catapults for a missed toss, and aligned to a catapult pan for aiming/dismissal.
/// </summary>
public static class Level1CueValidationProbe
{
    const string ScenePath = "Assets/Scenes/FinalScene.unity";
    const string SessionActiveKey = "WPF.Level1CueValidationProbe.Active";
    const string SessionBatchKey = "WPF.Level1CueValidationProbe.Batch";
    const string LogPrefix = "[WPF_PROBE]";

    const string CueIntro = "Cross the forest on pig-powered catapults.";
    const string CueWalk = "Walk to a pig (WASD / Arrows) and press Space to pick it up.";
    const string CueNearPig = "Press Space to pick up the pig.";
    const string CueCarry = "Carry the pig to a catapult and aim the arc onto a pan.";
    const string CueAimed = "In position \u2014 press Space to toss the pig onto the catapult.";

    const float KeyHoldSeconds = 0.12f;
    const float KeyReleaseSeconds = 0.12f;
    const float BootTimeoutSeconds = 30f;
    const float StepTimeoutSeconds = 12f;

    static readonly FieldInfo ControlUiActiveCueField =
        typeof(ControlUI).GetField("activeCueText", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo ControlUiCompletedField =
        typeof(ControlUI).GetField("completedLevel1Cue", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo ControlUiIntroElapsedField =
        typeof(ControlUI).GetField("introElapsed", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo ControlUiHelpField =
        typeof(ControlUI).GetField("help", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo ControlUiTitleField =
        typeof(ControlUI).GetField("title", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo MovementTargetDirField =
        typeof(newMovement).GetField("targetDirection", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo VariablesTimeStartedField =
        typeof(Variables).GetField("timeStarted", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo VariablesPressedHField =
        typeof(Variables).GetField("pressedH", BindingFlags.Instance | BindingFlags.NonPublic);

    enum Step
    {
        WaitForSceneInit,
        WaitForNormalBoot,
        DismissBootHelpPress,
        DismissBootHelpRelease,
        VerifyOpeningCue,
        HoldHelpKey,
        VerifyHelpSuppressed,
        ReleaseHelpKey,
        VerifyHelpRecovered,
        WaitForIntroExpiry,
        PositionNearPigAndVerify,
        PressSpacePickup,
        ReleaseSpacePickup,
        VerifyCarryCue,
        PositionAimAtCatapult,
        VerifyAimedCue,
        PositionAwayForMissedToss,
        PressSpaceMissedToss,
        ReleaseSpaceMissedToss,
        WaitMissedTossLanding,
        RepositionNearLandedPig,
        PressSpacePickupAgain,
        ReleaseSpacePickupAgain,
        PositionAimForValidDismissal,
        PressSpaceValidToss,
        ReleaseSpaceValidToss,
        WaitValidTossLanding,
        VerifyDismissalPersists,
        Finish
    }

    static bool isRunning;
    static bool isBatchMode;
    static bool pendingExit;
    static int exitCode;
    static Step currentStep;
    static double stepStartRealtime;
    static int settleFrames;
    static int helpDismissedFrame;

    static Keyboard virtualKeyboard;
    static Variables settings;
    static ControlUI controlUi;
    static newMovement playerMovement;
    static pigController activePig;
    static readonly List<string> checkpoints = new List<string>();

    [MenuItem("Tools/When Pigs Fly/Validate Level 1 Cues (Play Mode Probe)")]
    public static void RunFromMenu()
    {
        Run();
    }

    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError($"{LogPrefix} LEVEL1_CUES_FAIL reason=AlreadyInPlayMode");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
            return;
        }

        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            Debug.Log($"{LogPrefix} Cancelled by user before opening {ScenePath}.");
            return;
        }

        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        SessionState.SetBool(SessionActiveKey, true);
        SessionState.SetBool(SessionBatchKey, Application.isBatchMode);
        isBatchMode = Application.isBatchMode;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        Debug.Log($"{LogPrefix} Starting Level 1 cue validation probe in Play Mode for {ScenePath}.");
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void ResumeIfRequested()
    {
        if (!SessionState.GetBool(SessionActiveKey, false))
        {
            return;
        }

        isBatchMode = SessionState.GetBool(SessionBatchKey, false);
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

        if (EditorApplication.isPlaying)
        {
            SessionState.EraseBool(SessionActiveKey);
            BeginPlayModeRun();
        }
    }

    static void OnPlayModeStateChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(SessionActiveKey, false))
        {
            isBatchMode = SessionState.GetBool(SessionBatchKey, false);
            SessionState.EraseBool(SessionActiveKey);
            BeginPlayModeRun();
        }
        else if (change == PlayModeStateChange.EnteredEditMode)
        {
            CleanupHooksAndDevices();
            if (pendingExit)
            {
                pendingExit = false;
                int code = exitCode;
                if (isBatchMode)
                {
                    EditorApplication.Exit(code);
                }
            }
        }
    }

    static void BeginPlayModeRun()
    {
        if (isRunning)
        {
            return;
        }

        isRunning = true;
        settings = null;
        controlUi = null;
        playerMovement = null;
        activePig = null;
        checkpoints.Clear();
        virtualKeyboard = InputSystem.AddDevice<Keyboard>();
        TransitionTo(Step.WaitForSceneInit);

        EditorApplication.update -= OnEditorUpdate;
        EditorApplication.update += OnEditorUpdate;
    }

    static void OnEditorUpdate()
    {
        if (!isRunning || !EditorApplication.isPlaying)
        {
            return;
        }

        try
        {
            float timeoutSeconds = currentStep == Step.WaitForNormalBoot ? BootTimeoutSeconds : StepTimeoutSeconds;
            if (EditorApplication.timeSinceStartup - stepStartRealtime > timeoutSeconds)
            {
                Fail($"Timeout in step {currentStep} (activeCue='{GetActiveCueText()}', completed={GetCompletedFlag()}, introElapsed={GetIntroElapsed():F2})");
                return;
            }

            TickStateMachine();
        }
        catch (Exception ex)
        {
            Fail($"Unhandled exception in step {currentStep}: {ex.GetType().Name}: {ex.Message}");
        }
    }

    static void TickStateMachine()
    {
        switch (currentStep)
        {
            case Step.WaitForSceneInit:
                if (!ResolveSceneObjects())
                {
                    return;
                }
                if (settleFrames++ < 3)
                {
                    return;
                }
                GameObject titleObj = GetTitleObject();
                GameObject helpObj = GetHelpObject();
                if (titleObj == null || helpObj == null || !titleObj.activeSelf || !helpObj.activeSelf)
                {
                    Fail("Expected TitleScreenAnim and ControlsMenu to be active on initial scene start.");
                    return;
                }
                if (!string.IsNullOrEmpty(GetActiveCueText()))
                {
                    Fail($"Expected cue to be suppressed during opening overlays, got '{GetActiveCueText()}'.");
                    return;
                }
                RecordCheckpoint("initial_overlay_suppressed");
                TransitionTo(Step.WaitForNormalBoot);
                break;

            case Step.WaitForNormalBoot:
                GameObject bootTitleObj = GetTitleObject();
                if (bootTitleObj == null || bootTitleObj.activeSelf || GetVariablesTimeStarted() != -1f)
                {
                    return;
                }
                RecordCheckpoint("normal_boot_completed");
                GameObject bootHelpObj = GetHelpObject();
                if (bootHelpObj != null && bootHelpObj.activeSelf)
                {
                    SendKey(Key.H);
                    TransitionTo(Step.DismissBootHelpPress);
                }
                else
                {
                    TransitionTo(Step.VerifyOpeningCue);
                }
                break;

            case Step.DismissBootHelpPress:
                if (!GetVariablesPressedH())
                {
                    return;
                }
                ReleaseAllKeys();
                TransitionTo(Step.DismissBootHelpRelease);
                break;

            case Step.DismissBootHelpRelease:
                GameObject dismissHelpObj = GetHelpObject();
                if (dismissHelpObj != null && dismissHelpObj.activeSelf)
                {
                    return;
                }
                if (helpDismissedFrame < 0)
                {
                    helpDismissedFrame = Time.frameCount;
                    return;
                }
                if (Time.frameCount < helpDismissedFrame + 2)
                {
                    return;
                }
                TransitionTo(Step.VerifyOpeningCue);
                break;

            case Step.VerifyOpeningCue:
                if (settings.currentLvl != 1)
                {
                    Fail($"Expected currentLvl == 1 after normal boot, got {settings.currentLvl}.");
                    return;
                }
                if (settings.pigs == null || settings.pigs.childCount == 0)
                {
                    Fail("Expected at least one spawned Level 1 pig after normal boot.");
                    return;
                }
                if (settings.catapults == null || settings.catapults.childCount == 0)
                {
                    Fail("Expected at least one spawned Level 1 catapult after normal boot.");
                    return;
                }
                if (GetActiveCueText() != CueIntro)
                {
                    Fail($"Expected opening cue '{CueIntro}', got '{GetActiveCueText()}'.");
                    return;
                }
                RecordCheckpoint("opening_cue_visible");
                SendKey(Key.H);
                TransitionTo(Step.HoldHelpKey);
                break;

            case Step.HoldHelpKey:
                if (ElapsedInStep() < KeyHoldSeconds)
                {
                    return;
                }
                TransitionTo(Step.VerifyHelpSuppressed);
                break;

            case Step.VerifyHelpSuppressed:
                if (GetHelpObject() == null || !GetHelpObject().activeSelf)
                {
                    Fail("Expected ControlsMenu (Help) to become active while holding H.");
                    return;
                }
                if (!string.IsNullOrEmpty(GetActiveCueText()))
                {
                    Fail($"Expected cue to be suppressed while Help is open, got '{GetActiveCueText()}'.");
                    return;
                }
                RecordCheckpoint("help_overlay_suppressed");
                ReleaseAllKeys();
                TransitionTo(Step.ReleaseHelpKey);
                break;

            case Step.ReleaseHelpKey:
                if (ElapsedInStep() < KeyReleaseSeconds)
                {
                    return;
                }
                TransitionTo(Step.VerifyHelpRecovered);
                break;

            case Step.VerifyHelpRecovered:
                if (GetHelpObject() != null && GetHelpObject().activeSelf)
                {
                    Fail("Expected ControlsMenu (Help) to close after releasing H.");
                    return;
                }
                if (string.IsNullOrEmpty(GetActiveCueText()))
                {
                    Fail("Expected Level 1 cue to recover after closing Help.");
                    return;
                }
                RecordCheckpoint("help_overlay_recovered");
                TransitionTo(Step.WaitForIntroExpiry);
                break;

            case Step.WaitForIntroExpiry:
                if (GetIntroElapsed() < 3.5f)
                {
                    return;
                }
                if (settleFrames++ < 2)
                {
                    return;
                }
                string postIntroCue = GetActiveCueText();
                if (postIntroCue != CueWalk && postIntroCue != CueNearPig)
                {
                    Fail($"Expected walk or near-pig cue after intro expiry, got '{postIntroCue}'.");
                    return;
                }
                RecordCheckpoint("post_intro_cue_visible");
                activePig = settings.pigs.GetChild(0).GetComponent<pigController>();
                if (activePig == null)
                {
                    Fail("First child of settings.pigs does not have pigController.");
                    return;
                }
                // Controlled fixture shortcut: place player within grab distance of the pig
                // facing away from catapults so pickup and non-aimed carry cues are deterministic.
                PlacePlayerNearPig(activePig.transform);
                TransitionTo(Step.PositionNearPigAndVerify);
                break;

            case Step.PositionNearPigAndVerify:
                if (settleFrames++ < 3)
                {
                    return;
                }
                if (!playerMovement.IsNearPig())
                {
                    Fail("Expected playerMovement.IsNearPig() == true after fixture placement near pig.");
                    return;
                }
                if (GetActiveCueText() != CueNearPig)
                {
                    Fail($"Expected near-pig cue '{CueNearPig}', got '{GetActiveCueText()}'.");
                    return;
                }
                RecordCheckpoint("near_pig_cue_visible");
                SendKey(Key.Space);
                TransitionTo(Step.PressSpacePickup);
                break;

            case Step.PressSpacePickup:
                if (ElapsedInStep() < KeyHoldSeconds)
                {
                    return;
                }
                ReleaseAllKeys();
                TransitionTo(Step.ReleaseSpacePickup);
                break;

            case Step.ReleaseSpacePickup:
                if (ElapsedInStep() < KeyReleaseSeconds)
                {
                    return;
                }
                TransitionTo(Step.VerifyCarryCue);
                break;

            case Step.VerifyCarryCue:
                if (!playerMovement.IsHoldingPig)
                {
                    Fail("Expected playerMovement.IsHoldingPig == true after Space pickup.");
                    return;
                }
                if (settleFrames == 0)
                {
                    // Ensure player is facing away from catapults for the non-aimed carry check.
                    FacePlayerAwayFromCatapults();
                }
                if (settleFrames++ < 3)
                {
                    return;
                }
                if (playerMovement.IsAimingPigAtCatapult)
                {
                    Fail("Expected playerMovement.IsAimingPigAtCatapult == false when facing away from catapults.");
                    return;
                }
                if (GetActiveCueText() != CueCarry)
                {
                    Fail($"Expected carry cue '{CueCarry}', got '{GetActiveCueText()}'.");
                    return;
                }
                RecordCheckpoint("pickup_and_carry_cue_visible");
                // Controlled fixture shortcut: align player with a Level 1 catapult pan.
                if (!PositionPlayerToAimAtFirstCatapult())
                {
                    Fail("Could not find a clear fixture spot to aim held pig at a Level 1 catapult pan.");
                    return;
                }
                TransitionTo(Step.PositionAimAtCatapult);
                break;

            case Step.PositionAimAtCatapult:
                if (settleFrames++ < 4)
                {
                    return;
                }
                TransitionTo(Step.VerifyAimedCue);
                break;

            case Step.VerifyAimedCue:
                if (!playerMovement.IsAimingPigAtCatapult)
                {
                    Fail("Expected playerMovement.IsAimingPigAtCatapult == true when aligned with catapult pan.");
                    return;
                }
                if (GetActiveCueText() != CueAimed)
                {
                    Fail($"Expected aimed cue '{CueAimed}', got '{GetActiveCueText()}'.");
                    return;
                }
                RecordCheckpoint("aimed_cue_visible");
                // Controlled fixture shortcut: turn/move away from catapults to execute a clean missed toss.
                MovePlayerToMissedTossSpot();
                TransitionTo(Step.PositionAwayForMissedToss);
                break;

            case Step.PositionAwayForMissedToss:
                if (settleFrames++ < 4)
                {
                    return;
                }
                if (playerMovement.IsAimingPigAtCatapult)
                {
                    Fail("Expected IsAimingPigAtCatapult == false before executing missed toss.");
                    return;
                }
                SendKey(Key.Space);
                TransitionTo(Step.PressSpaceMissedToss);
                break;

            case Step.PressSpaceMissedToss:
                if (ElapsedInStep() < KeyHoldSeconds)
                {
                    return;
                }
                if (playerMovement.IsHoldingPig)
                {
                    Fail("Expected Space toss to release the held pig.");
                    return;
                }
                if (activePig.CurrentState == pigController.PigState.launching && !string.IsNullOrEmpty(GetActiveCueText()))
                {
                    Fail($"Expected cue to be suppressed while pig is launching, got '{GetActiveCueText()}'.");
                    return;
                }
                ReleaseAllKeys();
                TransitionTo(Step.ReleaseSpaceMissedToss);
                break;

            case Step.ReleaseSpaceMissedToss:
                if (ElapsedInStep() < KeyReleaseSeconds)
                {
                    return;
                }
                TransitionTo(Step.WaitMissedTossLanding);
                break;

            case Step.WaitMissedTossLanding:
                if (activePig.CurrentState == pigController.PigState.launching)
                {
                    if (!string.IsNullOrEmpty(GetActiveCueText()))
                    {
                        Fail($"Expected cue to stay suppressed mid-air during missed toss, got '{GetActiveCueText()}'.");
                    }
                    return;
                }
                if (activePig.CurrentState != pigController.PigState.still)
                {
                    Fail($"Expected missed toss to land in PigState.still, got {activePig.CurrentState}.");
                    return;
                }
                if (settleFrames++ < 3)
                {
                    return;
                }
                if (GetCompletedFlag())
                {
                    Fail("Missed toss must NOT mark completedLevel1Cue = true.");
                    return;
                }
                string afterMissCue = GetActiveCueText();
                if (afterMissCue != CueWalk && afterMissCue != CueNearPig)
                {
                    Fail($"Expected walk or near-pig cue after missed toss, got '{afterMissCue}'.");
                    return;
                }
                RecordCheckpoint("missed_toss_recovered_without_dismissal");
                // Controlled fixture shortcut: place player beside landed pig for the valid dismissal pass.
                PlacePlayerNearPig(activePig.transform);
                TransitionTo(Step.RepositionNearLandedPig);
                break;

            case Step.RepositionNearLandedPig:
                if (settleFrames++ < 3)
                {
                    return;
                }
                if (!playerMovement.IsNearPig())
                {
                    Fail("Expected playerMovement.IsNearPig() == true near landed pig.");
                    return;
                }
                SendKey(Key.Space);
                TransitionTo(Step.PressSpacePickupAgain);
                break;

            case Step.PressSpacePickupAgain:
                if (ElapsedInStep() < KeyHoldSeconds)
                {
                    return;
                }
                ReleaseAllKeys();
                TransitionTo(Step.ReleaseSpacePickupAgain);
                break;

            case Step.ReleaseSpacePickupAgain:
                if (ElapsedInStep() < KeyReleaseSeconds)
                {
                    return;
                }
                if (!playerMovement.IsHoldingPig)
                {
                    Fail("Expected second Space pickup to succeed before valid dismissal toss.");
                    return;
                }
                if (!PositionPlayerToAimAtFirstCatapult())
                {
                    Fail("Could not align player with catapult pan for valid dismissal toss.");
                    return;
                }
                TransitionTo(Step.PositionAimForValidDismissal);
                break;

            case Step.PositionAimForValidDismissal:
                if (settleFrames++ < 4)
                {
                    return;
                }
                if (!playerMovement.IsAimingPigAtCatapult || GetActiveCueText() != CueAimed)
                {
                    Fail($"Expected aimed state before valid dismissal toss (aiming={playerMovement.IsAimingPigAtCatapult}, cue='{GetActiveCueText()}').");
                    return;
                }
                SendKey(Key.Space);
                TransitionTo(Step.PressSpaceValidToss);
                break;

            case Step.PressSpaceValidToss:
                if (ElapsedInStep() < KeyHoldSeconds)
                {
                    return;
                }
                ReleaseAllKeys();
                TransitionTo(Step.ReleaseSpaceValidToss);
                break;

            case Step.ReleaseSpaceValidToss:
                if (ElapsedInStep() < KeyReleaseSeconds)
                {
                    return;
                }
                TransitionTo(Step.WaitValidTossLanding);
                break;

            case Step.WaitValidTossLanding:
                if (activePig.CurrentState == pigController.PigState.launching)
                {
                    return;
                }
                if (activePig.CurrentState != pigController.PigState.onCatapult)
                {
                    Fail($"Expected aimed toss to land in PigState.onCatapult, got {activePig.CurrentState}.");
                    return;
                }
                TransitionTo(Step.VerifyDismissalPersists);
                break;

            case Step.VerifyDismissalPersists:
                if (settleFrames++ < 5)
                {
                    return;
                }
                if (!GetCompletedFlag())
                {
                    Fail("Expected completedLevel1Cue == true after landing pig on catapult.");
                    return;
                }
                if (!string.IsNullOrEmpty(GetActiveCueText()))
                {
                    Fail($"Expected activeCueText to remain null after valid dismissal, got '{GetActiveCueText()}'.");
                    return;
                }
                RecordCheckpoint("valid_dismissal_confirmed");
                TransitionTo(Step.Finish);
                break;

            case Step.Finish:
                Pass();
                break;
        }
    }

    static bool ResolveSceneObjects()
    {
        if (settings == null)
        {
            GameObject controllerObj = GameObject.Find("Controller");
            if (controllerObj != null)
            {
                settings = controllerObj.GetComponent<Variables>();
            }
            if (settings == null)
            {
                settings = UnityEngine.Object.FindFirstObjectByType<Variables>();
            }
        }
        if (controlUi == null)
        {
            GameObject uiObj = GameObject.Find("UIController");
            if (uiObj != null)
            {
                controlUi = uiObj.GetComponent<ControlUI>();
            }
            if (controlUi == null)
            {
                controlUi = UnityEngine.Object.FindFirstObjectByType<ControlUI>();
            }
        }
        if (playerMovement == null && settings != null && settings.PLAYER != null)
        {
            playerMovement = settings.PLAYER.GetComponent<newMovement>();
        }
        return settings != null && controlUi != null && playerMovement != null
            && GetTitleObject() != null && GetHelpObject() != null;
    }

    static void PlacePlayerNearPig(Transform pigTransform)
    {
        float grabOffset = Mathf.Max(settings.PL_RAD + settings.PIG_RAD + 0.5f, settings.PL_PIG_GRAB_DIST * 0.45f);
        grabOffset = Mathf.Min(grabOffset, settings.PL_PIG_GRAB_DIST - 0.35f);

        Vector3 chosenPos = pigTransform.position + Vector3.back * grabOffset;
        for (int i = 0; i < 8; i++)
        {
            float rad = i * Mathf.PI * 0.25f;
            Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
            Vector3 candidate = new Vector3(pigTransform.position.x, 0f, pigTransform.position.z) + dir * grabOffset;
            if (global::Physics.checkCircles(candidate, Vector3.zero, settings.PL_RAD) == Vector3.zero)
            {
                chosenPos = candidate;
                break;
            }
        }

        SetPlayerPose(chosenPos, Vector3.back);
        Debug.Log($"{LogPrefix} Fixture shortcut: placed player near pig at {chosenPos}.");
    }

    static void FacePlayerAwayFromCatapults()
    {
        Vector3 playerPos = settings.PLAYER.position;
        Vector3 bestDir = Vector3.back;
        float bestMinDist = -1f;

        for (int i = 0; i < 8; i++)
        {
            float rad = i * Mathf.PI * 0.25f;
            Vector3 dir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
            Vector3 projectedLand = playerPos + dir * (settings.PIG_PICKED_DIST + settings.PIG_LAUNCH_DIST);
            float minDist = NearestCatapultDistance(projectedLand);
            if (minDist > bestMinDist)
            {
                bestMinDist = minDist;
                bestDir = dir;
            }
        }

        SetPlayerPose(new Vector3(playerPos.x, 0f, playerPos.z), bestDir);
    }

    static void MovePlayerToMissedTossSpot()
    {
        Vector3 spawnPos = new Vector3((settings.currentLvl - 1) * 100f + 25f, 0f, 0f);
        SetPlayerPose(spawnPos, Vector3.back);
        FacePlayerAwayFromCatapults();
        Debug.Log($"{LogPrefix} Fixture shortcut: moved player to missed-toss spot at {settings.PLAYER.position} facing {settings.PLAYER.forward}.");
    }

    static bool PositionPlayerToAimAtFirstCatapult()
    {
        foreach (Transform catapult in settings.catapults)
        {
            launcher catLauncher = catapult.GetComponent<launcher>();
            if (catLauncher == null)
            {
                continue;
            }

            GameObject[] pans = { catLauncher.lScale, catLauncher.rScale };
            foreach (GameObject pan in pans)
            {
                if (pan == null)
                {
                    continue;
                }
                SphereCollider panCol = pan.GetComponent<SphereCollider>();
                if (panCol == null)
                {
                    continue;
                }

                Vector3 panPos = pan.transform.TransformPoint(panCol.center);
                float standDistance = settings.PIG_PICKED_DIST + settings.PIG_LAUNCH_DIST * 0.75f;

                for (int i = 0; i < 12; i++)
                {
                    float rad = i * (Mathf.PI * 2f / 12f);
                    Vector3 aimDir = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                    Vector3 candidate = new Vector3(panPos.x, 0f, panPos.z) - aimDir * standDistance;
                    if (global::Physics.checkCircles(candidate, Vector3.zero, settings.PL_RAD) == Vector3.zero)
                    {
                        SetPlayerPose(candidate, aimDir);
                        Debug.Log($"{LogPrefix} Fixture shortcut: aligned player at {candidate} aiming toward pan '{pan.name}' at {panPos}.");
                        return true;
                    }
                }
            }
        }
        return false;
    }

    static float NearestCatapultDistance(Vector3 point)
    {
        float minDist = float.MaxValue;
        foreach (Transform catapult in settings.catapults)
        {
            float d = Vector3.Distance(new Vector3(point.x, 0f, point.z), new Vector3(catapult.position.x, 0f, catapult.position.z));
            if (d < minDist)
            {
                minDist = d;
            }
        }
        return minDist;
    }

    static void SetPlayerPose(Vector3 position, Vector3 forward)
    {
        Vector3 flatForward = new Vector3(forward.x, 0f, forward.z);
        if (flatForward.sqrMagnitude < 0.0001f)
        {
            flatForward = Vector3.forward;
        }
        flatForward.Normalize();

        settings.PLAYER.position = new Vector3(position.x, 0f, position.z);
        Quaternion rot = Quaternion.LookRotation(flatForward, Vector3.up);
        settings.PLAYER.rotation = rot;
        playerMovement.finalVelocity = Vector3.zero;
        if (MovementTargetDirField != null)
        {
            MovementTargetDirField.SetValue(playerMovement, rot.eulerAngles.y);
        }
    }

    static void SendKey(Key key)
    {
        if (virtualKeyboard == null)
        {
            return;
        }
        InputSystem.QueueStateEvent(virtualKeyboard, new KeyboardState(key));
        InputSystem.Update();
    }

    static void ReleaseAllKeys()
    {
        if (virtualKeyboard == null)
        {
            return;
        }
        InputSystem.QueueStateEvent(virtualKeyboard, new KeyboardState());
        InputSystem.Update();
    }

    static string GetActiveCueText() => ControlUiActiveCueField?.GetValue(controlUi) as string;
    static bool GetCompletedFlag() => ControlUiCompletedField != null && (bool)ControlUiCompletedField.GetValue(controlUi);
    static float GetIntroElapsed() => ControlUiIntroElapsedField != null ? (float)ControlUiIntroElapsedField.GetValue(controlUi) : 0f;
    static GameObject GetHelpObject() => ControlUiHelpField?.GetValue(controlUi) as GameObject;
    static GameObject GetTitleObject() => ControlUiTitleField?.GetValue(controlUi) as GameObject;
    static float GetVariablesTimeStarted() => settings != null && VariablesTimeStartedField != null ? (float)VariablesTimeStartedField.GetValue(settings) : 0f;
    static bool GetVariablesPressedH() => settings != null && VariablesPressedHField != null && (bool)VariablesPressedHField.GetValue(settings);

    static void RecordCheckpoint(string name)
    {
        checkpoints.Add(name);
        Debug.Log($"{LogPrefix} checkpoint={name}");
    }

    static void TransitionTo(Step next)
    {
        currentStep = next;
        stepStartRealtime = EditorApplication.timeSinceStartup;
        settleFrames = 0;
        helpDismissedFrame = -1;
    }

    static double ElapsedInStep() => EditorApplication.timeSinceStartup - stepStartRealtime;

    static void Pass()
    {
        Debug.Log($"{LogPrefix} LEVEL1_CUES_PASS checkpoints={string.Join(",", checkpoints)}");
        CompleteRun(0);
    }

    static void Fail(string reason)
    {
        Debug.LogError($"{LogPrefix} LEVEL1_CUES_FAIL reason={reason} checkpoints={string.Join(",", checkpoints)}");
        CompleteRun(1);
    }

    static void CompleteRun(int code)
    {
        isRunning = false;
        exitCode = code;
        pendingExit = true;
        SessionState.EraseBool(SessionActiveKey);
        SessionState.EraseBool(SessionBatchKey);
        ReleaseAllKeys();
        EditorApplication.update -= OnEditorUpdate;
        EditorApplication.ExitPlaymode();
    }

    static void CleanupHooksAndDevices()
    {
        isRunning = false;
        SessionState.EraseBool(SessionActiveKey);
        SessionState.EraseBool(SessionBatchKey);
        EditorApplication.update -= OnEditorUpdate;
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        if (virtualKeyboard != null)
        {
            InputSystem.RemoveDevice(virtualKeyboard);
            virtualKeyboard = null;
        }
    }
}
