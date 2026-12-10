(function () {
  const BRIDGE_OBJECT = "WebMobileGamepadBridge";
  const STICK_DEADZONE = 0.1;

  let unityInstance = null;
  let overlay = null;
  let overlayHost = document.body;
  let isEnabled = false;

  // Track active pointers independently so held movement + multi-button combos work simultaneously.
  let stickPointerId = null;
  let lastStickX = 0;
  let lastStickY = 0;
  const activeButtonPointers = new Map(); // pointerId -> { action, el }
  const heldCountByAction = new Map();    // action -> count
  const toggleState = new Map();          // action -> boolean (used for Help)

  function isTouchCapableBrowser() {
    const maxTouch = navigator.maxTouchPoints || navigator.msMaxTouchPoints || 0;
    const hasTouch = maxTouch > 0 || "ontouchstart" in window;
    const coarse = window.matchMedia && window.matchMedia("(any-pointer: coarse)").matches;
    const fineHover = window.matchMedia && window.matchMedia("(pointer: fine) and (hover: hover)").matches;
    return (coarse && !fineHover) || (hasTouch && !fineHover);
  }

  function sendStick(x, y) {
    if (!unityInstance) return;
    if (Math.abs(x - lastStickX) < 0.01 && Math.abs(y - lastStickY) < 0.01 && !(x === 0 && y === 0)) {
      return;
    }
    lastStickX = x;
    lastStickY = y;
    unityInstance.SendMessage(BRIDGE_OBJECT, "OnStickInput", `${x.toFixed(4)},${y.toFixed(4)}`);
  }

  function sendButton(action, pressed) {
    if (!unityInstance) return;
    unityInstance.SendMessage(BRIDGE_OBJECT, "OnButtonInput", `${action},${pressed ? 1 : 0}`);
  }

  function buildOverlay() {
    if (overlay) return overlay;
    overlay = document.createElement("div");
    overlay.id = "touch-overlay";
    overlay.innerHTML = `
      <div class="tc-topbar">
        <button class="tc-util-btn" data-action="help" data-mode="toggle" aria-label="Help">Help</button>
        <button class="tc-util-btn" data-action="restart" aria-label="Restart">Reset</button>
        <button class="tc-util-btn" data-action="fullRestart" aria-label="Full Restart">Start / Replay</button>
        <button class="tc-util-btn" data-action="quit" aria-label="Menu or Quit">Esc</button>
      </div>
      <div class="tc-stick-zone" id="tc-stick-zone">
        <div class="tc-stick-knob" id="tc-stick-knob"></div>
      </div>
      <div class="tc-actions">
        <button class="tc-btn tc-btn-catmove" data-action="catMove">Cat<br>Move</button>
        <button class="tc-btn tc-btn-cat"     data-action="cat">Cat</button>
        <button class="tc-btn tc-btn-carrot"  data-action="carrot">Carrot</button>
        <button class="tc-btn tc-btn-whistle" data-action="whistle">Whistle</button>
        <button class="tc-btn tc-btn-grab"    data-action="grab">Grab</button>
      </div>
    `;
    overlayHost.appendChild(overlay);

    // Prevent browser context menu on long-press over controls.
    overlay.addEventListener("contextmenu", (e) => e.preventDefault());

    wireStick(
      overlay.querySelector("#tc-stick-zone"),
      overlay.querySelector("#tc-stick-knob")
    );
    overlay.querySelectorAll("[data-action]").forEach(wireButton);
    return overlay;
  }

  function wireStick(zone, knob) {
    function updateFromPointer(e) {
      const rect = zone.getBoundingClientRect();
      const cx = rect.left + rect.width / 2;
      const cy = rect.top + rect.height / 2;
      const maxR = rect.width * 0.42;

      let dx = (e.clientX - cx) / maxR;
      let dy = (e.clientY - cy) / maxR;
      const mag = Math.hypot(dx, dy);
      if (mag > 1) {
        dx /= mag;
        dy /= mag;
      }

      knob.style.transform = `translate3d(${dx * maxR}px, ${dy * maxR}px, 0)`;

      // Unity +Y is up; screen +Y is down.
      if (mag < STICK_DEADZONE) {
        sendStick(0, 0);
      } else {
        const clampedMag = Math.min(1, mag);
        const scaled = (clampedMag - STICK_DEADZONE) / (1 - STICK_DEADZONE);
        const nx = (dx / clampedMag) * scaled;
        const ny = (-dy / clampedMag) * scaled;
        sendStick(nx, ny);
      }
    }

    function releaseStick(e) {
      if (e && e.pointerId !== stickPointerId) return;
      stickPointerId = null;
      knob.style.transform = "translate3d(0, 0, 0)";
      sendStick(0, 0);
    }

    zone.addEventListener("pointerdown", (e) => {
      if (stickPointerId !== null) return;
      e.preventDefault();
      e.stopPropagation();
      stickPointerId = e.pointerId;
      zone.setPointerCapture(e.pointerId);
      updateFromPointer(e);
    });

    zone.addEventListener("pointermove", (e) => {
      if (e.pointerId !== stickPointerId) return;
      e.preventDefault();
      e.stopPropagation();
      updateFromPointer(e);
    });

    zone.addEventListener("pointerup", (e) => {
      if (e.pointerId !== stickPointerId) return;
      e.preventDefault();
      e.stopPropagation();
      releaseStick(e);
    });

    zone.addEventListener("pointercancel", (e) => releaseStick(e));
    zone.addEventListener("lostpointercapture", (e) => releaseStick(e));
  }

  function wireButton(el) {
    const action = el.dataset.action;
    const isToggle = el.dataset.mode === "toggle";

    function releasePointer(pointerId) {
      const entry = activeButtonPointers.get(pointerId);
      if (!entry) return;
      activeButtonPointers.delete(pointerId);

      const nextCount = Math.max(0, (heldCountByAction.get(entry.action) || 1) - 1);
      heldCountByAction.set(entry.action, nextCount);
      if (nextCount === 0) {
        entry.el.classList.remove("pressed");
        sendButton(entry.action, false);
      }
    }

    el.addEventListener("pointerdown", (e) => {
      e.preventDefault();
      e.stopPropagation();

      if (isToggle) {
        const next = !toggleState.get(action);
        toggleState.set(action, next);
        el.classList.toggle("toggled", next);
        sendButton(action, next);
        return;
      }

      el.setPointerCapture(e.pointerId);
      activeButtonPointers.set(e.pointerId, { action, el });
      const prev = heldCountByAction.get(action) || 0;
      heldCountByAction.set(action, prev + 1);
      if (prev === 0) {
        el.classList.add("pressed");
        sendButton(action, true);
      }
    });

    const onUp = (e) => {
      if (isToggle) return;
      e.preventDefault();
      e.stopPropagation();
      releasePointer(e.pointerId);
    };

    el.addEventListener("pointerup", onUp);
    el.addEventListener("pointercancel", onUp);
    el.addEventListener("lostpointercapture", onUp);
  }

  function resetAll() {
    stickPointerId = null;
    lastStickX = 0;
    lastStickY = 0;
    if (overlay) {
      const knob = overlay.querySelector("#tc-stick-knob");
      if (knob) knob.style.transform = "translate3d(0, 0, 0)";
      overlay.querySelectorAll(".pressed, .toggled").forEach((el) => {
        el.classList.remove("pressed", "toggled");
      });
    }
    activeButtonPointers.clear();
    heldCountByAction.clear();
    toggleState.clear();
    if (unityInstance) {
      unityInstance.SendMessage(BRIDGE_OBJECT, "OnResetAll", "");
    }
  }

  function enableOverlay() {
    if (isEnabled) return;
    isEnabled = true;
    overlayHost.classList.add("has-touch-controls");
    buildOverlay().classList.add("active");
  }

  function bindLifecycleResets() {
    window.addEventListener("blur", resetAll);
    window.addEventListener("pagehide", resetAll);
    window.addEventListener("orientationchange", resetAll);
    document.addEventListener("visibilitychange", () => {
      if (document.hidden) resetAll();
    });
  }

  window.initUnityTouchControls = function (instance, host = document.body) {
    unityInstance = instance;
    overlayHost = host;
    bindLifecycleResets();

    if (isTouchCapableBrowser()) {
      enableOverlay();
    } else {
      // Hybrid devices (e.g. touchscreen laptop / iPad + keyboard): activate on first real touch.
      window.addEventListener(
        "pointerdown",
        function onFirstTouch(e) {
          if (e.pointerType === "touch") {
            enableOverlay();
            window.removeEventListener("pointerdown", onFirstTouch, true);
          }
        },
        true
      );
    }
  };
})();
