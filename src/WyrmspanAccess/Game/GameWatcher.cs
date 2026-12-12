using System.Collections.Generic;
using MonsterCouch.Wyrmspan.Model;
using UnityEngine;
using WyrmspanAccess.Localization;
using WyrmspanAccess.Speech;

namespace WyrmspanAccess.Game;

/// <summary>
/// Announces the flow of the game from the model: new rounds, whose turn it is, and what the other
/// players did on their turns. Polled a few times per second.
/// </summary>
internal static class GameWatcher
{
    private const float Interval = 0.25f;

    private static float _nextCheck;
    private static GameModel _model;
    private static int _round = -1;
    private static PlayerID _turnOwner = PlayerID.None;
    private static GamePhaseType _phase = GamePhaseType.None;
    private static readonly Dictionary<PlayerID, string> LastActions = new();

    public static void Tick()
    {
        if (Time.realtimeSinceStartup < _nextCheck)
            return;
        _nextCheck = Time.realtimeSinceStartup + Interval;

        GameModel model = GameReader.Model;
        if (model == null)
            return;

        int currentRound = model.RoundTrackerModel?.CurrentRoundToDisplay ?? -1;
        if (_model == null || (_model.Pointer != model.Pointer && currentRound < _round))
        {
            // The first game model seen, or a new game: remember the state without announcing it.
            _model = model;
            Remember(model);
            return;
        }

        // The game replaces its model object during play (undo, bot turns); keep comparing values.
        if (_model.Pointer != model.Pointer)
            Plugin.Logger.LogInfo("[Game] model object replaced");
        _model = model;

        foreach (PlayerModel player in GameReader.Players)
        {
            string key = TurnSummary.Key(player);
            LastActions.TryGetValue(player.PlayerID, out string old);
            if (key == old)
                continue;
            LastActions[player.PlayerID] = key;
            if (key.Length == 0 || GameReader.IsHuman(player))
                continue;
            string summary = TurnSummary.Describe(player);
            if (summary.Length > 0)
            {
                Plugin.Logger.LogInfo($"[Turn] {summary}");
                ScreenReader.Say(summary, interrupt: false);
            }
        }

        RoundTrackerModel tracker = model.RoundTrackerModel;
        int round = tracker?.CurrentRoundToDisplay ?? -1;
        if (round != _round)
        {
            if (_round > 0 && round > _round)
            {
                string scoring = RoundScoring(tracker, _round - 1);
                if (scoring.Length > 0)
                {
                    Plugin.Logger.LogInfo($"[Round] {scoring}");
                    ScreenReader.Say(scoring, interrupt: false);
                }
            }

            _round = round;
            // After the last round the counter moves past the end; the game over announcement follows.
            if (round > 0 && round <= tracker.RoundsCount)
            {
                string text = Loc.Get("round.status", round, tracker.RoundsCount);
                Plugin.Logger.LogInfo($"[Round] {text}");
                ScreenReader.Say(text, interrupt: false);
            }
        }

        if (model.Phase != _phase)
        {
            _phase = model.Phase;
            if (_phase == GamePhaseType.EndGame)
                ScreenReader.Say(Loc.Get("game.over", Standings()), interrupt: false);
        }

        PlayerID owner = model.TurnOwnerID;
        if (owner != _turnOwner)
        {
            _turnOwner = owner;
            PlayerModel player = GameReader.ById(owner);
            // The other players' turns are announced by what they did; the model switches the turn
            // owner only after a bot's action is already known, so "X's turn" would come too late.
            if (player != null && GameReader.IsHuman(player) && model.Phase != GamePhaseType.SetupCardsAndItems
                && model.Phase != GamePhaseType.EndGame)
            {
                EnsureYourTurnAnnounced();
            }
        }
    }

    /// <summary>"Round 1 scored: 1st Lady Pepper Bot (2) 4 points, ..." for a scored round objective.</summary>
    private static float _yourTurnAt = -100f;

