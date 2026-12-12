# Changelog

All notable changes to Wyrmspan Access are listed here. New entries go under "Unreleased"; the
release workflow turns that section into the next version and uses it as the release notes.

## [Unreleased]

### Added

- First build: BepInEx 6 (IL2CPP, x64) plugin with Prism speech and braille output, the mod's
  strings in the game's language (English and German), the selected control of the game's UI is
  spoken, message history (Page Up/Down), update check (F5), problem reports (F4 twice) and the
  installer from Wingspan Access.
- The keyboard drives the game's gamepad interface through the game's own QA controller: arrow keys,
  Enter, Escape, Backspace, Space, Tab, W/S, O, E and F10.
- The playtest welcome and the tutorial lessons are read when they open, and Enter closes them.
- Cards on the table are read with their points, name, size, trait and ability; icons in texts
  are read by name.
- The game is playable from start to end: the decisions of the effect panels and the turn prompt
  are spoken, Space confirms or skips, P passes, Z undoes, H and M jump to the hand and the
  sanctuary, the arrow keys move the selection and never get stuck at the end of a row.
- Cards in the hand, the display and the setup are read from the game data: name, points, size,
  trait, cost, caves, eggs and the ability with its trigger ("If activated", "Once per round"...).
  Cave spaces are read with their dragon, cave card, excavation cost or exploration bonus.
- Switching the cave with W and S says the cave; Enter on a dragon that does not fit the shown cave
  or cannot be paid says so.
- What the bots did on their turns, your gains and payments, "Your turn", new rounds, the result of
  each round objective, game over and the final scoring table are announced.
- Zones on the number keys 1 to 9: caves, hand, supply, card display, players, round objectives and
  the dragon guild. T says the status, R repeats, F1 reads the help.
- The "Your turn" and "New round" popups close by themselves; Escape closes the game menu.
- The mouse no longer opens previews while the keyboard is used.
