using UnityEngine;
using UnityEngine.EventSystems;

namespace WyrmspanAccess.Input;

/// <summary>
/// Turns off the EventSystem's mouse input while the keyboard is used. A resting mouse pointer
/// would otherwise keep hover previews open (for example the Dragon Guild when the pointer sits in
/// the top left corner). Mouse input comes back as soon as the mouse moves.
/// </summary>
internal static class MouseGuard
{
    private const float MoveThreshold = 15f;

    private static bool _disabled;
    private static Vector3 _mouseAtDisable;

    public static void KeyboardUsed()
    {
        var module = Module;
        if (module == null || _disabled)
            return;
        module.allowMouseInput = false;
        _disabled = true;
        _mouseAtDisable = UnityEngine.Input.mousePosition;
        Plugin.Logger.LogInfo("[Input] mouse input off while the keyboard is used");
    }

    public static void Tick()
    {
        if (!_disabled)
            return;
        if ((UnityEngine.Input.mousePosition - _mouseAtDisable).sqrMagnitude < MoveThreshold * MoveThreshold)
            return;
        var module = Module;
        if (module != null)
            module.allowMouseInput = true;
        _disabled = false;
        Plugin.Logger.LogInfo("[Input] mouse moved, mouse input on again");
    }

    private static Rewired.Integration.UnityUI.RewiredStandaloneInputModule Module =>
        EventSystem.current == null ? null : EventSystem.current.currentInputModule?.TryCast<Rewired.Integration.UnityUI.RewiredStandaloneInputModule>();
}
