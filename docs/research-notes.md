# Wyrmspan accessibility mod: research notes

Findings from the initial investigation (2026-12-11). Everything below was read from the BepInEx
interop assemblies (with `tools/InteropInspector`), from string literals in `global-metadata.dat`,
and from one `LogOutput.log` of a game start. Nothing was decompiled and the game was not run for
this. Member names are reliable. Behaviour, string constant values and scene wiring are inferred and
marked as such where they are not certain.

## Game build

- Steam app **5659990** ("Wyrmspan Playtest"), build id 27291962, installed at
  `C:\Program Files (x86)\Steam\steamapps\common\Wyrmspan Playtest`. The game reports version
  `0.1.13.1210.1627`.
- Unity **6000.3.10f1**, IL2CPP, **x64** (`GameAssembly.dll` is PE32+ x86-64). Metadata version 39.
  BepInEx 6.0.0-be.793 generates 180 interop assemblies; the first start ran Cpp2IL and the
  interop generator without errors.
- Game code is split into several assemblies:
  - `MonsterCouch.Wyrmspan.Game` (1569 types): game flow, views, input, effects, AI, tutorial.
  - `MonsterCouch.Wyrmspan.Model`: game state (`GameModel`, `PlayerModel`...) and BGDatabase card data.
  - `MonsterCouch.Wyrmspan.Shared`: input manager, input constants, settings, scene names.
  - `MonsterCouch.Wyrmspan.AppMain` / `.MainMenu` / `.Online`: boot, (empty) main menu, Nakama online.
  - `MonsterCouch.UI`: the panel system (`MonsterCouch.View.UI.*`), `AdvancedButton`/`AdvancedToggle`, tabs.
  - `MonsterCouch.UI.Tooltips`, `MonsterCouch.Common` (FSM framework, utilities),
    `MonsterCouch.Common.Core` (languages, platform, Steam), `MonsterCouch.Common.SpanEssentials`
    (the **ability effect system**, hand/card slot views, `SelectableList`),
    `MonsterCouch.Common.DeveloperConsole`, `MonsterCouch.Common.Zenject`.
- Third party: Zenject/Extenject, UniTask, DOTween, Feel (MoreMountains), Rewired, TextMeshPro,
  I2 Localization (`I2loc.dll`), IEVO uGUIDirectedNavigation, BGDatabase, Spine, Addressables,
  Nakama, Steamworks.NET, GameAnalytics, Quantum Console (`QFSW.QC*`), Unity UserReporting.
- **No Unity Input System package** (`Unity.InputSystem.dll` is absent). Input is Rewired on top of the
  legacy input manager. **No Anti-Cheat Toolkit** assemblies are shipped.

### Scenes and boot

- `MonsterCouch.Wyrmspan.Shared.SceneNames`: `Preloading`, `UserEngagement`, `MainMenu`, `Game`,
  `Campaign`, `LoadingScreen` (static string properties; values are set in the static constructor).
- Log of one start: `Scn_UserEngagement` is loaded, then directly **`Scn_Game`**. The playtest has no
  main menu: `UserEngagementController.GrabUserAndLoadGameScene` goes straight to the game, and
  `MonsterCouch.Wyrmspan.MainMenu.MainMenuController` has no members at all.
- At start the log warns that the script on GameObject `QaattScriptRunner` is missing, so the QA
  automation runner was stripped from this build.
- Zenject `ProjectContext` is created on start (seen in a log stack trace). Most game services
  (`PanelSystem`, `PanelResolver`, `GameController`, `TurnActionPromptController`...) are plain C#
  objects bound in Zenject, not MonoBehaviours, so they cannot be found with `FindObjectOfType`.

## Input

- `MonsterCouch.Wyrmspan.Shared.WyrmspanInputManager` (MonoBehaviour) wraps Rewired:
  - `GetPlayer()` returns the Rewired `Player` (static `PlayerId`), `IsAnyNavigationInputPressed()`.
  - Static `GameControlType` (enum `MouseTouch`, `Gamepad`, `None`) and the event
    `Action<GameControlType> ControllerChanged`. It is updated in `OnActiveControllerChanged`.
  - **`SetJoystickState(Boolean isEnable, Boolean isForceGamepad)`**: candidate for forcing gamepad mode.
  - `HasAnyJoystickController()`, `CursorVisible`.
