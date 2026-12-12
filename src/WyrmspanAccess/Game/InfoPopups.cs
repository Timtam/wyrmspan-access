using MonsterCouch.Wyrmspan.Game;
using UnityEngine;

namespace WyrmspanAccess.Game;

/// <summary>
/// The "Your Turn" and "New Round" popups only show what the mod already announces, but wait for a
/// click. The mod dismisses them after a short moment so the player can act right away.
/// </summary>
internal static class InfoPopups
{
    private const float ShowTime = 1.2f;

    private static NewTurnPopupView _turn;
    private static NewRoundPopupView _round;
    private static float _nextSearch;
    private static float _turnSince = -1f;
    private static float _roundSince = -1f;

    public static void Tick()
    {
        if (Time.realtimeSinceStartup >= _nextSearch && (_turn == null || _round == null))
        {
            _nextSearch = Time.realtimeSinceStartup + 2f;
            _turn ??= Object.FindObjectOfType<NewTurnPopupView>();
            _round ??= Object.FindObjectOfType<NewRoundPopupView>();
        }

        if (_turn != null)
        {
            // The popup shows on the player's own turns; make sure the turn was announced.
            if (_turnSince < 0f && _turn.IsAwaitingDismiss)
                GameWatcher.EnsureYourTurnAnnounced();
            _turnSince = Check(_turn.IsAwaitingDismiss, _turnSince, () => _turn.Dismiss(), "turn");
        }
        if (_round != null)
            _roundSince = Check(_round.IsAwaitingDismiss, _roundSince, () => _round.Dismiss(), "round");
    }

    private static float Check(bool waiting, float since, System.Action dismiss, string name)
    {
        if (!waiting)
            return -1f;
        if (since < 0f)
            return Time.realtimeSinceStartup;
        if (Time.realtimeSinceStartup - since < ShowTime)
            return since;
        Plugin.Logger.LogInfo($"[Popup] dismissing {name} popup");
        dismiss();
        return -1f;
    }
}
