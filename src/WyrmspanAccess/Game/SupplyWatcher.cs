using System.Collections.Generic;
using MonsterCouch.Wyrmspan.Model;
using UnityEngine;
using WyrmspanAccess.Localization;
using WyrmspanAccess.Speech;

namespace WyrmspanAccess.Game;

/// <summary>
/// Tells the player what they gained and spent: coins, resources, cards in hand and eggs. Changes
/// are collected until the supply is stable for a moment, so one action gives one message.
/// </summary>
internal static class SupplyWatcher
{
    private const float Interval = 0.2f;
    private const float SettleTime = 0.6f;

    private static readonly ItemType[] Tracked = { ItemType.Coin, ItemType.Meat, ItemType.Gold, ItemType.Crystal, ItemType.Milk };

    private static float _nextCheck;
    private static Dictionary<ItemType, int> _baseline;
    private static Dictionary<ItemType, int> _last;
    private static float _changedAt = -1f;
    private static System.IntPtr _model;

    private static int _round;

    public static void Tick()
    {
        if (Time.realtimeSinceStartup < _nextCheck)
            return;
        _nextCheck = Time.realtimeSinceStartup + Interval;

        GameModel model = GameReader.Model;
        PlayerModel me = GameReader.Me;
        if (model == null || me == null)
            return;

        Dictionary<ItemType, int> now = Snapshot(me);
        // The game replaces its model object during play (undo, bot turns); only a new game, where
        // the round counter starts again, resets the baseline.
        int round = model.RoundTrackerModel?.CurrentRoundToDisplay ?? 0;
        bool newGame = model.Pointer != _model && round < _round;
        _round = round;
        _model = model.Pointer;
        if (_baseline == null || newGame)
        {
            _baseline = now;
            _last = now;
            _changedAt = -1f;
            return;
        }

        if (!Same(now, _last))
        {
            _last = now;
            _changedAt = Time.realtimeSinceStartup;
            return;
        }

        if (_changedAt < 0f || Time.realtimeSinceStartup - _changedAt < SettleTime)
            return;

        _changedAt = -1f;
        string text = Describe(_baseline, now);
        _baseline = now;
        if (text.Length > 0)
        {
            Plugin.Logger.LogInfo($"[Supply] {text}");
            ScreenReader.Say(text, interrupt: false);
        }
    }

    private static Dictionary<ItemType, int> Snapshot(PlayerModel me)
    {
        var values = new Dictionary<ItemType, int>();
        foreach (ItemType type in Tracked)
            values[type] = GameReader.Count(me, type);
        values[ItemType.DragonCard] = GameReader.DragonsInHand(me).Count;
        values[ItemType.CaveCard] = GameReader.CavesInHand(me).Count;
        values[ItemType.Egg] = me.Mat?.GetAllPlacedEggsCount() ?? 0;
        return values;
    }

    private static bool Same(Dictionary<ItemType, int> a, Dictionary<ItemType, int> b)
    {
        foreach (KeyValuePair<ItemType, int> pair in a)
        {
            if (!b.TryGetValue(pair.Key, out int other) || other != pair.Value)
                return false;
        }

        return true;
    }

    private static string Describe(Dictionary<ItemType, int> before, Dictionary<ItemType, int> after)
    {
        var gained = new List<string>();
        var lost = new List<string>();
        foreach (KeyValuePair<ItemType, int> pair in after)
        {
            int delta = pair.Value - (before.TryGetValue(pair.Key, out int old) ? old : 0);
            if (delta > 0)
                gained.Add(GameText.Count(delta, pair.Key));
            else if (delta < 0)
                lost.Add(GameText.Count(-delta, pair.Key));
        }

        var parts = new List<string>();
        if (gained.Count > 0)
            parts.Add(Loc.Get("supply.gained", string.Join(", ", gained)));
        if (lost.Count > 0)
            parts.Add(Loc.Get("supply.lost", string.Join(", ", lost)));
        return string.Join(". ", parts);
    }
}
