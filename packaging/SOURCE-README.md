# Dynamic HUD: source

Source code of Dynamic HUD, a Unity Mod Manager mod for Warhammer 40,000: Rogue
Trader. It hides the static HUD panels while you explore and brings them back in
combat or on a key press. This archive is the source of version @VERSION@; the
ready-to-use mod is the other download.

## Layout

    src/RTDynamicHud/      the mod: C# sources, project file, Info.json
    reference-dlls.txt     the game DLLs the mod was compiled against
    LICENSE                MIT

| File | Role |
|---|---|
| Main.cs | Unity Mod Manager entry point and the settings window |
| Settings.cs | saved settings and their defaults |
| Patches.cs | Harmony hooks that notice when the game builds its HUD |
| HudController.cs | decides each frame which panels should show, and why |
| Panel.cs | one HUD panel: finds its parts and applies visibility |
| ArtBounds.cs | screen rectangles of a panel's visible art, for the mouse zones |
| DebugOverlay.cs | optional overlay that draws zones and panel states |

## Build

You need the .NET 8 SDK (or newer) and your own copy of the game. No NuGet
packages are used. The mod compiles against the game's own DLLs, which are not
included here and must not be redistributed.

1. Make an empty directory for the reference DLLs.
2. Copy into it the DLLs from the game's `WH40KRT_Data/Managed` directory. The
   ones listed in `reference-dlls.txt` are enough; copying all of them also
   works in principle but only that list has been built against.
3. Copy `UnityModManager.dll` into it as well. It is in
   `<LocalLow>/Owlcat Games/Warhammer 40000 Rogue Trader/UnityModManager/`.
4. Build:

       dotnet build -c Release src/RTDynamicHud -p:RTRefs=/path/to/that/directory

   Instead of `-p:RTRefs` you can set the `RT_REFS` environment variable.

The result is `dist/RTDynamicHud/` with `RTDynamicHud.dll` and `Info.json`.

`<LocalLow>` is `%USERPROFILE%\AppData\LocalLow` on Windows. On Linux and the
Steam Deck it is inside the game's Proton prefix:
`steamapps/compatdata/2186680/pfx/drive_c/users/steamuser/AppData/LocalLow`.

## Install

Copy `dist/RTDynamicHud/` to
`<LocalLow>/Owlcat Games/Warhammer 40000 Rogue Trader/UnityModManager/RTDynamicHud/`.

## Notes for modders

- Written against game version 1.7.2. The mod reaches private fields of the
  game's HUD views by name, so a game update can break it; the field names are
  at the top of `HudController.cs`.
- Nothing is patched on generic classes, and no game object is ever
  deactivated: panels are hidden through CanvasGroup alpha and by switching off
  their raycasters, and everything is restored when the mod is turned off.

## Licence

MIT; see `LICENSE`. The game and its DLLs belong to their owners and are not
covered by it.
