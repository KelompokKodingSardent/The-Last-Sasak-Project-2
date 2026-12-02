using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.Serialization;

/// <summary>
/// Legacy single-slot buffer kinds kept for Dodge/Parry/Attack callers until fully on
/// <see cref="PlayerBufferedAction"/> (T-53). Prefer <see cref="PlayerInputBuffer"/>.
/// </summary>
public enum BufferedActionType
{
    None,
    Attack,
    Parry,
    Dodge
}

/// <summary>§36 prompt family for HUD / rebind labels (T-110).</summary>
public enum InputPromptDeviceFamily : byte
{
    KeyboardMouse = 0,
    Xbox = 1,
    PlayStation = 2,
    GenericGamepad = 3
}

/// <summary>
/// Player gameplay input (Re-make §36.1–36.2 / §15.4 / T-110).
/// Presses are forwarded into <see cref="PlayerInputBuffer"/> (sole buffer authority).
/// Mappings are runtime-validated and optionally rebindable; Pause = Esc / Menu.
/// </summary>
[DefaultExecutionOrder(-100)]
public class PlayerInputReader : MonoBehaviour
{
    public const float RemakeGamepadAimDeadzone = 0.15f;
    public const float RemakeDefaultActionBufferSeconds = PlayerInputBuffer.RemakeBufferExpirationSeconds;
    public const float RemakeSkipDialogueHoldSeconds = 0.35f;

    public static event Action<InputPromptDeviceFamily> OnActiveDeviceFamilyChanged;
    public static event Action OnBindingsChanged;

    [Header("Input Buffer Settings")]
    [FormerlySerializedAs("bufferDuration")]
    [SerializeField] float bufferDuration = RemakeDefaultActionBufferSeconds;

    [Header("Aim (§4.6)")]
    [Tooltip("Right-stick magnitude below this is ignored. Remake baseline 0.15.")]
    [SerializeField] float gamepadAimDeadzone = RemakeGamepadAimDeadzone;

    [Header("Skip Dialogue (§36)")]
    [SerializeField] float skipDialogueHoldSeconds = RemakeSkipDialogueHoldSeconds;

    [Header("Optional External Asset (T-110)")]
    [Tooltip("When assigned, bindings are taken from this asset's Gameplay map instead of code defaults.")]
    [SerializeField] InputActionAsset inputActionsAsset;
    [SerializeField] string gameplayMapName = "Gameplay";

    public Vector2 Move { get; private set; }
    public Vector2 AimScreenPosition { get; private set; }
    public Vector2 AimStick { get; private set; }
    public bool UsingGamepadAim { get; private set; }

    public bool AttackPressed { get; private set; }
    public bool ParryPressed { get; private set; }
    public bool DodgePressed { get; private set; }
    public bool InteractPressed { get; private set; }
    public bool PausePressed { get; private set; }
    public bool Artifact1Pressed { get; private set; }
    public bool Artifact2Pressed { get; private set; }
    public int WeaponSlotPressed { get; private set; } = -1;
    public bool Enabled = true;

    public bool AttackHeld { get; private set; }
    public bool ParryHeld { get; private set; }
    public bool DodgeHeld { get; private set; }
    public bool InteractHeld { get; private set; }
    public bool SkipDialogueHeld { get; private set; }
    public bool SkipDialogueCompletedThisFrame { get; private set; }
    public float SkipDialogueHoldProgress { get; private set; }

    public InputPromptDeviceFamily ActiveDeviceFamily { get; private set; } = InputPromptDeviceFamily.KeyboardMouse;

    public BufferedActionType BufferedAction
    {
        get
        {
            if (buffer == null)
                return legacyBuffered;
            return ToLegacy(buffer.BufferedAction);
        }
    }

    float legacyExpireTime;
    BufferedActionType legacyBuffered = BufferedActionType.None;
    float _skipHoldTimer;
    InputPromptDeviceFamily _lastFamily = InputPromptDeviceFamily.KeyboardMouse;
    bool _ownsGeneratedMap = true;

    PlayerInputBuffer buffer;

    InputActionMap gameplay;
    InputAction moveAction;
    InputAction aimStickAction;
    InputAction mousePosAction;
    InputAction attackAction;
    InputAction parryAction;
    InputAction dodgeAction;
    InputAction interactAction;
    InputAction pauseAction;
    InputAction weapon1Action;
    InputAction weapon2Action;
    InputActionRebindingExtensions.RebindingOperation _rebindOp;

