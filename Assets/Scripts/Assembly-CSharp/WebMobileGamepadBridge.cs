#if UNITY_WEBGL
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed class WebMobileGamepadBridge : MonoBehaviour
{
    public const string BridgeObjectName = "WebMobileGamepadBridge";

    // Guarantees quick taps are seen by at least one Update AND FixedUpdate tick.
    private const float MinTapHoldSeconds = 0.05f;

    private static WebMobileGamepadBridge _instance;

    private Gamepad _virtualGamepad;
    private GamepadState _state;
    private bool _dirty;

    private readonly Dictionary<GamepadButton, float> _pressedAtTime = new Dictionary<GamepadButton, float>();
    private readonly Dictionary<GamepadButton, int> _pressedAtFrame = new Dictionary<GamepadButton, int>();
    private readonly HashSet<GamepadButton> _pendingRelease = new HashSet<GamepadButton>();
    private readonly List<GamepadButton> _releaseBuffer = new List<GamepadButton>(8);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (_instance != null) return;
        var go = new GameObject(BridgeObjectName);
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<WebMobileGamepadBridge>();
    }

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureVirtualGamepad();
    }

    private void EnsureVirtualGamepad()
    {
        if (_virtualGamepad != null && _virtualGamepad.added) return;
        _virtualGamepad = InputSystem.AddDevice<Gamepad>("WebTouchGamepad");
        _state = default;
        QueueStateNow();
    }

    /// <summary>Called from WebGL JS: SendMessage("WebMobileGamepadBridge", "OnStickInput", "x,y")</summary>
    public void OnStickInput(string payload)
    {
        if (string.IsNullOrEmpty(payload)) return;
        var parts = payload.Split(',');
        if (parts.Length != 2) return;

        if (!float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float x)) return;
        if (!float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float y)) return;

        var stick = Vector2.ClampMagnitude(new Vector2(x, y), 1f);
        if ((_state.leftStick - stick).sqrMagnitude > 0.00001f)
        {
            _state.leftStick = stick;
            _dirty = true;
        }
    }

    /// <summary>Called from WebGL JS: SendMessage("WebMobileGamepadBridge", "OnButtonInput", "grab,1")</summary>
    public void OnButtonInput(string payload)
    {
        if (string.IsNullOrEmpty(payload)) return;
        var parts = payload.Split(',');
        if (parts.Length != 2) return;

        if (!TryMapButton(parts[0], out GamepadButton button)) return;
        bool pressed = parts[1] == "1";

        if (pressed)
        {
            _pendingRelease.Remove(button);
            _pressedAtTime[button] = Time.unscaledTime;
            _pressedAtFrame[button] = Time.frameCount;
            _state = _state.WithButton(button, true);
            _dirty = true;
        }
        else
        {
            bool pressedThisFrame = _pressedAtFrame.TryGetValue(button, out int f) && f == Time.frameCount;
            bool withinMinHold = _pressedAtTime.TryGetValue(button, out float t) &&
                                 (Time.unscaledTime - t) < MinTapHoldSeconds;

            if (pressedThisFrame || withinMinHold)
            {
                _pendingRelease.Add(button);
            }
            else
            {
                _state = _state.WithButton(button, false);
                _dirty = true;
            }
        }
    }

    public void ToggleHelp(string _)
    {
        var settings = FindFirstObjectByType<Variables>();
        if (settings != null) settings.ToggleWebHelp();
    }

    /// <summary>Called from WebGL JS on blur/visibilitychange/pagehide/orientationchange.</summary>
    public void OnResetAll(string _ = "")
    {
        ResetAllInputs();
    }

    private void Update()
    {
        if (_pendingRelease.Count > 0)
        {
            _releaseBuffer.Clear();
            foreach (var btn in _pendingRelease)
            {
                bool pastFrame = !_pressedAtFrame.TryGetValue(btn, out int f) || Time.frameCount > f;
                bool pastMinHold = !_pressedAtTime.TryGetValue(btn, out float t) ||
                                   (Time.unscaledTime - t) >= MinTapHoldSeconds;
                if (pastFrame && pastMinHold)
                {
                    _releaseBuffer.Add(btn);
                }
            }

            for (int i = 0; i < _releaseBuffer.Count; i++)
            {
                var btn = _releaseBuffer[i];
                _pendingRelease.Remove(btn);
                _state = _state.WithButton(btn, false);
                _dirty = true;
            }
        }

        if (_dirty)
        {
            QueueStateNow();
            _dirty = false;
        }
    }

    private void QueueStateNow()
    {
        EnsureVirtualGamepad();
        InputSystem.QueueStateEvent(_virtualGamepad, _state);
    }

    private void ResetAllInputs()
    {
        _pendingRelease.Clear();
        _pressedAtTime.Clear();
        _pressedAtFrame.Clear();
        _state = default;
        _dirty = false;
        if (_virtualGamepad != null && _virtualGamepad.added)
        {
            InputSystem.QueueStateEvent(_virtualGamepad, _state);
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) ResetAllInputs();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) ResetAllInputs();
    }

    private void OnDisable()
    {
        ResetAllInputs();
    }

    private void OnDestroy()
    {
        if (_virtualGamepad != null && _virtualGamepad.added)
        {
            InputSystem.QueueStateEvent(_virtualGamepad, default(GamepadState));
            InputSystem.RemoveDevice(_virtualGamepad);
            _virtualGamepad = null;
        }
        if (_instance == this) _instance = null;
    }

    private static bool TryMapButton(string name, out GamepadButton button)
    {
        switch (name)
        {
            case "grab":        button = GamepadButton.South;        return true;
            case "whistle":     button = GamepadButton.East;         return true;
            case "carrot":      button = GamepadButton.West;         return true;
            case "cat":         button = GamepadButton.North;        return true;
            case "catMove":     button = GamepadButton.LeftShoulder; return true;
            case "restart":     button = GamepadButton.DpadLeft;     return true;
            case "fullRestart": button = GamepadButton.Start;        return true;
            default:            button = default;                    return false;
        }
    }
}

#endif
