---
name: facet-runtime-uitk
description: "Runtime UI Toolkit landmines Facet is built around: never SetActive a panel, fonts (inheritance before Unity 6, files then family, 64px SDF, real bold, CJK fallback, PingFang path), flexShrink/minHeight rules that make scrolling work, clipping without a theme, Skin for built-in controls, hand-drawn Toggle/Choice/Colour, the first-window WarmUp, drawn cursors and HostOptions.Cursor. Use before changing any Facet layout, font, container sizing, control skin, warm-up or cursor code."
---

# UI Toolkit at runtime: Facet's landmines (moved from CLAUDE.md)

## UI Toolkit at runtime

Unity 6000.3 verified in game (2026-09-24): `ScriptableObject.CreateInstance<PanelSettings>()` + an
empty `ThemeStyleSheet` + `UIDocument` gives a live `rootVisualElement`. The real constraint: **USS
and UXML cannot be authored at runtime** (the importer is editor-only), so styling is inline C# and
theme values live in code (`Theme`).

- **Never show/hide a panel with `SetActive`.** `UIDocument` rebuilds its visual tree in `OnEnable`,
  so the second show hands back a different `rootVisualElement` and everything built into the old
  one is orphaned: the panel comes back empty with no error. Use `display`.
- **Before Unity 6 a font does not inherit.** This is Unity 2022 behaviour as PrismLib.UI met it,
  unverified in any game Facet has run on. A font definition set on the root never reached the labels: each resolved no font and laid out 0px tall, so the window drew
  shapes and no text. Set per element, both the SDF asset and a legacy Font draw.
  `Surface.HandDownFonts` stamps the nearest ancestor's font onto every text element on a 200ms
  schedule there (rows recycle, popups add elements later). Unity 2022 also has no 5-arg SDF family
  overload, so on macOS the font comes from files (Arial, Menlo, which also carries the panel icons
  Arial lacks, hence it is the sans face's fallback).
- **A panel with no font draws no text.** `TMP_FontAsset.sourceFontFile` is an editor-time reference
  and is null in a player build, so a mod generally cannot supply a `Font`; `Surface` falls back to
  `Font.CreateDynamicFontFromOSFont` (on demand, not safe at `Time.frameCount == 0`).
- **Fonts load from FILES, then by family name** (`Surface.FileFontAsset`). A family+style FontAsset
  only works while TextCore can find that family again: it reloads the face by name whenever it adds
  glyphs, and on Steam Linux Runtime that reload asks for "DejaVu Sans" / "Regular", which
  fontconfig's "Book"-tagged DejaVu does not answer to. The asset built fine, then every label drew
  nothing. Every panel also gets one shared `PanelTextSettings` whose default font is ours and whose
  fallback list is empty; left null, UI Toolkit falls back to a built-in default that does the same
  failing OS lookup.
- **Fonts are sampled at 64px, not at the size they draw.** 14-16px SDF masters with 9px padding were
  magnified by the panel scale (1.4 at 1440p) and a Retina backing scale, and the text came out
  blurry; 64/6 fixed it (confirmed in game 2026-11-05). Keep padding near a tenth of the size.
- **Bold is a real face, not faux bold.** The bold file is attached as weight 700
  (`fontWeightTable[7].regularTypeface`); without it UI Toolkit dilates the regular SDF glyphs, which
  came out smeared on every header.
- **A scrolling container's ANCESTORS must be allowed to shrink.** `Window.Body` and `Nav`'s panes
  set `flexShrink = 1` back on themselves, against the `Ui.Box` default, because they have to become
  whatever the window is rather than whatever their content is. Left at 0, the body grew to its
  content and the window merely clipped it: a log's viewport came out 2700px tall inside a 580px
  window, so the list reported that everything fitted and nothing scrolled. `minHeight = 0` alone
  is not enough; both are needed.
- **Flex items shrink by default, and `Ui.Box` turns that off.** CSS `flexShrink: 1` would rather
  squash than overflow; a settings page wants the opposite: something too tall should SCROLL, not
  compress until its text prints through the row below. Three overlaps came from it, so every
  `Ui.Box` and everything built on it defaults to `flexShrink = 0`. Anything that should absorb slack
  sets it back to 1 on itself. A `ScrollView`'s `contentContainer` is not a `Box`, so set it by hand.
- **A Button or Label that gains a child loses its text measure.** UI Toolkit's `Hierarchy.Insert` removes
  the measure function, so the box collapses to its padding (a 13px label came out 12px tall and a long item
  overflowed instead of widening it). Never add a decoration (a tab's underline, a dropdown's arrow) to a
  text element: wrap it in a `Ui.Box` cell and pin the decoration in the cell. A check is `MeasureTextSize`
  against `contentRect` (the tab-row and dropdown autotests).
- **A flex item's minimum size is its CONTENT, which silently disables scrolling.** A list taller
  than the window makes its container taller than the window too, so the window just clips it: no
  scrollbar, no wheel, nothing in any log. Every scroll container AND every ancestor up to the
  fixed-height window needs `minHeight = 0` (`Window.Body`, the `ScrollView`, the `ListView`).
  An absolutely positioned element with only `left`/`top` is sized by its CONTENT: pin all four
  offsets.
- **Nothing clips without the theme.** The default style sheet is what gives a `ScrollView`'s
  viewport `overflow: hidden`; at runtime, scrolled rows drew over the search box and title bar.
  `Skin.Scroll` sets it on the view and its `contentViewport`, so build every `ScrollView` through
  it. A single-line `TextField` cuts long text off at its width: long read-only text goes in an
  `Info` row, a wrapped label. Verified 2026-11-06.
- **Built-in controls have NO appearance.** UI Toolkit styles `Slider`, `TextField` and `ScrollView`
  from the default theme style sheet, an asset a runtime mod cannot have. `Skin` sets inline styles
  on their named parts (`unity-base-slider__tracker`, `unity-base-slider__dragger`,
  `unity-base-text-field__input`). Those names are Unity's: a rename makes a control invisible
  again, so every lookup is null-checked, and `Skin.When` waits for `AttachToPanelEvent` because the
  parts do not exist until the control joins a panel. Both a slider's tracker AND its dragger are
  laid out by the default style sheet, so each is placed by hand against the drag container's
  midline; fixing only the dragger moves the mismatch instead of removing it.
- **Drawn by hand rather than using UI Toolkit's own:** `Toggle` (its `Toggle` is a tick box),
  `Choice` (its `DropdownField` menu) and `Colour`. The first two are styled by the theme style
  sheet a runtime mod does not have, so they would come out unstyled.
- **The first window drawn in a session costs ~85 ms more than any after it**: the first run of the
  window, widget and UI Toolkit code, not glyphs (with every glyph pre-rasterised it was still 91 ms;
  a second window took 17). So the first surface schedules `WarmUp.Run`: one throwaway window drawn
  off screen for 100 ms, half a second after load. Measured 2026-11-06. It builds one of each control
  and of each 0.2 part (header, columns, card with Advanced, preview, tile, tab pages): without the
  parts, a suite page opened straight after it took 19-42 ms against 11-18 ms warm (2026-11-07). It runs
  once per minor and session, from whichever mod's surface comes first. Unity's own UI Toolkit code is
  warmed by the first Facet of ANY minor (0.2's warm-up took 34 ms after 0.1's 185 on the rig), so with
  0.1 mods loaded the 0.2 figures understate a 0.2-only player's first open. **The window goes only once a
  frame has drawn it** (`WarmUp.Drawn`, checked by the autotest). Beside the Prism mods the warm-up runs
  during the game's loading, where one frame outlasted the 100 ms (237 ms): the window was thrown away
  before it was ever laid out or drawn, and the Gallery's first open took 56-68 ms instead of 10 (2026-11-13).
- **Cursors are drawn, and the swap is GLOBAL.** USS `cursor` keywords are editor-only and a runtime
  mod has no cursor assets, so `Cursors` draws them in code and swaps through
  `UnityEngine.Cursor.SetCursor` on pointer enter. There is no per-element cursor at runtime, so
  every element that sets one must clear it on exit AND on `DetachFromPanelEvent`: a panel hidden
  while the pointer is over it would otherwise strand the cursor. Only the ambiguous ones get one
  (a resize edge, a text field). **A host can set the OS cursor instead** (`HostOptions.Cursor`, a
  `Func<Cursors.Kind, bool>`): it is asked first on every enter and clear, and again every frame while
  a kind is held, because the game or another mod may set its own cursor in between; returning false
  falls back to the drawn one. With no hook, `OsCursor` (Facet's port of Quartz's NativeCursor, 2026-11-17) shows
  macOS's NSCursor (seen working by the user in CamDisplay's window, 2026-11-17) or Windows' user32 cursor; Linux and a private macOS cursor the OS lacks stay drawn. Before
  it, every PrismLib window and CamDisplay's showed the drawn I-beam in text fields. **A hook must return false for a kind
  it does not know:** `Kind` is appended to within a minor (0.2 added `Move`, `ResizeVertical`,
  `ResizeCornerNESW`), and a hook that claims every kind shows its own arrow for the new ones.
  A drawn shape is written y down and flipped into the texture, whose rows run bottom-up: unflipped, a
  diagonal came out mirrored (the top-left corner arrow pointed top-right).

