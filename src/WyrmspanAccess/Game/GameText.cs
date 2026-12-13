using System.Collections.Generic;
using MonsterCouch.Wyrmspan.Model;
using WyrmspanAccess.Localization;
using WyrmspanAccess.UI;

namespace WyrmspanAccess.Game;

/// <summary>Builds spoken texts for cards, items and caves from the game model and the game's own terms.</summary>
internal static class GameText
{
    /// <summary>Translates an I2 term of the game and turns its icons into words. Empty if the term is missing.</summary>
    public static string Term(string term)
    {
        if (string.IsNullOrEmpty(term))
            return string.Empty;
        string text = I2.Loc.LocalizationManager.GetTranslation(term, true, 0, true, false, null, null, true);
        if (string.IsNullOrEmpty(text))
            return string.Empty;
        return UiText.Clean(text.Replace("{[ICON_PREFIX]}", "light-"));
    }

    public static string CaveName(CaveType cave) => Fallback(Term("UI/Game/Caves/" + cave), cave.ToString());

    public static string ItemName(ItemType type) => type switch
    {
        ItemType.Gold => Loc.Get("sprite.gold"),
        ItemType.Crystal => Loc.Get("sprite.crystal"),
        ItemType.Meat => Loc.Get("sprite.meat"),
        ItemType.Milk => Loc.Get("sprite.milk"),
        ItemType.Egg => Loc.Get("sprite.egg"),
        ItemType.Coin => Loc.Get("sprite.coin"),
        ItemType.DragonCard => Loc.Get("sprite.dragon-card"),
        ItemType.CaveCard => Loc.Get("sprite.cave-card"),
        ItemType.DragonGuild => Loc.Get("sprite.dragon-guild"),
        ItemType.VictoryPoints => Loc.Get("sprite.vp"),
        ItemType.None => Loc.Get("sprite.any-resource"),
        _ => type.ToString(),
    };

    private static string SpriteKey(ItemType type) => type switch
    {
        ItemType.DragonCard => "dragon-card",
        ItemType.CaveCard => "cave-card",
        ItemType.VictoryPoints => "vp",
        ItemType.DragonGuild => "dragon-guild",
        ItemType.None => "any-resource",
        _ => type.ToString().ToLowerInvariant(),
    };

    /// <summary>"1 egg", "2 eggs".</summary>
    public static string Count(int count, ItemType type) => $"{count} {UiText.SpriteName(SpriteKey(type), count)}";

    /// <summary>"1 meat, 2 gold"; empty for an empty list.</summary>
    public static string Items(Il2CppSystem.Collections.Generic.List<ItemCount> items)
    {
        if (items == null)
            return string.Empty;
        var parts = new List<string>();
        for (int i = 0; i < items.Count; i++)
        {
            ItemCount item = items[i];
            if (item != null && item.Count > 0)
                parts.Add(Count(item.Count, TypeOf(item)));
        }

        return string.Join(", ", parts);
    }

    private static bool _loggedItemFormat;

    /// <summary>
    /// The item type of an ItemCount. The generic Type getter returns garbage through the interop,
    /// so the type is read from ToString when it is not a valid enum value.
    /// </summary>
    public static ItemType TypeOf(ItemCount item)
    {
        ItemType type = item.Type;
        if (System.Enum.IsDefined(typeof(ItemType), type))
            return type;
        string text = item.ToString() ?? string.Empty;
        if (!_loggedItemFormat)
        {
            _loggedItemFormat = true;
            Plugin.Logger.LogInfo($"[Items] ItemCount.ToString() = '{text}'");
        }

        ItemType best = ItemType.None;
        int bestIndex = int.MaxValue;
        foreach (ItemType candidate in System.Enum.GetValues(typeof(ItemType)))
        {
            if (candidate == ItemType.None)
                continue;
            int index = text.IndexOf(candidate.ToString(), System.StringComparison.OrdinalIgnoreCase);
            if (index >= 0 && index < bestIndex)
                (best, bestIndex) = (candidate, index);
        }

        return best;
    }

    public static string DragonName(string id) => Fallback(Term("Dragons/Names/" + id), UiText.HumanizeName(id));

