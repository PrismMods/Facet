using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Facet
{
    /// Id, VisibleWhen, EnabledWhen, Tooltip/TooltipText and ContextMenu act on the whole grid. Help is not shown.
    public sealed class TilesOptions : ControlOptions
    {
        public int Columns { get; set; } = 5;
    }

    /// Help is not shown: a tile is one fixed-height line that would clip it. Use Tooltip.
    public sealed class TileOptions : Options<bool>
    {
        /// The consumer's data colour (a judgement colour): a coloured left edge, and a tint when on.
        public Color? Colour { get; set; }

        /// Run when the tile body is clicked; only the switch then toggles. Null: a click toggles.
        public Action Open { get; set; }

        /// A switch on the right. False: a click anywhere toggles.
        public bool Switch { get; set; } = true;
    }

    /// One tile of a mask grid: its label, the bit it flips, and the tile's own options (Id, Colour, Tooltip...).
    public sealed class MaskTile
    {
        public MaskTile(string label, int bit, Action<TileOptions> configure = null)
        {
            Label = label; Bit = bit; Configure = configure;
        }

        public string Label { get; }
        public int Bit { get; }
        public Action<TileOptions> Configure { get; }
    }

    /// Id, VisibleWhen, EnabledWhen, Tooltip/TooltipText and ContextMenu act on the whole grid, as TilesOptions' do.
    /// Undoable false records no step for SetAll or any tile's click.
    public sealed class MaskTilesOptions : ControlOptions
    {
        public int Columns { get; set; } = 4;
    }

    /// A tile grid over the bits of an int (Controls.MaskTiles).
    public sealed class MaskTiles
    {
        private static int _steps;   // SetAll's History keys: two quick calls stay two steps
        private readonly Bind<int> _mask;
        private readonly int[] _bits;
        private readonly string _label;
        private readonly Func<string, string> _translate;
        private readonly Host _host;
        private readonly bool _undoable;

        /// The Tiles grid.
        public VisualElement Root { get; }

        /// One switch tile per entry, in the order given.
        public IReadOnlyList<Control<bool>> Tiles { get; }

        internal MaskTiles(VisualElement root, IReadOnlyList<Control<bool>> tiles, Bind<int> mask, int[] bits, string label, bool undoable)
        {
            Root = root; Tiles = tiles; _mask = mask; _bits = bits; _label = label; _undoable = undoable;
            _translate = Words.Translator(root);
            _host = Host.For(root);
        }

        /// Turns every listed bit on or off in one write, one History step; nothing when nothing changes.
        public void SetAll(bool on)
        {
            int was = 0;
            if (!Safe.Run(_host, "Bind.Get '" + _label + "'", () => was = _mask.Get())) return;
            int now = MaskMath.WithAll(was, _bits, on);
            if (now == was) return;
            var mask = _mask; var bits = _bits;
            bool landed = Safe.Run(_host, "Bind.Set '" + _label + "'", () => mask.Set(now));
            // Undo and redo restore the listed bits alone: a bit no tile names may have changed since.
            if (landed && _undoable)
                History.Record(_label, _label + "#all#" + ++_steps, () => mask.Set(MaskMath.Merge(mask.Get(), was, bits)),
                               () => mask.Set(MaskMath.Merge(mask.Get(), now, bits)), _translate);
            for (int i = 0; i < Tiles.Count; i++) Tiles[i].Refresh();
        }
    }

    /* Toggle tiles in a wrapping grid: judgement choices, a Features page, a home page's quick switches. */
    public static partial class Controls
    {
        private sealed class GridWidth { public float W; }

        /* The grid. Each tile is (width - Columns * Gap) / Columns of the grid's own content width, which
           is the parent's plus one Gap (a negative right margin) because each tile carries a Gap to its
           right. In a card body the grid is a card row: Sizes.Pad at the sides, Gap above the first line
           (the tiles' own bottom Gap closes it), and the row after it takes its rule. */
        public static VisualElement Tiles(VisualElement parent, Action<TilesOptions> configure = null)
        {
            var o = ControlOptions.Make(parent, "Tiles", configure);
            return Tiles(parent, o, o.Columns);
        }

        private static VisualElement Tiles(VisualElement parent, ControlOptions o, int columns)
        {
            var grid = Ui.Box(parent);
            var sz = Theme.For(grid).Sizes;
            float gap = sz.Gap;
            int cols = Math.Max(1, columns);
            grid.style.flexDirection = FlexDirection.Row;
            grid.style.flexWrap = Wrap.Wrap;
            grid.style.marginRight = -gap;
            if (Carded(grid, sz)) grid.style.paddingTop = gap;
            Events.On<GeometryChangedEvent>(grid, e =>
            {
                // The gap as laid out: whole device pixels, so 8 is 8.25 on a panel scaled 4/3 (2560x1440), and five of
                // the nominal 8 came out too short for the fifth tile to stay on the line.
                float laid = grid.childCount > 0 ? grid[0].resolvedStyle.marginRight : gap;
                if (float.IsNaN(laid) || laid <= 0f) laid = gap;
                // 1 px slack: contentRect is pixel-snapped, up to half a device pixel wider than Yoga wraps against.
                float w = Mathf.Floor((grid.contentRect.width - cols * laid - 1f) / cols * 100f) / 100f;
                if (float.IsNaN(w) || w <= 0f) return;
                Data.Get<GridWidth>(grid).W = w;
                for (int i = 0; i < grid.childCount; i++) grid[i].style.width = w;
            });
            Hook(grid, null, "Tiles", o);
            return grid;
        }

        public static Control<bool> Tile(VisualElement grid, string label, Bind<bool> on, Action<TileOptions> configure = null)
        {
            var o = ControlOptions.Make(grid, label, configure);
            var tile = Ui.Row(grid);
            var t = Theme.For(tile); var sz = t.Sizes; var lk = t.Looks;
            var gw = Data.Find<GridWidth>(grid);
            if (gw != null && gw.W > 0f) tile.style.width = gw.W;   // a tile added after the grid's last layout
            tile.style.height = sz.RowHeight;
            tile.style.marginRight = sz.Gap;
            tile.style.marginBottom = sz.Gap;
            tile.style.overflow = Overflow.Hidden;
            tile.focusable = true;
            tile.pickingMode = PickingMode.Position;
            Ui.SetBorderWidth(tile, sz.Line);
            Ui.SetRadius(tile, sz.Radius);
            Noted(tile, label);
            Paint.Look(tile, lk.Tile);

            // The tint and edge are the consumer's data colour: literal, so Paint.Forget keeps them off the role painter.
            VisualElement tint = null;
            if (o.Colour.HasValue)
            {
                tint = Ui.Box(tile);
                tint.style.position = Position.Absolute;
                tint.style.left = tint.style.right = tint.style.top = tint.style.bottom = 0f;
                tint.pickingMode = PickingMode.Ignore;
                Paint.Forget(tint);
                var c = o.Colour.Value; c.a = 0.18f;
                tint.style.backgroundColor = c;
            }
            var edge = Ui.Box(tile);
            edge.style.position = Position.Absolute;
            edge.style.left = edge.style.top = edge.style.bottom = 0f;
            edge.style.width = sz.Indicator;
            edge.pickingMode = PickingMode.Ignore;
            if (o.Colour.HasValue) { Paint.Forget(edge); edge.style.backgroundColor = o.Colour.Value; }
            else Paint.Look(edge, lk.Indicator);

            var l = Ui.Text(tile, label, sz.Body);
            l.style.flexGrow = 1f;
            l.style.flexShrink = 1f;
            l.style.minWidth = 0f;
            l.style.marginLeft = sz.Pad;
            l.pickingMode = PickingMode.Ignore;
            Paint.Inherit(l);   // the tile's look: muted off, Text on
            Data.Get<Noting>(tile).Label = l;

            Action<bool> sw = null;
            VisualElement track = null;
            Control<bool> ctl = null;
            if (o.Switch)
            {
                track = Switch(tile, out sw, () => ctl.Set(!ctl.Value));
                track.focusable = false;   // one tab stop per tile: the tile answers Enter/Space
                track.style.flexShrink = 0f;
                track.style.marginLeft = sz.Gap;
                track.style.marginRight = sz.Pad;
            }
            Action<bool> show = v =>
            {
                Paint.Select(tile, v);
                if (!o.Colour.HasValue) Paint.Select(edge, v);
                if (tint != null) tint.style.display = v ? DisplayStyle.Flex : DisplayStyle.None;
                if (sw != null) sw(v);
            };
            var host = Host.For(tile);
            o.Help = null;   // a fixed-height, overflow-hidden tile would clip a help line (TileOptions says so)
            ctl = TrackedRow(tile, track, grid, label, o, on, show);
            Action activate = () =>
            {
                if (o.Switch && o.Open != null) Safe.Run(host, "Open '" + label + "'", o.Open);
                else ctl.Set(!ctl.Value);
            };
            Events.On<ClickEvent>(tile, e => activate());
            Events.On<NavigationSubmitEvent>(tile, e => { activate(); e.StopPropagation(); });
            return ctl;
        }

        /* A grid of switch tiles over the bits of mask: tile i reads and writes tiles[i].Bit alone, so bits no tile
           names never change. A click is one History step (the tile's own); MaskTiles.SetAll writes every listed bit at once. */
        public static MaskTiles MaskTiles(VisualElement parent, Bind<int> mask, IList<MaskTile> tiles, Action<MaskTilesOptions> configure = null)
        {
            var o = ControlOptions.Make(parent, "MaskTiles", configure);
            var grid = Tiles(parent, o, o.Columns);
            var made = new List<Control<bool>>(tiles.Count);
            var bits = new int[tiles.Count];
            for (int i = 0; i < tiles.Count; i++)
            {
                int bit = bits[i] = tiles[i].Bit;
                var own = tiles[i].Configure;
                Action<TileOptions> cfg = own;
                if (!o.Undoable) cfg = t => { own?.Invoke(t); t.Undoable = false; };   // the grid's Undoable covers its clicks too
                made.Add(Tile(grid, tiles[i].Label, Bind.To(() => (mask.Get() >> bit & 1) != 0, v => mask.Set(MaskMath.With(mask.Get(), bit, v))),
                              cfg));
            }
            return new MaskTiles(grid, made, mask, bits, o.Id ?? "Tiles", o.Undoable);
        }
    }
}
