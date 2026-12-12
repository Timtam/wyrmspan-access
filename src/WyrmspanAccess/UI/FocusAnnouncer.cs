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
        GameObject selected = Selected;
        int id = selected == null ? 0 : selected.GetInstanceID();
        if (id == _lastSelectedId)
            return;

        _lastSelectedId = id;
        if (selected == null)
            return;

        Plugin.Logger.LogInfo($"[Focus] {UiText.PathOf(selected)}");
        ScreenReader.SayTransient(UiText.Describe(selected));
    }

    /// <summary>Speaks the current selection again.</summary>
    public static void Repeat()
    {
        GameObject selected = Selected;
        if (selected != null)
            ScreenReader.SayTransient(UiText.Describe(selected));
    }
}
