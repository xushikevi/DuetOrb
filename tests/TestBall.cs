using System;
using System.Windows.Forms;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Runtime.InteropServices;

class TestBall
{
    [DllImport("user32.dll")]
    static extern bool PrintWindow(IntPtr hwnd, IntPtr hdc, uint flags);
    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
    static void Check(bool condition, string test)
    {
        if (!condition)
            throw new Exception(test);
        Console.WriteLine("OK " + test);
    }

    static T Field<T>(object obj, string name)
    {
        return (T)obj.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);
    }

    static void Click(Form f, bool drag = false)
    {
        SendMessage(f.Handle, 0x201, (IntPtr)1, (IntPtr)0x00160016);
        if (drag)
            SendMessage(f.Handle, 0x200, (IntPtr)1, (IntPtr)0x00380016);
        SendMessage(f.Handle, 0x202, IntPtr.Zero, (IntPtr)0x00160016);
        Application.DoEvents();
    }

    [STAThread]
    static int Main()
    {
        FloatBall.SetProcessDPIAware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try
        {
            using (var img = OrbArt.Render(192, 0))
                img.Save("preview.png");
            var path = Path.Combine(Environment.CurrentDirectory, "fixture-" + Guid.NewGuid().ToString("N"));
            var dir = Path.Combine(path, "exchanges");
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, "2.json");
            File.WriteAllText(Path.Combine(dir, "1.json"), "{bad");
            var json = "{\"topic\":\"桌面阅读器 · 交互复核\",\"question\":\"长文阅读器需要记住上次的阅读位置。窗口宽度改变后，怎样才能让读者回到同一句话？\",\"answer\":\"可以保存段落编号和段内字符偏移。窗口变宽后，文字会重新换行，原来的滚动距离就不准了。\",\"state\":\"done\",\"started\":\"2026-12-13T09:10:12+08:00\",\"finished\":\"2026-12-13T09:10:20+08:00\"}";
            File.WriteAllText(file, json);
            Point saved;
            using (var ball = new FloatBall(path))
            {
                ball.Show();
                Application.DoEvents();
                Console.WriteLine(ball.Bounds);
                Check(ball.Visible && ball.TopMost && ball.Width == ball.Height && Field<Board>(ball, "board") == null, "start collapsed");
                var start = ball.Location;
                Click(ball, true);
                saved = ball.Location;
                Check(start != saved && Field<Board>(ball, "board") == null, "drag without opening");
                Click(ball);
                var panel = Field<Board>(ball, "board");
                Check(panel != null && panel.Visible, "expand");
                Check(Field<RichTextBox>(panel, "answer").Text == "可以保存段落编号和段内字符偏移。窗口变宽后，文字会重新换行，原来的滚动距离就不准了。", "load history with one broken file");
                Console.WriteLine(panel.Bounds);
                foreach (bool light in new[]
                {
                    false,
                    true
                }

                )
                {
                    panel.SetTheme(light);
                    panel.Refresh();
                    Application.DoEvents();
                    using (var pic = new Bitmap(panel.Width, panel.Height))
                    {
                        using (var g = Graphics.FromImage(pic))
                        {
                            var h = g.GetHdc();
                            PrintWindow(panel.Handle, h, 2);
                            g.ReleaseHdc(h);
                        }

                        pic.Save(light ? "light.png" : "dark.png");
                    }
                }

                File.WriteAllText(file, json.Replace("可以保存段落编号和段内字符偏移。窗口变宽后，文字会重新换行，原来的滚动距离就不准了。", "更新成功"));
                File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddSeconds(2));
                System.Threading.Thread.Sleep(960);
                Application.DoEvents();
                Check(Field<RichTextBox>(panel, "answer").Text == "更新成功", "refresh");
                Check(FloatBall.Snap(new Point(2, 1), new Size(40, 40), new Rectangle(0, 0, 800, 600), 8) == new Point(8, 8), "edge snap");
                File.WriteAllText(Path.Combine(dir, "3.json"), json.Replace("桌面阅读器", "新版"));
                typeof(Board).GetMethod("RefreshHistory", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(panel, null);
                var history = Field<Button>(panel, "history");
                Check(history.Text.Contains("新版"), "follow latest");
                history.PerformClick();
                Application.DoEvents();
                var choices = Field<ContextMenuStrip>(panel, "list");
                Check(choices.Visible && choices.Items.Count == 2, "history list");
                choices.Items[1].PerformClick();
                choices.Close();
                Application.DoEvents();
                Check(history.Text.Contains("桌面阅读器") && panel.Visible, "switch history");
                history.PerformClick();
                choices.Close();
                Click(ball);
                Check(!panel.Visible && !Field<Timer>(panel, "timer").Enabled, "second click hides and stops timer");
                Click(ball);
                panel.Close();
                Application.DoEvents();
                Check(!panel.Visible && !panel.IsDisposed && ball.Visible, "close returns to ball");
                Click(ball);
                using (var other = new Form
                {
                    ShowInTaskbar = false,
                    Size = new Size(40, 40)
                }

                )
                {
                    other.Show();
                    other.Activate();
                    Application.DoEvents();
                }

                Check(!panel.Visible, "deactivate hides");
                Click(ball);
                Message m = Message.Create(panel.Handle, 0x100, (IntPtr)27, IntPtr.Zero);
                typeof(Board).GetMethod("ProcessCmdKey", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(panel, new object[] { m, Keys.Escape });
                Check(!panel.Visible, "escape hides");
                var menu = Field<ContextMenuStrip>(ball, "menu");
                menu.Items[1].PerformClick();
                ((ToolStripMenuItem)menu.Items[2]).DropDownItems[0].PerformClick();
                Check(Field<bool>(ball, "light") && Field<int>(ball, "opacity") == 60, "appearance");
                Click(ball);
                Field<Button>(panel, "pin").PerformClick();
                using (var other = new Form
                {
                    ShowInTaskbar = false,
                    Size = new Size(40, 40)
                }

                )
                {
                    other.Show();
                    other.Activate();
                    Application.DoEvents();
                }

                Check(panel.Visible, "pin keeps panel open");
                Field<Button>(panel, "close").PerformClick();
                Check(!panel.Visible, "close pinned panel");
                ball.Close();
            }

            using (var ball = new FloatBall(path))
            {
                Check(saved == ball.Location, "restore position");
                Check(Field<bool>(ball, "light") && Field<int>(ball, "opacity") == 60, "restore appearance");
            }

            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex);
            return 1;
        }
    }
}