- `MonsterCouch.View.UI.InputControllerState`: static `IsUsingGamepad`, `IsUsingTouch` (used by the UI library).
- Rewired action names are strings in `MonsterCouch.Wyrmspan.Shared.InputConsts`:
  `UIHorizontal`, `UIVertical`, `UIRightHorizontal`, `UIRightVertical`, `UISubmit`, `UICancel`,
  `UICloseWindow`, `UISkip`, `UIMenu`, `UIOption1`-`UIOption6`, `UIDPadUp/Down/Left/Right`,
  `UIRightStickButton`, `UIToggleDragonPark`, `UIToggleEnchantments`, `UIToggleResources`,
  `UiTogglePlayerHand`, `UIPreviousTab`, `UINextTab`, `SanctuarySwitchCave`, `SanctuaryToggleOverview`,
  `SanctuaryExplore`, `RightMouseButton`. The literals `UIHorizontal`, `UIVertical`, `UISubmit`,
  `UICancel`, `UICloseWindow`, `UISkip`, `UIMenu`, `UIDPadUp/Down`, `UINextTab`, `UIPreviousTab`
  exist in the string literal pool, so those actions are most likely named exactly like the
  properties. For the others (Sanctuary*, Option*) the literals could not be matched; read the values
  at runtime. There is **no generated `RewiredConsts` class**.
- Keyboard bindings live in the Rewired `InputManager` data inside the scene assets and could not be
  read statically. **Dump the keyboard map at runtime** (as in Wingspan) before designing keys.
- EventSystem: `Assembly-CSharp` contains `Rewired.Integration.UnityUI.RewiredEventSystem` and
  `RewiredStandaloneInputModule` (as in Wingspan). Whether the scene uses them was not verified;
  check `EventSystem.current` and its input module at runtime.
- How the game consumes actions:
  - **`MonsterCouch.Wyrmspan.Game.GameInputController`** (MonoBehaviour): `ProcessInput()` and
    `ProcessAction(String actionName, Func<IGamepadInputReceiver, Boolean> handler)` dispatch to a
    Zenject-injected `List<IGamepadInputReceiver> _receivers`; it also handles right-click-cancel.
    Static `IsGamepadFocusInPanel()`, `ClearDeactivatedSelection()`.
  - `IGamepadInputReceiver` (Shared): `CanProcessInput`, `HandleUISubmit`, `HandleUICancel`,
    `HandleDPadUp/Down`, `HandlePreviousTab/NextTab`, `HandleUICloseWindow`, `HandleUISkip`,
    `HandleExplore`. Implemented by `PlayerHandInput` (DPadDown, UICancel), `SanctuaryGamepadInput`
    (DPadUp), `CaveExplorationGamepadInput` (Explore).
  - Per-control bindings (component on the button, with an `_actionName` string, polled in `LateUpdate`
    through `GamepadPressEdge.TryTakePress`): `ButtonGamepadBinding` (clicks a `Button`),
    `ToggleGamepadBinding` (flips an `AdvancedToggle`), `HidePanelGamepadBinding` (hides its panel),
    `NewTurnPopupView.TryDismissFromGamepad`, `PauseMenuController.IsMenuTogglePressed`.
  - `GamepadInputArbiter` (static): `MarkHandled(action)`, `WasHandledThisFrame(action)`,
    `IsDeveloperConsoleActive()`, `IsGameInputSuspended()` (true while the user report panel is open).
  - `ShoulderButtonsTabGroupInputMode` switches tabs with `UIPreviousTab`/`UINextTab`.

## UI architecture: panels

There is no screen stack like Wingspan's `GamepadController`. All windows are
`MonsterCouch.View.UI.Panel` components managed by `PanelSystem`.

- **`Panel`** (MonoBehaviour, `MonsterCouch.UI`):
  - `Show()`, `ShowImmediate()`, `Hide(CancellationToken)`, `HideImmediate()`, `SetVisible(bool)`, `Destroy`.
  - State: `IsVisible`, `IsOnScreen`, `IsShowing`, `IsHiding`, `IsTransitioning`, `IsInteractable`,
    `IsTakingInput`, `IsBlockingLowerPriorityPanels`, `CurrentSortingOrder`.
  - `DefaultSelectable` (`_defaultSelectable`) is the element to focus when the panel opens.
  - Events per instance: `VisibilityChanged(bool)`, `BecameVisible`, `BecameHidden`, `ShowCompleted`,
    `HideCommitting`, `Destroying`, `Revalidated`.
  - **Static `Action<Panel> Awoke`**: fires for every panel's `Awake`. `PanelSystem` subscribes to it.
  - Static `IsSelectedGameObjectOnPanel(Panel)`.
  - Lifecycle hooks on attached `PanelBehaviour`s: `OnShow`, `OnHide`, `OnActivate`, `OnDeactivate`,
    `OnBringToTop`, `OnMoveFromTop` (`Panel.RaiseBringToTop` / `RaiseMoveFromTop`).
