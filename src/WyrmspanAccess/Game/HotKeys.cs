using UnityEngine;
using WyrmspanAccess.Localization;
using WyrmspanAccess.Speech;
using WyrmspanAccess.UI;

namespace WyrmspanAccess.Game;

/// <summary>The mod's own keys outside the zones: help, status, repeat.</summary>
internal static class HotKeys
{
    public static void Tick()
    {
        bool modifier = UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl)
            || UnityEngine.Input.GetKey(KeyCode.LeftAlt) || UnityEngine.Input.GetKey(KeyCode.RightAlt);
        if (modifier)
            return;

        if (UnityEngine.Input.GetKeyDown(KeyCode.Escape) && ClosePauseMenu())
            return;

        if (Input.Keys.Pressed(KeyCode.F1))
            ScreenReader.Say(Loc.Get("help"));
        else if (UnityEngine.Input.GetKeyDown(KeyCode.T))
            GameWatcher.SayStatus();
        else if (UnityEngine.Input.GetKeyDown(KeyCode.R))
        {
            if (EndScoring.IsOpen)
                ScreenReader.Say(EndScoring.Text);
            else
                DecisionAnnouncer.Repeat();
            FocusAnnouncer.Repeat(queued: true);
        }
    }

    /// <summary>Escape leaves the pause menu like its Resume button (the game only closes it with F10).</summary>
    private static bool ClosePauseMenu()
    {
        GameObject resume = GameObject.Find("View/MainCanvas/Panels_Canvas/PauseMenu_Panel/Panel/Content_Container/MenuButtons/Resume_Button");
        if (resume == null || !Visibility.IsShown(resume))
            return false;
        Input.KeyboardBridge.Swallow(KeyCode.Escape);
        Plugin.Logger.LogInfo("[Action] closing the pause menu");
        UnityEngine.EventSystems.ExecuteEvents.Execute(resume, new UnityEngine.EventSystems.BaseEventData(UnityEngine.EventSystems.EventSystem.current),
            UnityEngine.EventSystems.ExecuteEvents.submitHandler);
        return true;
    }
}
