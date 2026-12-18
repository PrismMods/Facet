---
name: facet-state-text
description: "Facet's History undo/redo (by value, Step scopes, Snapshot, validity by reference, Committed relay, allocation-free coalescing), window geometry persistence, keybind capture, Theme/Paint roles and recolouring, Sizes and Looks (ControlPad, RowPadY, TabGap, Card/Group/Stage/Rule), Look presets, Paint.Forget, hover/pressed tracking, and Words translation per host. Use before changing undo, themes, colours, sizes, looks, hover states or translated text."
---

# Facet state, themes and text (moved from CLAUDE.md)

## State and text

- **Undo/redo (`History`) is session-wide and by VALUE.** Every widget records how to put its change
  back and how to do it again. `History.Applying` must suppress recording while an undo runs, or the
  widget's own change handler pushes a fresh entry and undo becomes inescapable. Consecutive changes to
  the same non-null key within `CoalesceSeconds` merge, keeping the FIRST undo and the LAST redo, so a
  slider drag is one step; a null key never merges. `History.AfterApply` is how a panel re-reads what it
  shows. `History.Clock` is injectable so the offline tests set their own.
  - **`Step` scopes** group records into one step. Close one in the call that opened it (`using`), never
    across a frame or a `yield`: one still open 5 s later is force-closed by the next record (logged), and
    `Clear` abandons it. A scope opened while recording is off (a snapshot's change, an undo) does not AND
    its `valid` into the outer step: a row written inside an import's change would bind the import to the
    new document and its undo could never be redone.
  - **`Snapshot` copies a value** for changes easier to copy than describe. Captures compare by VALUE: a
    list mutated in place equals itself and records nothing, so capture a copy. `change` runs with recording
    off, and its exceptions are logged and swallowed: load before, swap inside.
  - **Validity is by REFERENCE** (`BoundTo`, `UndoDocument`): the getter returns the document object, never
    an int or a computed string (a new box or string is never the same reference: every step stale at once).
    Stale steps stay in place and are skipped; a step whose document getter throws is DROPPED, or a drag
    would push one dead entry a frame and `Limit` would evict the live history. A stale top merges only a
    step with its very check (one drag on one document).
  - **An undo raises a row's `Committed` only while the row is on a panel.** Entries reach the row through a
    relay emptied on `DetachFromPanelEvent`, and no step closure reads the row's options (their tooltip func,
    menu actions and `VisibleWhen` often capture the row), so History (500 entries, session-long) does not
    hold a removed row; it still holds whatever the consumer's bind captures. Off a panel the bind is still
    written, so work every undo needs belongs in the setter. `SectionHistorySteps` checks the row is collected.
  - **A coalescing frame allocates nothing**: a merge reuses the spare entry and per-depth scopes, a row
    extends its own top step instead of recording (`History.Extend`), and a merge that leaves the header as
    it was raises no `Changed`. A lambda capturing a parameter makes its closure at the top of the method on
    every call, even on paths that never build it: keep such lambdas in helpers off the per-frame path.
    In game `GC.GetAllocatedBytesForCurrentThread` reads 0 even for code that allocates (2026-11-13), so an
    in-game probe counts heap growth with the collector paused (`SectionHistorySteps`); offline mono counts exactly.
- **Window geometry** persists through the Host's `Read`/`Write` (`HostOptions.Read`/`Write`,
  host-supplied delegates: Facet cannot own a file). Hosts flush at most once a second because a drag writes every frame, and keep
  it out of the real settings file: a mid-write crash must not corrupt settings.
- **Keybind capture is polled by the HOST, not read from a UI event.** Tab, the arrows and Escape are
  all worth binding and all get eaten as navigation inside a panel.
