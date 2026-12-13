# Wyrmspan Access

A screen reader accessibility mod for the Steam version of Wyrmspan (currently the Wyrmspan
playtest, Steam app 5659990). It is built like [Wingspan Access](https://github.com/Timtam/wingspan-access):
a BepInEx 6 plugin that speaks and brailles the game through [Prism](https://github.com/ethindp/prism)
(NVDA, JAWS, SAPI and others) and adds keys to read and operate the game.

**Status: playable.** A whole game against the bots can be played from the keyboard: setup,
enticing dragons, excavating, exploring, the dragon guild, passing, the end of each round and the
final scoring. The mod switches the game to its gamepad mode, drives it from the keyboard and
speaks what happens: your decisions, the selected card or cave space, what the other players did,
what you gained or paid, the round objectives and the final scores.

**Note: the mod currently works only with the Wyrmspan Playtest demo** (Steam app 5659990). It does
not support the full release of Wyrmspan yet.

Start the game through Steam; started directly, Wyrmspan does not get past its first screen.

## Starting a game

The playtest starts a game against two bots right away. Enter closes the welcome text. For your
starting egg, press an arrow key (the egg panel is selected) and Enter. The starting choice is one
row: Left and Right go through the 3 dragon cards, the 3 cave cards, the resources and the
resources you chose ("3 of 10"), Home and End jump, and Up and Down read the selected card line by
line. Enter takes a card or puts it back (choose 4 of the 6; the mod counts "Gain: 2/4") and takes
a resource (3 in total, the same one can be taken more than once). Space confirms the setup. After a
game, "Play Again" is selected on the final scoring screen.

## How a turn works

- At the start of your turn the mod says "Your turn" with your coins, then the choices
  (entice a dragon, excavate a space, explore a cave, or pass).
- **Entice a dragon:** H goes to your hand. Pick a dragon with the arrow keys and press Enter. The
  dragon can only go into the cave that is shown; W and S switch the cave, and the mod says which
  caves fit the dragon if the shown one does not. After Enter the selection moves to a free space;
  Enter places the dragon.
- **Excavate:** in your hand, Tab or the arrow keys reach the cave cards. Enter on a cave card,
  then Enter on a space that is not excavated yet.
- **Explore:** show the cave with W or S and press E. The bonuses along the way are asked one by
  one.
- Effects ask what to do ("Choose a benefit", "Lay 1 egg", "Cache a resource"). The decision is
  spoken; choose with the arrow keys and Enter, Space confirms or skips, Z undoes.
- After your action the mod asks "Ready to end your turn?" with the End Turn button selected.
- P passes for the round (the game asks again if you still have coins).

## Keys

- Arrow keys: move inside the current area: your hand, the shown cave, the card display (O), the
  decision window, the turn prompt, the supply, the guild, a popup or the menu. They never jump to
  another area; H, M, W / S and O change it. In the hand, a cave and the card display, Left and
  Right go through the cards or spaces ("3 of 7"), Home and End jump, and Up and Down read the
  selected card or space line by line. Enter: choose, place, confirm.
- Space: confirm the current decision, or skip it when only Skip is offered.
- Escape: back; closes the menu. Backspace: close a window.
- H: your hand. M: your sanctuary. W / S: previous / next cave (the new cave is announced).
  E: explore the shown cave. O: overview. Tab / Shift+Tab: switch between dragon and cave cards.
- P: pass for the round. Z: undo.
- T: round, whose turn, your coins and the current task. R: repeat the current task and the
  selected element; on the final scoring screen R reads the scores again.
- F1: help. F10: game menu (Resume, New game, Settings, Quit).
- Page Up / Page Down: previous / next message, Ctrl for the first / last one.
- F4 twice: report a problem. F5: check for updates.
- F12: write all visible texts to the log (development); Ctrl+F12 writes all game texts of the
  current language to `BepInEx\terms-<language>.txt`.

### Zones

The number keys open read-only views of the game. Left / Right go through the items, Up / Down read
an item line by line, Home / End jump to the first / last item, Escape returns to the game (Enter,
Space, Tab and Backspace also leave the zone and go to the game).

The numbers match Wingspan Access: the board areas on 1 to 3, the shared cards on 5, your supply on
6, your hand on 7, the status on 8, the players on 9 and the goals on 0.

- 1 to 3: your caves (Crimson Cavern, Golden Grotto, Amethyst Abyss): every space with its dragon,
  cave card or excavation cost, and the exploration bonuses between them ("Bonus 1", "Bonus 2").
- 4: the dragon guild.
- 5: the card display.
- 6: your supply: coins, then each resource on its own (meat, gold, crystal, milk), eggs and cards.
- 7: your hand: dragons with cost, caves and ability, then the cave cards.
- 8: status: round, whose turn it is, your coins, who has passed and the current decision.
- 9: the players: coins, points, resources and their dragons.
- 0: the round objectives with each player's count and the points per place.

## Known limitations

- The minimize button of the effect panel is skipped by the arrow keys; if the panel gets
  minimized anyway, the mouse is needed to restore it.
- The playtest only offers games against bots; online play is not tested.

## Building

See [docs/build-and-release.md](docs/build-and-release.md) once it exists; in short:

1. Install BepInEx 6.0.0-be.793 (IL2CPP, win-x64) into the game folder (`tools\fetch-bepinex.ps1`
   downloads it to `third_party\bepinex`) and start the game once, so BepInEx generates
   `BepInEx\interop`.
2. Build Prism as a 64-bit DLL: `tools\build-prism.cmd` (Visual Studio with C++, CMake, Ninja).
3. `dotnet build src/WyrmspanAccess/WyrmspanAccess.csproj -c Release -p:DeployToGame=true`
   (game closed) copies the mod and `prism.dll` into `BepInEx\plugins\WyrmspanAccess`.

Research notes about the game's code are in [docs/research-notes.md](docs/research-notes.md).

## License

GNU GPL 3.0 or later, see [LICENSE](LICENSE). Wyrmspan is a game by Monster Couch and Stonemaier
Games; this mod is unofficial.
