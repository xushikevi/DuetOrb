using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

class Exchange
{
    public string topic { get; set; }
    public string question { get; set; }
    public string answer { get; set; }
    public string state { get; set; }
    public string started { get; set; }
    public string finished { get; set; }
    public int pid { get; set; }
    public string processTicks { get; set; }
}

class Card : Panel
{
    public Color Surface, Border;
    public Card()
    {
        DoubleBuffered = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int d = Math.Min((int)(20 * g.DpiX / 96), Math.Min(Width, Height) - 2);
        if (d <= 0)
            return;
        using (var p = new GraphicsPath())
        using (var b = new SolidBrush(Surface))
        using (var pen = new Pen(Border))
        {
            p.AddArc(0, 0, d, d, 180, 90);
            p.AddArc(Width - d - 1, 0, d, d, 270, 90);
            p.AddArc(Width - d - 1, Height - d - 1, d, d, 0, 90);
            p.AddArc(0, Height - d - 1, d, d, 90, 90);
            p.CloseFigure();
            g.FillPath(b, p);
            g.DrawPath(pen, p);
        }
    }
}

class Board : Form
{
    readonly string dir;
    readonly Label status = new Label(), title = new Label(), qTitle = new Label(), aTitle = new Label();
    readonly RichTextBox question = new RichTextBox(), answer = new RichTextBox();
    readonly Button history = new Button(), pin = new Button(), close = new Button(), copyQ = new Button(), copyA = new Button();
    readonly Card req = new Card(), res = new Card();
    readonly PictureBox mark = new PictureBox();
    readonly Timer timer = new Timer
    {
        Interval = 850
    }, copied = new Timer
    {
        Interval = 1400
    };
    readonly ContextMenuStrip list = new ContextMenuStrip();
    readonly JavaScriptSerializer json = new JavaScriptSerializer
    {
        MaxJsonLength = int.MaxValue
    };
    readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();
    Entry[] items = new Entry[0];
    Entry current;
    string active, lastQuestion, lastAnswer;
    bool pinned, light;
    readonly float scale;
    int Px(int n)
    {
        return (int)Math.Round(n * scale);
    }

    static Color C(int rgb)
    {
        return Color.FromArgb(255, Color.FromArgb(rgb));
    }

    Color ink, secondary, accent, teal, surface, edge, roll;
    class Entry
    {
        public string path;
        public DateTime stamp;
        public Exchange value;
        public override string ToString()
        {
            var topic = (value.topic ?? "协作记录").Replace("\n", " ").Replace("\r", " ");
            if (topic.Length > 44)
                topic = topic.Substring(0, 43) + "…";
            return DateTimeOffset.Parse(value.started).ToLocalTime().ToString("MM-dd HH:mm") + "    " + topic;
        }
    }

