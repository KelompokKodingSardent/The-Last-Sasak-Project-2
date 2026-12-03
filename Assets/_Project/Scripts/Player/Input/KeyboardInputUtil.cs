using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// KeyCode helpers for the new Input System only (no legacy Input Manager).
/// Prefer <see cref="PlayerInputReader"/> for gameplay actions.
/// </summary>
public static class KeyboardInputUtil
{
    // Unity aliases LeftApple↔LeftCommand and RightApple↔RightCommand to the same ints.
    const int LeftCommandOrApple = (int)KeyCode.LeftCommand;
    const int RightCommandOrApple = (int)KeyCode.RightCommand;

    public static bool WasPressedThisFrame(KeyCode keyCode)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return false;

        if (!TryMapKeyCode(keyCode, out Key key))
            return false;

        return keyboard[key].wasPressedThisFrame;
    }

    public static bool TryMapKeyCode(KeyCode keyCode, out Key key)
    {
        int code = (int)keyCode;
        if (code == LeftCommandOrApple)
        {
            key = Key.LeftCommand;
            return true;
        }

        if (code == RightCommandOrApple)
        {
            key = Key.RightCommand;
            return true;
        }

        switch (keyCode)
        {
            case KeyCode.None:
                key = Key.None;
                return false;
            case KeyCode.Return:
            case KeyCode.KeypadEnter:
                key = Key.Enter;
                return true;
            case KeyCode.Alpha0:
            case KeyCode.Keypad0:
                key = Key.Digit0;
                return true;
            case KeyCode.Alpha1:
            case KeyCode.Keypad1:
                key = Key.Digit1;
                return true;
            case KeyCode.Alpha2:
            case KeyCode.Keypad2:
                key = Key.Digit2;
                return true;
            case KeyCode.Alpha3:
            case KeyCode.Keypad3:
                key = Key.Digit3;
                return true;
            case KeyCode.Alpha4:
            case KeyCode.Keypad4:
                key = Key.Digit4;
                return true;
            case KeyCode.Alpha5:
            case KeyCode.Keypad5:
                key = Key.Digit5;
                return true;
            case KeyCode.Alpha6:
            case KeyCode.Keypad6:
                key = Key.Digit6;
                return true;
            case KeyCode.Alpha7:
            case KeyCode.Keypad7:
                key = Key.Digit7;
                return true;
            case KeyCode.Alpha8:
            case KeyCode.Keypad8:
                key = Key.Digit8;
                return true;
            case KeyCode.Alpha9:
            case KeyCode.Keypad9:
                key = Key.Digit9;
                return true;
            case KeyCode.LeftControl:
                key = Key.LeftCtrl;
                return true;
            case KeyCode.RightControl:
                key = Key.RightCtrl;
                return true;
            case KeyCode.AltGr:
                key = Key.AltGr;
                return true;
            default:
                return System.Enum.TryParse(keyCode.ToString(), ignoreCase: true, out key) && key != Key.None;
        }
    }
}