    public float GamepadAimDeadzone => Mathf.Max(0f, gamepadAimDeadzone);
    public bool HasGamepadAimInput => AimStick.sqrMagnitude >= GamepadAimDeadzone * GamepadAimDeadzone;
    public PlayerInputBuffer Buffer => buffer;
    public bool ArtifactPressed => Artifact1Pressed || Artifact2Pressed;
    public InputActionMap GameplayMap => gameplay;
    public float SkipDialogueHoldSeconds => Mathf.Max(0.05f, skipDialogueHoldSeconds);
    public bool IsRebinding => _rebindOp != null;

    void Awake()
    {
        buffer = GetComponent<PlayerInputBuffer>();
        if (buffer == null)
            buffer = gameObject.AddComponent<PlayerInputBuffer>();

        bufferDuration = PlayerInputBuffer.RemakeBufferExpirationSeconds;
        BuildOrBindActionMap();
        ValidateRemakeBindings(logWarnings: true);
    }

    void OnEnable() => gameplay?.Enable();
    void OnDisable()
    {
        CancelRebind();
        gameplay?.Disable();
    }

    void OnDestroy()
    {
        CancelRebind();
        if (_ownsGeneratedMap)
            gameplay?.Dispose();
        else
            gameplay?.Disable();
    }

    void OnValidate()
    {
        bufferDuration = Mathf.Max(0f, bufferDuration);
        gamepadAimDeadzone = Mathf.Max(0f, gamepadAimDeadzone);
        skipDialogueHoldSeconds = Mathf.Max(0.05f, skipDialogueHoldSeconds);
    }

    void Update()
    {
        AttackPressed = false;
        ParryPressed = false;
        DodgePressed = false;
        InteractPressed = false;
        PausePressed = false;
        Artifact1Pressed = false;
        Artifact2Pressed = false;
        WeaponSlotPressed = -1;
        SkipDialogueCompletedThisFrame = false;

        if (!Enabled || gameplay == null)
        {
            Move = Vector2.zero;
            AimStick = Vector2.zero;
            AttackHeld = ParryHeld = DodgeHeld = InteractHeld = SkipDialogueHeld = false;
            SkipDialogueHoldProgress = 0f;
            _skipHoldTimer = 0f;
            ClearBuffer();
            return;
        }

        Vector2 value = moveAction.ReadValue<Vector2>();
        Move = PlayerMovementConfig.NormalizeMovementInput(value);

        Vector2 stick = aimStickAction.ReadValue<Vector2>();
        float deadzone = GamepadAimDeadzone;
        if (stick.sqrMagnitude < deadzone * deadzone)
            stick = Vector2.zero;
        AimStick = stick;

        if (HasGamepadAimInput)
            UsingGamepadAim = true;
        else if (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0.1f)
            UsingGamepadAim = false;

        AimScreenPosition = mousePosAction.ReadValue<Vector2>();

        AttackPressed = attackAction.WasPressedThisFrame();
        ParryPressed = parryAction.WasPressedThisFrame();
        DodgePressed = dodgeAction.WasPressedThisFrame();
        InteractPressed = interactAction.WasPressedThisFrame();
        PausePressed = pauseAction.WasPressedThisFrame();

        AttackHeld = attackAction.IsPressed();
        ParryHeld = parryAction.IsPressed();
        DodgeHeld = dodgeAction.IsPressed();
        InteractHeld = interactAction.IsPressed();

        // §36.1 Skip Dialogue = Hold Space / E ; §36.2 = Hold Interact
        SkipDialogueHeld = DodgeHeld || InteractHeld;
        if (SkipDialogueHeld)
        {
            _skipHoldTimer += Time.unscaledDeltaTime;
            SkipDialogueHoldProgress = Mathf.Clamp01(_skipHoldTimer / SkipDialogueHoldSeconds);
            if (_skipHoldTimer >= SkipDialogueHoldSeconds)
            {
                SkipDialogueCompletedThisFrame = true;
                _skipHoldTimer = 0f;
            }
        }
        else
        {
            _skipHoldTimer = 0f;
            SkipDialogueHoldProgress = 0f;
        }

        if (weapon1Action.WasPressedThisFrame())
        {
            WeaponSlotPressed = 0;
            Artifact1Pressed = true;
        }
        else if (weapon2Action.WasPressedThisFrame())
        {
            WeaponSlotPressed = 1;
            Artifact2Pressed = true;
        }

        TickActiveDeviceFamily();

        // §10.1 / §10.2 — push into sole buffer; higher priority invalidates lower.
        if (DodgePressed)
            BufferAction(BufferedActionType.Dodge);
        if (ParryPressed)
            BufferAction(BufferedActionType.Parry);
        if (AttackPressed)
            BufferAction(BufferedActionType.Attack);
        if (ArtifactPressed)
            buffer?.TryBuffer(PlayerBufferedAction.Artifact);

        if (buffer == null && legacyBuffered != BufferedActionType.None && Time.unscaledTime > legacyExpireTime)
            ClearBuffer();
    }

