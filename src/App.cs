using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Reflection;
[assembly: AssemblyTitle("DualSense Battery")]
[assembly: AssemblyProduct("DualSense Battery")]
[assembly: AssemblyVersion("1.4.0.0")]
[assembly: AssemblyDescription("Индикатор заряда DualSense для USB и Bluetooth")]

partial class BatteryWindow : Form
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run", Product = "DualSenseBattery";
    readonly NotifyIcon tray = new NotifyIcon();
    bool overflow;
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly ToolStripMenuItem launchItem = new ToolStripMenuItem("Запуск с Windows");
    readonly ToolStripMenuItem pinItem = new ToolStripMenuItem("Показывать возле часов");
    readonly ToolStripMenuItem hideItem = new ToolStripMenuItem("Запускать свёрнутой");
    readonly ToolStripMenuItem settingsItem = new ToolStripMenuItem("Параметры панели задач…");
    readonly ToolStripMenuItem padItem = new ToolStripMenuItem("Значок геймпада вместо цифр");
    const string Settings = @"HKEY_CURRENT_USER\Software\DualSenseBattery";
    bool light;
    int iconSize;
    readonly System.Windows.Forms.Timer clock = new System.Windows.Forms.Timer();
    readonly EventWaitHandle reopen;
    readonly float zoom;
    Reading reading = new Reading("", "Поиск геймпада…");
    Icon badge;
    int hover, pressed, ticks;
    bool startup, exiting, busy;
    bool pin, minimize, placing, placementFailed;
    int placementAttempt, generation, delay;
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
    static readonly int TaskbarCreated = RegisterWindowMessage("TaskbarCreated");
    volatile bool stopped;
    DateTime pending;
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr wp, IntPtr lp);
    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.ClassStyle |= 0x20000;
            return p;
        }
    }
    public BatteryWindow(EventWaitHandle signal)
    {
        reopen = signal;
        AppTheme.Init(Settings);
        AppTheme.Style(menu);
        AppTheme.Changed += OnAppearance;
        Text = "DualSense Battery";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        DoubleBuffered = true;
        using (var g = Graphics.FromHwnd(IntPtr.Zero))
            zoom = g.DpiX / 96f;
        ClientSize = new Size((int)Math.Round(Art.W * zoom), (int)Math.Round(Art.H * zoom));
        using (var path = Art.Box(0, 0, Width, Height, 15 * zoom))
            Region = new Region(path);
        menu.Items.Add("Показать заряд", null, delegate
        {
            Reveal();
        });
        menu.Items.Add(padItem);
        padItem.CheckOnClick = true;
        try
        {
            padItem.Checked = Convert.ToInt32(Registry.GetValue(Settings, "ShowGamepad", 0)) == 1;
        }
        catch { }
        padItem.CheckedChanged += delegate
        {
            try
            {
                Registry.SetValue(Settings, "ShowGamepad", padItem.Checked ? 1 : 0, RegistryValueKind.DWord);
            }
            catch { }
            Display(reading);
        };
        menu.Items.Add(AppTheme.MenuItem());
        InitUpdates();
        menu.Items.Add(pinItem);
        menu.Items.Add(hideItem);
        menu.Items.Add(launchItem);
        menu.Items.Add(settingsItem);
        settingsItem.Visible = false;
        settingsItem.Click += delegate
        {
            TaskbarSettings();
        };
        pin = pinItem.Checked = Option("NearClock");
        minimize = hideItem.Checked = Option("StartMinimized");
        pinItem.Click += delegate
        {
            TogglePin();
        };
        hideItem.Click += delegate
        {
            ToggleMinimize();
        };
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Выйти", null, delegate
        {
            Quit();
        });
        launchItem.Click += delegate
        {
            ToggleStartup();
        };
        startup = launchItem.Checked = GetStartup();
        tray.ContextMenuStrip = menu;
        tray.MouseClick += delegate (object sender, MouseEventArgs e)
        {
            if (updates != null) { updates.Activate(); return; }
            if (e.Button == MouseButtons.Left)
            {
                if (Visible)
                    Hide();
                else
                    Reveal();
            }
        };
        IntPtr handle = Handle;
        SelectTray();
        SchedulePlacement();
        clock.Interval = 500;
        int themeTicks = 0;
        clock.Tick += delegate
        {
            UpdateTick();
            if (++themeTicks >= 4)
            {
                themeTicks = 0;
                if (AppTheme.Mode == 0)
                    AppTheme.Refresh();
            }
            if (updates == null && reopen.WaitOne(0))
                Reveal();
            if (!placing && delay > 0 && --delay == 0)
                PlaceIcon();
            if (++ticks >= 6)
            {
                ticks = 0;
                if (IsLight() != light || iconSize != SystemInformation.SmallIconSize.Width)
                    Display(reading);
                RefreshBattery();
            }
            if (busy && (DateTime.UtcNow - pending).TotalSeconds > 8 && reading.Percent >= 0)
                Display(new Reading("", "Нет ответа от геймпада"));
        };
        clock.Start();
        RefreshBattery();
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == TaskbarCreated && !stopped && clock != null)
        {
            if (overflow)
                Display(reading);
            SchedulePlacement();
        }
        if (m.Msg == Overflow.Callback && overflow && !stopped)
        {
            if (updates != null) { updates.Activate(); return; }
            if (m.LParam.ToInt32() == 0x202)
            {
                if (Visible)
                    Hide();
                else
                    Reveal();
            }
            if (m.LParam.ToInt32() == 0x205)
            {
                menu.Show(Cursor.Position);
            }
        }
    }
    static bool Option(string key)
    {
        try
        {
            return Convert.ToInt32(Registry.GetValue(Settings, key, 1) ?? 1) != 0;
        }
        catch { return true; }
    }
    bool StoreOption(string key, bool value)
    {
        try
        {
            Registry.SetValue(Settings, key, value ? 1 : 0, RegistryValueKind.DWord);
            return true;
        }
        catch (Exception e) { MessageBox.Show(this, e.Message, "Не удалось сохранить настройку", MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
    }
    void TogglePin()
    {
        if (!StoreOption("NearClock", !pin))
            return;
        pinItem.Checked = pin = !pin;
        SelectTray();
        SchedulePlacement();
        Invalidate();
    }
    void SelectTray()
    {
        bool next = !pin && !PinTray.ModernSystem;
        if (overflow && !next)
            Overflow.Remove(Handle);
        overflow = next;
        if (overflow)
        {
            tray.Visible = false;
            tray.Icon = null;
        }
        Display(reading);
    }
    void ToggleMinimize()
    {
        if (!StoreOption("StartMinimized", !minimize))
            return;
        hideItem.Checked = minimize = !minimize;
        if (startup)
            WriteStartup(true);
        Invalidate();
    }
    void SchedulePlacement()
    {
        generation++;
        placementAttempt = 0;
        delay = 1;
        placementFailed = settingsItem.Visible = false;
        Invalidate();
    }
    void PlaceIcon()
    {
        bool target = pin;
        int serial = generation, attempt = ++placementAttempt;
        placing = true;
        var thread = new Thread(new ThreadStart(delegate
        {
            bool ok = PinTray.Apply(target, attempt);
            if (stopped)
                return;
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    placing = false;
                    if (stopped || serial != generation)
                        return;
                    if (!ok && attempt < 6)
                    {
                        delay = attempt;
                        return;
                    }
                    placementFailed = settingsItem.Visible = !ok;
                    Invalidate();
                });
            }
            catch (InvalidOperationException) { }
        }));
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
    }
    void TaskbarSettings()
    {
        try
        {
            System.Diagnostics.Process.Start("ms-settings:taskbar");
        }
        catch { MessageBox.Show(this, "Откройте «Параметры» → «Персонализация» → «Панель задач».", "Значок DualSense"); }
    }
    bool GetStartup()
    {
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(Key))
                return k != null && k.GetValue(Product) != null;
        }
        catch { return false; }
    }
    void ToggleStartup()
    {
        WriteStartup(!startup);
    }
    void WriteStartup(bool enable)
    {
        try
        {
            using (var k = Registry.CurrentUser.CreateSubKey(Key))
            {
                if (!enable)
                    k.DeleteValue(Product, false);
                else
                    k.SetValue(Product, "\"" + Application.ExecutablePath + "\"" + (minimize ? " --tray" : " --show"));
            }
        }
        catch (Exception e) { MessageBox.Show(this, e.Message, "Автозапуск", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        startup = launchItem.Checked = GetStartup();
        Invalidate();
    }
    void RefreshBattery()
    {
        if (busy || stopped)
            return;
        busy = true;
        pending = DateTime.UtcNow;
        ThreadPool.QueueUserWorkItem(delegate
        {
            Reading result;
            try
            {
                result = Pad.Poll();
            }
            catch { result = new Reading("", "Ошибка чтения"); }
            if (stopped)
                return;
            try
            {
                BeginInvoke((MethodInvoker)delegate
                {
                    busy = false;
                    if (!stopped && result.Summary != reading.Summary)
                        Display(result);
                });
            }
            catch (InvalidOperationException) { }
        });
    }
    void OnAppearance()
    {
        BackColor = AppTheme.Paper;
        Invalidate();
    }
    static bool IsLight()
    {
        if (SystemInformation.HighContrast)
            return SystemColors.Window.GetBrightness() > .5f;
        try
        {
            return Convert.ToInt32(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0)) == 1;
        }
        catch { return false; }
    }
    void Display(Reading r)
    {
        reading = r;
        tray.Text = r.Summary;
        AccessibleName = r.Summary;
        Icon old = badge;
        light = IsLight();
        iconSize = SystemInformation.SmallIconSize.Width;
        badge = Art.Badge(r, iconSize, light, padItem.Checked);
        if (!overflow || !Overflow.Update(Handle, badge, r.Summary))
        {
            overflow = false;
            tray.Icon = badge;
            tray.Visible = true;
        }
        if (old != null)
            old.Dispose();
        Invalidate();
    }
    public void Reveal()
    {
        if (!Visible)
        {
            var area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(area.Right - Width - 12, area.Bottom - Height - 12);
            Show();
        }
        Activate();
        BringToFront();
        RefreshBattery();
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.ScaleTransform(zoom, zoom);
        Art.Paint(e.Graphics, reading, startup, hover, pin, minimize, placementFailed);
    }
    int Hit(Point pt)
    {
        float x = pt.X / zoom, y = pt.Y / zoom;
        if (x >= 300 && x < 341 && y < 52)
            return 8;
        if (x >= 341 && y < 52)
            return 1;
        if (x < 275 && y > 205 && y < 241)
            return 4;
        if (x < 275 && y >= 241 && y < 277)
            return 5;
        if (x < 275 && y >= 277 && y < 318)
            return 2;
        if (x > 300 && y >= 277 && y < 318)
            return 3;
        if (placementFailed && x >= 275 && y > 205 && y < 241)
            return 6;
        return 0;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        int next = Hit(e.Location);
        if (next != hover)
        {
            hover = next;
            Cursor = hover == 0 ? Cursors.Default : Cursors.Hand;
            Invalidate();
        }
    }
    protected override void OnMouseLeave(EventArgs e)
    {
        hover = 0;
        Cursor = Cursors.Default;
        Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left)
            return;
        pressed = Hit(e.Location);
        if (pressed == 0)
        {
            ReleaseCapture();
            SendMessage(Handle, 0xa1, (IntPtr)2, IntPtr.Zero);
        }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || pressed != Hit(e.Location))
            return;
        int target = pressed;
        pressed = 0;
        if (target == 1)
            Hide();
        if (target == 2)
            ToggleStartup();
        if (target == 3)
            Quit();
        if (target == 4)
            TogglePin();
        if (target == 5)
            ToggleMinimize();
        if (target == 8)
            AppTheme.Show(this, (int)(321 * zoom), (int)(47 * zoom));
        if (target == 6)
            TaskbarSettings();
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys key)
    {
        if (key == Keys.Escape)
        {
            Hide();
            return true;
        }
        if (key == Keys.Apps || key == (Keys.Shift | Keys.F10))
        {
            menu.Show(this, new Point(20, 50));
            return true;
        }
        return base.ProcessCmdKey(ref msg, key);
    }
    bool UpdateBlocked()
    {
        return false;
    }
    void Quit()
    {
        exiting = true;
        Close();
        Application.ExitThread();
    }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!exiting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            return;
        }
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing && !stopped)
        {
            stopped = true;
            AppTheme.Changed -= OnAppearance;
            AppTheme.OpenUpdates = null;
            clock.Dispose();
            if (overflow && IsHandleCreated)
                Overflow.Remove(Handle);
            tray.Visible = false;
            tray.Dispose();
            if (badge != null)
                badge.Dispose();
            menu.Dispose();
        }
        base.Dispose(disposing);
    }
    [STAThread]
    static void Main(string[] args)
    {
        bool first;
        using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\DualSenseBattery.Reveal.v1", out first))
        {
            bool trayOnly = Array.IndexOf(args, "--tray") >= 0;
            bool handoff = args.Length == 3 && trayOnly && args[1] == "--handoff";
            if (first && handoff) return;
            if (!first && !handoff)
            {
                if (!trayOnly)
                    show.Set();
                return;
            }
            bool hidden = trayOnly || (Array.IndexOf(args, "--show") < 0 && Option("StartMinimized"));
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var window = new BatteryWindow(show))
            {
                if (!hidden)
                    window.Reveal();
                if (handoff)
                {
                    if (!Install.Accept(args[2])) return;
                    window.BeginInvoke((MethodInvoker)delegate
                    {
                        if (window.tray.Visible)
                            window.tray.ShowBalloonTip(4000, window.Text, "Установлена версия " + window.feed.Current, ToolTipIcon.Info);
                    });
                }
                Application.Run();
            }
        }
    }
}
