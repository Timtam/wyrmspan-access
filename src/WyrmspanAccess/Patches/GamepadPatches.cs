using HarmonyLib;
using MonsterCouch.Wyrmspan.Shared;
using WyrmspanAccess.Input;

namespace WyrmspanAccess.Patches;

/// <summary>
/// The game only counts real joysticks as "a controller is connected". The mod's virtual gamepad
/// is a Rewired custom controller, so this reports a controller while it is active.
/// </summary>
[HarmonyPatch(typeof(WyrmspanInputManager), nameof(WyrmspanInputManager.HasAnyJoystickController))]
internal static class HasAnyJoystickControllerPatch
{
    private static void Postfix(ref bool __result)
    {
        if (VirtualGamepad.IsActive)
            __result = true;
    }
}