    public void BufferAction(BufferedActionType action)
    {
        if (action == BufferedActionType.None)
            return;

        if (buffer != null)
        {
            buffer.TryBuffer(ToRemake(action));
            return;
        }

        legacyBuffered = action;
        legacyExpireTime = Time.unscaledTime + bufferDuration;
    }

    public bool HasBufferedAction(BufferedActionType action)
    {
        if (buffer != null)
            return buffer.Has(ToRemake(action));
        return legacyBuffered == action && Time.unscaledTime <= legacyExpireTime;
    }

    public bool TryConsumeBufferedAction(BufferedActionType action)
    {
        if (buffer != null)
            return buffer.TryConsume(ToRemake(action));

        if (!HasBufferedAction(action))
            return false;
        ClearBuffer();
        return true;
    }

    public void ClearBuffer()
    {
        buffer?.Clear();
        legacyBuffered = BufferedActionType.None;
        legacyExpireTime = 0f;
    }

    public void ConsumeAttack()
    {
        AttackPressed = false;
        TryConsumeBufferedAction(BufferedActionType.Attack);
    }

    public void ConsumeParry()
    {
        ParryPressed = false;
        TryConsumeBufferedAction(BufferedActionType.Parry);
    }

    public void ConsumeDodge()
    {
        DodgePressed = false;
        TryConsumeBufferedAction(BufferedActionType.Dodge);
    }

    public void SetBufferDuration(float seconds)
    {
        bufferDuration = Mathf.Max(0f, seconds);
    }

    public float GetBufferDuration() => bufferDuration;

    public void SetInputActionsAsset(InputActionAsset asset)
    {
        if (gameplay != null && gameplay.enabled)
            gameplay.Disable();
        if (_ownsGeneratedMap)
            gameplay?.Dispose();

        inputActionsAsset = asset;
        BuildOrBindActionMap();
        if (isActiveAndEnabled)
            gameplay?.Enable();
        OnBindingsChanged?.Invoke();
    }

    /// <summary>§36 prompt glyph for HUD (Xbox / PlayStation / KBM).</summary>
    public string GetPromptLabel(string actionName)
    {
        return GetPromptLabel(actionName, ActiveDeviceFamily);
    }

    public string GetPromptLabel(string actionName, InputPromptDeviceFamily family)
    {
        InputAction action = FindAction(actionName);
        if (action != null && action.controls.Count > 0)
        {
            // Prefer a control matching the active family when possible.
            for (int i = 0; i < action.controls.Count; i++)
            {
                InputControl control = action.controls[i];
                if (control == null)
                    continue;
                if (family == InputPromptDeviceFamily.KeyboardMouse &&
                    (control.device is Keyboard || control.device is Mouse))
                    return FormatControlDisplay(control, family);
                if (family != InputPromptDeviceFamily.KeyboardMouse && control.device is Gamepad)
                    return FormatControlDisplay(control, family);
            }

            return FormatControlDisplay(action.controls[0], family);
        }

        return GetDefaultPromptLabel(actionName, family);
    }

