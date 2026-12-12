using System.Collections.Generic;
using UnityEngine;
using WyrmspanAccess.Speech;

namespace WyrmspanAccess.UI;

/// <summary>
/// Speaks what the game asks the player to do: the headers of the decision panels on the effect
/// screen ("Lay your starting egg", "Choose a benefit") and the turn prompt. Progress counters
/// ("Gain: 1/4") are spoken when they change. Polled a few times per second.
/// </summary>
internal static class DecisionAnnouncer
{
    private const float Interval = 0.15f;

    private static float _nextCheck;
    private static string _lastHeader = string.Empty;
    private static readonly Dictionary<int, string> LastProgress = new();
    private static GameObject _effectScreen;

    /// <summary>The headers that were spoken last (for the repeat key and the status).</summary>
    public static string CurrentHeader => _lastHeader;

    /// <summary>Frame in which a header was spoken, so that the focus announcement is queued behind it.</summary>
    public static int SpokeInFrame { get; private set; } = -1;

    public static void Tick()
    {
        if (Time.realtimeSinceStartup < _nextCheck)
            return;
        _nextCheck = Time.realtimeSinceStartup + Interval;

        // A popup on top speaks first; the decision behind it follows when it closes.
        if (PopupAnnouncer.IsOpen)
            return;

        if (_effectScreen == null)
            _effectScreen = GameObject.Find("EffectScreen");

        var headers = new List<string>();
        var seenProgress = new HashSet<int>();
        var progressChanges = new List<string>();
        if (_effectScreen != null && _effectScreen.activeInHierarchy)
            Collect(_effectScreen, headers, seenProgress, progressChanges);

        foreach (GameObject prompt in TurnPrompts())
            Collect(prompt, headers, seenProgress, progressChanges);

        foreach (int id in new List<int>(LastProgress.Keys))
        {
            if (!seenProgress.Contains(id))
                LastProgress.Remove(id);
        }

        string header = UiText.JoinSentences(headers);
        if (header != _lastHeader)
        {
            string previous = _lastHeader;
            _lastHeader = header;
            if (header.Length == 0)
            {
                _lastSpoken = previous.Length > 0 ? previous : _lastSpoken;
                _goneAt = Time.realtimeSinceStartup;
            }
            else if (IsFadeEcho(header, previous))
            {
                // A panel fading in or out shows parts of the same text; nothing new to say.
            }
            else
            {
                Plugin.Logger.LogInfo($"[Decision] {header}");
                ScreenReader.Say(header);
                SpokeInFrame = Time.frameCount;
            }
        }
        else if (progressChanges.Count > 0)
        {
            ScreenReader.Say(string.Join(", ", progressChanges), interrupt: false, history: false);
        }
    }

    private static string _lastSpoken = string.Empty;
    private static float _goneAt = -10f;

    /// <summary>
    /// True when the new header is only a part of the header just spoken (its description faded out
    /// first) or the same header reappearing right after it vanished.
    /// </summary>
    private static bool IsFadeEcho(string header, string previous)
    {
        if (previous.Length > 0 && previous.Contains(header))
            return true;
        return previous.Length == 0 && Time.realtimeSinceStartup - _goneAt < 1.5f
            && _lastSpoken.Length > 0 && _lastSpoken.Contains(header);
    }

    /// <summary>Lets the next focus announcement queue behind something just spoken by another announcer.</summary>
    public static void MarkSpoken() => SpokeInFrame = Time.frameCount;

    /// <summary>Speaks the current decision again.</summary>
    public static void Repeat()
    {
        if (_lastHeader.Length > 0)
            ScreenReader.Say(_lastHeader);
    }

    private static MonsterCouch.Wyrmspan.Game.TurnActionPromptView _prompt;
    private static float _nextPromptSearch;

    private static IEnumerable<GameObject> TurnPrompts()
    {
        if (_prompt == null && Time.realtimeSinceStartup >= _nextPromptSearch)
        {
            _nextPromptSearch = Time.realtimeSinceStartup + 2f;
            _prompt = Object.FindObjectOfType<MonsterCouch.Wyrmspan.Game.TurnActionPromptView>();
        }

        if (_prompt != null && Visibility.IsShown(_prompt.gameObject))
            yield return _prompt.gameObject;
    }

    private static void Collect(GameObject root, List<string> headers, HashSet<int> seenProgress, List<string> progressChanges)
    {
        foreach (TMPro.TMP_Text text in root.GetComponentsInChildren<TMPro.TMP_Text>(false))
        {
            if (text == null || !text.enabled || !Visibility.IsShown(text.gameObject))
                continue;

            string name = text.gameObject.name;
            string value = UiText.TextOf(text);
            if (value.Length == 0)
                continue;

            if (IsHeader(text, name) || IsPromptLine(text))
            {
                if (!headers.Contains(value))
                    headers.Add(value);
            }
            else if (text.transform.parent != null && text.transform.parent.name.Contains("ProgressController"))
            {
                int id = text.GetInstanceID();
                seenProgress.Add(id);
                if (LastProgress.TryGetValue(id, out string old) && old != value)
                    progressChanges.Add(value);
                LastProgress[id] = value;
            }
        }
    }

    /// <summary>The lines of the turn prompt ("Entice a dragon", "Excavate a space"...).</summary>
    private static bool IsPromptLine(TMPro.TMP_Text text)
    {
        for (Transform t = text.transform.parent; t != null; t = t.parent)
        {
            if (t.name.StartsWith("TextPrompts"))
                return true;
        }

        return false;
    }

    private static bool IsHeader(TMPro.TMP_Text text, string name)
    {
        if (name.Contains("Header") || name.Contains("Prompt"))
            return true;
        // The description line under a decision header ("You always have 2 slots for eggs").
        Transform parent = text.transform.parent;
        return name.StartsWith("Description") && parent != null && parent.name.Contains("TextContainer");
    }
}
