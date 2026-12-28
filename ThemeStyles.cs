using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace HikDoorGuard;

internal sealed class VideoFullButton : Button
{
    public bool FollowTheme { get; set; }

    public void ApplyTheme(bool dark)
    {
        if (!FollowTheme) return;
        BackColor = dark ? Color.FromArgb(52, 65, 82) : Color.FromArgb(226, 234, 244);
        ForeColor = dark ? Color.White : Color.FromArgb(30, 45, 65);
        FlatAppearance.MouseOverBackColor = dark ? Color.FromArgb(65, 80, 99) : Color.FromArgb(210, 223, 239);
        FlatAppearance.MouseDownBackColor = dark ? Color.FromArgb(42, 54, 70) : Color.FromArgb(195, 211, 230);
    }

    public VideoFullButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseVisualStyleBackColor = false;
        BackColor = Color.FromArgb(45, 57, 73);
        ForeColor = Color.White;
        Cursor = Cursors.Hand;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width < 2 || Height < 2) return;
        using var path = new System.Drawing.Drawing2D.GraphicsPath();
        int diameter = Math.Min(12, Math.Min(Width, Height));
        path.AddArc(0, 0, diameter, diameter, 180, 90);
        path.AddArc(Width - diameter - 1, 0, diameter, diameter, 270, 90);
        path.AddArc(Width - diameter - 1, Height - diameter - 1, diameter, diameter, 0, 90);
        path.AddArc(0, Height - diameter - 1, diameter, diameter, 90, 90);
        path.CloseFigure();
        var old = Region;
        Region = new Region(path);
        old?.Dispose();
    }

    protected override bool ShowFocusCues => false;
}

