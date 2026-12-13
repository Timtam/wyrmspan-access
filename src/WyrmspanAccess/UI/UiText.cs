using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using WyrmspanAccess.Localization;

namespace WyrmspanAccess.UI;

/// <summary>Turns the game's UI texts and controls into speakable text.</summary>
internal static class UiText
{
    private static readonly Regex SpriteTag = new(@"<sprite[^>]*?name=""?([^"">\s]+)""?[^>]*>", RegexOptions.IgnoreCase);
    private static readonly Regex SpriteRun = new(@"(?:<sprite[^>]*>\s*){2,}", RegexOptions.IgnoreCase);
    private static readonly Regex InlineTag = new(@"</?(?:b|i|u|s|color|size|font|mark|alpha|cspace|mspace|voffset|sup|sub|link|nobr|noparse|style|lowercase|uppercase|smallcaps|material)(?:=[^>]*)?>", RegexOptions.IgnoreCase);
    private static readonly Regex AnyTag = new(@"<[^>]+>");
    private static readonly Regex Whitespace = new(@"\s+");
    private static readonly Regex SpaceBeforePunctuation = new(@"\s+([.,;:!?)])");

    /// <summary>
    /// Removes rich text tags. TMP sprites (icons inside texts) become their name from the language
    /// file ("sprite.&lt;name&gt;"), or [name] when the mod does not know them yet.
    /// </summary>
    public static string Clean(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;
        text = text.Replace("\u200B", string.Empty);
        // Repeated icons are counted: "coin coin" becomes "2 coin".
        text = SpriteRun.Replace(text, CountSprites);
        text = SpriteTag.Replace(text, match => $" {SpriteName(match.Groups[1].Value)} ");
        text = InlineTag.Replace(text, string.Empty);
        text = AnyTag.Replace(text, " ");
        text = Whitespace.Replace(text, " ").Trim();
        return SpaceBeforePunctuation.Replace(text, "$1");
    }

    private static string CountSprites(Match run)
    {
        var names = new List<string>();
        var raw = new List<string>();
        foreach (Match sprite in SpriteTag.Matches(run.Value))
        {
            names.Add(SpriteName(sprite.Groups[1].Value));
            raw.Add(sprite.Groups[1].Value);
        }
        if (names.Count == 0)
            return run.Value;

        var parts = new List<string>();
        int i = 0;
        while (i < names.Count)
        {
            int j = i;
            while (j < names.Count && names[j] == names[i])
                j++;
            parts.Add(j - i > 1 ? $"{j - i} {SpriteName(raw[i], j - i)}" : names[i]);
            i = j;
        }

        return $" {string.Join(", ", parts)} ";
    }

    /// <summary>The icon's name for a count, using the plural "sprite.&lt;name&gt;.many" when there is one.</summary>
    public static string SpriteName(string sprite, int count)
    {
        string name = sprite.StartsWith("light-") ? sprite.Substring(6) : sprite.StartsWith("dark-") ? sprite.Substring(5) : sprite;
        if (count != 1 && Loc.Has($"sprite.{name}.many"))
            return Loc.Get($"sprite.{name}.many");
        return SpriteName(sprite);
    }

    public static string SpriteName(string sprite)
    {
        // The same icon comes in a light and a dark variant ("light-egg", "dark-egg").
        string name = sprite.StartsWith("light-") ? sprite.Substring(6) : sprite.StartsWith("dark-") ? sprite.Substring(5) : sprite;
        string key = "sprite." + name;
        return Loc.Has(key) ? Loc.Get(key) : $"[{name}]";
    }

    public static string TextOf(TMPro.TMP_Text text) => text == null ? string.Empty : Clean(text.text);

    /// <summary>Joins texts into sentences without doubling punctuation ("Text." + "More" -> "Text. More").</summary>
    public static string JoinSentences(IEnumerable<string> parts)
    {
        var builder = new StringBuilder();
        foreach (string part in parts)
        {
            if (string.IsNullOrWhiteSpace(part))
                continue;
            if (builder.Length > 0)
            {
                char last = builder[builder.Length - 1];
                builder.Append(last is '.' or '!' or '?' or ':' ? " " : ". ");
            }

            builder.Append(part.Trim());
        }

        return builder.ToString();
    }

