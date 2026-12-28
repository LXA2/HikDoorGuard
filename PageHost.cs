using System.Drawing.Drawing2D;

namespace HikDoorGuard;

// Hosts pages without drawing the native Win32 tab strip.
internal sealed class PageHost : Panel
{
    private Control[] _pages = [];
    private int _selected;
    public event EventHandler? SelectedIndexChanged;

    public int SelectedIndex
    {
        get => _selected;
        set
        {
            if (value < 0 || value >= _pages.Length || value == _selected) return;
            _pages[_selected].Visible = false;
            _selected = value;
            _pages[_selected].Visible = true;
            _pages[_selected].BringToFront();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public void SetPages(Control[] pages)
    {
        _pages = pages;
        _selected = 0;
        for (int i = 0; i < pages.Length; i++)
        {
            pages[i].Dock = DockStyle.Fill;
            pages[i].Visible = i == 0;
            Controls.Add(pages[i]);
        }
    }
}

// A painted scrollbar keeps the system's light scroll track out of the card view.
internal sealed class CardScrollHost : Panel, IMessageFilter
{
    public FlowLayoutPanel Content { get; } = new()
    {
        Padding = new Padding(10), AutoScroll = false, WrapContents = true
    };
    private readonly Panel _viewport = new() { Dock = DockStyle.Fill };
    private readonly ScrollTrack _track;
    private int _offset, _extent;
    private bool _updating;
    private const int TrackWidth = 12;

    public CardScrollHost()
    {
        _track = new ScrollTrack(this) { Dock = DockStyle.Right, Width = TrackWidth };
        Controls.Add(_viewport);
        Controls.Add(_track);
        _viewport.Controls.Add(Content);
        Content.Location = Point.Empty;
        Content.Layout += (_, _) => RefreshExtent();
        Resize += (_, _) => LayoutViewport();
        _viewport.Resize += (_, _) => LayoutViewport();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Application.AddMessageFilter(this);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        Application.RemoveMessageFilter(this);
        base.OnHandleDestroyed(e);
    }

    public bool PreFilterMessage(ref Message m)
    {
        const int WmMouseWheel = 0x020A;
        if (m.Msg != WmMouseWheel || !Visible || !_viewport.RectangleToScreen(_viewport.ClientRectangle).Contains(Cursor.Position))
            return false;
        if (MaximumOffset == 0) return false;
        int delta = unchecked((short)((long)m.WParam >> 16));
        SetOffset(_offset - delta * 75 / 120);
        return true;
    }

    private void LayoutViewport()
    {
        if (_updating || _viewport.ClientSize.Width <= 0) return;
        _updating = true;
        try
        {
            Content.Width = _viewport.ClientSize.Width;
            Content.PerformLayout();
        }
        finally { _updating = false; }
        RefreshExtent();
    }

    public void RefreshExtent()
    {
        if (_updating) return;
        _updating = true;
        try
        {
            _extent = Content.Controls.Cast<Control>()
                .Select(c => c.Bottom + c.Margin.Bottom + Content.Padding.Bottom)
                .DefaultIfEmpty(Content.Padding.Vertical).Max();
            Content.Height = Math.Max(_extent, _viewport.ClientSize.Height);
            SetOffset(_offset);
        }
        finally { _updating = false; }
    }

    private int MaximumOffset => Math.Max(0, _extent - _viewport.ClientSize.Height);
    private void SetOffset(int value)
    {
        _offset = Math.Clamp(value, 0, MaximumOffset);
        Content.Location = new Point(0, -_offset);
        _track.Invalidate();
    }

    private Rectangle Thumb
    {
        get
        {
            int h = _track.ClientSize.Height;
            if (h <= 0) return Rectangle.Empty;
            int size = _extent <= 0 ? h : Math.Clamp((int)((long)h * h / _extent), Math.Min(24, h), h);
            int y = MaximumOffset == 0 ? 0 : (int)((long)(h - size) * _offset / MaximumOffset);
            return new Rectangle(3, y, Math.Max(1, _track.Width - 6), size);
        }
    }

    private sealed class ScrollTrack(CardScrollHost owner) : Control
    {
        private int _dragStart, _initialOffset;
        private bool _dragging;
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(ThemeStyles.Dark ? Color.FromArgb(26, 33, 45) : Color.FromArgb(242, 245, 249));
            if (owner.MaximumOffset == 0) return;
            var r = owner.Thumb;
            if (r.Height < r.Width) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, r.Width, r.Width, 180, 180);
            path.AddArc(r.X, r.Bottom - r.Width, r.Width, r.Width, 0, 180);
            path.CloseFigure();
            using var brush = new SolidBrush(ThemeStyles.Dark ? Color.FromArgb(84, 100, 121) : Color.FromArgb(153, 167, 185));
            e.Graphics.FillPath(brush, path);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || owner.MaximumOffset == 0) return;
            if (!owner.Thumb.Contains(e.Location))
                owner.SetOffset(owner._offset + (e.Y < owner.Thumb.Top ? -1 : 1) * owner._viewport.Height);
            _dragStart = e.Y;
            _initialOffset = owner._offset;
            _dragging = true;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            int travel = Height - owner.Thumb.Height;
            if (_dragging && travel > 0)
                owner.SetOffset(_initialOffset + (int)((long)(e.Y - _dragStart) * owner.MaximumOffset / travel));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
            Capture = false;
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture) _dragging = false;
        }
    }
}
