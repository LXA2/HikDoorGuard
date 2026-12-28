namespace HikDoorGuard;

internal static class HoverVisibility
{
    public static void Attach(Control surface, Control button)
    {
        var timer = new System.Windows.Forms.Timer { Interval = 3000 };
        void Reveal(object? sender, EventArgs e)
        {
            button.Visible = true;
            button.BringToFront();
            timer.Stop();
            timer.Start();
        }
        surface.MouseEnter += Reveal;
        foreach (Control child in surface.Controls)
            if (child != button) child.MouseEnter += Reveal;
        timer.Tick += (_, _) => { timer.Stop(); button.Visible = false; };
        surface.Disposed += (_, _) => timer.Dispose();
    }
}