    private static void SayYourTurn(PlayerModel me)
    {
        _yourTurnAt = Time.realtimeSinceStartup;
        string text = Loc.Get("turn.yours", GameReader.Count(me, ItemType.Coin));
        Plugin.Logger.LogInfo($"[Turn] {text}");
        ScreenReader.Say(text, interrupt: false);
    }

    /// <summary>Called when the game shows its "Your Turn" popup; announces the turn unless that just happened.</summary>
    public static void EnsureYourTurnAnnounced()
    {
        PlayerModel me = GameReader.Me;
        if (me != null && Time.realtimeSinceStartup - _yourTurnAt > 5f)
            SayYourTurn(me);
    }

    public static string RoundScoring(RoundTrackerModel tracker, int index)
    {
        if (tracker?.Spaces == null || index < 0 || index >= tracker.Spaces.Count)
            return string.Empty;
        RoundTrackerSpaceModel space = tracker.Spaces[index];
        if (space == null || !space.IsScored)
            return string.Empty;

        var scoring = space.Scoring?.Elements;
        var places = new List<string>();
        int listed = 0;
        for (int position = 0; position < 4; position++)
        {
            Il2CppSystem.Collections.Generic.List<PlayerID> players;
            try
            {
                players = space.GetPlayersForPosition(position);
            }
            catch
            {
                break;
            }

            if (players == null || players.Count == 0)
                continue;
            int points = scoring != null && position < scoring.Count ? scoring[position] : 0;
            var names = new List<string>();
            for (int i = 0; i < players.Count; i++)
            {
                PlayerModel player = GameReader.ById(players[i]);
                if (player != null)
                    names.Add($"{GameReader.Name(player)} ({space.GetPlayerCount(players[i])})");
            }

            // Tied players share a place; the next place counts the players before it.
            places.Add(Loc.Get("objective.place", listed + 1, string.Join(", ", names), points));
            listed += players.Count;
        }

        return places.Count == 0 ? string.Empty : Loc.Get("objective.result", index + 1, string.Join("; ", places));
    }

    /// <summary>Everyone's score, highest first.</summary>
    public static string Standings()
    {
        List<PlayerModel> players = GameReader.Players;
        players.Sort((a, b) => Zones.Score(b).CompareTo(Zones.Score(a)));
        var parts = new List<string>();
        foreach (PlayerModel player in players)
            parts.Add($"{GameReader.Name(player)} {Zones.Score(player)}");
        return string.Join(", ", parts);
    }

    /// <summary>Speaks the round, whose turn it is, the coins and the current decision (status key).</summary>
    public static void SayStatus()
    {
        GameModel model = GameReader.Model;
        if (model == null)
            return;
        if (model.Phase == GamePhaseType.EndGame)
        {
            ScreenReader.Say(Loc.Get("game.over", Standings()));
            return;
        }

        var parts = new List<string>();
        RoundTrackerModel tracker = model.RoundTrackerModel;
        if (tracker != null)
            parts.Add(Loc.Get("round.status", tracker.CurrentRoundToDisplay, tracker.RoundsCount));
        PlayerModel owner = GameReader.ById(model.TurnOwnerID);
        if (owner != null)
            parts.Add(GameReader.IsHuman(owner) ? Loc.Get("status.your-turn") : Loc.Get("turn.other", GameReader.Name(owner)));
        PlayerModel me = GameReader.Me;
        if (me != null)
            parts.Add(Loc.Get("supply.coins", GameReader.Count(me, ItemType.Coin)));
        string decision = UI.DecisionAnnouncer.CurrentHeader;
        if (decision.Length > 0)
            parts.Add(decision);
        ScreenReader.Say(string.Join(". ", parts));
    }

    private static void Remember(GameModel model)
    {
        LastActions.Clear();
        foreach (PlayerModel player in GameReader.Players)
            LastActions[player.PlayerID] = TurnSummary.Key(player);
        _round = model.RoundTrackerModel?.CurrentRoundToDisplay ?? -1;
        _turnOwner = model.TurnOwnerID;
        _phase = model.Phase;
    }
}
