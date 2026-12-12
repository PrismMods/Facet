using System;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Facet.Mod
{
    /* Celestine's look on the Gallery's windows, as the suite's menus wear it. The values are PrismLib.UI's
       Suite and SuiteChrome, written out again because the Gallery references Facet alone. The autotest
       measures Facet's own look, so a run armed for it keeps that. */
    static class GalleryLook
    {
        const float Full = 1.25f;   // the scale that draws text at Celestine's own 100%

        static Color Grey(byte v) => new Color32(v, v, v, 0xFF);

        internal static void Host(HostOptions o)
        {
            if (Main.Auto) return;
            o.Theme = Dark();
            o.SansFonts = Suit();
        }

        static Theme Dark()
        {
            var t = new Theme();
            Color window = Grey(0x1C), accent = new Color32(0x4A, 0x8C, 0xF0, 0xFF);
            t[Role.Panel] = window; t[Role.Rail] = window; t[Role.TitleBar] = Grey(0x16);
            t[Role.Row] = Grey(0x23); t[Role.RowHover] = Grey(0x2A); t[Role.RowAlt] = Grey(0x32);
            t[Role.Line] = t[Role.Off] = Grey(0x38);
            t[Role.Text] = Grey(0xE6); t[Role.TextMuted] = Grey(0x9A); t[Role.Danger] = new Color32(0xEF, 0x6A, 0x50, 0xFF);
            t[Role.Accent] = accent; t[Role.AccentText] = Color.white;
            t[Role.Focus] = Color.Lerp(accent, Color.white, 0.14f);
            t[Role.PanelBorder] = Color.Lerp(window, accent, 0.23f);   // a chosen option's fill; borders draw in Line

            var s = t.Sizes;
            s.Pad = 14f; s.ControlPad = 7f;
            s.RowHeight = 38f; s.NavRowHeight = 34f; s.TitleBarHeight = 49f;
            s.Title = 16f; s.Body = 13f; s.Small = 12f; s.Caps = 12f; s.CapsSpacing = 0f;
            s.SwitchWidth = 24f; s.SwitchHeight = 14f; s.SwitchRadius = 7f; s.KnobRadius = 5f;
            s.ThumbWidth = 6f; s.ThumbHeight = 16f;
            s.SliderWidth = 160f; s.NumberWidth = 64f; s.DropdownWidth = 140f;
            s.RowPadY = 6f; s.TabGap = 22f;

            // No outlines: a control is its fill. Only focus draws one.
            var k = t.Looks;
            k.Button = new Look { Bg = Role.RowHover, Text = Role.Text, HoverBg = Role.RowAlt, PressedBg = Role.Line,
                SelectedBg = Role.PanelBorder, SelectedText = Role.Text, FocusBorder = Role.Focus };
            k.DangerButton = new Look { Bg = Role.RowHover, Text = Role.Danger, HoverBg = Role.RowAlt, PressedBg = Role.Line,
                SelectedBg = Role.Danger, SelectedText = Role.AccentText, FocusBorder = Role.Focus };
            k.FlatButton = new Look { Text = Role.Text, FocusBorder = Role.Focus };
            k.AccentButton = new Look { Bg = Role.Accent, Text = Role.AccentText, HoverBg = Role.Focus, PressedBg = Role.Accent, FocusBorder = Role.Focus };
            k.Row = new Look(); k.Group = new Look(); k.Indicator = new Look(); k.Rule = new Look();
            k.RailItem = new Look { Text = Role.TextMuted, HoverBg = Role.Row, HoverText = Role.Text, SelectedBg = Role.RowHover, SelectedText = Role.Text };
            k.Field = new Look { Bg = Role.TitleBar, Text = Role.Text, Border = Role.TitleBar, FocusBorder = Role.Focus };
            k.Chrome = new Look { Bg = Role.Panel };
            k.Card = new Look { Bg = Role.Panel, Border = Role.Line };
            k.Stage = new Look { Bg = Role.Row, Border = Role.Line };
            k.Switch = new Look { Bg = Role.Off, HoverBg = Role.TextMuted, SelectedBg = Role.Accent, FocusBorder = Role.Focus };
            k.Knob = new Look { Bg = Role.Text };
            k.Track = new Look { Bg = Role.Off };
            k.Thumb = new Look { Bg = Role.Accent, HoverBg = Role.Focus };
            k.Tab = new Look { Text = Role.TextMuted, HoverBg = Role.Row, HoverText = Role.Text, SelectedBg = Role.RowHover, SelectedText = Role.Text, FocusBorder = Role.Focus };
            k.Tile = new Look { Bg = Role.RowHover, Text = Role.TextMuted, HoverBg = Role.RowAlt, SelectedText = Role.Text, FocusBorder = Role.Focus };
            k.Caps = new Look { Text = Role.TextMuted };
            return t;
        }

        // Celestine's menu face, where Celestine is installed; null leaves Facet's own list.
        static string[][] Suit()
        {
            try
            {
                for (var d = new DirectoryInfo(Application.dataPath); d != null; d = d.Parent)
                {
                    string dir = Path.Combine(d.FullName, "celestine", "Fonts"), regular = Path.Combine(dir, "SUIT-Regular.ttf");
                    if (File.Exists(regular)) return new[] { new[] { regular, Path.Combine(dir, "SUIT-Bold.ttf") } };
                }
            }
            catch (Exception e) { Main.Log("no SUIT font: " + e.Message); }
            return null;
        }

        /// The window's chrome and first size. Call it once its body is built.
        internal static Window Dress(Window w)
        {
            if (Main.Auto) return w;
            if (!w.HasStoredGeometry)
            {
                var r = w.Rect;
                w.Scale = Full;
                w.Rect = new Rect(r.x, r.y, r.width * Full, r.height * Full);
            }
            var sz = Theme.For(w.Root).Sizes;
            foreach (var b in w.TitleBarRight.Query<Button>().ToList())
                if (b.text == "✕")
                {
                    Words.Label(b, "Close");
                    Paint.Look(b, Theme.For(b).Looks.Button);
                    b.style.width = StyleKeyword.Auto;
                    b.style.height = 31f;
                    b.style.paddingLeft = b.style.paddingRight = 14f;
                }
                else if (b.text == "\u21B6" || b.text == "\u21B7") b.style.fontSize = 24f;   // SUIT's fallback draws them small
            w.TitleLabel.style.fontSize = sz.Title;
            var bar = w.TitleBarRight.parent;
            bar.style.paddingLeft = 18f; bar.style.paddingRight = 12f; bar.style.paddingTop = 6f;
            Ui.SetRadius(w.Root, 6f);
            w.Body.style.paddingLeft = 10f; w.Body.style.paddingTop = 6f;

            var first = w.Body.Q<ScrollView>();
            var split = first == null ? null : first.parent;
            if (w.MainNav == null || split == null || split.childCount < 3) { bar.style.paddingLeft = 12f; Page(first); return w; }
            // A sidebar: its line stops short of the window's edges and stands as far from it as it does from them.
            var handle = split[split.IndexOf(first) + 1];
            handle.style.marginLeft = 7f;
            handle[0].style.top = handle[0].style.bottom = 14f;
            handle[0].style.opacity = 0.5f;
            var pane = split[split.childCount - 1];
            pane.style.paddingLeft = 8f;
            Page(pane.Q<ScrollView>());
            return w;
        }

        /// Lines a page header up with the text of the rows under it.
        internal static void Header(VisualElement header)
        {
            if (Main.Auto) return;
            var s = Theme.For(header).Sizes;
            header.style.paddingLeft = s.Line + s.Pad;
        }

        // The scrollbar stands out at the window's edge, off the controls; headings read as written, not in capitals.
        static void Page(ScrollView v)
        {
            if (v == null) return;
            v.style.marginRight = -10f;
            v.contentContainer.style.paddingRight = 10f;
            Events.On<GeometryChangedEvent>(v.contentContainer, _ => v.contentContainer.Query<Label>().ForEach(Words.Plain));
        }
    }
}