- **`PanelSystem : IPanelSystem`** (Zenject service):
  - `AllPanels`, `VisiblePanelsCount`, **`CurrentTopVisiblePanel`**, **`FocusedPanel`**,
    `TopPanelPriority`, `TopInteractionBlockingPanelPriority`.
  - Internals worth patching: `OnPanelShowCompleted(Panel)`, `OnPanelHideCommitting(Panel)`,
    `HandlePanelAddedToVisible`, `HandlePanelHidden`, `UpdateFocusedPanel()`,
    **`DetectTopInteractablePanelChange()`** (tracks `_lastTopMostPanel`), `RefreshInteractivity()`.
  - `_registry` is a `PanelRegistry` with `AllPanels`, `VisiblePanels`, `GetPriorityGroup(panel)`,
    `GetFocusable(panel)`.
- `FocusablePanelBehaviour`: `PriorityGroup` (from a `PanelPriorityGroup` ScriptableObject with
  `Priority`), `DefaultOrder`, `IsBroughtToTopWhenFocused`, `CanBeFocusedWhenNotInHighestPriorityGroup`.
  Other behaviours: `ShowHidePanelBehaviour`, `SlidePanelBehaviour`, `AutoHidePanelBehaviour`,
  `ClickawayDismissPanelBehaviour`, `OverlayPanelBehaviour` (dim overlay), `VisibilityLockPanelBehaviour`,
  `TopTransitionPanelBehaviour`, and in the game `EffectTransitionPanelBehaviour`.
- `OverlaySystem` only manages the dimming overlays (`RequestOverlay`/`ReleaseOverlay`); it is not
  needed for screen tracking.
- Tabs: `TabGroup` (`ActiveIndex`, `ActiveTab`, `TabCount`, `SetActiveTab`, `RequestNextTab`,
  `RequestPreviousTab`, events `TabRequested`, `ActiveTabChanged`), `Tab`, `TabToggle : AdvancedToggle`,
  `NavigableTabGroupInputMode`, `ShoulderButtonsTabGroupInputMode`.

**Recommended hooks.** Harmony postfix on `PanelSystem.DetectTopInteractablePanelChange` and/or
`UpdateFocusedPanel` (capture `__instance`, then read `CurrentTopVisiblePanel` / `FocusedPanel`).
Postfixes on `PanelSystem.OnPanelShowCompleted` and `OnPanelHideCommitting` give open and close
events. Get the `PanelSystem` instance from the first patched call, or from
`PanelSystem.Initialize`, or from any component holding `_panelSystem`, for example
`TurnActionPromptView`.

### Game panels (`MonsterCouch.Wyrmspan.Game`)

- `PanelId` enum: `None`, `CardDisplay`, `DragonGuild`, `SetupOverlay`, `RoundObjectives`,
  `GameScoring`, `PauseMenu`, `Settings`, `ExchangeResources`, `EndingPopup`, `Help`.
- `PanelResolver : IPanelResolver`: `Show(PanelId)`, `Hide(PanelId, ct)`, `HideImmediate`,
  `IsVisible(PanelId)`, `Resolve(PanelId) -> Panel`, `AddVisibilityListener(PanelId, Action<bool>)`,
  visibility locks. `PanelBinder` (on the panel GameObject) maps a `Panel` to its `PanelId`.
  `PanelOpenIntentNotifier.PanelOpenedDeliberately(PanelId)`.
- Buttons that open panels: `ShowPanelButton`, `HidePanelButton`, `PanelVisibilityToggle`
  (HUD toggles with hover preview), `PanelTabGroupBinding`.
- Pause menu: `PauseMenuController` (`ToggleMenu`, `HideMenu`) and `PauseMenuPanel` (`_resumeButton`,
  `_newGameButton`, `_settingsButton`, `_quitButton`).
- Settings: `SettingsPanel` (`TabGroup _tabGroup`, `List<SettingsCategoryPage> _pages`, `ShowPage`,
  `_backButton`), `SettingsPanelController`. Pages: `GeneralSettingsPage`, `GraphicsSettingsPage`,
  `AudioSettingsPage`, `ControlsSettingsPage`, `AccessibilitySettingsPage` (toggles for hover previews,
  disable animations, tooltips, run in background).