    public static string DragonAbility(DragonCard data)
    {
        string text = AbilityText(data);
        string trigger = data == null ? string.Empty : AbilityTrigger(data);
        return text.Length > 0 && trigger.Length > 0 ? $"{trigger}: {text}" : text;
    }

    /// <summary>"When played", "If activated"... from the first ability of a dragon card.</summary>
    private static string AbilityTrigger(DragonCard data)
    {
        try
        {
            var abilities = data.Abilities;
            if (abilities == null || abilities.Count == 0 || abilities[0] == null)
                return string.Empty;
            AbilityType type = abilities[0].Type;
            if (type == AbilityType.None || !System.Enum.IsDefined(typeof(AbilityType), type))
                return string.Empty;
            string key = "ability." + type;
            return Loc.Has(key) ? Loc.Get(key) : string.Empty;
        }
        catch (System.Exception)
        {
            return string.Empty;
        }
    }

    private static string AbilityText(DragonCard data)
    {
        if (data == null)
            return string.Empty;
        string text = Term("Dragons/Abilities/" + data.ID);
        if (text.Length > 0)
            return text;

        var parts = new List<string>();
        for (int i = 0; i < 3; i++)
        {
            string part = Term($"Dragons/Abilities/{data.ID}_{i}");
            if (part.Length > 0)
                parts.Add(part);
        }

        return UiText.JoinSentences(parts);
    }

    public static string CaveAbility(string caveId) => Term("Caves/" + caveId);

    /// <summary>The lines of a dragon card: name and points, size and trait, cost, caves, what lies on it, ability.</summary>
    public static List<string> DragonLines(DragonCardModel model, bool onBoard)
    {
        var lines = new List<string>();
        DragonCard data = model?.Data;
        if (data == null)
            return lines;

        lines.Add(Loc.Get(data.Score == 1 ? "card.dragon.name.one" : "card.dragon.name", DragonName(data.ID), data.Score));
        string size = Term("UI/Game/" + data.Size);
        string trait = data.Trait == DragonTraitType.None ? string.Empty : Term("UI/Game/" + data.Trait);
        lines.Add(trait.Length > 0 ? $"{size}, {trait}" : size);

        if (!onBoard)
        {
            string cost = Items(data.Cost);
            lines.Add(Loc.Get("card.dragon.cost", cost.Length > 0 ? cost : Loc.Get("card.free")));
            var caves = new List<string>();
            if (data.Places != null)
            {
                for (int i = 0; i < data.Places.Count; i++)
                    caves.Add(CaveName(data.Places[i]));
            }

            lines.Add(Loc.Get("card.dragon.caves", string.Join(", ", caves)));
        }

        string held = DragonContents(model);
        lines.Add(held.Length > 0 ? held : Loc.Get("card.dragon.eggs", model.PlacedEggs, data.Eggs));

        string ability = DragonAbility(data);
        if (ability.Length > 0)
            lines.Add(ability);
        return lines;
    }

    /// <summary>Eggs, cached resources and tucked cards on a dragon, e.g. "Eggs 1 of 3, cached: 1 meat, 2 tucked".</summary>
    public static string DragonContents(DragonCardModel model)
    {
        var parts = new List<string> { Loc.Get("card.dragon.eggs", model.PlacedEggs, model.Data.Eggs) };
        string cached = Items(model.CachedItems);
        if (cached.Length > 0)
            parts.Add(Loc.Get("card.dragon.cached", cached));
        int tucked = model.TuckedDragons?.Count ?? 0;
        if (tucked > 0)
            parts.Add(Loc.Get("card.dragon.tucked", tucked));
        return string.Join(", ", parts);
    }

    public static List<string> CaveLines(CaveCardModel model)
    {
        var lines = new List<string>();
        if (model?.Data == null)
            return lines;
        // The card's number says nothing at the table; the ability is the card.
        string ability = CaveAbility(model.Data.ID);
        lines.Add(ability.Length > 0 ? ability : Loc.Get("card.cave.name", model.Data.Number));
        return lines;
    }

    public static string Join(List<string> lines) => UiText.JoinSentences(lines);

    private static string Fallback(string text, string fallback) => string.IsNullOrEmpty(text) ? fallback : text;
}
