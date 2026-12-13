# Changelog

All notable changes to Wyrmspan Access are listed here. New entries go under "Unreleased"; the
release workflow turns that section into the next version and uses it as the release notes.

## [Unreleased]

## [0.1.1] - 2026-12-13

### Changed

- The number keys now open the same kind of zone as in Wingspan Access: 4 the dragon guild, 5 the
  card display, 6 your supply, 7 your hand, 8 the new status zone (round, whose turn, coins, who
  has passed, current decision), 9 the players and 0 the round objectives. 1 to 3 stay your caves.
- The supply zone (6) lists every resource as its own entry, like the food in Wingspan Access; the
  zone's name says how many resources you have in total.

## [0.1.0] - 2026-12-13

### Added

- The starting choice is one row as in Wingspan Access: Left and Right go through the dragon
  cards, the cave cards and the resources with their place in the row, Home and End jump, Up and
  Down read the selected card line by line, and Enter on a card says whether it is now selected.
  The resource buttons say which resource they give.
- The arrow keys stay in fixed areas as in Wingspan Access (hand, shown cave, card display,
  decision window, turn prompt, supply, guild, popups, menu) and never wander over the whole
  screen. In the hand, a cave and the card display, Left and Right go through the row with the
  place in it, Home and End jump, and Up and Down read the card or space line by line. An arrow
  pressed on a control outside every area returns to the decision or the sanctuary.
- Cave cards are read by their ability only, without "Cave card 34" in front.
- Space on an incomplete starting choice says what is missing ("cards 4/4, resources 0/3").
- The help, pause and cave switcher buttons of the HUD have names instead of reading every text
  of the screen.
- The starting egg: an arrow key selects the egg panel when the game has not selected it.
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
