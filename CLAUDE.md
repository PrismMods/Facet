# Facet

A game-agnostic UI engine for Unity mods, on runtime UI Toolkit. The landmines here and in the
skills below were found in PrismLib.UI (source: PrismLib commit db70474) and bind every change here. This file may name the
game where a landmine was verified; nothing under `Facet/` may (`test.sh` greps for it).

## Skills (load the one that matches the task before starting it)

Area knowledge lives in `.claude/skills/`, loaded on demand instead of every session:

- `facet-runtime-uitk` — SetActive, fonts, shrink/minHeight, clipping, Skin, WarmUp, cursors.
- `facet-wheel-scroll` — wheel delivery, WheelSpeed, smooth-scroll glide, WheelStamp, trackpad traps.
- `facet-state-text` — History/undo, geometry, Theme/Paint/Sizes/Looks, hover, Words.
- `facet-parts` — 0.2 parts: options, tabs, previews, tiles, row edges, canvas, Nav, search.
- `run-facet` — build.sh, ingame.sh, rig-guard.sh, release.sh, packaging, shared state.

A new finding goes into the skill for its area, not back into this file.

## Layers, popups, Escape

- `Surface` takes a `Layer` (Hud, Window, Popup, Modal, Tooltip); each owns a band of
  `PanelSettings.sortingOrder`, so raising a window never lifts it over an open popup. Separate
  `UIDocument` panels order by that number and nothing else. `Ui.Stack` is in (layer, raise) order.
  A uGUI canvas sorted higher than the panel still draws on top.
- **Popups** share one Popup-layer surface, sit under their anchor (above when there is no room),
  take the anchor's window scale, and close on an outside click (a transparent catcher under the
  card), on Escape, when their window hides, or when the anchor leaves the panel. Place from the
  PANEL's size: a just-shown surface has no layout yet.
- **Escape is answered once** (`Ui.HandleEscape`): the topmost visible surface takes it. A focused
  text field in it blurs first, then its `EscapeHandler` (the popup host closes only its newest
  popup), else it hides. At most once per frame, because every mod polls Escape; a mod that spent
  the key on a keybind capture says so with `Ui.ConsumeEscape`.
- **The key that closes a window is still down for the rest of that frame.** A hiding surface calls
  `Input.HoldThisFrame()` so the host keeps it from the game, or Escape closed the window and then
  paused the game behind it.

## Dev loop and packaging

- The public docs (every part and the 0.2 API table) live in the PrismWebsite repo, `docs/facet/docs/`,
  published at prismmods.github.io/docs/facet/; the README is a short overview. A public API change
  updates them, written per `../PrismWebsite/agents/docs.md` (formal voice, an example per API, every
  example checked against source).
- `./test.sh`: offline tests plus the grep rules (no loader or game names in `Facet/`, no `RegisterCallback`
  outside `Events.cs`, no Unity-derived public types, colour only through `Paint` except the pickers'
  swatches and a tile's data colour, no size literal in a part (`SetRadius(e, 4f)`, `fontSize = 13`),
  no `Look` preset painted by a part, and no public member naming a UI Toolkit event type,
  `IVisualElementScheduledItem` or `ITextEdition` outside `Events.cs` and `Glide.cs`: Quartz's CI compiles
  against stubs that have none of them).
  More in skill `run-facet`.

## Rulings that shaped the code

- Facet targets netstandard2.1 (Unity 2022.3's reference assemblies reference it).
- Colours are per host (`Theme`); a host without a theme gets a copy, `Theme.Dark` itself is frozen.
- R13: a bound control is "being edited" (skipped by the refresher) while a text field in its row has focus
  or anything in the row holds pointer capture, not merely while its own input has focus.
- R14: `History.Apply` calls an internal Facet-only refresh hook before the public `AfterApply`, so a
  consumer assigning `AfterApply` cannot clobber Facet's in-place refresh.
- R21: a patch release adds no public API; any new public member bumps the minor.
