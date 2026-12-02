using TheLastSasak.EditorTools;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Idempotent generator for remake InputActionAsset (§36.1–36.2 / §15.4 / T-110).
/// Optional — PlayerInputReader embeds the same defaults when no asset is assigned.
/// </summary>
public static class GeneratePlayerInputActions
{
    public const string InputFolder = SasakEditorPaths.Root + "/Input";
    public const string AssetPath = InputFolder + "/IA_Player_Remake.inputactions";

    const string MenuPath = "The Last Sasak/Input/Generate Player Input Actions";

    [MenuItem(MenuPath)]
    public static void Generate()
    {
        SasakEditorPaths.EnsureFolder(InputFolder);

        InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetPath);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "IA_Player_Remake";
            AssetDatabase.CreateAsset(asset, AssetPath);
        }

        InputActionMap existing = asset.FindActionMap("Gameplay");
        if (existing != null)
            asset.RemoveActionMap(existing);

        InputActionMap gameplay = asset.AddActionMap("Gameplay");

        InputAction move = gameplay.AddAction("Move", InputActionType.Value);
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w")
            .With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a")
            .With("Right", "<Keyboard>/d");
        move.AddBinding("<Gamepad>/leftStick");

        gameplay.AddAction("AimStick", InputActionType.Value)
            .AddBinding("<Gamepad>/rightStick");

        gameplay.AddAction("MousePosition", InputActionType.Value)
            .AddBinding("<Mouse>/position");

        InputAction attack = gameplay.AddAction("Attack", InputActionType.Button);
        attack.AddBinding("<Mouse>/leftButton");
        attack.AddBinding("<Keyboard>/j");
        attack.AddBinding("<Gamepad>/buttonWest");

        InputAction parry = gameplay.AddAction("Parry", InputActionType.Button);
        parry.AddBinding("<Mouse>/rightButton");
        parry.AddBinding("<Keyboard>/k");
        parry.AddBinding("<Gamepad>/buttonEast");

        InputAction dash = gameplay.AddAction("Dash", InputActionType.Button);
        dash.AddBinding("<Keyboard>/space");
        dash.AddBinding("<Keyboard>/leftShift");
        dash.AddBinding("<Gamepad>/buttonSouth");

        InputAction interact = gameplay.AddAction("Interact", InputActionType.Button);
        interact.AddBinding("<Keyboard>/e");
        interact.AddBinding("<Gamepad>/buttonNorth");

        InputAction pause = gameplay.AddAction("Pause", InputActionType.Button);
        pause.AddBinding("<Keyboard>/escape");
        pause.AddBinding("<Gamepad>/start");

        InputAction a1 = gameplay.AddAction("Artifact1", InputActionType.Button);
        a1.AddBinding("<Keyboard>/1");
        a1.AddBinding("<Gamepad>/leftShoulder");

        InputAction a2 = gameplay.AddAction("Artifact2", InputActionType.Button);
        a2.AddBinding("<Keyboard>/2");
        a2.AddBinding("<Gamepad>/rightShoulder");

        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log(
            $"[{nameof(GeneratePlayerInputActions)}] Wrote {AssetPath}. " +
            "Assign on PlayerInputReader.inputActionsAsset (optional). " +
            "KBM: WASD/Mouse/LMB/RMB/Space/1/2/E/Esc. " +
            "Pad: L-Stick/R-Stick/X□/B○/A✕/LB/RB/Y△/Menu. Skip Dialogue = Hold Space|E / Hold Interact.");
    }
}