    void LabelStyle(Label label, string text, float size, bool bold)
    {
        label.Text = text;
        label.Font = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular);
        label.TextAlign = ContentAlignment.MiddleLeft;
        label.AutoEllipsis = true;
        label.UseMnemonic = false;
    }

    void ActionStyle(Button b, string text, string name, bool symbol)
    {
        b.Text = text;
        b.AccessibleName = name;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.Cursor = Cursors.Hand;
        b.UseMnemonic = false;
        b.AutoEllipsis = true;
        b.Font = symbol ? new Font("Segoe MDL2 Assets", 11) : new Font("Microsoft YaHei UI", 9);
    }

    void MessageCard(Card card, Label heading, string name, RichTextBox box, Button copy)
    {
        LabelStyle(heading, name, 10, true);
        ActionStyle(copy, "复制", "复制 " + name, false);
        copy.Click += (s, e) =>
        {
            if (box.TextLength == 0)
                return;
            try
            {
                Clipboard.SetText(box.Text);
                copy.Text = "已复制";
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                copy.Text = "请重试";
            }

            copied.Stop();
            copied.Start();
        };
        box.BorderStyle = BorderStyle.None;
        box.ReadOnly = true;
        box.DetectUrls = false;
        box.AccessibleName = name;
        box.ScrollBars = RichTextBoxScrollBars.Vertical;
        box.Font = new Font("Microsoft YaHei UI", 10);
        card.Controls.AddRange(new Control[] { heading, copy, box });
        card.Resize += (s, e) =>
        {
            heading.SetBounds(Px(15), Px(6), card.Width - Px(98), Px(28));
            copy.SetBounds(card.Width - Px(70), Px(7), Px(60), Px(26));
            box.SetBounds(Px(15), Px(40), card.Width - Px(28), card.Height - Px(53));
        };
    }

    public Board(string folder, bool useLight)
    {
        dir = folder;
        Text = "DuetOrb · Codex × DeepSeek";
        Font = new Font("Microsoft YaHei UI", 9);
        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        using (var g = Graphics.FromHwnd(IntPtr.Zero))
            scale = g.DpiX / 96f;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        FormBorderStyle = FormBorderStyle.None;
        TopMost = true;
        KeyPreview = true;
        mark.Image = OrbArt.Render(Px(32), 0);
        LabelStyle(title, "DuetOrb", 13, true);
        LabelStyle(status, "", 8.6f, false);
        ActionStyle(pin, "\uE718", "保持展开", true);
        ActionStyle(close, "\uE711", "收起", true);
        ActionStyle(history, "", "选择协作记录", false);
        history.TextAlign = ContentAlignment.MiddleLeft;
        history.Padding = new Padding(Px(10), 0, Px(32), 0);
        history.Paint += (s, e) =>
        {
            int x = history.Width - Px(18), y = history.Height / 2;
            using (var pen = new Pen(secondary, 1.5f * scale))
                e.Graphics.DrawLines(pen, new[] { new Point(x - Px(4), y - Px(2)), new Point(x, y + Px(2)), new Point(x + Px(4), y - Px(2)) });
        };
        MessageCard(req, qTitle, "Codex  提问", question, copyQ);
        MessageCard(res, aTitle, "DeepSeek  回复", answer, copyA);
        Controls.AddRange(new Control[] { mark, title, pin, close, history, status, req, res });
        pin.Click += (s, e) =>
        {
            pinned = !pinned;
            UpdatePin();
        };
        close.Click += (s, e) => Hide();
        history.Click += (s, e) => ShowList();
        timer.Tick += (s, e) => RefreshHistory();
        copied.Tick += (s, e) =>
        {
            copyQ.Text = copyA.Text = "复制";
            copied.Stop();
        };
        VisibleChanged += (s, e) =>
        {
            timer.Enabled = Visible;
            if (!Visible)
                list.Close();
        };
        Deactivate += (s, e) =>
        {
            if (!pinned && Visible)
                Hide();
        };
        FormClosing += (s, e) =>
        {
            if (e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                Hide();
            }
        };
        Resize += (s, e) => LayoutBoard();
        MinimumSize = new Size(Px(330), Px(418));
        ClientSize = new Size(Px(436), Px(510));
        SetTheme(useLight);
    }

    void LayoutBoard()
    {
        int w = ClientSize.Width, h = ClientSize.Height;
        mark.SetBounds(Px(14), Px(12), Px(32), Px(32));
        title.SetBounds(Px(54), Px(10), w - Px(142), Px(34));
        pin.SetBounds(w - Px(84), Px(11), Px(32), Px(32));
        close.SetBounds(w - Px(46), Px(11), Px(32), Px(32));
        history.SetBounds(Px(16), Px(55), w - Px(32), Px(33));
        status.SetBounds(Px(19), Px(89), w - Px(38), Px(33));
        int first = (int)((h - Px(148)) * .38);
        req.SetBounds(Px(16), Px(122), w - Px(32), first);
        res.SetBounds(Px(16), req.Bottom + Px(10), w - Px(32), h - req.Bottom - Px(26));
        using (var shape = new GraphicsPath())
        {
            int d = Px(30);
            shape.AddArc(0, 0, d, d, 180, 90);
            shape.AddArc(w - d, 0, d, d, 270, 90);
            shape.AddArc(w - d, h - d, d, d, 0, 90);
            shape.AddArc(0, h - d, d, d, 90, 90);
            shape.CloseFigure();
            Region = new Region(shape);
        }
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x84 && m.Result == (IntPtr)1)
        {
            Point p = PointToClient(new Point(unchecked((int)m.LParam.ToInt64())));
            if (p.X > Width - Px(20) && p.Y > Height - Px(20))
                m.Result = (IntPtr)17;
            else if (p.Y < Px(50) && p.X < Width - Px(86))
                m.Result = (IntPtr)2;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using (var p = new Pen(edge, scale))
        {
            for (int i = 8; i <= 12; i += 4)
                e.Graphics.DrawLine(p, Width - Px(i + 4), Height - Px(5), Width - Px(5), Height - Px(i + 4));
        }
    }

    void UpdatePin()
    {
        pin.Text = pinned ? "\uE77A" : "\uE718";
        pin.AccessibleName = pinned ? "取消保持展开" : "保持展开";
        pin.ForeColor = pinned ? teal : secondary;
        pin.BackColor = pinned ? surface : BackColor;
    }

    public void SetTheme(bool useLight)
    {
        light = useLight;
        BackColor = C(light ? 0xEFF3FA : 0x101422);
        ink = C(light ? 0x1E293B : 0xEEF1FC);
        secondary = C(light ? 0x53637B : 0xACB7D0);
        accent = C(light ? 0x4949B6 : 0xB1A9FF);
        teal = C(light ? 0x00776C : 0x68E4D1);
        surface = C(light ? 0xFFFFFF : 0x1A2032);
        edge = C(light ? 0xD2DDED : 0x303951);
        roll = C(light ? 0xE1E7F6 : 0x2A354E);
        title.ForeColor = ink;
        status.ForeColor = secondary;
        foreach (var card in new[]
        {
            req,
            res
        }

        )
        {
            card.Border = edge;
            card.Surface = surface;
            card.Invalidate();
        }

        qTitle.ForeColor = accent;
        aTitle.ForeColor = teal;
        qTitle.BackColor = aTitle.BackColor = surface;
        foreach (var box in new[]
        {
            question,
            answer
        }

        )
        {
            box.BackColor = surface;
            box.ForeColor = ink;
        }

        foreach (var b in new[]
        {
            pin,
            close,
            copyQ,
            copyA,
            history
        }

        )
        {
            b.FlatAppearance.MouseOverBackColor = roll;
            b.FlatAppearance.MouseDownBackColor = edge;
            b.BackColor = surface;
            b.ForeColor = secondary;
        }

        close.BackColor = BackColor;
        history.ForeColor = ink;
        UpdatePin();
        Invalidate(true);
    }

    void ShowList()
    {
        if (items.Length == 0)
            return;
        while (list.Items.Count > 0)
            list.Items[0].Dispose();
        foreach (var entry in items)
        {
            var option = new ToolStripMenuItem(entry.ToString().Replace("&", "&&"))
            {
                Checked = current == entry
            };
            option.Click += (s, e) =>
            {
                current = entry;
                Display();
            };
            list.Items.Add(option);
        }

        list.Show(history, new Point(0, history.Height));
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys key)
    {
        if (key == Keys.Escape)
        {
            if (list.Visible)
                list.Close();
            else
                Hide();
            return true;
        }

        if (key == (Keys.Control | Keys.H))
        {
            ShowList();
            return true;
        }

        return base.ProcessCmdKey(ref msg, key);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            timer.Dispose();
            copied.Dispose();
            list.Dispose();
            if (mark.Image != null)
                mark.Image.Dispose();
        }

        base.Dispose(disposing);
    }

    public void Expand(Rectangle ball, Rectangle area, int gap)
    {
        RefreshHistory();
        Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
        int x = ball.Left - gap - Width;
        if (x < area.Left)
            x = ball.Right + gap;
        int y = ball.Top + (ball.Height - Height) / 2;
        if (x + Width > area.Right && ball.Left - gap - Width < area.Left)
            y = ball.Top - area.Top > area.Bottom - ball.Bottom ? ball.Top - gap - Height : ball.Bottom + gap;
        Location = FloatBall.Fit(new Point(x, y), Size, area);
        Show();
        Activate();
    }

    void RefreshHistory()
    {
        try
        {
            var files = Directory.Exists(dir) ? new DirectoryInfo(dir).GetFiles("*.json").OrderByDescending(x => x.Name).Take(100).ToArray() : new FileInfo[0];
            var valid = new List<Entry>();
            foreach (var f in files)
            {
                Entry ent;
                if (!entries.TryGetValue(f.FullName, out ent) || ent.stamp != f.LastWriteTimeUtc)
                {
                    Exchange v;
                    DateTimeOffset date;
                    try
                    {
                        v = json.Deserialize<Exchange>(File.ReadAllText(f.FullName, Encoding.UTF8));
                    }
                    catch (ArgumentException)
                    {
                        continue;
                    }
                    catch (InvalidOperationException)
                    {
                        continue;
                    }
                    catch (FormatException)
                    {
                        continue;
                    }
                    catch (OverflowException)
                    {
                        continue;
                    }

                    if (v == null || !DateTimeOffset.TryParse(v.started, out date) || (!String.IsNullOrEmpty(v.finished) && !DateTimeOffset.TryParse(v.finished, out date)))
                        continue;
                    if (ent == null)
                    {
                        ent = new Entry
                        {
                            path = f.FullName
                        };
                        entries[f.FullName] = ent;
                    }

                    ent.value = v;
                    ent.stamp = f.LastWriteTimeUtc;
                }

                valid.Add(ent);
            }

            bool follow = current == null || items.Length == 0 || current == items[0];
            items = valid.ToArray();
            if (follow || !items.Contains(current))
                current = items.FirstOrDefault();
            var keep = new HashSet<string>(items.Select(x => x.path));
            foreach (var k in entries.Keys.Where(k => !keep.Contains(k)).ToArray())
                entries.Remove(k);
            Display();
            if (items.Length == 0 && files.Length != 0)
                status.Text = "记录格式无法读取";
        }
        catch (IOException)
        {
            status.Text = "正在读取协作记录…";
        }
        catch (UnauthorizedAccessException)
        {
            status.Text = "无法读取本机协作记录";
        }
        catch (ArgumentException)
        {
            status.Text = "记录格式无法读取";
        }
    }

    static bool Running(Exchange v)
    {
        try
        {
            using (var p = Process.GetProcessById(v.pid))
            {
                return p.StartTime.ToUniversalTime().Ticks.ToString() == v.processTicks;
            }
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return true;
        }
    }

    void Display()
    {
        var ent = current;
        if (ent == null)
        {
            history.Text = "暂无协作记录";
            status.Text = "等待首次协作";
            question.Clear();
            answer.Clear();
            active = null;
            copyQ.Enabled = copyA.Enabled = false;
            return;
        }

        var v = ent.value;
        history.Text = ent.ToString();
        var begin = DateTimeOffset.Parse(v.started);
        var end = String.IsNullOrEmpty(v.finished) ? DateTimeOffset.Now : DateTimeOffset.Parse(v.finished);
        var state = v.state == "done" ? "已收到回复" : v.state == "error" ? "调用失败" : Running(v) ? "等待 DeepSeek 回复" : "调用已中断";
        status.ForeColor = v.state == "error" ? C(light ? 0xAE3838 : 0xFF9C94) : secondary;
        status.Text = state + "    ·    " + begin.ToLocalTime().ToString("HH:mm:ss") + (String.IsNullOrEmpty(v.finished) ? "" : "    ·    用时 " + Math.Max(0, (end - begin).TotalSeconds).ToString("0.#") + " 秒");
        var a = v.answer ?? "";
        if (active != ent.path || lastQuestion != v.question)
        {
            question.Text = v.question;
            lastQuestion = v.question;
        }

        if (active != ent.path || lastAnswer != a)
        {
            answer.Text = a;
            lastAnswer = a;
        }

        if (active != ent.path)
            copyQ.Text = copyA.Text = "复制";
        copyQ.Enabled = question.TextLength != 0;
        copyA.Enabled = answer.TextLength != 0;
        active = ent.path;
    }
}
