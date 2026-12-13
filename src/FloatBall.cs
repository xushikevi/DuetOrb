using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// The idle process owns just this non-activating window. No record polling until a click.
class FloatBall : Form
{
    readonly string root;
    readonly int gap;
    readonly System.Windows.Forms.Timer motion = new System.Windows.Forms.Timer
    {
        Interval = 16
    };
    float focus;
    bool light;
    int opacity = 90;
    string SettingsFile
    {
        get
        {
            return Path.Combine(root, "appearance.txt");
        }
    }

    readonly ContextMenuStrip menu = new ContextMenuStrip();
    Board board;
    Point origin, down;
    bool pressed, dragging, hover;
    string PositionFile
    {
        get
        {
            return Path.Combine(root, "ball-position.txt");
        }
    }

    protected override bool ShowWithoutActivation
    {
        get
        {
            return true;
        }
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000 | 0x08000000 | 0x80; // layered, no activate, tool window
            return cp;
        }
    }

    public FloatBall(string folder)
    {
        root = folder;
        Text = "Codex × DeepSeek 悬浮球";
        AccessibleName = Text;
        StartPosition = FormStartPosition.Manual;
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        ShowInTaskbar = false;
        TopMost = true;
        float scale;
        using (var g = Graphics.FromHwnd(IntPtr.Zero))
            scale = g.DpiX / 96f;
        int side = (int)Math.Round(44 * scale);
        gap = (int)Math.Round(8 * scale);
        ClientSize = new Size(side, side);
        Cursor = Cursors.Hand;
        var area = Screen.PrimaryScreen.WorkingArea;
        Location = new Point(area.Right - side - 2 * gap, area.Top + (area.Height - side) / 2);
        try
        {
            if (File.Exists(PositionFile))
            {
                var parts = File.ReadAllText(PositionFile).Split(',');
                int x, y;
                if (parts.Length == 2 && Int32.TryParse(parts[0], out x) && Int32.TryParse(parts[1], out y))
                    Location = new Point(x, y);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        KeepVisible();
        try
        {
            if (File.Exists(SettingsFile))
            {
                var prefs = File.ReadAllText(SettingsFile).Split(',');
                light = prefs[0] == "light";
                int n;
                if (prefs.Length > 1 && int.TryParse(prefs[1], out n) && n >= 50 && n <= 100)
                    opacity = n;
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }

        motion.Tick += (s, e) =>
        {
            focus = Math.Max(0, Math.Min(1, focus + (hover ? .125f : -.125f)));
            PaintBall();
            if (focus == 0 || focus == 1)
                motion.Stop();
        };
        menu.Items.Add("查看协作记录", null, (s, e) => OpenBoard());
        var theme = new ToolStripMenuItem("浅色面板")
        {
            Checked = light,
            CheckOnClick = true
        };
        theme.CheckedChanged += (s, e) =>
        {
            light = theme.Checked;
            if (board != null)
                board.SetTheme(light);
            SaveAppearance();
        };
        menu.Items.Add(theme);
        var alpha = new ToolStripMenuItem("闲置时不透明度");
        foreach (int value in new[]
        {
            60,
            75,
            90,
            100
        }

        )
        {
            var item = new ToolStripMenuItem(value + "%")
            {
                Checked = opacity == value
            };
            item.Click += (s, e) =>
            {
                opacity = value;
                foreach (ToolStripMenuItem option in alpha.DropDownItems)
                    option.Checked = option == item;
                SaveAppearance();
                PaintBall();
            };
            alpha.DropDownItems.Add(item);
        }

        menu.Items.Add(alpha);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出悬浮球", null, (s, e) => Close());
        menu.Closed += (s, e) =>
        {
            if (!IsDisposed)
                PaintBall();
        };
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += DisplayChanged;
    }

    void SaveAppearance()
    {
        try
        {
            Directory.CreateDirectory(root);
            File.WriteAllText(SettingsFile, (light ? "light" : "dark") + "," + opacity);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    void DisplayChanged(object s, EventArgs e)
    {
        if (IsHandleCreated && !IsDisposed)
            BeginInvoke((Action)KeepVisible);
    }

    public static Point Fit(Point p, Size size, Rectangle area)
    {
        return new Point(Math.Max(area.Left, Math.Min(area.Right - size.Width, p.X)), Math.Max(area.Top, Math.Min(area.Bottom - size.Height, p.Y)));
    }

    internal static Point Snap(Point p, Size size, Rectangle area, int gap)
    {
        p = Fit(p, size, area);
        int right = area.Right - size.Width, bottom = area.Bottom - size.Height;
        if (p.X - area.Left < gap * 3)
            p.X = area.Left + gap;
        else if (right - p.X < gap * 3)
            p.X = right - gap;
        if (p.Y - area.Top < gap * 3)
            p.Y = area.Top + gap;
        else if (bottom - p.Y < gap * 3)
            p.Y = bottom - gap;
        return Fit(p, size, area);
    }

    void KeepVisible()
    {
        Location = Fit(Location, Size, Screen.FromRectangle(Bounds).WorkingArea);
    }

    void Remember()
    {
        try
        {
            Directory.CreateDirectory(root);
            File.WriteAllText(PositionFile, Left + "," + Top);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    void OpenBoard()
    {
        if (board == null || board.IsDisposed)
            board = new Board(Path.Combine(root, "exchanges"), light);
        board.Expand(Bounds, Screen.FromRectangle(Bounds).WorkingArea, gap);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        PaintBall();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        Animate(true);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        Animate(false);
    }

    void Animate(bool enter)
    {
        hover = enter;
        if (SystemInformation.IsMenuAnimationEnabled)
            motion.Start();
        else
        {
            focus = enter ? 1 : 0;
            PaintBall();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;
        pressed = true;
        dragging = false;
        origin = Location;
        down = PointToScreen(e.Location);
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!pressed)
            return;
        var p = PointToScreen(e.Location);
        int dx = p.X - down.X, dy = p.Y - down.Y;
        if (!dragging)
        {
            if (Math.Abs(dx) < SystemInformation.DragSize.Width && Math.Abs(dy) < SystemInformation.DragSize.Height)
                return;
            dragging = true;
            if (board != null)
                board.Hide();
        }

        Location = Fit(new Point(origin.X + dx, origin.Y + dy), Size, Screen.FromPoint(p).WorkingArea);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture)
            pressed = false;
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Right)
        {
            menu.Show(this, e.Location);
            return;
        }

        if (e.Button != MouseButtons.Left || !pressed)
            return;
        pressed = false;
        Capture = false;
        if (dragging)
        {
            Location = Snap(Location, Size, Screen.FromRectangle(Bounds).WorkingArea, gap);
            Remember();
            return;
        }

        if (board != null && board.Visible)
            board.Hide();
        else
            OpenBoard();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x21)
        {
            m.Result = new IntPtr(3);
            return;
        } // MA_NOACTIVATE

        base.WndProc(ref m);
        if (m.Msg == 0x1a && IsHandleCreated)
            KeepVisible();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= DisplayChanged;
            if (board != null)
                board.Dispose();
            motion.Dispose();
            menu.Dispose();
        }

        base.Dispose(disposing);
    }

    // Per-pixel alpha keeps the circular edge smooth on light and dark desktops.
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct Blend
    {
        public byte op, flags, alpha, format;
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UpdateLayeredWindow(IntPtr w, IntPtr dst, ref Point at, ref Size size, IntPtr src, ref Point from, uint key, ref Blend blend, uint flags);
    [DllImport("gdi32.dll")]
    static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")]
    static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")]
    static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")]
    static extern bool DeleteDC(IntPtr dc);
    void PaintBall()
    {
        if (!IsHandleCreated || IsDisposed)
            return;
        using (var bmp = OrbArt.Render(Width, focus))
        {
            var handle = bmp.GetHbitmap(Color.FromArgb(0));
            var dc = CreateCompatibleDC(IntPtr.Zero);
            var old = SelectObject(dc, handle);
            try
            {
                Point at = Location, from = Point.Empty;
                Size size = Size;
                var blend = new Blend
                {
                    alpha = (byte)Math.Round(2.55 * (opacity + (100 - opacity) * focus)),
                    format = 1
                };
                if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref at, ref size, dc, ref from, 0, ref blend, 2))
                    throw new System.ComponentModel.Win32Exception();
            }
            finally
            {
                SelectObject(dc, old);
                DeleteObject(handle);
                DeleteDC(dc);
            }
        }
    }

    [DllImport("user32.dll")]
    internal static extern bool SetProcessDPIAware();
    [STAThread]
    static void Main()
    {
        bool created;
        using (var mutex = new Mutex(true, @"Local\CodexDeepSeekInteractionBoard_v1", out created))
        {
            if (!created)
                return;
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CodexDeepSeekBoard");
            using (var ball = new FloatBall(root))
                Application.Run(ball);
        }
    }
}
