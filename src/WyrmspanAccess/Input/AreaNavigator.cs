using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WyrmspanAccess.Localization;
using WyrmspanAccess.Speech;

namespace WyrmspanAccess.Input;

/// <summary>
/// The rows of cards and spaces (the hand, a cave, the card display) as in Wingspan Access: Left and
/// Right go through the row from left to right, Home and End jump, Up and Down read the selected card
/// or space line by line. The keys do not reach the game there, so its navigation cannot leave the
/// row. The other areas keep the game's navigation, held inside the area by <see cref="SpatialNavigator"/>.
/// </summary>
internal static class AreaNavigator
{
    private static int _lineSelectionId;
    private static int _line = -1;

    public static void Tick()
    {
        if (Game.Zones.IsOpen || Game.SetupKeys.Progress() != null || EventSystem.current == null)
            return;
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        if (selected == null || !selected.activeInHierarchy)
            return;
        string area = Areas.Of(selected, out Transform root);
        if (!Areas.IsRow(area) || root == null)
            return;

        if (Pressed(KeyCode.RightArrow))
            Move(selected, root, 1);
        else if (Pressed(KeyCode.LeftArrow))
            Move(selected, root, -1);
        else if (Pressed(KeyCode.Home))
            Move(selected, root, int.MinValue);
        else if (Pressed(KeyCode.End))
            Move(selected, root, int.MaxValue);
        else if (Pressed(KeyCode.DownArrow))
            Read(selected, 1);
        else if (Pressed(KeyCode.UpArrow))
            Read(selected, -1);
    }

    /// <summary>", 3 of 7" for an item of a row, otherwise an empty string.</summary>
    public static string Position(GameObject target)
    {
        string area = Areas.Of(target, out Transform root);
        if (!Areas.IsRow(area) || root == null)
            return string.Empty;
        List<GameObject> row = Row(root, area);
        int index = row.IndexOf(target);
        return index < 0 || row.Count < 2 ? string.Empty : $", {Loc.Get("setup.position", index + 1, row.Count)}";
    }

    private static bool Pressed(KeyCode key)
    {
        if (!UnityEngine.Input.GetKeyDown(key))
            return false;
        KeyboardBridge.Swallow(key);
        return true;
    }

    private static void Move(GameObject selected, Transform root, int step)
    {
        List<GameObject> row = Row(root, Areas.Of(selected));
        int index = row.IndexOf(selected);
        int target = step == int.MinValue ? 0 : step == int.MaxValue ? row.Count - 1 : index < 0 ? 0 : index + step;
        if (row.Count == 0 || target < 0 || target >= row.Count || target == index)
        {
            // At the end of the row the key repeats the item, as in the zones.
            UI.FocusAnnouncer.Repeat();
            return;
        }

        EventSystem.current.SetSelectedGameObject(row[target]);
    }

    private static void Read(GameObject selected, int step)
    {
        List<string> lines = Game.CardFocus.Lines(selected);
        if (lines == null || lines.Count == 0)
        {
            UI.FocusAnnouncer.Repeat();
            return;
        }

        if (selected.GetInstanceID() != _lineSelectionId)
        {
            _lineSelectionId = selected.GetInstanceID();
            _line = -1;
        }

        _line = Mathf.Clamp(_line < 0 ? 0 : _line + step, 0, lines.Count - 1);
        ScreenReader.SayTransient(lines[_line]);
    }

    /// <summary>
    /// The selectable controls of the row: a cave from left to right; the hand and the display by
    /// rows from top to bottom, each from left to right.
    /// </summary>
    private static List<GameObject> Row(Transform root, string area)
    {
        bool cave = area != null && area.StartsWith("cave:");
        var items = new List<(float y, float x, GameObject item)>();
        foreach (Selectable selectable in root.GetComponentsInChildren<Selectable>(false))
        {
            if (selectable == null || !selectable.IsInteractable() || !UI.Visibility.IsShown(selectable.gameObject))
                continue;
            Vector2 position = SpatialNavigator.ScreenPosition(selectable.gameObject);
            // Rows of cards: positions within 40 pixels count as one line.
            items.Add((cave ? 0f : -Mathf.Round(position.y / 40f), position.x, selectable.gameObject));
        }

        return items.OrderBy(entry => entry.y).ThenBy(entry => entry.x).Select(entry => entry.item).ToList();
    }
}