- Popups: `PlaytestWelcomePopup` (`_okButton`), `NewTurnPopupView`, `NewRoundPopupView`,
  `TurnPopupController`, `RoundPopupController`, `EndingPopupPanel`/`EndingPopupController`
  (Play again, Quit, Back). `IDismissiblePopup` (`Dismiss`, `IsAwaitingDismiss`).
- HUD and boards: `TurnActionPromptView` (Pass, Undo, Minimize), `CardDisplayController`
  (dragon/cave market), `DragonGuildController`, `RoundObjectivesPanelView`, `GameScoringPanelView`,
  `ItemsPanel`, `MatEggPanelView`, `SanctuaryNavigationPanel`, `HelpPanelPagesView`,
  `EndgameSanctuaryPreviewPanelView`.
- Game setup: there is no setup screen in the playtest. The game starts with `InitialSetupState`,
  then `SetupCardsAndItemsState` (choose starting cards/resources through `SetupCardsSelectionView`),
  shown with the `SetupOverlay` panel (`SetupOverlayController`). New games start from the pause menu.

## Selection and navigation

- The UI is uGUI with the standard `EventSystem` selection. Gamepad mode is a full UI path on PC:
  - `GamepadFocusReviver` (Shared, ticked) restores `EventSystem` selection after a controller change
    or when the selection is lost (`TryRestoreFocus`, `_lastSelectedGameObject`).
  - `GamepadFocusOrder.FindFirstFocusable()`.
  - The effect system has its own `EffectGamepadFocusController` (`RequestInitialFocus`,
    `TryFocusFinalTarget`, `FindFirstFocusable`).
  - `CardDisplaySlotGamepadFocus` and `ExchangeResourcesGamepadFocus` (`OnSelect`/`OnDeselect`).
- Controls: `AdvancedButton : Button` (events `Clicked`, `ButtonClicked`, `FocusStarted`,
  `FocusFinished`; `IsFocused`, `IsFocusable`; `OnSubmit` is overridden) and
  `AdvancedToggle : Toggle` (`FocusStarted`/`FocusFinished`, `SetIsOnWithoutNotify`). `AdvancedSlider`
  is in Shared, `DraggableAdvancedButton`/`DroppableAdvancedButton` handle drag and drop.
  "Focus" means hover or selection.
- Navigation: `IEVO.UI.uGUIDirectedNavigation.DirectedNavigation` (per-Selectable component;
  `FindSelectableLeft/Right/Up/Down`, `OnMove`), `Layout.DirectedNavigationGrid`, and
  `SelectableList<T>` / `AdvancedButtonsSelectableList` (SpanEssentials), which wire explicit
  grid/linear navigation.
- Board selection is **not** plain `Selectable` navigation. `SanctuaryInputController` runs
  selection modes with filters and callbacks: `BeginSlotsSelection`, `BeginEggsSelection`,
  `BeginExplorationStepsSelection`, `FinishSelection`, and events such as `OnCardSpaceSelected`,
  `OnDragonSlotSelected`, `OnCaveSlotSelected`, `OnExplorationStepSelected`. The hand works the
  same way: `PlayerHandInputController.BeginCardSelection(filter, callback)`, `OnCardSelected`,
  `OnCardFocusStarted`, `_focusedCard`. The views are `CardSpaceView`, `DragonPlayerMatCardSlotView`,
  `CavePlayerMatCardSlotView`, `BonusCaveSpaceView`, and `HandCardSlotView` (`CardID`). They
  implement SpanEssentials `ISelectable` (`SetIsHighlighted`/`SetIsFocused`/`SetIsSelected`).
- Driving the game from the keyboard will most likely work like Wingspan: force gamepad mode (via
  `WyrmspanInputManager.SetJoystickState(true, true)`, or by feeding a Rewired custom controller and
  disabling the keyboard map), then move the `EventSystem` selection and submit. This still has to be
  verified at runtime: which controller types count as `Gamepad`, and whether a QAATT custom
  controller still exists in the Rewired data.

## Game flow and decisions

- FSM framework in `MonsterCouch.Common` (`MonsterCouch.Fsm`):
  - `FsmDispatcher` (MonoBehaviour): `CurrentState`, `CurrentRequest`, `CurrentPlayer`,
    `IsWaitingForResponse`, `SendRequest`, `SendResponse`, and the events `DidSwitchStateEvent(prev,
    next)`, `WillSendRequestEvent`, `DidSendRequestEvent`, `DidSendResponseEvent`.
  - `FsmPlayer` → `GamePlayer` (`PlayerModel`) → `HumanPlayer` / `AIPlayer` / `RemotePlayer` / `TutorialPlayer`.
  - `FsmHandler` (MonoBehaviour per player): `CanHandleRequest`, `Activate`, `ProcessRequest`,
    `Deactivate`, `Request`.
