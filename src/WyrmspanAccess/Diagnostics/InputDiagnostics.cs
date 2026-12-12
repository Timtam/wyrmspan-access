using MonsterCouch.Wyrmspan.Shared;
using UnityEngine;
using WyrmspanAccess.Input;
using WyrmspanAccess.Speech;

namespace WyrmspanAccess.Diagnostics;

/// <summary>
/// Development aid: writes the game's Rewired setup (controller maps, bindings, custom controller
/// types) to the log once, and F11 switches the game's own gamepad mode on for testing.
/// </summary>
internal static class InputDiagnostics
{
    private static bool _done;

    public static WyrmspanInputManager Manager => Object.FindObjectOfType<WyrmspanInputManager>();

    public static void Tick()
    {
        if (!_done)
            DumpOnce();

        if (Keys.Pressed(KeyCode.F11) && (UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl)))
        {
            Input.KeyboardBridge.ArrowsOnDPad = !Input.KeyboardBridge.ArrowsOnDPad;
            ScreenReader.SayTransient(Input.KeyboardBridge.ArrowsOnDPad ? "Arrows on d-pad" : "Arrows on stick");
            return;
        }

        if (Keys.Pressed(KeyCode.F11))
        {
            WyrmspanInputManager manager = Manager;
            if (manager == null)
            {
                ScreenReader.SayTransient("No input manager");
                return;
            }

            manager.SetJoystickState(true, true);
            Plugin.Logger.LogInfo($"[Input] SetJoystickState(true, true): control type now {WyrmspanInputManager.GameControlType}");
            ScreenReader.SayTransient($"Gamepad mode: {WyrmspanInputManager.GameControlType}");
        }
    }

    private static void DumpOnce()
    {
        WyrmspanInputManager manager = Manager;
        Rewired.Player player = manager == null ? null : manager.GetPlayer();
        if (player == null)
            return;

        _done = true;
        Plugin.Logger.LogInfo($"[Input] player id={player.id} name={player.name}, control type={WyrmspanInputManager.GameControlType}, " +
            $"hasKeyboard={player.controllers.hasKeyboard}, joysticks={player.controllers.joystickCount}, custom={player.controllers.customControllerCount}");

        var maps = new Il2CppSystem.Collections.Generic.List<Rewired.ControllerMap>();
        player.controllers.maps.GetAllMaps(maps);
        for (int i = 0; i < maps.Count; i++)
            DumpMap(maps[i]);

        // Rewired keeps its actions in a list with ids from 0; the ids are probed until a gap of 50.
        var names = new System.Collections.Generic.List<string>();
        for (int id = 0, misses = 0; misses < 50; id++)
        {
            Rewired.InputAction action = Rewired.ReInput.mapping.GetAction(id);
            if (action == null)
            {
                misses++;
                continue;
            }

            misses = 0;
            names.Add($"{action.name}#{id}");
        }

        // Custom controller types: source ids are probed the same way.
        for (int id = 0; id < 10; id++)
        {
            Rewired.CustomController custom = Rewired.ReInput.controllers.CreateCustomController(id);
            if (custom == null)
                continue;
            Plugin.Logger.LogInfo($"[Input] custom controller type #{id}: {custom.name}, buttons={custom.buttonCount}, axes={custom.axisCount}");
            for (int layout = 0; layout < 3; layout++)
            {
                for (int category = 0; category < 4; category++)
                {
                    Rewired.ControllerMap template = Rewired.ReInput.mapping.GetControllerMapInstance(custom, category, layout);
                    if (template != null)
                        DumpMap(template);
                }
            }

            for (int i = 0; i < custom.buttonCount; i++)
                Plugin.Logger.LogInfo($"[Input]   button {i}: id={custom.Buttons[i].elementIdentifier.id} {custom.Buttons[i].elementIdentifier.name}");
            for (int i = 0; i < custom.axisCount; i++)
                Plugin.Logger.LogInfo($"[Input]   axis {i}: id={custom.Axes[i].elementIdentifier.id} {custom.Axes[i].elementIdentifier.name}");
            Rewired.ReInput.controllers.DestroyCustomController(custom);
        }

        Plugin.Logger.LogInfo($"[Input] actions: {string.Join(", ", names)}");
    }

    private static void DumpMap(Rewired.ControllerMap map)
    {
        Plugin.Logger.LogInfo($"[Input] map '{map.name}' type={map.controllerType} controller={map.controllerId} enabled={map.enabled} " +
            $"category={map.categoryId} layout={map.layoutId} elements={map.elementMapCount}");
        foreach (Rewired.ActionElementMap element in map.GetElementMaps())
        {
            Plugin.Logger.LogInfo($"[Input]   {element.actionDescriptiveName} (#{element.actionId}) <- {element.elementIdentifierName} " +
                $"key={element.keyboardKeyCode} modifier={element.modifierKey1} enabled={element.enabled}");
        }
    }
}
