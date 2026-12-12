using System;
using MonsterCouch.View.UI.Tooltips;
using MonsterCouch.Wyrmspan.Game;
using UnityEngine;
using WyrmspanAccess.Speech;

namespace WyrmspanAccess.UI;

/// <summary>
/// Dialogs the game only made for the mouse (they take no gamepad focus and ignore the gamepad's
/// submit): the playtest welcome and pinned tooltips such as tutorial lessons. When one shows, its
/// text is read and its button selected; Enter confirms it and does not reach the game behind it.
/// </summary>
internal static class PopupAnnouncer
{
    private sealed class Dialog
    {
        public string Name;
        public GameObject Root;
        public UnityEngine.UI.Selectable Button;
        public Action Confirm;
        /// <summary>The game reuses tooltip windows, so a new text counts as a new dialog.</summary>
        public string Id => Root.GetInstanceID() + "|" + UiText.JoinSentences(UiText.CollectTexts(Root));
    }

    private static string _shownId;

    /// <summary>Whether one of these dialogs is open (the mod's other keys leave it alone then).</summary>
    public static bool IsOpen { get; private set; }

    public static void Tick()
    {
        Dialog dialog = FindDialog();
        IsOpen = dialog != null;
        if (dialog == null)
        {
            _shownId = null;
            return;
        }

        if (UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            // The game's decisions read the gamepad's submit on their own, so Enter must not reach them.
            Input.KeyboardBridge.Swallow(KeyCode.Return);
            Input.KeyboardBridge.Swallow(KeyCode.KeypadEnter);
            Plugin.Logger.LogInfo($"[Popup] confirm {dialog.Name}");
            dialog.Confirm();
            return;
        }

        if (dialog.Id != _shownId)
        {
            _shownId = dialog.Id;
            Plugin.Logger.LogInfo($"[Popup] {dialog.Name}: {UiText.PathOf(dialog.Root)}");
            var texts = UiText.CollectTexts(dialog.Root);
            if (dialog.Button != null)
                texts.RemoveAll(text => UiText.CollectTexts(dialog.Button.gameObject).Contains(text));
            ScreenReader.Say(UiText.JoinSentences(texts));
        }

        // Keep the selection on the dialog's button while it is open; the game moves it to the board behind.
        if (dialog.Button != null && FocusAnnouncer.Selected != dialog.Button.gameObject)
            dialog.Button.Select();
    }

    private static Dialog FindDialog()
    {
        // The playtest welcome lies above everything, also above the first lesson.
        PlaytestWelcomePopup welcome = UnityEngine.Object.FindObjectOfType<PlaytestWelcomePopup>();
        if (welcome != null && welcome.isActiveAndEnabled && IsShown(welcome.gameObject))
        {
            return new Dialog
            {
                Name = "playtest welcome",
                Root = welcome.gameObject,
                Button = welcome._okButton,
                Confirm = () => welcome.OnOkClicked(),
            };
        }

        // Pinned tooltips: tutorial lessons and help.
        foreach (TooltipView view in UnityEngine.Object.FindObjectsOfType<TooltipView>())
        {
            if (!view.isActiveAndEnabled || !IsShown(view.gameObject) || view.transform.parent == null || view.transform.parent.name != "Pinned")
                continue;
            TooltipView current = view;
            UnityEngine.UI.Button close = view._closeButton;
            return new Dialog
            {
                Name = "pinned tooltip",
                Root = view.gameObject,
                Button = close != null && close.isActiveAndEnabled ? close : null,
                Confirm = () => current.OnCloseButtonClicked(),
            };
        }

        return null;
    }

    private static bool IsShown(GameObject root)
    {
        CanvasGroup group = root.GetComponent<CanvasGroup>();
        return group == null || group.alpha > 0.01f;
    }
}