- `GameFsm : FsmDispatcher` → **`GameFlowFsm`** (MonoBehaviour, so `FindObjectOfType` works):
  `GameModel`, `GameRules`, event `GameModelChanged`, `RequestSendingToSeat`, `CurrentSeat`.
  `GameGroupDispatcher.IsAwaitingHumanResponse()` and `FindActiveHumanAwaitingResponse()`.
- `GameController` (Zenject): `IsStarted`, `GameStarted` event, `RestartGame`, `IsTutorialGame`,
  `IsNetworkGame`.
- States (`GameState`/`PlayerGameState`): `InitialSetupState`, `SetupCardsAndItemsState`,
  `BeginRoundState`, `BeginTurnState`, `ChooseActionState`, `EnticeState`, `ExcavateState`,
  `ExploreState`, `ExploreCaveSpaceState`, `ExecuteEffectsState`, `EndTurnState`, `EndGameState`, plus
  one state per effect (`GainItemsState`, `CacheState`, `AdvanceDragonGuildState`...). Requests and
  responses: `ChooseTurnActionRequest/Response` (`TurnActionType Action`), `EnticeRequest`,
  `ExcavateRequest`, `ExploreRequest`, `ActivateEffectRequest/Response`, `ChooseItemsRequest`,
  `DiscardCardsRequest`, `GainCardRequest`, `ChooseEffectAlternativeRequest` and others.
- Human handlers: `HumanChooseTurnActionHandler` (uses `CardPlacingController`,
  `CaveExplorationController`, `TurnActionPromptController`, `EffectController`; methods
  `OnDragonCardPlaced`, `OnCaveCardPlaced`, `OnCaveToExploreSelected(CaveType)`, `OnPassRequested`),
  `HumanEnticeHandler`, `HumanExcavateHandler`, `HumanExploreHandler`, `HumanSetupCardsAndItemsHandler`,
  and `EffectScreenHandler` subclasses (`HumanActivateEffectHandler`, `HumanChooseEffectAlternativeHandler`,
  `HumanChooseRoundAbilityHandler`, `HumanEndTurnHandler`...).
- **Turn prompt**: `TurnActionPromptController` (`IsPromptOpen`, `IsPassAvailable`,
  `IsExchangeUndoAvailable`, `TryRequestPass`, event `Changed`). The actions are chosen by
  interacting with the board: entice means placing a dragon from the hand, excavate means placing a
  cave card, explore means picking a cave (`CaveExplorationGamepadInput.HandleExplore`).
- `PlayerDecisionInputTracker` (`IsOpen`, event `Refreshed`) tracks whether a human decision is open.
- **Effect (choice) screens** (`MonsterCouch.Common.SpanEssentials.AbilityEffectSystem`):
  - `EffectController.Show(EffectDefinitionData, IEffectResponseReceiver, StronglyTypedStore params, bool)`,
    `ConfirmEffect`, `SkipEffect`, `ExecuteUndo`, `IsReadyToConfirm`, `ToggleMinimized`.
  - Its tree consists of `EffectPanelController` objects (`And`/`Or`/`SequentialPanelController`;
    `ChildControllers`, `CollectDefaultSelectables`), which hold `EffectElementController` objects
    (`Model`, `IsActive`, `EffectType`, `SendResponse`, `CollectDefaultSelectables`).
  - Game element controllers (26): `GainItemsEffectController`, `PayItemsEffectController`,
    `ChooseBenefitEffectController`, `ChooseEffectAlternativeEffectController`,
    `ChooseCacheResourceEffectController`, `ChooseEnticeDiscountEffectController`,
    `ChooseRoundAbilityEffectController`, `PlaceCardEffectController`, `PayCardsDropEffectController`,
    `TuckFromHandEffectController`, `TuckCardsToDragonsEffectController`, `EggsTransactionEffectController`,
    `AdvanceDragonGuildEffectController`, `GainDragonGuildBonusEffectController`,
    `SetupCardsAndItemsEffectController`, `EffectTextController`, `EffectProgressController`.
  - Flow buttons: `ConfirmButtonElementController`, `SkipButtonElementController`, `UndoButtonElementController`,
    `MinimizeButtonElementController`.
  - Views: `ChooseBenefitSelectionView`, `GainItemsSelectionView`, `SelectDragonElementView`,
    `DragonTargetsSelectionView`, `SetupCardsSelectionView`, `EffectTextElementView`.
  - `EffectDefinitionData.AuthoredTextID` gives the panel title via `EffectPanelTitleTerm.Build(id)`.
  - `EffectDecisionSession` (`IsOpen`, `IsAwaitingInput`, `Request`).