- **USS `filter` (blur and the rest) does not work in the game.** The build has the name of
  `Hidden/UIR/GaussianBlur` but not the shader (only `Internal-UIRDefault` is in `unity_builtin_extra`),
  though it works in the editor. Stats draws its glows from a wide-padded SDF atlas (`UI/Big.cs`, `Light`).
- **An arrow key gives the first text field the focus**, on a page that turns with the arrows too: Unity's
  own navigation takes whatever has `tabIndex >= 0`. `tabIndex = -1` on the field and all its parts keeps
  it out; a click still enters it, `field.Focus()` does not (focus its `TextElement`).
- **`FontAsset.HasCharacter(c, false)` is true for a letter of a fallback** once it was drawn: the face
  keeps it. The font it is really from is `characterLookupTable[c].textAsset`.
- **Two CJK languages in one process share Han glyph forms.** `Fonts.ForLanguage` appends one OS CJK
  face per script to a face set's single fallback table, and Chinese, Japanese and Korean share Han
  code points, so the first-loaded file's forms win (zh then ja draws kanji in Chinese shapes; ko first
  draws zh/ja Han in Korean ones). One language per process is exact. Per-script face sets would fix
  it; not built.
- **PingFang is not where the font table looks on macOS 14+.** It lives under
  `/System/Library/AssetsV2/<hash>/`, not `/System/Library/Fonts/PingFang.ttc`, so zh falls through to
  Hiragino Sans GB there (verified on macOS 15).
- **Margins, paddings and borders are laid out in whole device pixels; a width is not.** On a panel
  scaled 4/3 (2560x1440 against the 1920x1080 reference) `resolvedStyle` gives 8.25 for a margin of 8
  and 0.75 for a border of 1, while a width of 136.55 stays 136.55 for wrapping and only its edges snap
  (136.5 or 137.25). Arithmetic on the nominal `Sizes` is short by that much per item: a five-column
  tile grid wrapped its fifth tile until `Controls.Tiles` took the gap from the first tile's
  `resolvedStyle.marginRight`. Read sizes back from `resolvedStyle`. At scale 1 nothing shows, so a
  layout check has to run at a fractional scale too (verified in game 2026-12-26, gallery Tiles page).
