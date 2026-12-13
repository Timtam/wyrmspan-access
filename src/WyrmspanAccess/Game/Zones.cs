using System;
using System.Collections.Generic;
using MonsterCouch.Wyrmspan.Model;
using UnityEngine;
using WyrmspanAccess.Input;
using WyrmspanAccess.Localization;
using WyrmspanAccess.Speech;

namespace WyrmspanAccess.Game;

/// <summary>
/// Read-only views of the game, opened with the number keys like in Wingspan Access. Inside a zone,
/// Left and Right go through the items, Up and Down through the lines of an item, Home and End jump,
/// and Escape returns to the game. The keys a zone uses do not reach the game.
/// </summary>
internal static class Zones
{
    private sealed class Item
    {
        public List<string> Lines = new();
        public string Text => GameText.Join(Lines);
    }

    private sealed class Zone
    {
        public string Name;
        public Func<string> Summary;
        public Func<List<Item>> Items;
    }

    private static readonly KeyCode[] NumberKeys =
    {
        KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5,
        KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9, KeyCode.Alpha0,
    };

    private static readonly KeyCode[] ZoneKeys =
    {
        KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.Home, KeyCode.End, KeyCode.Escape,
    };

    private static Zone _zone;
    private static int _zoneNumber;
    private static int _item;
    private static int _line;

    public static bool IsOpen => _zone != null;

    public static void Tick()
    {
        bool modifier = UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl)
            || UnityEngine.Input.GetKey(KeyCode.LeftAlt) || UnityEngine.Input.GetKey(KeyCode.RightAlt);
        if (modifier || GameReader.Model == null)
            return;

        for (int i = 0; i < NumberKeys.Length; i++)
        {
            if (UnityEngine.Input.GetKeyDown(NumberKeys[i]))
            {
                Open(i + 1);
                return;
            }
        }

        if (_zone == null)
            return;

        bool shift = UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
        if (shift)
            return;

        if (Pressed(KeyCode.Escape))
        {
            _zone = null;
            ScreenReader.Say(Loc.Get("zone.closed"));
            return;
        }

