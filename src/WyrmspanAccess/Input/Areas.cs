using System.Text.RegularExpressions;
using UnityEngine;

namespace WyrmspanAccess.Input;

/// <summary>
/// The fixed areas the arrow keys move in, like the zones of Wingspan Access: the hand, a cave of the
/// sanctuary, the card display, the window of the current decision, the turn prompt, the supply,
/// the dragon guild, popups, the pause menu and the final scoring. The arrows never leave an area;
/// H, M, W and S, O and the decisions themselves change it. Controls outside every area (help,
/// pause and cave switcher buttons, round objectives, bug report) are not reached with the arrows.
/// </summary>
internal static class Areas
{
    private static readonly Regex CaveRoot = new(@"^SanctuaryCave_\d+$");

    /// <summary>The area key of a control ("hand", "cave:SanctuaryCave_1", "effect:&lt;window&gt;"), or null outside every area.</summary>
    public static string Of(GameObject target) => target == null ? null : Of(target, out _);

    /// <summary>The area key and the object that holds the area's controls.</summary>
    public static string Of(GameObject target, out Transform root)
    {
        root = null;
        if (target == null)
            return null;
        Transform child = null;
        for (Transform current = target.transform; current != null; child = current, current = current.parent)
        {
            string name = current.name;
            root = current;
            if (name == "GameScoring_Panel")
                return "scoring";
            if (name == "PauseMenu_Panel")
                return "menu";
            if (name == "EffectScreen" && child != null)
            {
                root = child;
                return "effect:" + child.name;
            }
            if (name.StartsWith("TooltipLayer") || name.EndsWith("Popup"))
                return "popup";
            if (name == "PlayerHand_Container")
                return "hand";
            if (name == "CardDisplay_Overview")
                return "display";
            if (CaveRoot.IsMatch(name))
                return "cave:" + name;
            if (name == "TurnActionPrompt")
                return "prompt";
            if (name == "ItemsPanel")
                return name;
            if (name.StartsWith("DragonGuild"))
                return "guild";
        }

        root = null;
        return null;
    }

    /// <summary>Areas that are one row of cards or spaces: Left and Right go through it, Up and Down read the selected item line by line.</summary>
    public static bool IsRow(string area) => area != null && (area == "hand" || area == "display" || area.StartsWith("cave:"));
}
