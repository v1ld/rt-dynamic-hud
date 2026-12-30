# Dynamic HUD

A Unity Mod Manager mod for Warhammer 40,000: Rogue Trader. It hides the static
HUD panels while you explore, to protect OLED screens from burn-in, and brings
them back when you need them.

Download: <https://www.nexusmods.com/warhammer40kroguetrader/mods/885>

Written against game version 1.7.2 (build 1.7.2.2549) and played on that build, on
a 5120x2160 desktop and on a Steam Deck with mouse and keyboard bindings.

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

## Install

The game comes with Unity Mod Manager built in; no other mod is needed.

Download the mod from
[Nexus Mods](https://www.nexusmods.com/warhammer40kroguetrader/mods/885),
or build it as described below.
Copy the `RTDynamicHud` folder, with `RTDynamicHud.dll` and `Info.json`, to
`<LocalLow>/Owlcat Games/Warhammer 40000 Rogue Trader/UnityModManager/RTDynamicHud/`,
then start the game.

`<LocalLow>` is `%USERPROFILE%\AppData\LocalLow` on Windows. On Linux and the
Steam Deck it is inside the game's Proton prefix:
`steamapps/compatdata/2186680/pfx/drive_c/users/steamuser/AppData/LocalLow`.

The mod changes only the interface, not save data, so it can be added or removed
at any time.

## Compatibility and limits

- Mouse and keyboard interface only. In controller mode the mod does nothing.
- Level-up and other markers on hidden panels cannot be seen.
- In space only the menu bar and the settings buttons are handled.
- While portraits are hidden, barks also ignore the game's own hide-interface
  presets (Ctrl+F11).

Not tested: ability targeting outside combat, and space combat.

## Building from source

### Prerequisites

- The .NET 8 SDK or newer. No NuGet packages are used.
- Your own copy of the game, for the reference DLLs.

### Reference DLLs

The mod compiles against the game's own DLLs. They are copyrighted, are not
included in this repository and must not be redistributed.

1. Make an empty folder for them.
2. Copy into it the DLLs listed below from the game's `WH40KRT_Data/Managed`
   folder.
3. Copy `UnityModManager.dll` into it as well. It is in
   `<LocalLow>/Owlcat Games/Warhammer 40000 Rogue Trader/UnityModManager/`.

<details>
<summary>DLLs from <code>WH40KRT_Data/Managed</code> (46)</summary>

```
0Harmony.dll
Assembly-CSharp-firstpass.dll
Code.dll
Core.Async.dll
DOTween.dll
Kingmaker.Blueprints.Base.dll
Kingmaker.Controllers.Enums.dll
Kingmaker.Controllers.Interfaces.dll
Kingmaker.Enums.dll
Kingmaker.GameInfo.dll
Kingmaker.PubSubSystem.Core.Interfaces.dll
Kingmaker.Settings.Interfaces.dll
Kingmaker.UI.InputSystems.Enums.dll
Kingmaker.Utility.Enums.dll
Kingmaker.Utility.FlagCountable.dll
Newtonsoft.Json.dll
Owlcat.Runtime.Core.dll
Owlcat.Runtime.UI.dll
Owlcat.Runtime.UniRx.dll
Rewired_Core.dll
RogueTrader.GameCore.dll
RogueTrader.SharedTypes.dll
StatefulRandom.dll
System.Core.dll
System.Runtime.dll
System.Xml.dll
System.dll
UberLogger.dll
UniRx.dll
Unity.TextMeshPro.dll
UnityEngine.AnimationModule.dll
UnityEngine.CoreModule.dll
UnityEngine.IMGUIModule.dll
UnityEngine.InputLegacyModule.dll
UnityEngine.JSONSerializeModule.dll
UnityEngine.PhysicsModule.dll
UnityEngine.SharedInternalsModule.dll
UnityEngine.TextRenderingModule.dll
UnityEngine.UI.dll
UnityEngine.UIModule.dll
UnityEngine.dll
UnityModManagerBridge.dll
Utility.DotNetExtensions.dll
Utility.UnityExtensions.dll
mscorlib.dll
netstandard.dll
```

</details>

### Build

    dotnet build -c Release src/RTDynamicHud -p:RTRefs=<folder with the reference DLLs>

Give the full path of the folder. Instead of `-p:RTRefs` you can set the
`RT_REFS` environment variable. The result is `dist/RTDynamicHud/` with
`RTDynamicHud.dll` and `Info.json`, ready to install.

### Source layout

| Folder | Contents |
|---|---|
| `src/RTDynamicHud/` | the mod: C# sources, project file, `Info.json` |
| `src/RTHudDump/` | a separate diagnostic mod, see below |

Files of the mod:

| File | Role |
|---|---|
| Main.cs | Unity Mod Manager entry point and the settings window |
| Settings.cs | saved settings and their defaults |
| Patches.cs | Harmony patches that notice when the game builds its HUD |
| HudController.cs | decides each frame which panels should show, and why |
| Panel.cs | one HUD panel: finds its parts and applies visibility |
| ArtBounds.cs | screen rectangles of a panel's visible art, for the mouse zones |
| DebugOverlay.cs | optional overlay that draws zones and panel states |

[DESIGN.md](DESIGN.md) explains why the mod works the way it does.

### Notes for modders

- Written against game version 1.7.2. The mod reaches private fields of the
  game's HUD views by name, so a game update can break it; the field names are
  at the top of `HudController.cs`.
- Nothing is patched on generic classes, and no game object is ever
  deactivated: panels are hidden through CanvasGroup alpha and by switching off
  their raycasters, and everything is restored when the mod is turned off.

### RTHudDump

The diagnostic tool behind this mod: a separate Unity Mod Manager mod that
changes nothing in the game. It writes the HUD layout (panel paths, screen
rectangles, canvas groups, canvases, key bindings) to a text file.

Press **Ctrl+Shift+F9** in game, or use the button in the mod's Unity Mod
Manager settings. Each dump is a new `hud-dump-YYYYMMDD-HHMMSS.txt` in the mod's
own folder.

It uses the same reference DLLs and is built and installed the same way, with
`RTHudDump` in place of `RTDynamicHud`:

    dotnet build -c Release src/RTHudDump -p:RTRefs=<folder with the reference DLLs>

## Licence

MIT; see [LICENSE](LICENSE). The game and its DLLs belong to their owners and are
not covered by it.
