using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using WyrmspanAccess.Input;
using WyrmspanAccess.Localization;
using WyrmspanAccess.Speech;

namespace WyrmspanAccess.Game;

/// <summary>
/// The starting choice ("Choose your 4 starting cards and 3 starting resources") shows the dragon
/// cards, the cave cards and the resources in rows; the game wraps around inside each row. As in
/// Wingspan Access they are one row: Left and Right go through the dragons, the caves, the resources
/// and the chosen resources, Home and End jump, and Up and Down read the selected card line by line.
/// </summary>
internal static class SetupKeys
{
    private const string ScreenName = "SetupCardsAndItemsScreen(Clone)";

    private static GameObject _screen;
    private static int _lineSelectionId;
    private static int _line = -1;
    private static string _loggedRow;

    /// <summary>The card Enter was pressed on and the frame its new state is read (0: none).</summary>
    private static GameObject _toggled;
    private static int _checkFrame;
    private static bool _wasTaken;

    public static void Tick()
    {
        _screen = FindScreen();
        if (_screen == null)
        {
            _checkFrame = 0;
            return;
        }

        if (_checkFrame > 0 && Time.frameCount >= _checkFrame)
        {
            _checkFrame = 0;
            if (_toggled != null)
            {
                bool taken = IsTaken(_toggled);
                if (taken != _wasTaken)
                    ScreenReader.SayTransient(Loc.Get(taken ? "card.selected" : "card.unselected"));
            }
        }

        if (Zones.IsOpen)
            return;

        GameObject selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
        if (Pressed(KeyCode.RightArrow))
            Move(1);
        else if (Pressed(KeyCode.LeftArrow))
            Move(-1);
        else if (Pressed(KeyCode.Home))
            Move(int.MinValue);
        else if (Pressed(KeyCode.End))
            Move(int.MaxValue);
        else if (Pressed(KeyCode.DownArrow))
            Read(1);
        else if (Pressed(KeyCode.UpArrow))
            Read(-1);
        else if ((UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter))
                 && selected != null && CardFocus.FindCardId(selected.transform) != null)
        {
            _toggled = selected;
            _wasTaken = IsTaken(selected);
            _checkFrame = Time.frameCount + 12;
        }
    }

    /// <summary>
    /// An item of the row: a card in short (the dragon's name and points, a cave card with its
    /// ability), a resource by name; "selected" for taken cards; then the place in the row ("3 of 10").
    /// Null off the starting choice.
    /// </summary>
    public static string Describe(GameObject target)
    {
        if (target == null || FindScreen() == null)
            return null;
        List<GameObject> row = Row();
        int index = row.IndexOf(target);
        if (index < 0)
            return null;

        string text;
        string id = CardFocus.FindCardId(target.transform);
        if (id != null)
        {
            List<string> lines = CardFocus.LinesForCard(id) ?? new List<string>();
            text = id.StartsWith("Dragon_") && lines.Count > 0 ? lines[0] : GameText.Join(lines);
            if (IsTaken(target))
                text = $"{text}, {Loc.Get("card.selected")}";
        }
        else
        {
            string resource = ResourceName(target);
            if (target.name.StartsWith("ResourceChosenPreview_Button"))
                text = Loc.Get("setup.chosen", resource ?? UI.UiText.Describe(target));
            else if (target.name.StartsWith("ChooseResource_Button") && resource != null)
                text = Loc.Get("setup.resource", resource, ProgressOf("SetupResources") ?? "?");
            else
                text = UI.UiText.Describe(target);
        }

        return $"{text}, {Loc.Get("setup.position", index + 1, row.Count)}";
    }

    /// <summary>"Cards 4/4, resources 0/3" while the starting choice is open, otherwise null.</summary>
    public static string Progress()
    {
        if (FindScreen() == null)
            return null;
        return Loc.Get("setup.progress", ProgressOf("SetupCardsSelectionView") ?? "?", ProgressOf("SetupResources") ?? "?");
    }

    /// <summary>The "x/y" of the progress text ("Gain: 1/4") inside the named part of the screen.</summary>
    private static string ProgressOf(string part)
    {
        GameObject screen = _screen ?? FindScreen();
        if (screen == null)
            return null;
        foreach (TMPro.TMP_Text text in screen.GetComponentsInChildren<TMPro.TMP_Text>(false))
        {
            string path = UI.UiText.PathOf(text.gameObject);
            if (!path.Contains("/" + part + "/") || !path.Contains("ProgressController"))
                continue;
            System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(UI.UiText.TextOf(text), @"\d+\s*/\s*\d+");
            if (match.Success)
                return match.Value.Replace(" ", string.Empty);
        }

        return null;
    }

    private static bool Pressed(KeyCode key)
    {
        if (!UnityEngine.Input.GetKeyDown(key))
            return false;
        KeyboardBridge.Swallow(key);
        return true;
    }

    private static void Move(int step)
    {
        List<GameObject> row = Row();
        if (row.Count == 0)
            return;
        GameObject selected = EventSystem.current.currentSelectedGameObject;
        int index = selected == null ? -1 : row.IndexOf(selected);
        int target = step == int.MinValue ? 0 : step == int.MaxValue ? row.Count - 1 : index < 0 ? 0 : index + step;
        if (target < 0 || target >= row.Count || target == index)
        {
            // At the first or last item the key repeats it, as in the zones.
            UI.FocusAnnouncer.Repeat();
            return;
        }

        EventSystem.current.SetSelectedGameObject(row[target]);
    }

    /// <summary>Up and Down: the selected card line by line; anything else is read again.</summary>
    private static void Read(int step)
    {
        GameObject selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
        if (selected == null || !Row().Contains(selected))
        {
            Move(0);
            return;
        }

        string id = CardFocus.FindCardId(selected.transform);
        List<string> lines = id == null ? null : CardFocus.LinesForCard(id);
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

    private static GameObject FindScreen()
    {
        GameObject effectScreen = GameObject.Find("View/MainCanvas/EffectScreen");
        if (effectScreen == null)
            return null;
        Transform screen = effectScreen.transform.Find(ScreenName);
        return screen != null && screen.gameObject.activeInHierarchy ? screen.gameObject : null;
    }

    /// <summary>The dragons, the caves, the resources to choose, the chosen resources, then anything else; each from left to right.</summary>
    private static List<GameObject> Row()
    {
        GameObject screen = _screen ?? FindScreen();
        var items = new List<(int group, float x, GameObject item)>();
        if (screen == null)
            return new List<GameObject>();
        foreach (UnityEngine.UI.Selectable selectable in screen.GetComponentsInChildren<UnityEngine.UI.Selectable>(false))
        {
            if (selectable == null || !selectable.IsInteractable() || !UI.Visibility.IsShown(selectable.gameObject))
                continue;
            GameObject item = selectable.gameObject;
            string path = UI.UiText.PathOf(item);
            if (path.Contains("MinimizeButton"))
                continue;
            int group = path.Contains("CardDisplaySlot_Dragon") ? 0
                : path.Contains("CardDisplaySlot_Cave") ? 1
                : item.name.StartsWith("ChooseResource_Button") ? 2
                : item.name.StartsWith("ResourceChosenPreview_Button") ? 3
                : 4;
            // An empty slot for a chosen resource has no icon yet.
            if (group == 3 && ResourceName(item) == null)
                continue;
            items.Add((group, item.transform.position.x, item));
        }

        List<GameObject> row = items.OrderBy(entry => entry.group).ThenBy(entry => entry.x).Select(entry => entry.item).ToList();
        string names = string.Join(", ", row.Select(item => item.name));
        if (names != _loggedRow)
        {
            _loggedRow = names;
            Plugin.Logger.LogInfo($"[Setup] one row: {names}");
        }

        return row;
    }

    /// <summary>The resource a button shows by its icon ("Icon_Meat"), or null.</summary>
    private static string ResourceName(GameObject button)
    {
        Transform icon = button.transform.Find("Label_Icon");
        if (icon == null || !icon.gameObject.activeInHierarchy)
            return null;
        UnityEngine.UI.Image image = icon.GetComponent<UnityEngine.UI.Image>();
        if (image == null || !image.enabled || image.sprite == null || !image.sprite.name.StartsWith("Icon_"))
            return null;
        return UI.UiText.SpriteName(image.sprite.name.Substring(5).ToLowerInvariant());
    }

    private static bool IsTaken(GameObject card) => CardFocus.CardState(card.transform).Contains(Loc.Get("card.selected"));
}
