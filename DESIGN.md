# Dynamic HUD: design notes

Settled design elements with their reasons, rejected alternatives, and game facts that explain a choice.
Edited in place. This file stays in the repository and does not ship.

## Purpose

- Hide the static parts of the HUD so they do not burn into an OLED screen, while keeping everything that changes (interaction prompts, highlight outlines, barks).
- Keyboard and mouse interface only. The mod does nothing in the game's gamepad mode.

## How panels are hidden

- A hard hide, not reduced opacity: a dim static image still burns in.
- The game's own interface visibility cycle (Ctrl+F11) is not reused. Its "static" layer also hides dialogue, loot and service windows.
- The applied alpha is the game's own alpha times the mod's weight, written late in the frame, so the game's fades still work underneath.
- Hidden panels stop catching the mouse by disabling their raycasters. The game's own "interactable" flags are never changed, so nothing is left in a wrong state when the mod is switched off.
- The action bar root covers the whole screen and has no group of its own, so the mod adds one and treats bar, current unit and End Turn as one panel. The party panel's group exists but is disabled; the mod enables it.
- The mod never drives the top-level canvases, only individual panels.
- Inventory, journal and other full-screen windows are left alone.
- The space and sector map HUD is a separate root and is not handled.

## When panels show

- The reveal key (G by default, unbound in the game) is a toggle, with an auto-hide after 10 seconds by default (0 means never).
- Reveal on mouse hover is an option and off by default. In real play it fired far too often, from click-to-move and from panning at the screen edge.
- Hover zones are computed from the visible art, not from the view rectangles, which are much larger than what is drawn.
- In combat the action bar shows. Portraits are automatic and forced on while a window is open.
- Portraits also show for a few seconds after the player selects characters, also when reselecting the same ones. Only selections within half a second of player input count, so the game's own selection changes do not trigger it.
- The right-hand menu bar is hidden, and shows for a few seconds when new cargo arrives, because the game's cue for that is a one-shot highlight that would otherwise be missed.
- The combat log stays visible while it is open, and its own hotkey also reveals it.

## Rejected

- Opacity instead of hiding (see above).
- Hover as the default way to reveal (see above).
- Checking the game version to detect breakage. The mod looks for its hook targets at start instead.
