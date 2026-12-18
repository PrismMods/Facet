---
name: facet-parts
description: "Rules for Facet 0.2 parts: option naming and text-key pairs, shared Anim.Speed, Tabs.Pages building fresh, Preview Show/Tick/Hide, tile grids in cards, Controls.Switch, row control edges and the arrow slot, the canvas editor (one painted chrome element, history part, undo on a panel, lost capture), button-only rows in search, Nav.Compact rail, Nav.Collapsible, Nav.AddSearchSource. Use before adding or changing a part, a row control, the canvas, Nav or search."
---

# Facet 0.2 parts (moved from CLAUDE.md)

## Parts (0.2)

- **Options are named after their part** (`PageHeaderOptions`, `CardOptions`, `ColumnsOptions`,
  `PreviewOptions`, `TilesOptions`, `TileOptions`, `FormOptions`; Ruling Q26), and text options come in
  pairs: an English key (`Note`, `Description`, `Tooltip`) that is translated and relabels, and a `…Text`
  func re-read on refresh and shown as returned, which wins over the key.
- **`Anim.Speed` is shared by every Facet from 0.2 on** (`Facet.AnimSpeed`; 0.1 keeps its own field), so
  one suite setting moves every window. The next fold, tab switch and hover use the new speed; 0 leaves
  the end state in the same call.
- **Tab pages build fresh.** `Tabs.Pages` builds only the selected page, anew on every select like a Nav
  page, and REMOVES the page it replaces (not `display:none`), so what it ran (a preview) stops. While a
  search index builds, every visible tab page is built for it, and a hit carries its tab (`Hit.Tab`).
  The picked tab is kept under `tab.<page>#<n>`, n the row's index among the Pages rows on its page (not
  counting rows inside another row's tabs), so two rows on a page, or rows outside a Nav, never share one.
- **A preview costs nothing while hidden.** `Show` runs when its stage is on a panel, its pane is not
  hidden by its own `VisibleWhen` (the pane, `Id-pane`, is a Control like a card; the stage is `Id`) and
  its surface is visible, `Tick` while that holds (every frame at `EveryMs` 0, allocation-free), `Hide`
  once when any of them stops, the surface is disposed included. All under `Safe`; three `Tick` throws in
  a row pause it until the next `Show`. Known gap: a `display:none` ANCESTOR inside a shown page (a
  `VisibleWhen`-hidden card, a folded Section) still counts as shown.
- **A tile grid in a card is a card row** (`Sizes.Pad` at the sides, `Gap` on top, the next row ruled);
  tile widths come from the grid's `contentRect`. `Help` is dropped on a tile (fixed height, clipped).
- **`Controls.Switch` takes the toggle action** and answers both `ClickEvent` and `NavigationSubmitEvent`,
  so every switch built on it is keyboard-operable; a tile's track is not focusable (the tile is the stop).
- **A row's control ends on the row's control edge**: `Sizes.Pad` inside a card's inner edge, 4 px in a
  bare container, and before the arrow slot beside a row that opens a page. A control placed in a row
  zeroes its own trailing margin (`Ui.Btn` adds `Gap`) and spaces its siblings with `marginLeft`; the
  colour swatch, the page header's switch and a card header's note with no actions after it follow the
  same edge. The arrow slot exists only where some row opens a page: in a card through its whole body,
  so the rows of its ToggleGroup, Section and Advanced bodies line up with the rest, and outside a card
  in that row's container (`Arrow` marks it and shows the slots under it whose box it is, the rule
  `AddArrowSlot` reads, so a card inside that container keeps its own decision). A card of plain rows
  reserves none. A new row control joins the row-edges autotest (`SectionRowEdges`); `SectionArrowSlot`
  pins the slot.
- **The canvas's chrome is ONE painted element** (`generateVisualContent` over `Content`): outlines, handles,
  guides, the marquee and the grid, whatever the selection's size; the zoom badge is a `Label` inside it. Never one
  element per item or per handle: the stage keeps two children with 1 or 12 selected (`SectionCanvasEdit` checks
  it). It paints in `Theme.For(chrome)`'s roles when it paints (roles only, never `Sizes`/`Looks`, which copy) and
  `Paint.Repaints` marks it, so `Paint.Apply` repaints it when its surface's theme is replaced or recoloured; a
  theme captured at attach kept the old colours. A gesture reads the `Sizes` captured when the canvas built (its
  hairlines are `Sizes.Line`), never `Theme.For` on a move. The pane is a `Controls.Preview` given the row options
  (`Help` is not shown). A history part holds keys and rects (with no `Key`, the items), the `Items`, `Key`, `Find`
  and `SetRect` delegates and the `UndoDocument` getter, and re-finds each item by `Find`, then `Key` in `Items()`,
  then reference, so an undo reaches items the canvas was rebuilt over; no step closure reads the options or the
  canvas, so History keeps only what those delegates capture. **An undo commits only a canvas on a panel** (`CanvasAll.Live`), INSIDE the apply like a row's
  relay: the part that wrote the rects has each canvas of its name re-read and raise `Changed`, then `Committed`,
  with `History.Applying` true; every other canvas re-reads and raises `Changed` after the apply. Off a panel the
  undo only writes through `SetRect`, so work every undo needs belongs there (`SectionCanvasEdit` checks an undo
  with the page switched away). **A lost pointer capture ends a gesture like a release** (one step, one
  `Committed`), as does the surface hiding: the model was written every frame.
- **A button-only row is found by its button.** An `Action` or `Danger` row with no label is indexed
  under the button's text (English key and as shown), with its tooltip.
- **The compact rail** (`Nav.Compact`) is an icon strip as wide as an entry's padding, its icon and the
  padding again. The rail floats absolute over the page with a spacer holding the strip's place, so a
  0.1 s hover widens it OVER the page (which does not move) and leaving narrows it; titles fade, rules and
  the open entry's marker stay. `Nav.CompactButton` adds a button at the top of the rail that flips
  Compact and raises `OnCompactChanged` (the host keeps the setting); collapsing under the pointer does
  not widen again until the pointer leaves. Its glyph is drawn chevrons at `Sizes.Icon` in the icons'
  column, tinted as an entry's icon: a » in text drew a third of an icon's height. `ToggleRail` does
  nothing while compact.
- **`Nav.Collapsible`** (default true) is for a host whose own setting decides whether the rail shows.
  False stops the handle's drag at `MinRail` instead of shutting the rail, keeps `ToggleRail` from
  shutting it, and opens a rail that is shut; the width still drags.
- **Search reaches pages Facet did not build.** `Nav.AddSearchSource` returns `SearchIndex.Entry`s
  (`Label`, `Where`, `Open`, `Tip`), asked each time the index builds; choosing one runs `Open`. `Label`
  and `Where` are English keys, shown through the host's table (unknown text shows as given).
  `NavItem.OnHit` runs once a hit lands on that page or tab.
