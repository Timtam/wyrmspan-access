using MonsterCouch.Wyrmspan.Game;
using MonsterCouch.Wyrmspan.Model;
using UnityEngine;
using WyrmspanAccess.Speech;

namespace WyrmspanAccess.Game;

/// <summary>
/// Says which cave of the sanctuary is shown when it changes (W and S switch caves, placing a card
/// can switch too), so that the player knows where Enter will place a dragon.
/// </summary>
internal static class CaveWatcher
{
    private static SanctuaryCaveSwitchInput _switcher;
    private static float _nextSearch;
    private static CaveType _visible = CaveType.None;

    /// <summary>The cave the sanctuary shows, or None before a game.</summary>
    public static CaveType Visible => _visible;

    public static void Tick()
    {
        if (_switcher == null)
        {
            if (Time.realtimeSinceStartup < _nextSearch)
                return;
            _nextSearch = Time.realtimeSinceStartup + 2f;
            _switcher = Object.FindObjectOfType<SanctuaryCaveSwitchInput>();
            _visible = CaveType.None;
            if (_switcher == null)
                return;
        }

        CaveType cave;
        try
        {
            var tracker = _switcher._visibleCaveTracker;
            if (tracker == null)
                return;
            cave = tracker.Value;
        }
        catch (System.Exception)
        {
            _switcher = null;
            return;
        }

        if (cave == _visible)
            return;
        bool first = _visible == CaveType.None;
        _visible = cave;
        if (first || cave == CaveType.None)
            return;

        PlayerModel me = GameReader.Me;
        string text = GameText.CaveName(cave);
        if (me != null)
            text += ", " + Zones.CaveSummary(me, cave);
        Plugin.Logger.LogInfo($"[Cave] {text}");
        ScreenReader.Say(text);
        UI.DecisionAnnouncer.MarkSpoken();
    }
}