    public bool ValidateRemakeBindings(bool logWarnings)
    {
        bool ok = true;
        ok &= RequireBinding(moveAction, "Move", logWarnings);
        ok &= RequireBinding(attackAction, "Attack", logWarnings);
        ok &= RequireBinding(parryAction, "Parry", logWarnings);
        ok &= RequireBinding(dodgeAction, "Dash", logWarnings);
        ok &= RequireBinding(interactAction, "Interact", logWarnings);
        ok &= RequireBinding(pauseAction, "Pause", logWarnings);
        ok &= RequireBinding(weapon1Action, "Artifact1", logWarnings);
        ok &= RequireBinding(weapon2Action, "Artifact2", logWarnings);

        // §15.4 / §36 explicit artifact mapping checks.
        if (weapon1Action != null && !BindingPathContains(weapon1Action, "/1") &&
            !BindingPathContains(weapon1Action, "leftShoulder"))
        {
            ok = false;
            if (logWarnings)
                Debug.LogWarning("[PlayerInputReader] Artifact1 should include Keyboard/1 and Gamepad LB.", this);
        }

        if (weapon2Action != null && !BindingPathContains(weapon2Action, "/2") &&
            !BindingPathContains(weapon2Action, "rightShoulder"))
        {
            ok = false;
            if (logWarnings)
                Debug.LogWarning("[PlayerInputReader] Artifact2 should include Keyboard/2 and Gamepad RB.", this);
        }

        if (pauseAction != null && !BindingPathContains(pauseAction, "escape") &&
            !BindingPathContains(pauseAction, "start"))
        {
            ok = false;
            if (logWarnings)
                Debug.LogWarning("[PlayerInputReader] Pause should include Esc and Gamepad Menu/Start.", this);
        }

        return ok;
    }

    /// <summary>Optional interactive rebind for Options UI (T-113/T-114).</summary>
    public bool BeginInteractiveRebind(string actionName, int bindingIndex, Action<bool> onComplete = null)
    {
        CancelRebind();
        InputAction action = FindAction(actionName);
        if (action == null || bindingIndex < 0 || bindingIndex >= action.bindings.Count)
        {
            onComplete?.Invoke(false);
            return false;
        }

        action.Disable();
        _rebindOp = action.PerformInteractiveRebinding(bindingIndex)
            .WithControlsExcluding("<Mouse>/position")
            .WithControlsExcluding("<Pointer>/delta")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnCancel(op =>
            {
                action.Enable();
                CleanupRebind();
                onComplete?.Invoke(false);
            })
            .OnComplete(op =>
            {
                action.Enable();
                CleanupRebind();
                OnBindingsChanged?.Invoke();
                onComplete?.Invoke(true);
            })
            .Start();

        return true;
    }

    public void CancelRebind()
    {
        if (_rebindOp == null)
            return;
        _rebindOp.Cancel();
        CleanupRebind();
    }

    public void ResetBindingsToRemakeDefaults()
    {
        CancelRebind();
        if (_ownsGeneratedMap)
        {
            gameplay?.Disable();
            gameplay?.Dispose();
        }

        inputActionsAsset = null;
        BuildOrBindActionMap();
        if (isActiveAndEnabled)
            gameplay?.Enable();
        OnBindingsChanged?.Invoke();
    }

    public static string GetDefaultPromptLabel(string actionName, InputPromptDeviceFamily family)
    {
        string key = (actionName ?? string.Empty).Trim().ToLowerInvariant();
        if (family == InputPromptDeviceFamily.KeyboardMouse)
        {
            switch (key)
            {
                case "move": return "WASD";
                case "aim":
                case "aimstick":
                case "mouseposition": return "Mouse";
                case "attack": return "LMB";
                case "parry": return "RMB";
                case "dash":
                case "dodge": return "Space";
                case "artifact1":
                case "weapon1": return "1";
                case "artifact2":
                case "weapon2": return "2";
                case "interact": return "E";
                case "pause": return "Esc";
                case "skipdialogue": return "Hold Space / E";
                default: return actionName;
            }
        }

        bool ps = family == InputPromptDeviceFamily.PlayStation;
        switch (key)
        {
            case "move": return "L-Stick";
            case "aim":
            case "aimstick": return "R-Stick";
            case "attack": return ps ? "□" : "X";
            case "parry": return ps ? "○" : "B";
            case "dash":
            case "dodge": return ps ? "✕" : "A";
            case "artifact1":
            case "weapon1": return "LB";
            case "artifact2":
            case "weapon2": return "RB";
            case "interact": return ps ? "△" : "Y";
            case "pause": return "Menu";
            case "skipdialogue": return "Hold Interact";
            default: return actionName;
        }
    }

    public static PlayerBufferedAction ToRemake(BufferedActionType legacy)
    {
        switch (legacy)
        {
            case BufferedActionType.Attack:
                return PlayerBufferedAction.Attack;
            case BufferedActionType.Parry:
                return PlayerBufferedAction.Parry;
            case BufferedActionType.Dodge:
                return PlayerBufferedAction.Dash;
            default:
                return PlayerBufferedAction.None;
        }
    }

