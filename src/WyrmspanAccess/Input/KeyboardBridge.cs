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
        new Binding { Key = KeyCode.M, Button = VirtualGamepad.Buttons.DPadUp },
        new Binding { Key = KeyCode.H, Button = VirtualGamepad.Buttons.DPadDown },
        new Binding { Key = KeyCode.Tab, Button = VirtualGamepad.Buttons.NextTab },
        new Binding { Key = KeyCode.Tab, Shift = true, Button = VirtualGamepad.Buttons.PreviousTab },
        new Binding { Key = KeyCode.O, Button = VirtualGamepad.Buttons.ToggleOverview },
        new Binding { Key = KeyCode.E, Button = VirtualGamepad.Buttons.Explore },
    };

    /// <summary>Development switch (Ctrl+F11): arrows on the left stick (default) or on the d-pad.</summary>
    public static bool ArrowsOnDPad;

    /// <summary>The arrow keys move the UI selection through the left stick (UIHorizontal, UIVertical).</summary>
    private static int _stickFrames;
    private static float _stickX, _stickY;

    /// <summary>W and S switch the cave (an axis on the controller).</summary>
    private static int _caveFrames;
    private static float _caveValue;

    /// <summary>Keys the mod handled itself this press; they reach the gamepad only after being released.</summary>
    private static readonly HashSet<KeyCode> Swallowed = new();

    /// <summary>Keeps a key the mod handled from reaching the game until it is released.</summary>
    public static void Swallow(KeyCode key) => Swallowed.Add(key);

    /// <summary>Presses the game's "go to the sanctuary" button (as M does).</summary>
    public static void PressSanctuary()
    {
        foreach (Binding binding in ButtonBindings)
        {
            if (binding.Button == VirtualGamepad.Buttons.DPadUp)
                binding.FramesLeft = MinimumHoldFrames;
        }
    }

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

        if (ArrowsOnDPad)
        {
            anyPressed |= DPad(KeyCode.LeftArrow, VirtualGamepad.Buttons.DPadLeft, down);
            anyPressed |= DPad(KeyCode.RightArrow, VirtualGamepad.Buttons.DPadRight, down);
            anyPressed |= DPad(KeyCode.UpArrow, VirtualGamepad.Buttons.DPadUp, down);
            anyPressed |= DPad(KeyCode.DownArrow, VirtualGamepad.Buttons.DPadDown, down);
        }
        else if (KeyDown(KeyCode.LeftArrow))
            Stick(-1f, 0f, ref anyPressed);
        else if (KeyDown(KeyCode.RightArrow))
            Stick(1f, 0f, ref anyPressed);
        else if (KeyDown(KeyCode.UpArrow))
            Stick(0f, 1f, ref anyPressed);
        else if (KeyDown(KeyCode.DownArrow))
            Stick(0f, -1f, ref anyPressed);

        MouseGuard.Tick();
        if (anyPressed)
        {
            VirtualGamepad.ForceGamepadMode();
            MouseGuard.KeyboardUsed();
        }

        bool stick = _stickFrames > 0;
        VirtualGamepad.SetAxis(VirtualGamepad.Axes.Horizontal, stick ? _stickX : 0f);
        VirtualGamepad.SetAxis(VirtualGamepad.Axes.Vertical, stick ? _stickY : 0f);
        if (_stickFrames > 0)
            _stickFrames--;

        foreach (KeyValuePair<int, bool> button in down)
            VirtualGamepad.SetButton(button.Key, button.Value);

        VirtualGamepad.SetAxis(VirtualGamepad.Axes.SwitchCave, _caveFrames > 0 ? _caveValue : 0f);
        if (_caveFrames > 0)
            _caveFrames--;
    }

    private static void Stick(float x, float y, ref bool anyPressed)
    {
        (_stickX, _stickY, _stickFrames, anyPressed) = (x, y, MinimumHoldFrames, true);
        SpatialNavigator.ArrowPressed(new Vector2(x, y));
    }

    private static readonly Dictionary<int, int> DPadFrames = new();

    private static bool DPad(KeyCode key, int button, Dictionary<int, bool> down)
    {
        bool pressed = KeyDown(key);
        if (pressed)
            DPadFrames[button] = MinimumHoldFrames;
        DPadFrames.TryGetValue(button, out int frames);
        bool held = frames > 0 || KeyHeld(key);
        if (frames > 0)
            DPadFrames[button] = frames - 1;
        down[button] = (down.TryGetValue(button, out bool other) && other) || held;
        return pressed;
    }

    private static void ReleaseAll()
    {
        foreach (Binding binding in ButtonBindings)
        {
            binding.FramesLeft = 0;
            VirtualGamepad.SetButton(binding.Button, false);
        }

        _caveFrames = 0;
        _stickFrames = 0;
        VirtualGamepad.SetAxis(VirtualGamepad.Axes.Horizontal, 0f);
        VirtualGamepad.SetAxis(VirtualGamepad.Axes.Vertical, 0f);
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