- **A window's `Theme` carries its colours, sizes and looks; `Facet.Tokens` is gone (0.2).** An
  element records the ROLE it draws with (`Paint.Bg/Fg/Border/Look`), never a `Color`, so
  `Theme.Recolour` (or role writes then `Notify`) re-themes open windows: each surface wearing the theme
  re-applies (`Paint.Apply`) inside `Safe`. `Sizes` and `Looks` are read when a part builds
  (`Theme.For(e).Sizes/.Looks`, once per build), so a change shows on the next build. `Theme.For`
  is the nearest themed ancestor (a Surface, a popup card that took its anchor's), else the
  `Theme.Use` scope, else the host's theme. `Theme.Dark` is ONE frozen instance shared by every mod:
  its roles refuse writes, and its `Sizes`/`Looks` getters return a fresh copy per read, so a write to
  `Theme.Dark.Sizes` goes nowhere. A copy is 23 Looks: never read them on a per-frame, drag, refresher,
  tick or bind path. A host without a theme gets its own copy, and only `Host.Fallback` wears Dark
  itself. An element painted before it joins the tree is repainted on `AttachToPanelEvent`.
- **`ColumnsOptions.StackBelow`** (default 560) stacks `Controls.Columns` below that width, with 40 px hysteresis
  (back to columns at StackBelow + 40).
- **`Sizes.ControlPad`, `FieldPad` and `ItemHeight`** are the control, field and list-row paddings/heights; read at build like the rest of `Sizes`.
- **`Sizes.RowPadY`** (default 0) is a margin above and below a row's TEXT (its label, a help column, an
  Info value), not padding on the row, so a one-line row stays `RowHeight` and only wrapped text grows
  it. **`Sizes.TabGap`** (default 8, Gap's value) is the space under a tab row. Both defaults keep the
  look Facet had; a skin raises them.
- **The first re-theme of a session is cold** (about 7-10 ms, within the 16 ms budget, not warmed); later ones take about 0.5 ms.
- **`Looks.Card` is the window shell and popups, `Looks.Group` a `Controls.Card` body, `Looks.Stage` a
  preview's stage**, so a skin can put cards on a fill of their own. Dark keeps 0.1's look (within 1px):
  `Looks.Rule` is invisible by default (`new Look()`) because 0.1 drew no rules, so Dark shows no card
  rules (header or rows), no nav group rule and no tab row rule; a skin gives Rule a colour (its `Bg`; a
  card row's rule is a `Sizes.Line` top border in it, and none at all while Rule has no `Bg`).
- **`Look` presets are copies.** `Look.Button` and the rest return a fresh `Look` on every read, so a
  mod restyling the one it was handed restyles nothing else. A part never paints a preset: it takes
  the theme's `Looks`, or a skin could not restyle it.
- **`Paint.Forget(e)` is the opt-out.** Paint re-applies recorded roles on attach, hover, focus and
  re-theme, so a literal colour set on a Facet-built element is reverted; after `Paint.Forget` it sticks.
- **There is no `:hover` at runtime; `Paint` tracks hover, pressed and focus.** A `Button`'s
  clickable stops the mouse's `PointerDownEvent` before any bubbling callback, so Paint registers
  pointer down/up with `TrickleDown`, which Unity 6 runs first (verified 2026-11-06). In a synthetic
  test, read a pressed colour in the same frame: the panel sends a `MouseLeaveEvent` next frame
  because the real pointer is elsewhere, and leave clears pressed.
- **Text is stored as its English key and translated through the element's Host** (`Words.Label`,
  `Words.Tip`; `Ui.Text`, `Ui.Btn` and row labels call them), so page code never translates. **A
  string is translated only by the table of whoever wrote it**: English keys carry no context, so one
  mod's "Undo" (remove a camera patch) once came out as the editor's "실행 취소". The host that
  answers is `Host.For(element)`, re-checked when the element joins a panel. Facet's own literals go
  through `Words.Own`/`OwnF` with the host's language, never through a host's table. Relabel is
  live: `Surface.Relabel` re-translates every keyed text in place after a language switch.
  A duplicate key in the table's initializer throws from the static constructor and takes every
  string with it: check with `grep -o '{ "[^"]*",' Facet/Core/Words.cs | sort | uniq -d`.