        if (Pressed(KeyCode.RightArrow))
            MoveItem(1);
        else if (Pressed(KeyCode.LeftArrow))
            MoveItem(-1);
        else if (Pressed(KeyCode.Home))
            MoveItem(int.MinValue);
        else if (Pressed(KeyCode.End))
            MoveItem(int.MaxValue);
        else if (Pressed(KeyCode.DownArrow))
            MoveLine(1);
        else if (Pressed(KeyCode.UpArrow))
            MoveLine(-1);
        else if (AnyOtherGameKey())
            _zone = null;
    }

    /// <summary>A key that goes to the game ends the zone, so that the arrows move the game's selection again.</summary>
    private static bool AnyOtherGameKey() =>
        UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter)
        || UnityEngine.Input.GetKeyDown(KeyCode.Space) || UnityEngine.Input.GetKeyDown(KeyCode.Tab)
        || UnityEngine.Input.GetKeyDown(KeyCode.Backspace);

    private static bool Pressed(KeyCode key)
    {
        if (!UnityEngine.Input.GetKeyDown(key))
            return false;
        KeyboardBridge.Swallow(key);
        return true;
    }

    private static void Open(int number)
    {
        Zone zone = Build(number);
        if (zone == null)
            return;

        _zone = zone;
        _zoneNumber = number;
        _item = 0;
        _line = 0;
        List<Item> items = zone.Items();
        string summary = zone.Summary?.Invoke() ?? string.Empty;
        string first = items.Count > 0 ? Position(items, 0) + items[0].Text : Loc.Get("zone.empty");
        string head = summary.Length > 0 ? $"{zone.Name}, {summary}" : zone.Name;
        ScreenReader.Say($"{head}. {first}");
    }

    private static string Position(List<Item> items, int index) =>
        items.Count > 1 ? Loc.Get("zone.position", index + 1, items.Count) + " " : string.Empty;

    private static void MoveItem(int step)
    {
        List<Item> items = _zone.Items();
        if (items.Count == 0)
        {
            ScreenReader.Say(Loc.Get("zone.empty"));
            return;
        }

        int target = step == int.MinValue ? 0 : step == int.MaxValue ? items.Count - 1 : _item + step;
        target = Math.Max(0, Math.Min(items.Count - 1, target));
        bool edge = target == _item && step != int.MinValue && step != int.MaxValue;
        _item = target;
        _line = 0;
        string text = Position(items, _item) + items[_item].Text;
        ScreenReader.Say(edge ? $"{Loc.Get(step > 0 ? "zone.end" : "zone.start")}. {text}" : text);
    }

    private static void MoveLine(int step)
    {
        List<Item> items = _zone.Items();
        if (items.Count == 0)
            return;
        _item = Math.Min(_item, items.Count - 1);
        List<string> lines = items[_item].Lines;
        if (lines.Count == 0)
            return;
        _line = Math.Max(0, Math.Min(lines.Count - 1, _line + step));
        ScreenReader.Say(lines[_line]);
    }

    private static Zone Build(int number)
    {
        PlayerModel me = GameReader.Me;
        if (me == null)
            return null;

        switch (number)
        {
            case 1:
            case 2:
            case 3:
                CaveType cave = GameReader.CaveOrder(me)[number - 1];
                return new Zone
                {
                    Name = GameText.CaveName(cave),
                    Summary = () => CaveSummary(me, cave),
                    Items = () => CaveItems(me, cave),
                };
            case 4:
                return new Zone { Name = Loc.Get("zone.guild"), Items = GuildItems };
            case 5:
                return new Zone { Name = Loc.Get("zone.display"), Items = DisplayItems };
            case 6:
                return new Zone { Name = Loc.Get("zone.supply"), Summary = () => ResourceTotal(me), Items = () => SupplyItems(me) };
            case 7:
                return new Zone
                {
                    Name = Loc.Get("zone.hand"),
                    Summary = () => Loc.Get("zone.hand.summary", GameReader.DragonsInHand(me).Count, GameReader.CavesInHand(me).Count),
                    Items = () => HandItems(me),
                };
            case 8:
                return new Zone { Name = Loc.Get("zone.status"), Items = StatusItems };
            case 9:
                return new Zone { Name = Loc.Get("zone.players"), Items = PlayerItems };
            case 10:
                return new Zone { Name = Loc.Get("zone.objectives"), Summary = RoundSummary, Items = ObjectiveItems };
        }

        return null;
    }

    // ---- caves ----

    internal static string CaveSummary(PlayerModel player, CaveType type)
    {
        CaveModel cave = player.Mat?.Sanctuary?.GetCave(type);
        if (cave == null)
            return string.Empty;
        return Loc.Get("zone.cave.summary", cave.GetDragonsCount(), cave.GetCaveCardsCount());
    }

    /// <summary>Texts and icons shown on a space of the visible sanctuary (the bonuses of exploration spaces).</summary>
    private static string SpaceViewText(CaveType cave, int index)
    {
        foreach (MonsterCouch.Wyrmspan.Game.CaveSpaceView view in UnityEngine.Object.FindObjectsOfType<MonsterCouch.Wyrmspan.Game.CaveSpaceView>())
        {
            if (view == null || view.CaveType != cave || view.Index != index)
                continue;
            var parts = UI.UiText.CollectTexts(view.gameObject);
            // Every bonus shows the explorer and a plus sign; only the reward itself is worth saying.
            string activated = Loc.Get("sprite.if-activated");
            foreach (string icon in UI.UiText.CollectIcons(view.gameObject))
            {
                if (icon != "plus" && icon != activated)
                    parts.Add(icon);
            }

            return UI.UiText.JoinTexts(parts);
        }

        return string.Empty;
    }

    /// <summary>
    /// True for spaces that hold a card (dragon or cave card); the others are the exploration
    /// bonuses printed between them and the end of the cave.
    /// </summary>
    private static bool IsCardSpace(CaveSpaceModel space)
    {
        if (space.HasDragon || space.HasCaveCard || space.IsExcavationSite)
            return true;
        CaveSpace data = space.CaveSpace;
        return data != null && data.IsStartingCave;
    }

    /// <summary>"Space 2" for the second card space of a cave, "Bonus 2" for the exploration bonus before it.</summary>
    internal static string SpaceLabel(CaveModel cave, int index)
    {
        if (cave?.CaveSpaces == null || index < 0 || index >= cave.CaveSpaces.Count)
            return Loc.Get("zone.cave.column", index + 1);
        int cards = 0;
        for (int i = 0; i < index; i++)
        {
            if (cave.CaveSpaces[i] != null && IsCardSpace(cave.CaveSpaces[i]))
                cards++;
        }

        CaveSpaceModel space = cave.CaveSpaces[index];
        if (space != null && IsCardSpace(space))
            return Loc.Get("zone.cave.column", cards + 1);
        if (space != null && space.EndsExploration)
            return Loc.Get("zone.cave.end");
        return Loc.Get("zone.cave.bonus", cards + 1);
    }

    internal static List<string> SpaceLines(CaveSpaceModel space, int index, CaveModel caveModel, CaveType cave = CaveType.None)
    {
        var lines = new List<string>();
        string where = caveModel == null ? Loc.Get("zone.cave.column", index + 1) : SpaceLabel(caveModel, index);
        if (space.HasDragon)
        {
            List<string> dragon = GameText.DragonLines(space.DragonCard, onBoard: true);
            if (dragon.Count > 0)
                dragon[0] = $"{where}: {dragon[0]}";
            lines.AddRange(dragon);
            return lines;
        }

        if (space.HasCaveCard)
        {
            List<string> caveCard = GameText.CaveLines(space.CaveCard);
            lines.Add($"{where}: {Loc.Get("zone.cave.excavated")}");
            lines.AddRange(caveCard);
            return lines;
        }

        CaveSpace data = space.CaveSpace;
        if (data != null && data.IsStartingCave)
        {
            lines.Add($"{where}: {Loc.Get("zone.cave.open")}");
            return lines;
        }

        if (space.IsExcavationSite)
        {
            string cost = data == null ? string.Empty : GameText.Items(data.ExcavateCost);
            lines.Add($"{where}: {Loc.Get("zone.cave.closed")}" + (cost.Length > 0 ? ", " + Loc.Get("zone.cave.cost", cost) : string.Empty));
            return lines;
        }

        string bonus = cave == MonsterCouch.Wyrmspan.Model.CaveType.None ? string.Empty : SpaceViewText(cave, index);
        if (bonus.Length == 0)
            bonus = Loc.Get(space.EndsExploration ? "zone.cave.end.none" : "zone.cave.step");
        lines.Add($"{where}: {bonus}");
        return lines;
    }

    private static List<Item> CaveItems(PlayerModel player, CaveType type)
    {
        var items = new List<Item>();
        CaveModel cave = player.Mat?.Sanctuary?.GetCave(type);
        if (cave?.CaveSpaces == null)
            return items;

        for (int i = 0; i < cave.CaveSpaces.Count; i++)
        {
            CaveSpaceModel space = cave.CaveSpaces[i];
            if (space == null)
                continue;
            items.Add(new Item { Lines = SpaceLines(space, i, cave, type) });
        }

        return items;
    }

    // ---- hand ----

    private static List<Item> HandItems(PlayerModel player)
    {
        var items = new List<Item>();
        foreach (DragonCardModel dragon in GameReader.DragonsInHand(player))
            items.Add(new Item { Lines = GameText.DragonLines(dragon, onBoard: false) });
        foreach (CaveCardModel caveCard in GameReader.CavesInHand(player))
            items.Add(new Item { Lines = GameText.CaveLines(caveCard) });
        return items;
    }

    // ---- supply ----

    private static readonly ItemType[] Resources = { ItemType.Meat, ItemType.Gold, ItemType.Crystal, ItemType.Milk };

    private static List<Item> SupplyItems(PlayerModel player)
    {
        var items = new List<Item>();
        void Add(string text) => items.Add(new Item { Lines = { text } });

        Add(Loc.Get("supply.coins", GameReader.Count(player, ItemType.Coin)));
        // One entry per resource, like the food in Wingspan Access.
        foreach (ItemType type in Resources)
            Add(GameText.Count(GameReader.Count(player, type), type));
        MatModel mat = player.Mat;
        if (mat != null)
        {
            Add(Loc.Get("supply.mat-eggs", mat.Eggs.PlacedEggs, mat.Eggs.MaximumEggs));
            Add(Loc.Get("supply.all-eggs", mat.GetAllPlacedEggsCount()));
        }

        Add(Loc.Get("zone.hand.summary", GameReader.DragonsInHand(player).Count, GameReader.CavesInHand(player).Count));
        GameModel model = GameReader.Model;
        if (model?.DragonGuild != null)
            Add(Loc.Get("supply.markers", model.DragonGuild.GetRemainingMarkersCount(player.PlayerID)));
        Add(Loc.Get("supply.score", Score(player)));
        return items;
    }

    private static string ResourceTotal(PlayerModel player)
    {
        int total = 0;
        foreach (ItemType type in Resources)
            total += GameReader.Count(player, type);
        return Loc.Get("supply.resources.total", total);
    }

    internal static int Score(PlayerModel player)
    {
        try
        {
            return player.PlayerScoreModel?.TotalScore() ?? 0;
        }
        catch
        {
            return 0;
        }
    }

    // ---- display ----

    private static List<Item> DisplayItems()
    {
        var items = new List<Item>();
        CardDisplayModel display = GameReader.Model?.CardDisplay;
        if (display == null)
            return items;

        var dragons = display.Dragons;
        if (dragons?._slots != null)
        {
            for (int i = 0; i < dragons._slots.Length; i++)
            {
                DragonCardModel dragon = dragons._slots[i];
                if (dragon != null)
                    items.Add(new Item { Lines = GameText.DragonLines(dragon, onBoard: false) });
            }
        }

        var caves = display.Caves;
        if (caves?._slots != null)
        {
            for (int i = 0; i < caves._slots.Length; i++)
            {
                CaveCardModel caveCard = caves._slots[i];
                if (caveCard != null)
                    items.Add(new Item { Lines = GameText.CaveLines(caveCard) });
            }
        }

        return items;
    }

    // ---- status ----

    private static List<Item> StatusItems()
    {
        var items = new List<Item>();
        void Add(string text) => items.Add(new Item { Lines = { text } });

        GameModel model = GameReader.Model;
        string round = RoundSummary();
        if (round.Length > 0)
            Add(round);
        PlayerModel owner = model == null ? null : GameReader.ById(model.TurnOwnerID);
        if (owner != null)
            Add(GameReader.IsHuman(owner) ? Loc.Get("status.your-turn") : Loc.Get("turn.other", GameReader.Name(owner)));
        PlayerModel me = GameReader.Me;
        if (me != null)
            Add(Loc.Get("supply.coins", GameReader.Count(me, ItemType.Coin)));
        var passed = new List<string>();
        foreach (PlayerModel player in GameReader.Players)
        {
            if (model?.PassedPlayers != null && model.PassedPlayers.Contains(player.PlayerID))
                passed.Add(GameReader.Name(player));
        }

        if (passed.Count > 0)
            Add(Loc.Get("status.passed", string.Join(", ", passed)));
        string decision = UI.DecisionAnnouncer.CurrentHeader;
        if (decision.Length > 0)
            Add(decision);
        return items;
    }

    // ---- players ----

    private static List<Item> PlayerItems()
    {
        var items = new List<Item>();
        GameModel model = GameReader.Model;
        foreach (PlayerModel player in GameReader.Players)
        {
            var item = new Item();
            bool passed = model?.PassedPlayers != null && model.PassedPlayers.Contains(player.PlayerID);
            string name = GameReader.Name(player);
            if (model != null && model.TurnOwnerID == player.PlayerID)
                name = Loc.Get("players.current", name);
            if (passed)
                name = Loc.Get("players.passed", name);
            item.Lines.Add(Loc.Get("players.head", name, GameReader.Count(player, ItemType.Coin), Score(player)));

            var resources = new List<string>();
            foreach (ItemType type in Resources)
                resources.Add(GameText.Count(GameReader.Count(player, type), type));
            item.Lines.Add(string.Join(", ", resources));
            item.Lines.Add(Loc.Get("zone.hand.summary", GameReader.DragonsInHand(player).Count, GameReader.CavesInHand(player).Count));

            var caves = new List<string>();
            foreach (CaveType cave in GameReader.CaveOrder(player))
            {
                CaveModel caveModel = player.Mat?.Sanctuary?.GetCave(cave);
                if (caveModel != null)
                    caves.Add($"{GameText.CaveName(cave)}: {Loc.Get("zone.cave.summary", caveModel.GetDragonsCount(), caveModel.GetCaveCardsCount())}");
            }

            item.Lines.Add(string.Join("; ", caves));
            if (player.Mat != null)
                item.Lines.Add(Loc.Get("supply.all-eggs", player.Mat.GetAllPlacedEggsCount()));
            string last = TurnSummary.Describe(player);
            if (last.Length > 0)
                item.Lines.Add(last);

            // The dragons of other players, one line each.
            if (!GameReader.IsHuman(player))
            {
                foreach (CaveType cave in GameReader.CaveOrder(player))
                {
                    CaveModel caveModel = player.Mat?.Sanctuary?.GetCave(cave);
                    if (caveModel?.CaveSpaces == null)
                        continue;
                    for (int i = 0; i < caveModel.CaveSpaces.Count; i++)
                    {
                        CaveSpaceModel space = caveModel.CaveSpaces[i];
                        if (space != null && space.HasDragon)
                            item.Lines.Add($"{GameText.CaveName(cave)}: {GameText.DragonName(space.DragonCard.Data.ID)}, {GameText.DragonContents(space.DragonCard)}");
                    }
                }
            }

            items.Add(item);
        }

        return items;
    }

    // ---- objectives ----

    private static string RoundSummary()
    {
        RoundTrackerModel tracker = GameReader.Model?.RoundTrackerModel;
        return tracker == null ? string.Empty : Loc.Get("round.status", tracker.CurrentRoundToDisplay, tracker.RoundsCount);
    }

    private static List<Item> ObjectiveItems()
    {
        var items = new List<Item>();
        RoundTrackerModel tracker = GameReader.Model?.RoundTrackerModel;
        if (tracker?.Spaces == null)
            return items;

        List<PlayerModel> players = GameReader.Players;
        for (int i = 0; i < tracker.Spaces.Count; i++)
        {
            RoundTrackerSpaceModel space = tracker.Spaces[i];
            if (space == null)
                continue;
            var item = new Item();
            item.Lines.Add(Loc.Get("objective.head", i + 1, ObjectiveName(space.Objective)));

            var counts = new List<string>();
            foreach (PlayerModel player in players)
            {
                int count = 0;
                try
                {
                    count = space.GetPlayerCount(player.PlayerID);
                }
                catch
                {
                    // Counts are only filled when the round is scored.
                }

                counts.Add($"{GameReader.Name(player)} {count}");
            }

            item.Lines.Add((space.IsScored ? Loc.Get("objective.scored") : Loc.Get("objective.open")) + ": " + string.Join(", ", counts));
            var scoring = space.Scoring?.Elements;
            if (scoring != null)
            {
                var points = new List<string>();
                for (int p = 0; p < scoring.Count; p++)
                    points.Add(scoring[p].ToString());
                item.Lines.Add(Loc.Get("objective.points", string.Join(", ", points)));
            }

            items.Add(item);
        }

        return items;
    }

    /// <summary>Objective names are only on the tiles of the HUD, so they are read from there.</summary>
    private static string ObjectiveName(Objective objective)
    {
        if (objective == null)
            return string.Empty;
        foreach (string id in new[] { objective.ID, objective.TileID, objective.name })
        {
            if (string.IsNullOrEmpty(id))
                continue;
            GameObject tile = GameObject.Find(id);
            if (tile == null)
                continue;
            Transform name = tile.transform.Find("Name_Text");
            TMPro.TMP_Text text = name == null ? tile.GetComponentInChildren<TMPro.TMP_Text>(true) : name.GetComponent<TMPro.TMP_Text>();
            string value = UI.UiText.TextOf(text);
            if (value.Length > 0)
                return value;
        }

        return UI.UiText.HumanizeName(objective.ID ?? string.Empty);
    }

    // ---- dragon guild ----

    private static List<Item> GuildItems()
    {
        var items = new List<Item>();
        GameObject panel = GameObject.Find("DragonGuild_Panel");
        if (panel == null)
        {
            foreach (Transform t in Resources_FindPanels())
                panel = t.gameObject;
        }

        GameModel model = GameReader.Model;
        if (model?.DragonGuildTrack != null)
        {
            var positions = new List<string>();
            foreach (PlayerModel player in GameReader.Players)
                positions.Add($"{GameReader.Name(player)} {model.DragonGuildTrack.GetPlayerPosition(player.PlayerID)}");
            items.Add(new Item { Lines = { Loc.Get("guild.track", string.Join(", ", positions)) } });
        }

        if (panel != null)
        {
            foreach (TMPro.TMP_Text text in panel.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                string value = UI.UiText.TextOf(text);
                string name = text.gameObject.name;
                bool useful = name == "GuildName_Text" || name == "BonusEffect_Text" || name == "Header_Text" || name == "Points_Text";
                if (useful && value.Length > 0)
                    items.Add(new Item { Lines = { value } });
            }
        }

        return items;
    }

    private static IEnumerable<Transform> Resources_FindPanels()
    {
        foreach (MonsterCouch.View.UI.Panel panel in UnityEngine.Resources.FindObjectsOfTypeAll<MonsterCouch.View.UI.Panel>())
        {
            if (panel != null && panel.gameObject.name.StartsWith("DragonGuild_Panel"))
                yield return panel.transform;
        }
    }
}