    public static BufferedActionType ToLegacy(PlayerBufferedAction remake)
    {
        switch (remake)
        {
            case PlayerBufferedAction.Attack:
                return BufferedActionType.Attack;
            case PlayerBufferedAction.Parry:
                return BufferedActionType.Parry;
            case PlayerBufferedAction.Dash:
                return BufferedActionType.Dodge;
            default:
                return BufferedActionType.None;
        }
    }

    void BuildOrBindActionMap()
    {
        _ownsGeneratedMap = true;

        if (inputActionsAsset != null)
        {
            InputActionMap map = inputActionsAsset.FindActionMap(gameplayMapName, throwIfNotFound: false);
            if (map != null)
            {
                gameplay = map;
                _ownsGeneratedMap = false;
                CacheActionsFromMap();
                return;
            }
        }

        gameplay = new InputActionMap("Gameplay");
        _ownsGeneratedMap = true;

        moveAction = gameplay.AddAction("Move", InputActionType.Value);
        moveAction.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        moveAction.AddBinding("<Gamepad>/leftStick");

        aimStickAction = gameplay.AddAction("AimStick", InputActionType.Value);
        aimStickAction.AddBinding("<Gamepad>/rightStick");

        mousePosAction = gameplay.AddAction("MousePosition", InputActionType.Value);
        mousePosAction.AddBinding("<Mouse>/position");

        // Attack: LMB / J / Xbox X / PS Square (buttonWest)
        attackAction = gameplay.AddAction("Attack", InputActionType.Button);
        attackAction.AddBinding("<Mouse>/leftButton");
        attackAction.AddBinding("<Keyboard>/j");
        attackAction.AddBinding("<Gamepad>/buttonWest");

        // Parry: RMB / K / Xbox B / PS Circle (buttonEast)
        parryAction = gameplay.AddAction("Parry", InputActionType.Button);
        parryAction.AddBinding("<Mouse>/rightButton");
        parryAction.AddBinding("<Keyboard>/k");
        parryAction.AddBinding("<Gamepad>/buttonEast");

        // Dash: Space (+ Shift convenience) / Xbox A / PS Cross (buttonSouth)
        dodgeAction = gameplay.AddAction("Dash", InputActionType.Button);
        dodgeAction.AddBinding("<Keyboard>/space");
        dodgeAction.AddBinding("<Keyboard>/leftShift");
        dodgeAction.AddBinding("<Gamepad>/buttonSouth");

        // Interact: E / Xbox Y / PS Triangle (buttonNorth)
        interactAction = gameplay.AddAction("Interact", InputActionType.Button);
        interactAction.AddBinding("<Keyboard>/e");
        interactAction.AddBinding("<Gamepad>/buttonNorth");

        // Pause: Esc / Gamepad Menu (start)
        pauseAction = gameplay.AddAction("Pause", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/escape");
        pauseAction.AddBinding("<Gamepad>/start");

        // §15.4 Artifact 1/2 = 1/2 + LB/RB
        weapon1Action = gameplay.AddAction("Artifact1", InputActionType.Button);
        weapon1Action.AddBinding("<Keyboard>/1");
        weapon1Action.AddBinding("<Gamepad>/leftShoulder");

        weapon2Action = gameplay.AddAction("Artifact2", InputActionType.Button);
        weapon2Action.AddBinding("<Keyboard>/2");
        weapon2Action.AddBinding("<Gamepad>/rightShoulder");
    }

    void CacheActionsFromMap()
    {
        moveAction = gameplay.FindAction("Move", throwIfNotFound: false);
        aimStickAction = gameplay.FindAction("AimStick", throwIfNotFound: false);
        mousePosAction = gameplay.FindAction("MousePosition", throwIfNotFound: false);
        attackAction = gameplay.FindAction("Attack", throwIfNotFound: false);
        parryAction = gameplay.FindAction("Parry", throwIfNotFound: false);
        dodgeAction = gameplay.FindAction("Dash", throwIfNotFound: false)
                      ?? gameplay.FindAction("Dodge", throwIfNotFound: false);
        interactAction = gameplay.FindAction("Interact", throwIfNotFound: false);
        pauseAction = gameplay.FindAction("Pause", throwIfNotFound: false);
        weapon1Action = gameplay.FindAction("Artifact1", throwIfNotFound: false)
                        ?? gameplay.FindAction("Weapon1", throwIfNotFound: false);
        weapon2Action = gameplay.FindAction("Artifact2", throwIfNotFound: false)
                        ?? gameplay.FindAction("Weapon2", throwIfNotFound: false);
    }

    InputAction FindAction(string actionName)
    {
        if (gameplay == null || string.IsNullOrWhiteSpace(actionName))
            return null;

        InputAction direct = gameplay.FindAction(actionName, throwIfNotFound: false);
        if (direct != null)
            return direct;

        string key = actionName.Trim().ToLowerInvariant();
        switch (key)
        {
            case "dodge": return dodgeAction;
            case "weapon1": return weapon1Action;
            case "weapon2": return weapon2Action;
            case "aim": return aimStickAction;
            case "skipdialogue": return interactAction;
            default: return null;
        }
    }

    void TickActiveDeviceFamily()
    {
        InputPromptDeviceFamily family = InputPromptDeviceFamily.KeyboardMouse;

        if (Gamepad.current != null &&
            (AimStick.sqrMagnitude > 0.01f ||
             dodgeAction.WasPressedThisFrame() ||
             attackAction.WasPressedThisFrame() ||
             parryAction.WasPressedThisFrame() ||
             interactAction.WasPressedThisFrame() ||
             pauseAction.WasPressedThisFrame() ||
             weapon1Action.WasPressedThisFrame() ||
             weapon2Action.WasPressedThisFrame() ||
             Gamepad.current.leftStick.ReadValue().sqrMagnitude > 0.01f))
        {
            family = ResolveGamepadFamily(Gamepad.current);
        }
        else if (Keyboard.current != null || Mouse.current != null)
        {
            family = InputPromptDeviceFamily.KeyboardMouse;
        }

        // Sticky: keep last gamepad family until KBM proves activity.
        if (family == InputPromptDeviceFamily.KeyboardMouse &&
            _lastFamily != InputPromptDeviceFamily.KeyboardMouse &&
            Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude < 0.1f &&
            (Keyboard.current == null || !AnyKeyboardGameplayKey()))
        {
            family = _lastFamily;
        }

        ActiveDeviceFamily = family;
        if (family != _lastFamily)
        {
            _lastFamily = family;
            OnActiveDeviceFamilyChanged?.Invoke(family);
        }
    }

    bool AnyKeyboardGameplayKey()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null)
            return false;
        return kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed ||
               kb.spaceKey.isPressed || kb.eKey.isPressed || kb.escapeKey.isPressed ||
               kb.digit1Key.isPressed || kb.digit2Key.isPressed ||
               kb.jKey.isPressed || kb.kKey.isPressed;
    }

    static InputPromptDeviceFamily ResolveGamepadFamily(Gamepad pad)
    {
        if (pad == null)
            return InputPromptDeviceFamily.GenericGamepad;

        string layout = pad.layout ?? string.Empty;
        string product = pad.description.product ?? string.Empty;
        string manufacturer = pad.description.manufacturer ?? string.Empty;
        string hay = (layout + " " + product + " " + manufacturer).ToLowerInvariant();

        if (hay.Contains("dualshock") || hay.Contains("dualsense") || hay.Contains("playstation") ||
            hay.Contains("sony") || hay.Contains("wireless controller"))
            return InputPromptDeviceFamily.PlayStation;

        if (hay.Contains("xbox") || hay.Contains("xinput") || hay.Contains("microsoft"))
            return InputPromptDeviceFamily.Xbox;

        return InputPromptDeviceFamily.GenericGamepad;
    }

    static string FormatControlDisplay(InputControl control, InputPromptDeviceFamily family)
    {
        if (control == null)
            return string.Empty;

        if (control.device is Keyboard || control.device is Mouse)
            return control.displayName;

        return GetDefaultPromptLabel(control.name, family == InputPromptDeviceFamily.KeyboardMouse
            ? InputPromptDeviceFamily.Xbox
            : family);
    }

    static bool RequireBinding(InputAction action, string label, bool logWarnings)
    {
        if (action != null && action.bindings.Count > 0)
            return true;
        if (logWarnings)
            Debug.LogWarning($"[PlayerInputReader] Missing bindings for '{label}'.", action?.actionMap?.asset);
        return false;
    }

    static bool BindingPathContains(InputAction action, string fragment)
    {
        if (action == null || string.IsNullOrEmpty(fragment))
            return false;
        ReadOnlyArray<InputBinding> bindings = action.bindings;
        for (int i = 0; i < bindings.Count; i++)
        {
            string path = bindings[i].effectivePath ?? bindings[i].path ?? string.Empty;
            if (path.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }
        return false;
    }

    void CleanupRebind()
    {
        _rebindOp?.Dispose();
        _rebindOp = null;
    }
}
