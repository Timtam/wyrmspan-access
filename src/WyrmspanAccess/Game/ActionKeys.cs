using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WyrmspanAccess.Input;
using WyrmspanAccess.Localization;
using WyrmspanAccess.Speech;
using WyrmspanAccess.UI;

namespace WyrmspanAccess.Game;

/// <summary>
/// Keys for the flow buttons that the game's gamepad navigation does not reach: Space confirms the
/// current decision (or skips it when only Skip is offered), Z undoes, P passes for the round.
/// They press the visible button, so the game reacts exactly as to a click.
/// </summary>
internal static class ActionKeys
{
    private static GameObject _enterOn;
    private static float _enterCheckAt = -1f;

    public static void Tick()
    {
        CheckEnterResult();
        if (Zones.IsOpen || PopupAnnouncer.IsOpen)
            return;
        bool modifier = UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl)
            || UnityEngine.Input.GetKey(KeyCode.LeftAlt) || UnityEngine.Input.GetKey(KeyCode.RightAlt)
            || UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
        if (modifier)
            return;

        if (UnityEngine.Input.GetKeyDown(KeyCode.Space))
        {
            Button button = FindEffectButton("ConfirmButton") ?? FindEffectButton("SkipButton");
            if (button != null)
            {
                KeyboardBridge.Swallow(KeyCode.Space);
                Press(button);
            }
            else if (SetupKeys.Progress() is string progress)
            {
                // The starting choice is confirmed only when all cards and resources are chosen.
                KeyboardBridge.Swallow(KeyCode.Space);
                ScreenReader.Say(Loc.Get("setup.incomplete", progress));
            }
        }
        else if (UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            WarnWrongCave();
        }
        else if (UnityEngine.Input.GetKeyDown(KeyCode.Z))
        {
            Button button = FindEffectButton("UndoButton") ?? PromptButton(undo: true);
            if (button != null)
                Press(button);
            else
                ScreenReader.Say(Loc.Get("action.no-undo"));
        }
        else if (UnityEngine.Input.GetKeyDown(KeyCode.P))
        {
            Button button = PromptButton(undo: false);
            if (button != null)
                Press(button);
            else
                ScreenReader.Say(Loc.Get("action.no-pass"));
        }
    }

    /// <summary>
    /// Enter on a dragon in the hand does nothing when the shown cave does not fit the dragon; says
    /// which caves would (the key still goes to the game).
    /// </summary>
    private static void WarnWrongCave()
    {
        GameObject selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
        if (selected == null || CaveWatcher.Visible == MonsterCouch.Wyrmspan.Model.CaveType.None || !InHand(selected.transform))
            return;
        // If the game does not react, the card cannot be played now; say so instead of staying silent.
        _enterOn = selected;
        _enterCheckAt = Time.realtimeSinceStartup + 0.8f;
        string id = CardFocus.FindCardId(selected.transform);
        MonsterCouch.Wyrmspan.Model.DragonCardModel dragon = id == null ? null : CardFocus.FindDragon(id);
        var places = dragon?.Data?.Places;
        if (places == null || places.Count == 0)
            return;
        var names = new System.Collections.Generic.List<string>();
        for (int i = 0; i < places.Count; i++)
        {
            if (places[i] == CaveWatcher.Visible)
                return;
            names.Add(GameText.CaveName(places[i]));
        }

        _enterCheckAt = -1f;
        ScreenReader.Say(Loc.Get("action.wrong-cave", GameText.CaveName(CaveWatcher.Visible), string.Join(", ", names)));
    }

    private static void CheckEnterResult()
    {
        if (_enterCheckAt < 0f || Time.realtimeSinceStartup < _enterCheckAt)
            return;
        _enterCheckAt = -1f;
        GameObject selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
        if (selected == null || selected != _enterOn || Zones.IsOpen || PopupAnnouncer.IsOpen)
            return;
        if (UI.DecisionAnnouncer.SpokeInFrame > 0 && Time.frameCount - UI.DecisionAnnouncer.SpokeInFrame < 60)
            return;
        ScreenReader.Say(Loc.Get("action.not-playable"));
    }

    private static bool InHand(Transform t)
    {
        for (; t != null; t = t.parent)
        {
            if (t.name.StartsWith("PlayerHand"))
                return true;
        }

        return false;
    }

    private static void Press(Button button)
    {
        string label = UiText.Describe(button.gameObject);
        Plugin.Logger.LogInfo($"[Action] pressing {UiText.PathOf(button.gameObject)}");
        // The focus announcement already said the button when it was selected.
        GameObject selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
        if (selected != button.gameObject)
            ScreenReader.Say(label);
        ExecuteEvents.Execute(button.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
    }

    /// <summary>An interactable, visible button on the effect screen below an object whose name contains <paramref name="kind"/>.</summary>
    private static Button FindEffectButton(string kind)
    {
        GameObject screen = GameObject.Find("EffectScreen");
        if (screen == null)
            return null;
        foreach (Button button in screen.GetComponentsInChildren<Button>(false))
        {
            if (button == null || !button.IsInteractable() || !Visibility.IsShown(button.gameObject))
                continue;
            for (Transform t = button.transform; t != null && t != screen.transform; t = t.parent)
            {
                if (t.name.Contains(kind))
                    return button;
            }
        }

        return null;
    }

    private static MonsterCouch.Wyrmspan.Game.TurnActionPromptView _prompt;

    private static Button PromptButton(bool undo)
    {
        if (_prompt == null)
            _prompt = Object.FindObjectOfType<MonsterCouch.Wyrmspan.Game.TurnActionPromptView>();
        if (_prompt == null)
            return null;
        Button button = undo ? _prompt._undoButton : _prompt._passButton;
        return button != null && button.IsInteractable() && Visibility.IsShown(button.gameObject) ? button : null;
    }
}
