using System.Collections.Generic;
using MonsterCouch.Wyrmspan.Game;
using MonsterCouch.Wyrmspan.Model;
using UnityEngine;
using WyrmspanAccess.Localization;

namespace WyrmspanAccess.Game;

/// <summary>
/// Describes selected game objects from the model instead of their visible texts: card slots (the
/// display, the hand, the setup choice) and the spaces of the caves.
/// </summary>
internal static class CardFocus
{
    /// <summary>Full text for the selected object, or null if it is not a card or cave space.</summary>
    public static string Describe(GameObject selected)
    {
        if (selected == null || GameReader.Model == null)
            return null;
        try
        {
            string space = DescribeSpace(selected);
            if (space != null)
                return space;

            string id = FindCardId(selected.transform);
            if (id == null)
                return null;
            List<string> lines = LinesForCard(id);
            if (lines == null)
                return null;
            string state = CardState(selected.transform);
            return state.Length > 0 ? $"{state}, {GameText.Join(lines)}" : GameText.Join(lines);
        }
        catch (System.Exception e)
        {
            Plugin.Logger.LogWarning($"CardFocus failed: {e.Message}");
            return null;
        }
    }

    public static DragonCardModel FindDragon(string id)
    {
        GameModel model = GameReader.Model;
        if (model?.AllDragons == null)
            return null;
        for (int i = 0; i < model.AllDragons.Count; i++)
        {
            DragonCardModel dragon = model.AllDragons[i];
            if (dragon != null && dragon.ID == id)
                return dragon;
        }

        return null;
    }

    public static List<string> LinesForCard(string id)
    {
        GameModel model = GameReader.Model;
        if (model == null)
            return null;
        if (id.StartsWith("Dragon_") && model.AllDragons != null)
        {
            for (int i = 0; i < model.AllDragons.Count; i++)
            {
                DragonCardModel dragon = model.AllDragons[i];
                if (dragon != null && dragon.ID == id)
                    return GameText.DragonLines(dragon, onBoard: false);
            }
        }
        else if (id.StartsWith("Cave_") && model.AllCaveCards != null)
        {
            for (int i = 0; i < model.AllCaveCards.Count; i++)
            {
                CaveCardModel caveCard = model.AllCaveCards[i];
                if (caveCard != null && caveCard.ID == id)
                    return GameText.CaveLines(caveCard);
            }
        }

        return null;
    }

    /// <summary>"selected" or "unavailable" from the highlight objects of a card slot.</summary>
    internal static string CardState(Transform selected)
    {
        Transform current = selected;
        for (int depth = 0; depth < 4 && current != null; depth++, current = current.parent)
        {
            Transform root = current.Find("CardViewRoot");
            if (root == null)
                continue;
            var parts = new List<string>();
            Transform chosen = root.Find("Highlights/Selected");
            if (chosen != null && chosen.gameObject.activeSelf)
                parts.Add(Loc.Get("card.selected"));
            Transform unavailable = current.Find("UnavailableOverlay");
            if (unavailable != null && unavailable.gameObject.activeSelf)
                parts.Add(Loc.Get("state.unavailable"));
            return string.Join(", ", parts);
        }

        return string.Empty;
    }

    /// <summary>Card views are children of a "CardViewRoot" next to the selected hit box, named after the card id.</summary>
    public static string FindCardId(Transform selected)
    {
        Transform current = selected;
        for (int depth = 0; depth < 4 && current != null; depth++, current = current.parent)
        {
            Transform root = current.Find("CardViewRoot");
            if (root == null && current.name == "CardViewRoot")
                root = current;
            if (root == null)
                continue;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.gameObject.activeSelf && (child.name.StartsWith("Dragon_") || child.name.StartsWith("Cave_")))
                    return child.name;
            }
        }

        return null;
    }

    /// <summary>
    /// The selected card or cave space line by line (Up and Down in a row of cards), or null: a
    /// card's state ("selected") comes first, a space starts with its label ("Space 2: ...").
    /// </summary>
    public static List<string> Lines(GameObject selected)
    {
        if (selected == null || GameReader.Model == null)
            return null;
        try
        {
            CardSpaceView view = selected.GetComponentInParent<CardSpaceView>();
            CaveSpaceModel space = view == null ? null : view._boundModel;
            if (space != null)
            {
                foreach (PlayerModel player in GameReader.Players)
                {
                    foreach (CaveType cave in GameReader.CaveOrder(player))
                    {
                        CaveModel caveModel = player.Mat?.Sanctuary?.GetCave(cave);
                        if (caveModel?.CaveSpaces == null)
                            continue;
                        for (int i = 0; i < caveModel.CaveSpaces.Count; i++)
                        {
                            if (caveModel.CaveSpaces[i] != null && caveModel.CaveSpaces[i].Pointer == space.Pointer)
                                return Zones.SpaceLines(space, i, caveModel, player == GameReader.Me ? cave : CaveType.None);
                        }
                    }
                }

                return Zones.SpaceLines(space, 0, null);
            }

            string id = FindCardId(selected.transform);
            List<string> lines = id == null ? null : LinesForCard(id);
            if (lines == null)
                return null;
            lines = new List<string>(lines);
            string state = CardState(selected.transform);
            if (state.Length > 0)
                lines.Insert(0, state);
            return lines;
        }
        catch (System.Exception e)
        {
            Plugin.Logger.LogWarning($"CardFocus lines failed: {e.Message}");
            return null;
        }
    }

    private static string DescribeSpace(GameObject selected)
    {
        CardSpaceView view = selected.GetComponentInParent<CardSpaceView>();
        CaveSpaceModel space = view == null ? null : view._boundModel;
        if (space == null)
            return null;

        foreach (PlayerModel player in GameReader.Players)
        {
            foreach (CaveType cave in GameReader.CaveOrder(player))
            {
                CaveModel caveModel = player.Mat?.Sanctuary?.GetCave(cave);
                if (caveModel?.CaveSpaces == null)
                    continue;
                for (int i = 0; i < caveModel.CaveSpaces.Count; i++)
                {
                    if (caveModel.CaveSpaces[i] != null && caveModel.CaveSpaces[i].Pointer == space.Pointer)
                    {
                        string text = GameText.Join(Zones.SpaceLines(space, i, caveModel, player == GameReader.Me ? cave : CaveType.None));
                        string where = GameText.CaveName(cave);
                        if (!GameReader.IsHuman(player))
                            where = $"{GameReader.Name(player)}, {where}";
                        return $"{where}, {text}";
                    }
                }
            }
        }

        return GameText.Join(Zones.SpaceLines(space, 0, null));
    }
}
