using UnityEngine;
using UnityEngine.EventSystems;
using WyrmspanAccess.Speech;

namespace WyrmspanAccess.UI;

/// <summary>
/// Speaks the control the EventSystem selects (keyboard, gamepad or the game itself) whenever the
/// selection changes. First, game-independent version: screen names and game-specific
/// descriptions follow once the panel system is hooked.
/// </summary>
internal static class FocusAnnouncer
{
    private static int _lastSelectedId;

    public static GameObject Selected => EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;

    /// <summary>Call once per frame.</summary>
    public static void Tick()
    {
        // An arrow press may still be corrected (wrapped around a row); speak only where it ends.
        if (Input.SpatialNavigator.Pending)
            return;
        GameObject selected = Selected;
        int id = selected == null ? 0 : selected.GetInstanceID();
        if (id == _lastSelectedId)
            return;

        _lastSelectedId = id;
        if (selected == null)
            return;

        Plugin.Logger.LogInfo($"[Focus] {UiText.PathOf(selected)}");
        // Queued behind a decision header that was spoken in the same moment.
        ScreenReader.SayTransient(Text(selected), interrupt: Time.frameCount - DecisionAnnouncer.SpokeInFrame > 10);
    }

    /// <summary>Game cards and cave spaces are described from the model, everything else from its texts.</summary>
    private static string Text(GameObject selected) =>
        Game.SetupKeys.Describe(selected) ?? (Game.CardFocus.Describe(selected) ?? UiText.Describe(selected)) + Input.AreaNavigator.Position(selected);

    /// <summary>Speaks the current selection again.</summary>
    public static void Repeat(bool queued = false)
    {
        GameObject selected = Selected;
        if (selected != null)
            ScreenReader.SayTransient(Text(selected), interrupt: !queued);
    }
}
