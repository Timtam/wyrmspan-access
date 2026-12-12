using System;
using MonsterCouch.Wyrmspan.Shared;
using Rewired;

namespace WyrmspanAccess.Input;

/// <summary>
/// A Rewired custom controller of the game's own QA type (source id 0, "CustomController0"), whose
/// map binds every UI action of the game. Feeding it and switching the game to gamepad mode lets
/// the keyboard drive the game's gamepad UI: screens select a default element, navigation follows
/// the console rules, and every action behaves as on a controller.
/// </summary>
internal static class VirtualGamepad
{
    private const int SourceId = 0;
    private const int Category = 0;
    private const int Layout = 0;

    private static CustomController _controller;
    private static bool _attempted;

    public static bool IsActive => _controller != null;

    /// <summary>Creates the controller once the game's Rewired player exists. Safe to call every frame.</summary>
    public static void EnsureCreated()
    {
        if (_attempted)
            return;

        WyrmspanInputManager manager = UnityEngine.Object.FindObjectOfType<WyrmspanInputManager>();
        Player player = manager == null ? null : manager.GetPlayer();
        if (player == null)
            return;

        _attempted = true;
        try
        {
            CustomController controller = ReInput.controllers.CreateCustomController(SourceId, "WyrmspanAccess");
            if (controller == null)
            {
                Plugin.Logger.LogError("[Gamepad] could not create the virtual controller");
                return;
            }

            player.controllers.AddController(controller, true);
            ControllerMap map = player.controllers.maps.GetMap(controller, Category, Layout);
            if (map == null)
            {
                ControllerMap template = ReInput.mapping.GetControllerMapInstance(controller, Category, Layout);
                if (template != null)
                    player.controllers.maps.AddMap(controller, template, true);
                map = player.controllers.maps.GetMap(controller, Category, Layout);
            }

            if (map == null || map.elementMapCount == 0)
            {
                Plugin.Logger.LogError("[Gamepad] the game has no controller map for the virtual controller");
                player.controllers.RemoveController(controller);
                ReInput.controllers.DestroyCustomController(controller);
                return;
            }

            map.enabled = true;
            _controller = controller;
            Plugin.Logger.LogInfo($"[Gamepad] virtual controller id={controller.id} with {map.elementMapCount} bindings");

            SetGameKeyboardEnabled(player, false);
            SwitchToGamepad(manager);
        }
        catch (Exception e)
        {
            Plugin.Logger.LogError($"[Gamepad] setup failed: {e}");
            _controller = null;
        }
    }

    /// <summary>Puts the game back into gamepad mode, e.g. after the mouse took over.</summary>
    public static void ForceGamepadMode()
    {
        if (!IsActive || WyrmspanInputManager.GameControlType == GameControlType.Gamepad)
            return;
        WyrmspanInputManager manager = UnityEngine.Object.FindObjectOfType<WyrmspanInputManager>();
        if (manager == null)
            return;
        SwitchToGamepad(manager);
    }

    /// <summary>
    /// The game switches its mode when Rewired reports a joystick as the active controller; a custom
    /// controller does not count, so the mod sets the mode and raises the game's change event itself.
    /// </summary>
    private static void SwitchToGamepad(WyrmspanInputManager manager)
    {
        manager.SetJoystickState(true, true);
        if (WyrmspanInputManager.GameControlType != GameControlType.Gamepad)
        {
            WyrmspanInputManager.GameControlType = GameControlType.Gamepad;
            manager.ControllerChanged?.Invoke(GameControlType.Gamepad);
        }

        Plugin.Logger.LogInfo($"[Gamepad] control type: {WyrmspanInputManager.GameControlType}");
    }

    public static void SetButton(int elementId, bool pressed) => _controller?.SetButtonValueById(elementId, pressed);

    public static void SetAxis(int elementId, float value) => _controller?.SetAxisValueById(elementId, value);

    /// <summary>
    /// The game's own keyboard bindings (arrows switch caves, Escape opens the menu) would collide
    /// with the mod's keys, so they are disabled while the mod translates the keyboard.
    /// </summary>
    private static void SetGameKeyboardEnabled(Player player, bool enabled)
    {
        var maps = new Il2CppSystem.Collections.Generic.List<ControllerMap>();
        player.controllers.maps.GetAllMaps(maps);
        for (int i = 0; i < maps.Count; i++)
        {
            if (maps[i].controllerType == ControllerType.Keyboard)
                maps[i].enabled = enabled;
        }

        Plugin.Logger.LogInfo($"[Gamepad] game keyboard bindings {(enabled ? "enabled" : "disabled")}");
    }

    /// <summary>Element ids of the QA controller (see the [Input] dump of InputDiagnostics).</summary>
    internal static class Buttons
    {
        public const int Submit = 4;
        public const int Cancel = 5;
        public const int CloseWindow = 6;
        public const int Skip = 7;
        public const int Menu = 8;
        public const int DPadRight = 9;
        public const int DPadLeft = 10;
        public const int DPadUp = 11;
        public const int DPadDown = 12;
        public const int PreviousTab = 13;
        public const int NextTab = 14;
        public const int ToggleOverview = 16;
        public const int Explore = 18;
    }

    internal static class Axes
    {
        public const int Horizontal = 0;
        public const int Vertical = 1;
        public const int SwitchCave = 15;
    }
}
