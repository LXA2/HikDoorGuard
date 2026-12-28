namespace HikDoorGuard;

// Observe input before individual controls consume it.
internal sealed class WindowActivity(Form window, Action activity) : IMessageFilter, IDisposable
{
    public bool PreFilterMessage(ref Message m)
    {
        int msg = m.Msg;
        bool input = (msg >= 0x0200 && msg <= 0x020E) ||  // mouse
                     (msg >= 0x00A0 && msg <= 0x00AD) ||  // non-client mouse
                     (msg >= 0x0100 && msg <= 0x0109) ||  // keyboard
                     msg == 0x0240 || msg == 0x0241 || msg == 0x0245; // touch / pointer
        if (!input || !window.Visible) return false;
        Control? target = Control.FromChildHandle(m.HWnd);
        for (Form? form = target?.FindForm(); form != null; form = form.Owner)
            if (form == window) { activity(); break; }
        return false;
    }

    public void Dispose() => Application.RemoveMessageFilter(this);
}

internal static class FullscreenToolbar
{
    public static void AutoHide(Form form, Control toolbar)
    {
        var timer = new System.Windows.Forms.Timer { Interval = 100 };
        Point last = Cursor.Position;
        long shownAt = Environment.TickCount64;
        form.Shown += (_, _) =>
        {
            last = Cursor.Position;
            shownAt = Environment.TickCount64;
            toolbar.Visible = true;
            toolbar.BringToFront();
            timer.Start();
        };
        timer.Tick += (_, _) =>
        {
            Point position = Cursor.Position;
            long now = Environment.TickCount64;
            if (position != last && form.Bounds.Contains(position))
            {
                last = position;
                shownAt = now;
                if (!toolbar.Visible) { toolbar.Visible = true; toolbar.BringToFront(); }
            }
            else last = position;
            if (toolbar.Visible && now - shownAt >= 3000)
                toolbar.Visible = false;
        };
        form.FormClosed += (_, _) => { timer.Stop(); timer.Dispose(); };
    }
}