## Game model (`MonsterCouch.Wyrmspan.Model`)

- **`GameModel`** (root, `GameFlowFsm.GameModel`):
  - Players: `PlayerModels`, `PlayerModelsOrder`, `PassedPlayers`, `GetCurrentPlayerModel()`,
    `GetActivePlayerModel()`, `TurnOwnerID`, `ActivePlayerID`, `CurrentTurnNumber`, `Phase`.
  - `GamePhaseType`: `SetupCardsAndItems`, `BeginTurn`, `ChooseAction`, `EndTurn`, `RoundUpkeep`,
    `EndGame`, `EndGameAbilities`.
  - Shared state: `CardDisplay` (`CardDisplayModel.Dragons`/`.Caves` slots), `DragonCardSupply`,
    `CaveCardSupply`, `DragonGuild` (`DragonGuildModel`: bonus rows, markers), `DragonGuildTrack`,
    `RoundTrackerModel` (`CurrentRound`, `CurrentRoundToDisplay`, `RoundsCount`, `Spaces`, `IsLastRound`),
    `AllObjectives`.
- `PlayerModel`:
  - `PlayerID`, `Profile` (`Name`, `ColorID`, `PortraitID`), `Items` (`PlayerItemCountDictionary`),
    `DragonsInHand`, `CavesInHand`, `PlayerHand`, `Mat`, `PlayerScoreModel`, `TurnsThisRound`,
    `CanExchangeThisTurn`, `LastTurnActionInfo`.
  - `CanAfford(List<ItemCount>)`, `CanExploreTier(CaveType)`.
- `ItemType`: `Gold`, `Crystal`, `Meat`, `Milk`, `Egg`, `Coin`, `DragonCard`, `CaveCard`,
  `DragonGuild`, `VictoryPoints`.
- `MatModel` (`Eggs`, `Sanctuary`) → `SanctuaryModel.Caves` (`Dictionary<CaveType, CaveModel>`;
  `CaveType` `Crimson`, `Golden`, `Amethyst`) → `CaveModel.CaveSpaces` (`List<CaveSpaceModel>`,
  `ExploreCosts`, `GetCurrentExploreCost(tier)`) → `CaveSpaceModel` (`CaveCard`, `DragonCard`,
  `IsExcavationSite`, `IsExploringStep`, `IsDragonSlot`, `HasDragon`, `CanPlaceDragonNow`, `CanExcavateNow`).
- `DragonCardModel`: `ID`, `Number`, `Data` (`DragonCard`), `PlacedEggs`, `CachedItems`,
  `TuckedDragons`, `CanLayEgg()`. `CaveCardModel`: `ID`, `Data` (`CaveCard`), `DragonCard`.
- BGDatabase data (global namespace, `BGScriptableObjectA`):
  - `DragonCard`: `ID`, `Number`, `Cost`, `Places`, `Score`, `Size` (`DragonSizeType`), `Eggs`, `Trait`,
    `Description`, `Abilities`, `Tags`.
  - `CaveCard`: `ID`, `Number`, `Description`, `Abilities`.
  - `Ability`: `ID`, `Type`, `Effects`.
  - `AbilityEffect`: `ID`, `Type`, `Params`.
  - `Objective`: `ID`, `TileID`, `Abilities`.
  - Dragon IDs look like `Dragon_9_LeafeatingCricketcatcher`, cave card IDs like `Cave_12`.
- `TurnActionType`: `Entice`, `Excavate`, `Explore`, `Pass`, `Setup`. `TurnSummaryTextFormatHelper.Format(
  PlayerTurnActionInfoModel)` builds the turn log text.

## Localization

- I2 Localization (`I2loc.dll`): `I2.Loc.LocalizationManager.CurrentLanguage`, `CurrentLanguageCode`,
  `GetTranslation(term, ...)`, `TryGetTranslation`, `OnLocalizeEvent`, `GetAllLanguagesCode`.
- Game languages (`MonsterCouch.Common.Core.LanguageID`): English, Polish, German, French, Spanish,
  Portuguese, Japanese, Russian, Chinese, ChineseSimplified, Italian, Korean, Ukrainian, Turkish.
  `LanguageHelper.GetLanguageCode(LanguageID)`. The setting is in `GeneralSettingsData.LanguageId`.
  The actual I2 codes were not extracted; read them at runtime.
