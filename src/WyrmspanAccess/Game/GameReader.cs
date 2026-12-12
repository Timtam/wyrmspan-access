using System.Collections.Generic;
using MonsterCouch.Wyrmspan.Game;
using MonsterCouch.Wyrmspan.Model;
using UnityEngine;

namespace WyrmspanAccess.Game;

/// <summary>Finds the running game's model. All reads are null-safe: outside a game everything is null or empty.</summary>
internal static class GameReader
{
    private static GameFlowFsm _fsm;
    private static float _nextSearch;

    public static GameModel Model
    {
        get
        {
            if (_fsm == null && Time.realtimeSinceStartup >= _nextSearch)
            {
                _nextSearch = Time.realtimeSinceStartup + 1f;
                _fsm = Object.FindObjectOfType<GameFlowFsm>();
            }

            return _fsm == null ? null : _fsm.GameModel;
        }
    }

    public static bool IsHuman(PlayerModel player) =>
        player?.Profile != null && player.Profile.TryCast<HumanPlayerProfileModel>() != null;

    /// <summary>The local human player (the first human in seat order).</summary>
    public static PlayerModel Me
    {
        get
        {
            foreach (PlayerModel player in Players)
            {
                if (IsHuman(player))
                    return player;
            }

            return null;
        }
    }

    /// <summary>All players in turn order.</summary>
    public static List<PlayerModel> Players
    {
        get
        {
            var result = new List<PlayerModel>();
            GameModel model = Model;
            if (model == null)
                return result;

            var order = model.PlayerModelsOrder;
            if (order != null && order.Count > 0)
            {
                for (int i = 0; i < order.Count; i++)
                {
                    PlayerModel player = model.GetPlayerModelForID(order[i]);
                    if (player != null)
                        result.Add(player);
                }
            }
            else if (model.PlayerModels != null)
            {
                for (int i = 0; i < model.PlayerModels.Count; i++)
                    result.Add(model.PlayerModels[i]);
            }

            return result;
        }
    }

    public static string Name(PlayerModel player) => player?.Profile?.Name ?? "?";

    public static PlayerModel ById(PlayerID id) => Model?.GetPlayerModelForID(id);

    /// <summary>The caves of a player's sanctuary in their order on the mat.</summary>
    public static List<CaveType> CaveOrder(PlayerModel player)
    {
        var caves = new List<CaveType> { CaveType.Crimson, CaveType.Golden, CaveType.Amethyst };
        SanctuaryModel sanctuary = player?.Mat?.Sanctuary;
        if (sanctuary != null)
            caves.Sort((a, b) => sanctuary.GetCaveOrder(a).CompareTo(sanctuary.GetCaveOrder(b)));
        return caves;
    }

    public static List<DragonCardModel> DragonsInHand(PlayerModel player)
    {
        var result = new List<DragonCardModel>();
        var list = player?.PlayerHand?._dragonCards;
        if (list != null)
        {
            for (int i = 0; i < list.Count; i++)
                result.Add(list[i]);
        }

        return result;
    }

    public static List<CaveCardModel> CavesInHand(PlayerModel player)
    {
        var result = new List<CaveCardModel>();
        var list = player?.PlayerHand?._caveCards;
        if (list != null)
        {
            for (int i = 0; i < list.Count; i++)
                result.Add(list[i]);
        }

        return result;
    }

    public static int Count(PlayerModel player, ItemType type) => player?.Items == null ? 0 : player.Items.Get(type);

    /// <summary>Number of dragons in a player's sanctuary.</summary>
    public static int DragonCount(PlayerModel player) => player?.Mat?.Sanctuary?.GetDragonsOnMatCount() ?? 0;
}
