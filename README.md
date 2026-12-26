# Dynamic HUD

A Unity Mod Manager mod for Warhammer 40,000: Rogue Trader. It hides the static
HUD panels while you explore, to protect OLED screens from burn-in, and brings
them back when you need them. Mouse and keyboard interface only; in controller
mode it does nothing.

Version 1.1.0 is written against game build 1.7.2.2549 and has been played on
that build, on a 5120x2160 desktop and on a Steam Deck with mouse and keyboard
bindings. The states listed under known limitations are still untested.

## What it does

| Panel | Shown when |
|---|---|
| Action bar, with the current unit, End Turn, momentum and veil | turn-based combat, targeting an ability, a while after combat, key |
| Party portraits | the same, while a full-screen window is open, and for a while after you select characters |
| Combat log and its button | turn-based combat, targeting an ability, a while after combat, key, while the log is open |
| Menu bar | key, a full-screen window, loot sent to cargo |
| Settings and pause buttons | key, a full-screen window |

- **G**, the key in the table, shows everything, and G again returns to
  automatic. It also returns by itself once the mouse has not been on a panel for
  10 seconds. It is ignored while you type or while the Unity Mod Manager window
  is open.
- **Mouse**: a panel that is showing, for whatever reason, stays while the mouse
  is on it and for a moment after, also when you press G to hide it.
- **Reveal on mouse hover** is optional and off by default. When on, moving the
  mouse to where a hidden panel is also shows it. For the action bar, that is the
  lower part of the bar at the bottom edge. It is off because the mouse goes there
  all the time for other reasons: clicking to move the character low or high on
  the screen, and pushing the screen edges to pan the camera.
- **Combat log hotkey** (the game's own): opens the log and shows it. It stays
  for as long as it is open, also after combat, so close it with the same hotkey
  or its button to let it hide again. If the panel is set to Always hidden, the
  hotkey does not show it.
- Barks of off-screen characters still appear when the portraits are hidden.
- Whatever the game itself hides, such as the bars in dialogue, stays hidden.
- Ability and menu hotkeys keep working while the panels are hidden.
- The initiative tracker, overtips and interaction prompts are never touched.

## Settings

In the Unity Mod Manager window (Ctrl+F10):

- For each panel: **Auto**, **Always shown** (the mod leaves it alone) or
  **Always hidden** (portraits still appear in full-screen windows).
- The show everything key.
- **Auto-hide after hotkey** (10 seconds): how long the mouse must be away from
  all panels set to Auto before show everything ends. 0 means never, so that only
  the key ends it.
- **Reveal on mouse hover** (off).
- Seconds to stay after the mouse leaves or the combat log closes (2), after
  combat (10) and on new cargo (5).
- **Portraits on selecting characters** (3 seconds): how long the portraits show
  after you select one character, several or the whole party, also when you
  select the same ones again. Selections the game makes by itself do not count.
  0 turns this off.
- Mouse margin around the panels (24 pixels at a height of 2160, scaled for other
  screens; it also counts for keeping a panel, so it matters with hover off) and
  fade times (0.15 in, 0.4 out).
- **Debug overlay**: draws the mouse zones, orange to keep and, with hover on, green
  to reveal. It lists each panel's state and the reason for it, whether hover is
  on, and the auto-hide countdown while it runs.
- **Log state changes**: writes them to the Unity Mod Manager log.

Switching the mod off restores the HUD.

## Known limitations

- Level-up and other markers on hidden panels cannot be seen.
- In space only the menu bar and the settings buttons are handled.
- While portraits are hidden, barks also ignore the game's own hide-interface
  presets (Ctrl+F11).

Not tested: a party of two or more, ability targeting outside combat, and space.

## Build

Needs the .NET 8 SDK and a directory holding the game's managed DLLs plus
`UnityModManager.dll` and `0Harmony.dll`. These are only referenced, never
copied.

    dotnet build -c Release src/RTDynamicHud -p:RTRefs=/path/to/dlls

`RTRefs` defaults to the `RT_REFS` environment variable, then to
`../../../rt-refs` relative to the project. Output goes to `dist/RTDynamicHud/`.

## Install

Copy `dist/RTDynamicHud/` to
`<LocalLow>/Owlcat Games/Warhammer 40000 Rogue Trader/UnityModManager/RTDynamicHud/`.

## RTHudDump

The diagnostic tool behind this mod: a separate Unity Mod Manager mod that
changes nothing in the game. It writes the HUD layout (panel paths, screen rectangles, canvas groups,
canvases, key bindings) to a text file.

Press **Ctrl+Shift+F9** in game, or use the button in the mod's Unity Mod
Manager settings. Each dump is a new `hud-dump-YYYYMMDD-HHMMSS.txt` in the mod's
own folder.

### Build

Needs the .NET 8 SDK and a directory holding the game's managed DLLs plus
`UnityModManager.dll`. These are only referenced, never copied.

    dotnet build -c Release src/RTHudDump -p:RTRefs=/path/to/dlls

`RTRefs` defaults to the `RT_REFS` environment variable, then to
`../../../rt-refs` relative to the project. Output goes to `dist/RTHudDump/`.

### Install

Copy `dist/RTHudDump/` to
`<LocalLow>/Owlcat Games/Warhammer 40000 Rogue Trader/UnityModManager/RTHudDump/`.

## Licence

MIT; see `LICENSE`.
