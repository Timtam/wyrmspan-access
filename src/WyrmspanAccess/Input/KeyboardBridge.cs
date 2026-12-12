using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace WyrmspanAccess.Input;

/// <summary>
/// Translates the keyboard into presses of the virtual gamepad. Every press is held for at least
/// <see cref="MinimumHoldFrames"/> frames so that Rewired sees short taps. Nothing is translated
/// while a text field has focus.
/// </summary>
internal static class KeyboardBridge
{
    private const int MinimumHoldFrames = 2;

    private sealed class Binding
    {
        public KeyCode Key;
        public bool Shift;
        public int Button;
        public int FramesLeft;
    }

    /// <summary>Keyboard layout, first version (gamepad action in brackets).</summary>
    private static readonly List<Binding> ButtonBindings = new()
    {
        new Binding { Key = KeyCode.Return, Button = VirtualGamepad.Buttons.Submit },
        new Binding { Key = KeyCode.KeypadEnter, Button = VirtualGamepad.Buttons.Submit },
        new Binding { Key = KeyCode.Escape, Button = VirtualGamepad.Buttons.Cancel },
        new Binding { Key = KeyCode.Backspace, Button = VirtualGamepad.Buttons.CloseWindow },
        new Binding { Key = KeyCode.Space, Button = VirtualGamepad.Buttons.Skip },
        new Binding { Key = KeyCode.F10, Button = VirtualGamepad.Buttons.Menu },
        new Binding { Key = KeyCode.UpArrow, Button = VirtualGamepad.Buttons.DPadUp },
        new Binding { Key = KeyCode.DownArrow, Button = VirtualGamepad.Buttons.DPadDown },
        new Binding { Key = KeyCode.LeftArrow, Button = VirtualGamepad.Buttons.DPadLeft },
        new Binding { Key = KeyCode.RightArrow, Button = VirtualGamepad.Buttons.DPadRight },
        new Binding { Key = KeyCode.Tab, Button = VirtualGamepad.Buttons.NextTab },
        new Binding { Key = KeyCode.Tab, Shift = true, Button = VirtualGamepad.Buttons.PreviousTab },
        new Binding { Key = KeyCode.O, Button = VirtualGamepad.Buttons.ToggleOverview },
        new Binding { Key = KeyCode.E, Button = VirtualGamepad.Buttons.Explore },
    };

    /// <summary>W and S switch the cave (an axis on the controller).</summary>
    private static int _caveFrames;
    private static float _caveValue;

    /// <summary>Keys the mod handled itself this press; they reach the gamepad only after being released.</summary>
    private static readonly HashSet<KeyCode> Swallowed = new();

    /// <summary>Keeps a key the mod handled from reaching the game until it is released.</summary>
    public static void Swallow(KeyCode key) => Swallowed.Add(key);

    private static bool KeyDown(KeyCode key) => !Swallowed.Contains(key) && UnityEngine.Input.GetKeyDown(key);

    private static bool KeyHeld(KeyCode key) => !Swallowed.Contains(key) && UnityEngine.Input.GetKey(key);

    public static void Tick()
    {
        if (!VirtualGamepad.IsActive)
            return;

        Swallowed.RemoveWhere(key => !UnityEngine.Input.GetKey(key) && !UnityEngine.Input.GetKeyDown(key));

        if (TextFieldHasFocus())
        {
            ReleaseAll();
            return;
        }

        bool shift = UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
        bool anyPressed = false;
        foreach (Binding binding in ButtonBindings)
        {
            if (binding.Shift == shift && KeyDown(binding.Key))
            {
                binding.FramesLeft = MinimumHoldFrames;
                anyPressed = true;
            }
        }

        // A button is down while its key is held or its minimum hold lasts; several bindings can share one.
        var down = new Dictionary<int, bool>();
        foreach (Binding binding in ButtonBindings)
        {
            bool held = binding.FramesLeft > 0 || (binding.Shift == shift && KeyHeld(binding.Key));
            if (binding.FramesLeft > 0)
                binding.FramesLeft--;
            down[binding.Button] = (down.TryGetValue(binding.Button, out bool other) && other) || held;
        }

        if (UnityEngine.Input.GetKeyDown(KeyCode.W))
            (_caveValue, _caveFrames, anyPressed) = (1f, MinimumHoldFrames, true);
        else if (UnityEngine.Input.GetKeyDown(KeyCode.S))
            (_caveValue, _caveFrames, anyPressed) = (-1f, MinimumHoldFrames, true);

        if (anyPressed)
            VirtualGamepad.ForceGamepadMode();

        foreach (KeyValuePair<int, bool> button in down)
            VirtualGamepad.SetButton(button.Key, button.Value);

        VirtualGamepad.SetAxis(VirtualGamepad.Axes.SwitchCave, _caveFrames > 0 ? _caveValue : 0f);
        if (_caveFrames > 0)
            _caveFrames--;
    }

    private static void ReleaseAll()
    {
        foreach (Binding binding in ButtonBindings)
        {
            binding.FramesLeft = 0;
            VirtualGamepad.SetButton(binding.Button, false);
        }

        _caveFrames = 0;
        VirtualGamepad.SetAxis(VirtualGamepad.Axes.SwitchCave, 0f);
    }

    private static bool TextFieldHasFocus()
    {
        GameObject selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
        if (selected == null)
            return false;
        TMPro.TMP_InputField field = selected.GetComponent<TMPro.TMP_InputField>();
        return field != null && field.isFocused;
    }
}