internal static class ThemeStyles
{
    private sealed record OriginalColors(Color Background, Color Foreground);
    private static readonly ConditionalWeakTable<Control, OriginalColors> Originals = new();
    private static readonly ConditionalWeakTable<TabControl, object> PaintedTabs = new();
    private static readonly ConditionalWeakTable<Form, object> ThemedForms = new();
    private sealed record ButtonBorder(FlatStyle Style, Color Color, int Size, bool VisualStyle);
    private static readonly ConditionalWeakTable<Button, ButtonBorder> ButtonBorders = new();
    private static readonly ConditionalWeakTable<Panel, object> PaintedPanels = new();
    private static readonly string PreferencePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "HikDoorGuard", "theme.txt");

    public static bool Dark { get; private set; }

    public static bool Load()
    {
        try { return File.Exists(PreferencePath) && File.ReadAllText(PreferencePath).Trim() == "dark"; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    public static void Save(bool dark)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PreferencePath)!);
            File.WriteAllText(PreferencePath, dark ? "dark" : "light");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static bool Same(Color a, Color b) => a.ToArgb() == b.ToArgb();

    public static void Apply(Control root, bool dark)
    {
        Dark = dark;
        CaptureColors(root);
        ApplyControl(root, dark);
        root.Invalidate(true);
    }

    private static void CaptureColors(Control control)
    {
        Originals.GetValue(control, c => new(c.BackColor, c.ForeColor));
        foreach (Control child in control.Controls) CaptureColors(child);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    internal static void ApplyTitleBar(Form form, bool dark)
    {
        if (!form.IsHandleCreated || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763)) return;
        try
        {
            int enabled = dark ? 1 : 0;
            if (DwmSetWindowAttribute(form.Handle, 20, ref enabled, sizeof(int)) != 0)
                DwmSetWindowAttribute(form.Handle, 19, ref enabled, sizeof(int));

            // Windows 11 supports explicit caption and text colors.
            int caption = dark ? (26 | (33 << 8) | (45 << 16)) : unchecked((int)0xffffffff);
            int text = dark ? (244 | (247 << 8) | (252 << 16)) : unchecked((int)0xffffffff);
            int border = dark ? (26 | (33 << 8) | (45 << 16)) : unchecked((int)0xffffffff);
            DwmSetWindowAttribute(form.Handle, 34, ref border, sizeof(int));
            int corner = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(form.Handle, 33, ref corner, sizeof(int));
            DwmSetWindowAttribute(form.Handle, 35, ref caption, sizeof(int));
            DwmSetWindowAttribute(form.Handle, 36, ref text, sizeof(int));
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }

    private static void ApplyControl(Control control, bool dark)
    {
        var original = Originals.GetValue(control, c => new(c.BackColor, c.ForeColor));
        // Keep video surfaces and their overlay text unchanged.
        if (Same(original.Background, Color.FromArgb(20, 24, 30)) ||
            Same(original.Background, Color.Black))
            return;

        if (control is TabControl tabs && !PaintedTabs.TryGetValue(tabs, out _))
        {
            PaintedTabs.Add(tabs, new object());
            tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabs.DrawItem += (_, e) =>
            {
                var selected = e.Index == tabs.SelectedIndex;
                var background = Dark
                    ? (selected ? Color.FromArgb(45, 55, 72) : Color.FromArgb(32, 40, 54))
                    : (selected ? Color.White : Color.FromArgb(235, 240, 246));
                using var brush = new SolidBrush(background);
                e.Graphics.FillRectangle(brush, e.Bounds);
                TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, tabs.Font,
                    e.Bounds, Dark ? Color.FromArgb(232, 237, 245) : Color.FromArgb(24, 34, 48),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
        }

        if (control is TabPage page) page.UseVisualStyleBackColor = false;

        if (control is Form form)
        {
            ThemedForms.GetValue(form, f =>
            {
                f.HandleCreated += (_, _) => ApplyTitleBar(f, Dark);
                f.Activated += (_, _) => ApplyTitleBar(f, Dark);
                f.Deactivate += (_, _) => ApplyTitleBar(f, Dark);
                return new object();
            });
            ApplyTitleBar(form, dark);
        }

        if (control is Button button)
        {
            if (button is VideoFullButton full)
            {
                full.ApplyTheme(dark);
                return;
            }
            if (button.Text == "⛶" || button.Text.Contains("全屏"))
            {
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderSize = 0;
                button.BackColor = Color.FromArgb(20, 24, 30);
                button.ForeColor = Color.White;
                return;
            }
            var border = ButtonBorders.GetValue(button, b =>
                new(b.FlatStyle, b.FlatAppearance.BorderColor, b.FlatAppearance.BorderSize, b.UseVisualStyleBackColor));
            button.UseVisualStyleBackColor = false;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            bool selected = button.Text.Contains("模式") && button.BackColor.ToArgb() == Color.FromArgb(23, 105, 210).ToArgb();
            button.BackColor = selected ? Color.FromArgb(23, 105, 210) : dark ? Color.FromArgb(52, 65, 82) : Color.FromArgb(226, 234, 244);
            button.ForeColor = selected || dark ? Color.White : Color.FromArgb(30, 45, 65);
            button.FlatAppearance.MouseOverBackColor = dark ? Color.FromArgb(65, 80, 99) : Color.FromArgb(210, 223, 239);
            button.FlatAppearance.MouseDownBackColor = dark ? Color.FromArgb(42, 54, 70) : Color.FromArgb(195, 211, 230);
        }

        if (control is Panel panel && panel.BorderStyle == BorderStyle.FixedSingle &&
            !PaintedPanels.TryGetValue(panel, out _))
        {
            PaintedPanels.Add(panel, new object());
            panel.Paint += (_, e) =>
            {
                if (!Dark || panel.ClientSize.Width < 2 || panel.ClientSize.Height < 2) return;
                using var pen = new Pen(panel.BackColor);
                e.Graphics.DrawRectangle(pen, 0, 0, panel.ClientSize.Width - 1, panel.ClientSize.Height - 1);
            };
        }
        if (control is Panel themedPanel && PaintedPanels.TryGetValue(themedPanel, out _))
            themedPanel.BorderStyle = dark ? BorderStyle.None : BorderStyle.FixedSingle;

        // Action buttons retain their semantic colors.
        if (control is not Button)
        {
            Color background = original.Background;
            if (Same(background, Color.White) || Same(background, SystemColors.Control) ||
                Same(background, SystemColors.Window) || Same(background, SystemColors.ControlLight) ||
                Same(background, SystemColors.ControlLightLight) ||
                Same(background, Color.FromArgb(248, 250, 252)))
                background = dark ? Color.FromArgb(38, 47, 61) : original.Background;
            else if (Same(background, Color.FromArgb(242, 245, 249)) ||
                     Same(background, Color.FromArgb(245, 247, 250)))
                background = dark ? Color.FromArgb(26, 33, 45) : original.Background;
            control.BackColor = background;

            Color foreground = original.Foreground;
            if (Same(foreground, SystemColors.ControlText) ||
                Same(foreground, Color.FromArgb(24, 34, 48)) ||
                Same(foreground, Color.FromArgb(75, 90, 110)) ||
                Same(foreground, Color.FromArgb(80, 95, 115)) ||
                Same(foreground, Color.FromArgb(100, 115, 135)) ||
                Same(foreground, Color.Gray))
                foreground = dark ? Color.FromArgb(229, 235, 245) : original.Foreground;
            control.ForeColor = foreground;

            if (control is ComboBox combo) combo.FlatStyle = dark ? FlatStyle.Flat : FlatStyle.Standard;

            // Explicit title backgrounds keep WinForms labels readable on cards.
            if (control is Label && Same(original.Foreground, Color.FromArgb(24, 34, 48)))
            {
                control.BackColor = dark ? Color.FromArgb(38, 47, 61) : Color.White;
                control.ForeColor = dark ? Color.FromArgb(244, 247, 252) : Color.FromArgb(24, 34, 48);
            }
        }

        if (control is DataGridView grid)
        {
            grid.EnableHeadersVisualStyles = false;
            grid.BackgroundColor = dark ? Color.FromArgb(38, 47, 61) : Color.White;
            grid.DefaultCellStyle.BackColor = dark ? Color.FromArgb(38, 47, 61) : Color.White;
            grid.DefaultCellStyle.ForeColor = dark ? Color.FromArgb(229, 235, 245) : Color.FromArgb(24, 34, 48);
            grid.ColumnHeadersDefaultCellStyle.BackColor = dark ? Color.FromArgb(48, 59, 75) : Color.FromArgb(235, 240, 246);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = dark ? Color.White : Color.FromArgb(24, 34, 48);
            grid.RowHeadersDefaultCellStyle.BackColor = grid.ColumnHeadersDefaultCellStyle.BackColor;
            grid.GridColor = dark ? Color.FromArgb(70, 82, 100) : Color.LightGray;
        }

        foreach (Control child in control.Controls) ApplyControl(child, dark);
    }
}

internal sealed class ThemedTabControl : TabControl
{
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        const int WmPaint = 0x000F;
        if (m.Msg != WmPaint || !ThemeStyles.Dark || !IsHandleCreated) return;

        // Cover the native light-colored space beside the tab headers and page border.
        using Graphics graphics = Graphics.FromHwnd(Handle);
        using var background = new SolidBrush(Color.FromArgb(38, 47, 61));
        using var header = new Region(new Rectangle(0, 0, ClientSize.Width, Math.Min(ClientSize.Height, ItemSize.Height + 5)));
        for (int i = 0; i < TabCount; i++) header.Exclude(GetTabRect(i));
        graphics.FillRegion(background, header);
        Rectangle page = DisplayRectangle;
        using var border = new Pen(Color.FromArgb(38, 47, 61), 3);
        page.Inflate(2, 2);
        graphics.DrawRectangle(border, page);
    }
}
