using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Facet
{
    /* A row bound to a value, and the handle its builder returns. A plain class, not a
       VisualElement subclass (IL2CPP rule): the row is Root, the part the user edits is Input.

       The builder makes the row and the input and hands over `show`, which draws a value without
       raising anything; everything else is here. While the surface is visible its Refresher calls
       Refresh every host.RefreshMs: the value is read again and, when it differs from what is shown,
       shown without notifying. A row being edited is skipped, so a refresh never yanks text out
       from under the caret or a slider from under the pointer. Three failed reads in a row and the
       row is unavailable: dimmed, its tooltip pointing at the log, and no longer read.

       Every call into consumer code — the bind, the predicates, the menu actions, the tooltip func
       and the event handlers — goes through Safe. */
    public sealed class Control<T>
    {
        public VisualElement Root { get; }
        public VisualElement Input { get; }

        /// What the row shows: the last value read or set.
        public T Value { get; private set; }

        /// The bind is a Bind.Many whose items disagree, as last read: the row shows its Mixed look.
        public bool Mixed { get; private set; }

        /// The getter failed three reads in a row. The row is dimmed and no longer read.
        public bool Unavailable { get; private set; }

        /// Every change made through the row or Set: each step of a drag.
        public event Action<T> Changed;

        /// The end of a change: a click, Enter, the end of a drag.
        public event Action<T> Committed;

        /// Called whenever the row shows a value (build, set, refresh): lets a group follow its switch.
        internal Action<T> OnShown;

        /// Called when VisibleWhen shows or hides the row: lets a preview pane stop and start with it.
        internal Action<bool> OnVisible;

        private const int FailLimit = 3;

        private readonly Bind<T> _bind;
        private readonly Action<T> _show;
        private readonly Action<T, bool> _showMixed;   // a row with a Mixed look draws through this instead
        private readonly ControlOptions _o;
        private readonly Options<T> _d;     // _o, when it can carry a Default
        private readonly VisualElement _dot;
        private readonly string _name, _getSite, _refreshSite;
        private readonly Action _read, _write, _refresh;   // allocated once: Refresh runs per tick
        private string _setSite, _enabledSite, _visibleSite;
        private Host _host;
        private Refresher _refresher;
        private T _got, _pending;
        private bool _gotMixed;
        private int _fails;
        private bool _enabled = true, _visible = true;

        internal Control(VisualElement root, VisualElement input, string label, Bind<T> bind, Action<T> show, ControlOptions options,
                         Action<T, bool> showMixed = null)
        {
            Root = root;
            Input = input;
            _bind = bind;
            _show = show;
            _showMixed = showMixed;
            _o = options ?? new ControlOptions();
            _d = options as Options<T>;
            _name = _o.Id ?? label;
            _getSite = "Bind.Get '" + _name + "'";
            _refreshSite = "Refresh '" + _name + "'";
            _read = () => { _got = _bind.Get(); _gotMixed = _bind.Mixed; };
            _write = () => _bind.Set(_pending);
            _refresh = Refresh;
            _host = Host.For(root);

            if (_o.Id != null)
            {
                Root.name = _o.Id;
                if (Input != null) Input.name = _o.Id + "-input";
            }
            if (_o.Tooltip != null) { Words.Tip(Root, _o.Tooltip); Controls.NotedTip(Root, _o.Tooltip); }
            Controls.Helped(Root, _o);
            if (_o.TooltipText != null)
                Events.On<MouseEnterEvent>(Root, _ =>
                {
                    if (!Unavailable) Root.tooltip = Safe.Get(_host, "TooltipText '" + _name + "'", _o.TooltipText, Root.tooltip);
                });

            if (_d != null && _d.HasDefault)
            {
                // Before the label: a changed row reads as changed from its left edge.
                // The dot is the way back too (WireDot), once it first shows: a page of rows at their defaults wires none.
                _dot = new VisualElement { name = "changed" };
                _dot.style.width = 6f;
                _dot.style.height = 6f;
                _dot.style.marginRight = 4f;
                _dot.style.marginLeft = -10f;   // hangs in the row's padding: the label stays put when it shows
                _dot.style.flexShrink = 0f;
                Ui.SetRadius(_dot, Theme.For(Root).Sizes.Radius);
                Paint.Bg(_dot, Role.Accent);
                Root.Insert(0, _dot);
            }

            Events.On<PointerDownEvent>(Root, OnPointerDown);
            Events.On<AttachToPanelEvent>(Root, _ => Attach());
            Events.On<DetachFromPanelEvent>(Root, _ => Detach());

            if (Safe.Run(_host, _getSite, _read)) { Value = _got; Mixed = _gotMixed; } else _fails = 1;
            Show(Value);
            Conditions();
            // Built straight into a live page: the attach event has already gone by.
            if (Root.panel != null) Attach();
        }

        /// Write v to the bind and show it. notify raises Changed and Committed.
        /// Then the surface refreshes at once (at most once per frame), so a row whose VisibleWhen reads v follows now;
        /// a write made inside this one (a Committed handler's) joins its refresh, run when this one returns.
        public void Set(T v, bool notify = true)
        {
            var r = Refresher.Enter(_refresher, Root);
            try
            {
                Write(v);
                if (notify)
                {
                    Raise(Changed, "Changed");
                    Commit();
                }
            }
            finally { Refresher.Exit(r); }
        }

        /// One step of a change still in progress (a drag frame): written, shown, Changed raised.
        internal void Edit(T v)
        {
            var r = Refresher.Enter(_refresher, Root);
            try
            {
                Write(v);
                Raise(Changed, "Changed");
            }
            finally { Refresher.Exit(r); }
        }

        /// The change in progress is done: Committed with the current value, then every AfterChange above the row.
        internal void Commit()
        {
            Raise(Committed, "Committed");
            Controls.AfterChanged(Root, _host);
        }

        /// What an undo or redo restored: show it and commit. A Many bind's value and Mixed are read
        /// again from its items (the step passes only the first captured item's value).
        internal void Restored(T v)
        {
            if (!_bind.CanMix) Mixed = false;
            else if (Safe.Run(_host, _getSite, _read)) { Mixed = _gotMixed; v = _got; }
            Show(v);
            Commit();
        }

        /// While its text is typed in, a Many row keeps writing the items selected when typing began.
        internal void Pin(bool on) { _bind.Pin(on); }

        /// Re-ask EnabledWhen and VisibleWhen, then read the value and show it if it changed. Skipped
        /// while the row is being edited; does nothing once the row is unavailable.
        public void Refresh()
        {
            if (Unavailable) return;
            Conditions();
            if (_o.NoRead || Editing()) return;
            if (!Safe.Run(_host, _getSite, _read))
            {
                if (++_fails >= FailLimit) Fail();
                return;
            }
            _fails = 0;
            // A Mixed flip re-shows too: the value read (the first item's) may be the one already shown.
            if (!EqualityComparer<T>.Default.Equals(_got, Value) || _gotMixed != Mixed) { Mixed = _gotMixed; Show(_got); }
        }

        private void Write(T v)
        {
            _pending = v;
            Safe.Run(_host, _setSite ?? (_setSite = "Bind.Set '" + _name + "'"), _write);
            Mixed = false;   // a write gave every item v
            Show(v);
        }

        /// Show v as the row's value without writing the bind or raising anything: an undo has
        /// already written the bind, and calls this before Commit.
        internal void Show(T v)
        {
            Value = v;
            if (_showMixed != null) _showMixed(v, Mixed);
            else if (_show != null) _show(v);
            if (OnShown != null) OnShown(v);
            if (_dot != null)
            {
                bool changed = !EqualityComparer<T>.Default.Equals(v, _d.Default);
                if (changed && !_dotWired) WireDot();
                _dot.style.display = changed ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private void Raise(Action<T> handler, string what)
        {
            if (handler == null) return;
            var v = Value;
            Safe.Run(_host, what + " '" + _name + "'", () => handler(v));
        }

        private void Conditions()
        {
            if (_o.VisibleWhen != null)
            {
                bool v = Safe.Get(_host, _visibleSite ?? (_visibleSite = "VisibleWhen '" + _name + "'"), _o.VisibleWhen, true);
                if (v != _visible)
                {
                    _visible = v;
                    Root.style.display = v ? DisplayStyle.Flex : DisplayStyle.None;
                    if (OnVisible != null) OnVisible(v);
                }
            }
            if (_o.EnabledWhen != null)
            {
                bool v = Safe.Get(_host, _enabledSite ?? (_enabledSite = "EnabledWhen '" + _name + "'"), _o.EnabledWhen, true);
                if (v != _enabled) { _enabled = v; Paint.Enable(Root, v); }
            }
        }

        /* Being edited: the pointer is captured inside the row (a slider drag), or a TEXT field in it
           has focus. Only a text field: a clicked Button keeps focus until something else takes it,
           and a segment row would otherwise never refresh again after its first click. The whole row,
           not just Input: a slider's typed-number box sits beside it. */
        private bool Editing()
        {
            var p = Root.panel;
            if (p == null) return false;
            var cap = p.GetCapturingElement(PointerId.mousePointerId) as VisualElement;
            if (cap != null && (cap == Root || Root.Contains(cap))) return true;
            var f = p.focusController != null ? p.focusController.focusedElement as VisualElement : null;
            if (f == null || !Root.Contains(f)) return false;
            for (var e = f; e != null && e != Root; e = e.parent)
                if (Facet.Input.IsTextInput(e.GetType())) return true;
            return false;
        }

        private void Fail()
        {
            Unavailable = true;
            Paint.Enable(Root, false);
            Words.Tip(Root, "unavailable, see the log", true);
        }

        private bool _dotWired;

        // A click on the dot, or Enter while it has the focus, sets the Default, and its tip says so. (A middle click on the
        // row and its right-click menu do the same.) The tip is made when the pointer or the focus first comes to it.
        private void WireDot()
        {
            _dotWired = true;
            _dot.focusable = true;
            Action tip = () => { if (string.IsNullOrEmpty(_dot.tooltip)) Words.Tip(_dot, "Reset to default", true); };
            Action back = () => { if (!EqualityComparer<T>.Default.Equals(Value, _d.Default)) Set(_d.Default); };
            Events.On<MouseEnterEvent>(_dot, _ => tip());
            Events.On<FocusInEvent>(_dot, _ => tip());
            Events.On<PointerDownEvent>(_dot, e => { if (e.button == 0) e.StopPropagation(); });
            Events.On<PointerUpEvent>(_dot, e => { if (e.button == 0) { back(); e.StopPropagation(); } });
            Events.On<NavigationSubmitEvent>(_dot, e => { back(); e.StopPropagation(); });
        }

        private void OnPointerDown(PointerDownEvent e)
        {
            if (e.button == 2 && _d != null && _d.HasDefault)
            {
                // Already at Default: no write, so no empty undo step and no Changed.
                if (!EqualityComparer<T>.Default.Equals(Value, _d.Default)) Set(_d.Default);
                e.StopPropagation();
            }
            else if (e.button == 1)
            {
                bool own = _o.ContextMenuItems != null || (_o.ContextMenu != null && _o.ContextMenu.Count > 0);
                IList<MenuItem> items = null;
                if (_o.ContextMenuItems != null) items = Safe.Get(_host, "ContextMenuItems '" + _name + "'", _o.ContextMenuItems, null);
                else if (own)
                {
                    var l = new List<MenuItem>();
                    foreach (var kv in _o.ContextMenu) l.Add(new MenuItem { Text = kv.Key, Run = kv.Value });
                    items = l;
                }
                // What a middle click does, where it can be found: a row away from its Default offers the way back.
                if (_d != null && _d.HasDefault && !EqualityComparer<T>.Default.Equals(Value, _d.Default))
                {
                    var l = items == null ? new List<MenuItem>() : new List<MenuItem>(items);
                    l.Add(new MenuItem { TextOf = () => Words.Own("Reset to default", _host), Run = () => Set(_d.Default) });
                    items = l;
                }
                if (items != null && items.Count > 0) Popup.Context(Root, e.localPosition, items);
                if (own || items != null) e.StopPropagation();
            }
        }

        // Join the refresher of the surface this row now sits in. Guarded: a row built straight into
        // a live page joins in the constructor and may still hear its (queued) attach event.
        private void Attach()
        {
            if (_refresher != null) return;
            if (_o.NoRead && _o.EnabledWhen == null && _o.VisibleWhen == null) return;   // nothing to poll
            _host = Host.For(Root);
            _refresher = Refresher.Of(Root);
            if (_refresher != null) _refresher.Add(_refresh, _refreshSite);
        }

        private void Detach()
        {
            if (_refresher != null) _refresher.Remove(_refresh);
            _refresher = null;
        }
    }
}