- Term prefixes found in the string literals:
  - `Dragons/Names/` + dragon ID (`TurnSummaryTextFormatHelper.DragonNameTermPrefix`).
  - `Dragons/Abilities/` (`DragonAbilityTerms.Prefix`; `GetDefaultTerm(dragonID)`,
    `GetHatchlingTerm(dragonID, index)`).
  - `UI/Game/Caves/` (`CaveTermPrefix`, `GetCaveTerm(CaveType)`).
  - `UI/Game/TurnSummary/Entice|Excavate|Explore|Pass|Setup`.
  - `UI/Game/Effect/...` (effect panel titles).
  - `UI/Game/Panel/GameScoring/Category/`.
  - `Tooltips/` + key + `/Header` or `/Description` (`I2TooltipContentProvider.GetHeaderTerm`/`GetDescriptionTerm`).
- Card views use I2 `Localize` components, so their localized text can also be read straight from
  the views: `DragonCardView._nameLocalize`, `_sizeLocalize`, `_traitLocalize`, `_scorePointsText`,
  `_abilityDescriptionView`; `CaveCardView._abilityLocalize` + `_abilityParams` (a
  `LocalizationParamsManager`; icons are inserted as parameters/sprite tags).
- `MonsterCouch.Wyrmspan.Shared.Localization.SetupParameters` fills I2 parameters. Texts contain TMP
  `<sprite>` tags for resources, which have to be mapped to words.

## Other modding-relevant facts

- Developer console: Quantum Console (`QFSW.QC.QuantumConsole`: `Toggle`, `Activate`,
  `InvokeCommand(string)`, `IsActive`) with `MonsterCouch.Common.DeveloperConsole.FsmCommands`,
  `DeveloperCommandsHelper`, `MonsterCouch.Wyrmspan.AppMain.AppCommands`, and the cheat states
  `AddDragonsCheatState`, `AddCavesCheatState`, `ChangeItemsState`, `GainGuildCheatState`...
  `Shared.DeveloperConsoleActivationButton` holds the console reference. This is useful for test setups.
- QAATT: the runner is stripped (see above), but `QaattGameModel`, `QaattGameRules`,
  `QaattPlayerSetup` and `QaattObjectivesSetup` remain as game setup code. Wingspan used the QAATT
  custom controller for input injection. Check whether a Rewired custom controller still exists here.
- Undo is a first-class feature: `GameUndoController`, `TurnActionPromptView._undoButton`, and the
  effect `UndoButtonElementController`.
- The built-in accessibility settings (`AccessibilitySettingsData`) are hover previews, disable
  animations, tooltips and run in background. Disabling animations will shorten waits.
- Analytics and match upload (`MatchIngest*`, GameAnalytics) and Nakama online play exist; nothing
  blocks modding.

## Runtime findings (2026-12-11)

- The game must be started through Steam (`steam://rungameid/5659990`). Started directly,
  `SteamAPI_Init()` fails and the game stays on a dark grey screen in `Scn_UserEngagement`.
- Scenes: `Scn_Preloading`, `Scn_UserEngagement` (no EventSystem, nothing to read), `Scn_Game`. The
  playtest goes straight into a game against two bots ("Lady Pepper Bot", "Hannah Bot").
- The EventSystem's input module is `Rewired.Integration.UnityUI.RewiredStandaloneInputModule`.
- Rewired player 0 has only these keyboard bindings: W/S and Up/Down → `SwitchCave` (+/-),
  BackQuote → `ToggleOverview`, Escape → `UIMenu`. The mouse map has `LeftMouseButton`,
  `RightMouseButton`, `ToggleOverview` and the wheel for `SwitchCave`.
- Actions (id): UIHorizontal 0, UIVertical 1, UISubmit 2, UICancel 3, SwitchCave 7, ToggleOverview 10,
  UIDPadRight 19, UIDPadLeft 20, UIDPadUp 21, UIDPadDown 22, UIMenu 24, UICloseWindow 29, UISkip 30,
  UIPreviousTab 35, UINextTab 36, MouseMove 37, LeftMouseButton 38, RightMouseButton 39, Explore 40.
- **Custom controller source id 0 ("CustomController0", the QA controller)** has a complete map in
  category 0, layout 0. Element ids: buttons UISubmit 4, UICancel 5, UICloseWindow 6, UISkip 7,
  UIMenu 8, UIDPadRight 9, UIDPadLeft 10, UIDPadUp 11, UIDPadDown 12, UIPreviousTab 13, UINextTab 14,
  ToggleOverview 16, Explore 18; axes UIHorizontal 0, UIVertical 1, SwitchCave 15. The mod's
  `VirtualGamepad` uses it like Wingspan Access used `CustomController_QAATT`.
