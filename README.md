# Wyrmspan Access

A screen reader accessibility mod for the Steam version of Wyrmspan (currently the Wyrmspan
playtest, Steam app 5659990). It is built like [Wingspan Access](https://github.com/Timtam/wingspan-access):
a BepInEx 6 plugin that speaks and brailles the game through [Prism](https://github.com/ethindp/prism)
(NVDA, JAWS, SAPI and others) and adds keys to read and operate the game.

**Status: early development.** The mod switches the game to its gamepad mode and drives it from the
keyboard, reads the selected element (cards with their texts), the playtest welcome and the tutorial
lessons. Most of the game board and the decisions are not accessible yet.

Start the game through Steam; started directly, Wyrmspan does not get past its first screen.

## Keys so far

- Arrow keys: move the game's selection (gamepad D-pad).
- Enter: choose / confirm; it also closes the welcome popup and tutorial lessons.
- Escape: back (cancel). Backspace: close a window. Space: skip.
- Tab / Shift+Tab: next / previous tab.
- W / S: switch the cave. O: overview. E: explore. F10: game menu.
- Page Up / Page Down: previous / next message, Ctrl for the first / last one.
- F4 twice: report a problem.
- F5: check for updates.
- F12: write all visible texts to the log (development); Ctrl+F12 writes all game texts of the
  current language to `BepInEx\terms-<language>.txt`.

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