    public static string PathOf(GameObject target)
    {
        var builder = new StringBuilder(target.name);
        Transform parent = target.transform.parent;
        for (int depth = 0; parent != null && depth < 8; depth++, parent = parent.parent)
            builder.Insert(0, parent.name + "/");
        return builder.ToString();
    }

    /// <summary>Visible texts under an element, in hierarchy order, without repeats.</summary>
    public static List<string> CollectTexts(GameObject root)
    {
        var result = new List<string>();
        var visibility = new Visibility(root.transform);
        foreach (TMPro.TMP_Text text in root.GetComponentsInChildren<TMPro.TMP_Text>(false))
        {
            if (!visibility.IsVisible(text.transform))
                continue;
            string clean = TextOf(text);
            if (clean.Length > 0 && !result.Contains(clean))
                result.Add(clean);
        }

        return result;
    }

    /// <summary>"Label, role/state" for a selected control; the object name when it has no text.</summary>
    public static string Describe(GameObject target)
    {
        var parts = new List<string>();
        // The cave switchers of the HUD have only an icon.
        if (target.name.StartsWith("ViewSwitcher_") && System.Enum.TryParse(target.name.Substring(13), out MonsterCouch.Wyrmspan.Model.CaveType cave))
            return $"{Loc.Get("control.view-switcher", Game.GameText.CaveName(cave))}, {RoleOf(target) ?? Loc.Get("role.button")}";
        List<string> ownTexts = CollectTexts(target);
        List<string> texts = new List<string>(ownTexts);
        texts.AddRange(CollectIcons(target));
        // Card slots and board spaces select an invisible hit box; the texts are beside it. A parent
        // with many texts is a whole panel (the HUD), not the label of this control.
        Transform parent = target.transform.parent;
        for (int depth = 0; texts.Count == 0 && parent != null && depth < 3; depth++, parent = parent.parent)
        {
            texts = CollectTexts(parent.gameObject);
            if (texts.Count > 4)
            {
                texts = new List<string>();
                break;
            }
        }
        string label = texts.Count > 0 ? JoinTexts(texts) : HumanizeName(target.name);
        // Controls whose text alone says little get a name from the language file ("Deck, 83 cards").
        string control = ControlKey(target.transform);
        if (control != null)
            label = Loc.Get(control, label);
        // Choice buttons named after what they give ("ChooseBenefit_Button_DragonCard").
        else if (texts.Count == 0 || IsOnlyParentText(target, texts))
            label = NameSuffix(target.name) ?? label;
        parts.Add(label);

        string role = RoleOf(target);
        if (role != null)
            parts.Add(role);
        return string.Join(", ", parts);
    }

    /// <summary>A language key "control.&lt;name&gt;" for the target or one of its three parents.</summary>
    private static string ControlKey(Transform target)
    {
        Transform current = target;
        for (int i = 0; i < 4 && current != null; i++, current = current.parent)
        {
            string key = "control." + current.name.Replace("(Clone)", string.Empty);
            if (Loc.Has(key))
                return key;
        }

        return null;
    }

    private static bool IsOnlyParentText(GameObject target, List<string> texts) => CollectTexts(target).Count == 0 && CollectIcons(target).Count == 0;

    /// <summary>"ChooseBenefit_Button_DragonCard" -> "dragon card" when the last part is a known icon.</summary>
    private static string NameSuffix(string name)
    {
        int index = name.LastIndexOf('_');
        if (index < 0 || index == name.Length - 1)
            return null;
        string key = IconWord.Replace(name.Substring(index + 1), "-").ToLowerInvariant();
        return Loc.Has("sprite." + key) ? Loc.Get("sprite." + key) : null;
    }

    private static readonly Regex IconWord = new("(?<=[a-z])(?=[A-Z])");

    /// <summary>Names of the icons on a control ("Icon_Meat" -> "meat"), for buttons that show only an icon.</summary>
    public static List<string> CollectIcons(GameObject root)
    {
        var result = new List<string>();
        var visibility = new Visibility(root.transform);
        foreach (UnityEngine.UI.Image image in root.GetComponentsInChildren<UnityEngine.UI.Image>(false))
        {
            if (image == null || !image.enabled || image.sprite == null || !visibility.IsVisible(image.transform))
                continue;
            string sprite = image.sprite.name;
            if (!sprite.StartsWith("Icon_") || sprite == "Icon_Check")
                continue;
            string key = IconWord.Replace(sprite.Substring(5), "-").ToLowerInvariant();
            string name = Loc.Has("sprite." + key) ? Loc.Get("sprite." + key) : HumanizeName(sprite.Substring(5)).ToLowerInvariant();
            if (!result.Contains(name))
                result.Add(name);
        }

        return result;
    }

