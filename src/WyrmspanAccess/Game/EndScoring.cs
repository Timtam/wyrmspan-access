using System.Collections.Generic;
using MonsterCouch.Wyrmspan.Model;
using UnityEngine;
using UnityEngine.EventSystems;
using WyrmspanAccess.Localization;
using WyrmspanAccess.Speech;
using WyrmspanAccess.UI;

namespace WyrmspanAccess.Game;

/// <summary>
/// Reads the end game scoring table when it appears: the ranking and each player's points per
/// category, and puts the focus on "Play Again". R reads it again.
/// </summary>
internal static class EndScoring
{
    private static GameObject _panel;
    private static float _nextSearch;
    private static bool _announced;
    private static float _shownAt = -1f;
    private static string _text = string.Empty;

    public static bool IsOpen => _panel != null && Visibility.IsShown(_panel);

    /// <summary>The whole table as one text, empty while the table is not shown.</summary>
    public static string Text => IsOpen ? _text : string.Empty;

    public static void Tick()
    {
        if (_panel == null)
        {
            if (Time.realtimeSinceStartup < _nextSearch)
                return;
            _nextSearch = Time.realtimeSinceStartup + 1f;
            _panel = GameObject.Find("View/MainCanvas/Panels_Canvas/GameScoring_Panel");
            if (_panel == null)
                return;
        }

        if (!IsOpen)
        {
            _announced = false;
            _shownAt = -1f;
            return;
        }

        if (_announced)
        {
            PressSelectedButton();
            return;
        }

        // Let the round result and "game over" go first.
        if (_shownAt < 0f)
            _shownAt = Time.realtimeSinceStartup;
        if (Time.realtimeSinceStartup - _shownAt < 1.5f)
            return;
        // Wait until the totals are filled in.
        List<string> rows = Rows();
        if (rows.Count == 0)
            return;
        _announced = true;
        _text = Loc.Get("scoring.head") + " " + string.Join(" ", rows);
        Plugin.Logger.LogInfo($"[Scoring] {_text}");
        ScreenReader.Say(_text, interrupt: false);
        DecisionAnnouncer.MarkSpoken();

        Transform replay = _panel.transform.Find("Content/EndGameButtons_Container/Replay_Button");
        if (replay != null && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(replay.gameObject);
    }

    /// <summary>
    /// The game's gamepad submit does not reach the buttons of the scoring panel; Enter presses
    /// the selected one ("Play Again", "View Sanctuary") directly.
    /// </summary>
    private static void PressSelectedButton()
    {
        if (!(UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter)) || EventSystem.current == null)
            return;
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null || !selected.transform.IsChildOf(_panel.transform))
        {
            // The game clears the selection on this screen; Enter means "Play Again" then.
            Transform replay = _panel.transform.Find("Content/EndGameButtons_Container/Replay_Button");
            if (replay == null)
                return;
            selected = replay.gameObject;
        }
        var button = selected.GetComponent<UnityEngine.UI.Button>();
        if (button == null || !button.IsInteractable())
            return;
        Input.KeyboardBridge.Swallow(KeyCode.Return);
        Plugin.Logger.LogInfo($"[Action] pressing {UiText.PathOf(selected)}");
        ScreenReader.Say(UiText.Describe(selected));
        ExecuteEvents.Execute(selected, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
    }

    /// <summary>One sentence per table row: "Lady Pepper Bot, 89 points: dragons 33, eggs 13, ...".</summary>
    private static List<string> Rows()
    {
        var result = new List<string>();
        Transform table = _panel.transform.Find("Content/Content_Container/Table_Container");
        if (table == null)
            return result;

        var rows = new List<(int Total, string Text)>();
        List<PlayerModel> players = GameReader.Players;
        for (int r = 1; r <= 6; r++)
        {
            Transform row = table.Find("Row_" + r);
            if (row == null || !row.gameObject.activeInHierarchy)
                continue;
            string total = Cell(row, "Total");
            if (total.Length == 0)
                return new List<string>();
            int.TryParse(FirstNumber(total), out int totalPoints);

            string name = Loc.Get("scoring.row", r);
            foreach (PlayerModel player in players)
            {
                if (Zones.Score(player) == totalPoints && !rows.Exists(x => x.Text.StartsWith(GameReader.Name(player) + ",")))
                {
                    name = GameReader.Name(player);
                    break;
                }
            }

            var parts = new List<string>();
            for (int i = 0; i < row.childCount; i++)
            {
                Transform cell = row.GetChild(i);
                if (!cell.name.StartsWith("Cell_") || cell.name == "Cell_Total" || !cell.gameObject.activeInHierarchy)
                    continue;
                string category = cell.name.Substring(5);
                string value = FirstNumber(Cell(row, category));
                if (value.Length == 0)
                    continue;
                string label = Loc.Has("scoring." + category) ? Loc.Get("scoring." + category) : UiText.HumanizeName(category).ToLowerInvariant();
                parts.Add($"{label} {value}");
            }

            rows.Add((totalPoints, Loc.Get("scoring.player", name, totalPoints, string.Join(", ", parts))));
        }

        rows.Sort((a, b) => b.Total.CompareTo(a.Total));
        int place = 0;
        int previous = int.MinValue;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Total != previous)
                place = i + 1;
            previous = rows[i].Total;
            result.Add(Loc.Get("scoring.place", place, rows[i].Text));
        }

        return result;
    }

    private static string Cell(Transform row, string category)
    {
        Transform text = row.Find($"Cell_{category}/Value_Text");
        var tmp = text == null ? null : text.GetComponent<TMPro.TMP_Text>();
        return tmp == null ? string.Empty : UiText.TextOf(tmp);
    }

    private static string FirstNumber(string text)
    {
        var match = System.Text.RegularExpressions.Regex.Match(text ?? string.Empty, "-?\\d+");
        return match.Success ? match.Value : string.Empty;
    }
}
