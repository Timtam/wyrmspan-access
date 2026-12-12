using System.Collections.Generic;
using UnityEngine;
using WyrmspanAccess.Input;
using WyrmspanAccess.Speech;
using WyrmspanAccess.UI;

namespace WyrmspanAccess.Diagnostics;

/// <summary>
/// Development dumps written to the BepInEx log: F12 every visible text and control,
/// Ctrl+F12 every I2 term of the current language into BepInEx\terms-&lt;language&gt;.txt.
/// </summary>
internal static class UiDump
{
    public static void Tick()
    {
        if (!Keys.Pressed(KeyCode.F12))
            return;

        bool control = UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl);
        if (control)
            ScreenReader.SayTransient($"{DumpAllTerms()} terms written");
        else
            ScreenReader.SayTransient($"{DumpAllVisible()} texts written to log");
    }

    /// <summary>Logs every visible text and control in all canvases. Returns the number of texts.</summary>
    public static int DumpAllVisible()
    {
        int count = 0;
        Plugin.Logger.LogInfo("[Dump] ---- visible texts in all canvases");
        foreach (TMPro.TMP_Text text in Object.FindObjectsOfType<TMPro.TMP_Text>())
        {
            if (!text.gameObject.activeInHierarchy || !new Visibility(text.transform.root).IsVisible(text.transform))
                continue;
            string clean = UiText.Clean(text.text);
            if (clean.Length == 0)
                continue;
            Plugin.Logger.LogInfo($"[Dump] text {UiText.PathOf(text.gameObject)} => {clean}");
            count++;
        }

        foreach (UnityEngine.UI.Selectable selectable in Object.FindObjectsOfType<UnityEngine.UI.Selectable>())
        {
            if (!selectable.gameObject.activeInHierarchy || !new Visibility(selectable.transform.root).IsVisible(selectable.transform))
                continue;
            Plugin.Logger.LogInfo($"[Dump] control {UiText.PathOf(selectable.gameObject)} type={selectable.GetIl2CppType().FullName} interactable={selectable.interactable}");
        }

        DumpPanels();
        return count;
    }

    /// <summary>Logs every panel of the game's panel system with its state, and the components of popups.</summary>
    public static void DumpPanels()
    {
        foreach (MonsterCouch.View.UI.Panel panel in Object.FindObjectsOfType<MonsterCouch.View.UI.Panel>())
        {
            Plugin.Logger.LogInfo($"[Dump] panel {UiText.PathOf(panel.gameObject)} type={panel.GetIl2CppType().FullName} visible={panel.IsVisible} " +
                $"onScreen={panel.IsOnScreen} input={panel.IsTakingInput} blocking={panel.IsBlockingLowerPriorityPanels} " +
                $"default={(panel.DefaultSelectable == null ? "none" : panel.DefaultSelectable.name)}");
        }

        foreach (Transform transform in Object.FindObjectsOfType<Transform>())
        {
            if (!transform.gameObject.activeInHierarchy || transform.name.IndexOf("Popup", System.StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            var types = new List<string>();
            foreach (Component component in transform.GetComponents<Component>())
                types.Add(component.GetIl2CppType().FullName);
            Plugin.Logger.LogInfo($"[Dump] popup {UiText.PathOf(transform.gameObject)}: {string.Join(", ", types)}");
        }
    }

    /// <summary>
    /// Writes every I2 term with its raw translation in the current language to
    /// BepInEx/terms-&lt;language&gt;.txt, one "term => text" per line. Returns the count.
    /// </summary>
    public static int DumpAllTerms()
    {
        var terms = I2.Loc.LocalizationManager.GetTermsList(null);
        var lines = new List<string>(terms.Count);
        for (int i = 0; i < terms.Count; i++)
        {
            string term = terms[i];
            string translation = I2.Loc.LocalizationManager.GetTranslation(term, true, 0, true, false, null, null, true) ?? string.Empty;
            lines.Add($"{term} => {translation.Replace("\r", string.Empty).Replace("\n", "\\n")}");
        }

        string path = System.IO.Path.Combine(BepInEx.Paths.BepInExRootPath, $"terms-{I2.Loc.LocalizationManager.CurrentLanguageCode}.txt");
        System.IO.File.WriteAllLines(path, lines);
        Plugin.Logger.LogInfo($"[Term] {lines.Count} terms written to {path}");
        return lines.Count;
    }
}