    /// <summary>Joins texts with commas; "0" and "/2" become "0/2", and a word repeated after its icon is dropped.</summary>
    public static string JoinTexts(List<string> texts)
    {
        var builder = new StringBuilder();
        string previous = null;
        foreach (string text in texts)
        {
            if (previous != null && string.Equals(previous, text, StringComparison.OrdinalIgnoreCase))
                continue;
            if (builder.Length > 0)
                builder.Append(text.StartsWith("/") ? string.Empty : ", ");
            builder.Append(text);
            previous = text;
        }

        return builder.ToString();
    }

    private static string RoleOf(GameObject target)
    {
        UnityEngine.UI.Toggle toggle = target.GetComponent<UnityEngine.UI.Toggle>();
        if (toggle != null)
            return toggle.group != null
                ? Loc.Get(toggle.isOn ? "role.option.on" : "role.option.off")
                : Loc.Get(toggle.isOn ? "role.toggle.on" : "role.toggle.off");

        UnityEngine.UI.Slider slider = target.GetComponent<UnityEngine.UI.Slider>();
        if (slider != null)
            return Loc.Get("role.slider", SliderValue(slider));

        if (target.GetComponent<TMPro.TMP_Dropdown>() != null)
            return Loc.Get("role.dropdown");

        if (target.GetComponent<TMPro.TMP_InputField>() != null)
            return Loc.Get("role.input");

        UnityEngine.UI.Selectable selectable = target.GetComponent<UnityEngine.UI.Selectable>();
        if (selectable != null && !selectable.interactable)
            return Loc.Get("state.unavailable");

        return target.GetComponent<UnityEngine.UI.Button>() != null ? Loc.Get("role.button") : null;
    }

    /// <summary>Percent for 0..1 sliders, the plain value otherwise.</summary>
    public static string SliderValue(UnityEngine.UI.Slider slider)
    {
        if (slider.minValue == 0f && slider.maxValue == 1f)
            return $"{Mathf.RoundToInt(slider.value * 100f)} %";
        return slider.wholeNumbers || Mathf.Approximately(slider.value, Mathf.Round(slider.value))
            ? Mathf.RoundToInt(slider.value).ToString()
            : slider.value.ToString("0.##");
    }

    private static readonly Regex CamelCase = new(@"(?<=[a-z])(?=[A-Z])");

    /// <summary>"Btn_StartGame" -> "Start Game", for controls without a text.</summary>
    public static string HumanizeName(string name)
    {
        foreach (string prefix in new[] { "Btn_", "Button_", "Button", "Btn", "Toggle_", "Tgl_" })
        {
            if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && name.Length > prefix.Length)
            {
                name = name.Substring(prefix.Length);
                break;
            }
        }

        return CamelCase.Replace(name.Replace("_", " "), " ").Trim();
    }
}

/// <summary>
/// Decides whether a UI element is shown: games hide screens by disabling their Canvas or by
/// fading a CanvasGroup to zero, so "active in hierarchy" is not enough. Results are cached per call.
/// </summary>
internal sealed class Visibility
{
    private readonly Transform _root;
    private readonly Dictionary<int, bool> _cache = new();

    public Visibility(Transform root) => _root = root;

    /// <summary>One-off check whether <paramref name="target"/> is active and not hidden by a canvas or a faded group.</summary>
    public static bool IsShown(GameObject target) =>
        target != null && target.activeInHierarchy && new Visibility(null).IsVisible(target.transform);

    public bool IsVisible(Transform transform)
    {
        var path = new List<int>();
        bool visible = true;
        for (Transform current = transform; current != null; current = current.parent)
        {
            int id = current.GetInstanceID();
            if (_cache.TryGetValue(id, out bool cached))
            {
                visible = cached;
                break;
            }

            path.Add(id);
            CanvasGroup group = current.GetComponent<CanvasGroup>();
            Canvas canvas = current.GetComponent<Canvas>();
            if ((group != null && group.alpha <= 0.01f) || (canvas != null && !canvas.enabled))
            {
                visible = false;
                break;
            }

            if (current == _root)
                break;
        }

        foreach (int id in path)
            _cache[id] = visible;
        return visible;
    }
}
