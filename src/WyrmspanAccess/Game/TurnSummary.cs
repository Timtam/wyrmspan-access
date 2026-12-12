using MonsterCouch.Wyrmspan.Model;
using WyrmspanAccess.Localization;

namespace WyrmspanAccess.Game;

/// <summary>Describes a player's last turn action ("Lady Pepper Bot enticed Jaunty Dragonette into the Crimson Cavern").</summary>
internal static class TurnSummary
{
    public static string Describe(PlayerModel player)
    {
        if (player == null)
            return string.Empty;
        PlayerTurnActionInfoModel info = player.LastTurnActionInfo;
        if (!info.IsSet)
            return string.Empty;

        string name = GameReader.Name(player);
        string cave = GameText.CaveName(info.Cave);
        switch (info.Action)
        {
            case TurnActionType.Entice:
                return Loc.Get("turn.entice", name, GameText.DragonName(info.DragonCardID), cave);
            case TurnActionType.Excavate:
                string card = string.IsNullOrEmpty(info.CaveCardID) ? string.Empty : GameText.CaveAbility(info.CaveCardID);
                return card.Length > 0 ? Loc.Get("turn.excavate.card", name, cave, card) : Loc.Get("turn.excavate", name, cave);
            case TurnActionType.Explore:
                return Loc.Get("turn.explore", name, cave);
            case TurnActionType.Pass:
                return Loc.Get("turn.pass", name);
            case TurnActionType.Setup:
                SetupChoiceModel setup = info.SetupChoice;
                return Loc.Get("turn.setup", name, GameText.Count(setup.DragonsKept, ItemType.DragonCard), GameText.Count(setup.CavesKept, ItemType.CaveCard));
        }

        return string.Empty;
    }

    /// <summary>A key that changes whenever the player takes a new turn action.</summary>
    public static string Key(PlayerModel player)
    {
        PlayerTurnActionInfoModel info = player.LastTurnActionInfo;
        return info.IsSet ? $"{info.TurnNumber}/{info.Action}/{info.DragonCardID}/{info.CaveCardID}/{info.Cave}" : string.Empty;
    }
}