- `SetJoystickState(true, true)` alone leaves `GameControlType` at MouseTouch; setting
  `WyrmspanInputManager.GameControlType = Gamepad` and invoking `ControllerChanged` switches the
  game to gamepad mode, and the game then selects elements itself (egg panel, board spaces, cards).
- The game's decisions read UISubmit on their own, independent of the uGUI selection: Enter on a
  selected button of a mouse-only popup still acts on the decision behind it. Such popups
  (`PlaytestWelcomePopup`, pinned `TooltipView` lessons under `TooltipLayer_Game(Clone)/Space/Pinned`)
  are therefore confirmed by the mod (`OnOkClicked`, `OnCloseButtonClicked`) and Enter is kept from
  the gamepad.
- Panels seen at the start: `MinimizeButton_Panel`, `RightCorner_Dynamic_Decision_Medium_SetupEgg`
  (decision "Lay your starting egg"), `SetupOverlay_Panel`; then `SetupCardsAndItemsScreen` ("Choose
  your 4 starting cards and 3 starting resources") and the `ExchangeResourcesPanel`.
- Card slots select an invisible `Hitbox`; the card's texts (VP, name, size, trait, ability) are
  siblings under `CardMovementRoot/CardViewRoot/<card id>`.
- TMP icons are `light-<name>` / `dark-<name>` sprites: egg, coin, crystal, gold, meat, milk, vp,
  dragon-card, cave-card, any-resource.

## Runtime findings (2026-12-12)

- Arrow keys drive the QA controller's stick axes UIHorizontal (0) / UIVertical (1); the D-pad
  buttons are game actions in gamepad mode: DPadDown focuses the hand, DPadUp the sanctuary.
- uGUI navigation wraps inside card rows (setup screen) and never reaches some panels; the mod
  checks 4 frames after an arrow press and moves to the nearest selectable in the pressed direction
  inside the same `MonsterCouch.View.UI.Panel`. The effect screen's `MinimizeButton*` hides the
  whole task window and is skipped.
- A mouse resting at (0,0) hover-previews the Dragon Guild panel;
  `RewiredStandaloneInputModule.allowMouseInput = false` while the keyboard is used avoids it.
- `ItemCount.Type` reads garbage through the interop; `ItemCount.ToString()` ("1x Coin") is reliable.
- `GameFlowFsm.GameModel` keeps the same object during a game; "Play Again" reloads `Scn_Game`
  (the welcome popup shows again).
- A cave's `CaveSpaces` alternate: index 0 is the bonus at the entrance, odd indices are card spaces,
  even indices the exploration bonuses between them, the last one ends the cave. The bonus icons
  are on `CaveSpaceView` (matched by `CaveType` and `Index`).
- The shown cave is `SanctuaryCaveSwitchInput._visibleCaveTracker.Value`
  (`ValueTracker<CaveType>` from `MonsterCouch.Common.SpanEssentials`).
- `Ability.Type` (`AbilityType`: WhenPlayed, IfActivated, OncePerRound, EndGame, WhenCovered,
  WhenCachedOrTucked, WhenThirdCachedOrTucked) is the trigger of a dragon's ability.
- `PlayerModel.LastTurnActionInfo` (turn number, action, dragon / cave card id, cave) describes the
  bots' turns. `TurnOwnerID` switches to a bot only after its action is already set.
- `RoundTrackerModel.Spaces[i]`: `IsScored`, `GetPlayersForPosition(position)`, `GetPlayerCount`,
  `Scoring` (points per place). `CurrentRoundToDisplay` goes to `RoundsCount + 1` after the game.
- `NewTurnPopupView` / `NewRoundPopupView` wait for a click (`IsAwaitingDismiss`, `Dismiss()`).
- The final scoring is `Panels_Canvas/GameScoring_Panel`: `Table_Container/Row_<n>/Cell_<Category>/Value_Text`
  (DragonGuildBonuses, DragonsOnMat, DragonsAbilities, Eggs, CachedItems, TuckedCards, Objectives,
  Resources, Coins, Total), rows in seat order; buttons `ViewSanctuary_Button`, `Replay_Button`.
  The gamepad submit does not reach these buttons, and the selection is cleared there.
- The pause menu (`PauseMenu_Panel`) opens and closes with UIMenu (F10); Escape (UICancel) does not
  close it.
