using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// Monitör parlaklığını DDC/CI üzerinden saate göre ayarlayan tepsi uygulaması.
public static class L
{
    public static bool English;
    public static string T(string turkish, string english) { return English ? english : turkish; }
    public static string AppName { get { return T("Otomatik Parlaklık", "Auto Monitor Brightness"); } }
}

public class MonitorInfo
{
    public string Id;
    public string Name;
    public int X;
}

public static class Ddc
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct PHYSICAL_MONITOR
    {
        public IntPtr Handle;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct MONITORINFOEX
    {
        public int Size; public RECT Monitor; public RECT Work; public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DISPLAY_DEVICE
    {
        public int Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public uint State;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Key;
    }
    delegate bool EnumProc(IntPtr monitor, IntPtr dc, ref RECT rect, IntPtr data);

    [DllImport("user32.dll")]
    static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, EnumProc proc, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetMonitorInfo(IntPtr monitor, ref MONITORINFOEX info);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplayDevices(string device, uint index, ref DISPLAY_DEVICE info, uint flags);
    [DllImport("dxva2.dll")]
    static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr monitor, out uint count);
    [DllImport("dxva2.dll", CharSet = CharSet.Unicode)]
    static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr monitor, uint count, [Out] PHYSICAL_MONITOR[] list);
    [DllImport("dxva2.dll")]
    static extern bool DestroyPhysicalMonitors(uint count, PHYSICAL_MONITOR[] list);
    [DllImport("dxva2.dll")]
    static extern bool GetMonitorBrightness(IntPtr handle, out uint min, out uint current, out uint max);
    [DllImport("dxva2.dll")]
    static extern bool SetMonitorBrightness(IntPtr handle, uint value);

    delegate void Visitor(MonitorInfo info, IntPtr handle);

    static void Visit(Visitor visitor)
    {
        EnumProc proc = delegate(IntPtr hm, IntPtr dc, ref RECT r, IntPtr data)
        {
            MONITORINFOEX mi = new MONITORINFOEX();
            mi.Size = Marshal.SizeOf(typeof(MONITORINFOEX));
            if (!GetMonitorInfo(hm, ref mi)) return true;
            DISPLAY_DEVICE dd = new DISPLAY_DEVICE();
            dd.Size = Marshal.SizeOf(typeof(DISPLAY_DEVICE));
            string id = EnumDisplayDevices(mi.Device, 0, ref dd, 1) ? dd.Id : mi.Device;

            uint n;
            if (!GetNumberOfPhysicalMonitorsFromHMONITOR(hm, out n) || n == 0) return true;
            PHYSICAL_MONITOR[] list = new PHYSICAL_MONITOR[n];
            if (!GetPhysicalMonitorsFromHMONITOR(hm, n, list)) return true;
            try
            {
                MonitorInfo info = new MonitorInfo();
                info.Id = id; info.Name = list[0].Description; info.X = r.Left;
                visitor(info, list[0].Handle);
            }
            finally { DestroyPhysicalMonitors(n, list); }
            return true;
        };
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, proc, IntPtr.Zero);
    }

    public static List<MonitorInfo> List()
    {
        List<MonitorInfo> result = new List<MonitorInfo>();
        Visit(delegate(MonitorInfo m, IntPtr h) { result.Add(m); });
        Dictionary<string, string> names = FriendlyNames();
        foreach (MonitorInfo m in result)
            foreach (KeyValuePair<string, string> kv in names)
                if (m.Id.ToUpperInvariant().Contains(kv.Key)) m.Name = kv.Value;
        result.Sort(delegate(MonitorInfo a, MonitorInfo b) { return a.X.CompareTo(b.X); });
        return result;
    }

    // Verilen parlaklıkları uygular; başarıyla ayarlanan monitörlerin kimliklerini döndürür.
    public static List<string> Set(Dictionary<string, int> wanted)
    {
        List<string> done = new List<string>();
        Visit(delegate(MonitorInfo m, IntPtr h)
        {
            int percent;
            uint min, cur, max;
            if (!wanted.TryGetValue(m.Id, out percent)) return;
            if (!GetMonitorBrightness(h, out min, out cur, out max)) return;
            uint value = min + (uint)Math.Round((max - min) * percent / 100.0);
            if (value != cur && !SetMonitorBrightness(h, value)) return;
            done.Add(m.Id);
        });
        return done;
    }

    static Dictionary<string, string> FriendlyNames()
    {
        Dictionary<string, string> names = new Dictionary<string, string>();
        try
        {
            using (ManagementObjectSearcher s = new ManagementObjectSearcher("root\\wmi", "SELECT * FROM WmiMonitorID"))
                foreach (ManagementObject o in s.Get())
                {
                    ushort[] chars = o["UserFriendlyName"] as ushort[];
                    if (chars == null) continue;
                    StringBuilder sb = new StringBuilder();
                    foreach (ushort c in chars) if (c != 0) sb.Append((char)c);
                    string key = ((string)o["InstanceName"]).ToUpperInvariant();
                    int cut = key.LastIndexOf('_');
                    if (cut > 0) key = key.Substring(0, cut);
                    if (sb.Length > 0) names[key.Replace('\\', '#')] = sb.ToString();
                }
        }
        catch (Exception) { } // Ad bulunamazsa sürücünün verdiği ad kullanılır.
        return names;
    }
}

public class Settings
{
    public const int DefaultDim = 30, DefaultBright = 80;
    public TimeSpan BrightAt = new TimeSpan(10, 0, 0);
    public TimeSpan EveningAt = new TimeSpan(17, 30, 0);
    public bool Evening = false;
    public bool Auto = true;
    // İlk açılışta Windows'un görüntü diline uyar.
    public bool English = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName != "tr";
    public Dictionary<string, int> Dim = new Dictionary<string, int>();
    public Dictionary<string, int> Bright = new Dictionary<string, int>();
    public Dictionary<string, string> Applied = new Dictionary<string, string>();

    public static string FilePath
    {
        get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "AutoMonitorBrightness.ini"); }
    }

    public int Level(string id, bool dim)
    {
        int v;
        if ((dim ? Dim : Bright).TryGetValue(id, out v)) return Math.Max(0, Math.Min(100, v));
        return dim ? DefaultDim : DefaultBright;
    }

    public static Settings Load()
    {
        Settings s = new Settings();
        if (!File.Exists(FilePath)) return s;
        foreach (string line in File.ReadAllLines(FilePath))
        {
            string[] p = line.Split('\t');
            TimeSpan t; int n;
            if (p.Length == 2 && p[0] == "BrightAt" && TimeSpan.TryParse(p[1], CultureInfo.InvariantCulture, out t)) s.BrightAt = t;
            else if (p.Length == 2 && p[0] == "EveningAt" && TimeSpan.TryParse(p[1], CultureInfo.InvariantCulture, out t)) s.EveningAt = t;
            else if (p.Length == 2 && p[0] == "Evening") s.Evening = p[1] == "1";
            else if (p.Length == 2 && p[0] == "Auto") s.Auto = p[1] == "1";
            else if (p.Length == 2 && p[0] == "Language") s.English = p[1] == "en";
            else if (p.Length == 3 && p[0] == "Dim" && int.TryParse(p[2], out n)) s.Dim[p[1]] = n;
            else if (p.Length == 3 && p[0] == "Bright" && int.TryParse(p[2], out n)) s.Bright[p[1]] = n;
            else if (p.Length == 3 && p[0] == "Applied") s.Applied[p[1]] = p[2];
        }
        return s;
    }

    public void Save()
    {
        List<string> l = new List<string>();
        l.Add("BrightAt\t" + BrightAt.ToString("c", CultureInfo.InvariantCulture));
        l.Add("EveningAt\t" + EveningAt.ToString("c", CultureInfo.InvariantCulture));
        l.Add("Evening\t" + (Evening ? "1" : "0"));
        l.Add("Auto\t" + (Auto ? "1" : "0"));
        l.Add("Language\t" + (English ? "en" : "tr"));
        foreach (KeyValuePair<string, int> k in Dim) l.Add("Dim\t" + k.Key + "\t" + k.Value);
        foreach (KeyValuePair<string, int> k in Bright) l.Add("Bright\t" + k.Key + "\t" + k.Value);
        foreach (KeyValuePair<string, string> k in Applied) l.Add("Applied\t" + k.Key + "\t" + k.Value);
        File.WriteAllLines(FilePath, l.ToArray());
    }

    // Günün dilimi: "sabah" ve "aksam" karanlık, "gunduz" aydınlık.
    public string Slot(DateTime now)
    {
        if (now.TimeOfDay < BrightAt) return "sabah";
        if (Evening && now.TimeOfDay >= EveningAt) return "aksam";
        return "gunduz";
    }
}

public class SettingsForm : Form
{
    class Row { public string Id; public TrackBar Dim, Bright; }

    readonly Settings settings;
    readonly List<Row> rows = new List<Row>();
    readonly DateTimePicker brightAt, eveningAt;
    readonly CheckBox evening, autostart;
    readonly ComboBox language;
    readonly System.Windows.Forms.Timer preview = new System.Windows.Forms.Timer();
    string previewId; int previewValue;

    public SettingsForm(Settings s, List<MonitorInfo> monitors)
    {
        settings = s;
        Text = L.AppName;
        Font = new Font("Segoe UI", 9.5f);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;

        int y = 16;
        AddLabel(L.T("Dil", "Language"), 16, y + 3, 240);
        language = new ComboBox();
        language.DropDownStyle = ComboBoxStyle.DropDownList;
        language.Items.Add("Türkçe");
        language.Items.Add("English");
        language.SelectedIndex = s.English ? 1 : 0;
        language.SetBounds(270, y, 110, 26);
        Controls.Add(language);
        y += 36;
        AddLabel(L.T("Aydınlık seviyeye geçiş saati", "Switch to bright level at"), 16, y + 3, 240);
        brightAt = AddTime(s.BrightAt, 270, y);
        y += 36;
        evening = new CheckBox();
        evening.Text = L.T("Akşam tekrar karart", "Dim again in the evening at");
        evening.Checked = s.Evening;
        evening.SetBounds(18, y, 240, 26);
        Controls.Add(evening);
        eveningAt = AddTime(s.EveningAt, 270, y);
        eveningAt.Enabled = s.Evening;
        evening.CheckedChanged += delegate { eveningAt.Enabled = evening.Checked; };
        y += 44;

        if (monitors.Count == 0)
        {
            AddLabel(L.T("Parlaklığı ayarlanabilen monitör bulunamadı.", "No monitor with adjustable brightness was found."), 16, y, 420);
            y += 36;
        }
        foreach (MonitorInfo m in monitors)
        {
            GroupBox g = new GroupBox();
            g.Text = m.Name;
            g.SetBounds(16, y, 428, 122);
            Controls.Add(g);
            Row row = new Row();
            row.Id = m.Id;
            row.Dim = AddSlider(g, L.T("Karanlık", "Dim"), s.Level(m.Id, true), 26, m.Id);
            row.Bright = AddSlider(g, L.T("Aydınlık", "Bright"), s.Level(m.Id, false), 72, m.Id);
            rows.Add(row);
            y += 134;
        }

        autostart = new CheckBox();
        autostart.Text = L.T("Windows açılınca otomatik başlat", "Start automatically with Windows");
        autostart.Checked = Startup.Enabled;
        autostart.SetBounds(18, y, 420, 26);
        Controls.Add(autostart);
        y += 40;

        Button save = new Button();
        save.Text = L.T("Kaydet", "Save");
        save.SetBounds(234, y, 100, 32);
        save.Click += delegate { Save(); };
        Button cancel = new Button();
        cancel.Text = L.T("Vazgeç", "Cancel");
        cancel.SetBounds(344, y, 100, 32);
        cancel.DialogResult = DialogResult.Cancel;
        Controls.Add(save);
        Controls.Add(cancel);
        AcceptButton = save;
        CancelButton = cancel;
        ClientSize = new Size(460, y + 48);

        preview.Interval = 200;
        preview.Tick += delegate
        {
            preview.Stop();
            Dictionary<string, int> one = new Dictionary<string, int>();
            one[previewId] = previewValue;
            Ddc.Set(one);
        };
        FormClosed += delegate { preview.Dispose(); };
    }

    void AddLabel(string text, int x, int y, int width)
    {
        Label l = new Label();
        l.Text = text;
        l.SetBounds(x, y, width, 24);
        Controls.Add(l);
    }

    DateTimePicker AddTime(TimeSpan value, int x, int y)
    {
        DateTimePicker p = new DateTimePicker();
        p.Format = DateTimePickerFormat.Custom;
        p.CustomFormat = "HH:mm";
        p.ShowUpDown = true;
        p.Value = DateTime.Today + value;
        p.SetBounds(x, y, 80, 26);
        Controls.Add(p);
        return p;
    }

    TrackBar AddSlider(GroupBox g, string text, int value, int y, string id)
    {
        Label name = new Label();
        name.Text = text;
        name.SetBounds(12, y + 4, 76, 24);
        TrackBar bar = new TrackBar();
        bar.Minimum = 0; bar.Maximum = 100; bar.TickFrequency = 10;
        bar.SmallChange = 1; bar.LargeChange = 5;
        bar.Value = value;
        bar.SetBounds(88, y, 276, 42);
        Label number = new Label();
        number.Text = Percent(value);
        number.SetBounds(370, y + 4, 50, 24);
        bar.ValueChanged += delegate
        {
            number.Text = Percent(bar.Value);
            previewId = id; previewValue = bar.Value;
            preview.Stop(); preview.Start(); // Sürükleme durunca monitörde göster.
        };
        g.Controls.Add(name); g.Controls.Add(bar); g.Controls.Add(number);
        return bar;
    }

    static string Percent(int value) { return L.T("%" + value, value + "%"); }

    void Save()
    {
        TimeSpan b = new TimeSpan(brightAt.Value.Hour, brightAt.Value.Minute, 0);
        TimeSpan e = new TimeSpan(eveningAt.Value.Hour, eveningAt.Value.Minute, 0);
        if (evening.Checked && e <= b)
        {
            MessageBox.Show(this, L.T("Akşam saati, aydınlık saatinden sonra olmalı.",
                "The evening time must be later than the bright time."), Text);
            return;
        }
        settings.English = language.SelectedIndex == 1;
        settings.BrightAt = b;
        settings.EveningAt = e;
        settings.Evening = evening.Checked;
        foreach (Row r in rows)
        {
            settings.Dim[r.Id] = r.Dim.Value;
            settings.Bright[r.Id] = r.Bright.Value;
        }
        Startup.Enabled = autostart.Checked;
        DialogResult = DialogResult.OK;
        Close();
    }
}

public static class Startup
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName = "AutoMonitorBrightness";
    const string OldValueName = "OtomatikParlaklik";
    static string Command { get { return "\"" + Application.ExecutablePath + "\" --sessiz"; } }

    public static bool Enabled
    {
        get
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                return k != null && k.GetValue(ValueName) != null;
        }
        set
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                if (value) k.SetValue(ValueName, Command);
                else k.DeleteValue(ValueName, false);
        }
    }

    // Exe taşındıysa kayıtlı yolu günceller, uygulamanın eski adıyla kalan kaydı yenisine çevirir.
    public static void Refresh()
    {
        bool old;
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            old = k.GetValue(OldValueName) != null;
            if (old) k.DeleteValue(OldValueName, false);
        }
        if (old || Enabled) Enabled = true;
    }
}

public class TrayApp : ApplicationContext
{
    readonly Settings settings = Settings.Load();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly EventWaitHandle showSignal;
    ToolStripMenuItem autoItem;
    SettingsForm form;

    public TrayApp(EventWaitHandle signal, bool showSettings)
    {
        showSignal = signal;
        L.English = settings.English;
        tray.Icon = SunIcon();
        tray.Text = L.AppName;
        tray.ContextMenuStrip = BuildMenu();
        tray.DoubleClick += delegate { ShowSettings(); };
        tray.Visible = true;

        Startup.Refresh();
        Check();
        int ticks = 0;
        timer.Interval = 1000;
        timer.Tick += delegate
        {
            if (showSignal.WaitOne(0)) ShowSettings();
            if (++ticks % 15 == 0) Check();
        };
        timer.Start();

        if (showSettings)
        {
            System.Windows.Forms.Timer once = new System.Windows.Forms.Timer();
            once.Interval = 100;
            once.Tick += delegate { once.Dispose(); ShowSettings(); };
            once.Start();
        }
    }

    ContextMenuStrip BuildMenu()
    {
        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Items.Add(L.T("Şimdi karart", "Dim now"), null, delegate { Force(true); });
        menu.Items.Add(L.T("Şimdi aydınlat", "Brighten now"), null, delegate { Force(false); });
        menu.Items.Add(new ToolStripSeparator());
        autoItem = new ToolStripMenuItem(L.T("Saate göre otomatik ayarla", "Adjust automatically by time"));
        autoItem.Checked = settings.Auto;
        autoItem.Click += delegate
        {
            settings.Auto = !settings.Auto;
            autoItem.Checked = settings.Auto;
            settings.Applied.Clear();
            TrySave();
            Check();
        };
        menu.Items.Add(autoItem);
        menu.Items.Add(L.T("Ayarlar...", "Settings..."), null, delegate { ShowSettings(); });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.T("Çıkış", "Exit"), null, delegate { tray.Visible = false; ExitThread(); });
        return menu;
    }

    // Her dilimde her monitöre bir kez uygular; böylece elle yapılan değişiklik ezilmez.
    // Yanıt vermeyen (uykudaki) monitör işaretlenmez, sonraki kontrolde yeniden denenir.
    void Check()
    {
        if (!settings.Auto || form != null) return;
        DateTime now = DateTime.Now;
        string slot = settings.Slot(now);
        string key = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " " + slot;
        Dictionary<string, int> wanted = new Dictionary<string, int>();
        foreach (MonitorInfo m in CachedMonitors())
        {
            string last;
            if (settings.Applied.TryGetValue(m.Id, out last) && last == key) continue;
            wanted[m.Id] = settings.Level(m.Id, slot != "gunduz");
        }
        if (wanted.Count == 0) return;
        List<string> done = Ddc.Set(wanted);
        foreach (string id in done) settings.Applied[id] = key;
        if (done.Count > 0) TrySave();
    }

    List<MonitorInfo> monitors;
    int monitorAge;
    List<MonitorInfo> CachedMonitors()
    {
        // Yeni takılan monitörü görmek için listeyi yaklaşık dakikada bir yenile.
        if (monitors == null || monitors.Count == 0 || ++monitorAge >= 4)
        {
            monitors = Ddc.List();
            monitorAge = 0;
        }
        return monitors;
    }

    void Force(bool dim)
    {
        Dictionary<string, int> wanted = new Dictionary<string, int>();
        foreach (MonitorInfo m in Ddc.List()) wanted[m.Id] = settings.Level(m.Id, dim);
        if (Ddc.Set(wanted).Count < wanted.Count || wanted.Count == 0)
            tray.ShowBalloonTip(4000, L.AppName,
                L.T("Bazı monitörler yanıt vermedi.", "Some monitors did not respond."), ToolTipIcon.Warning);
    }

    void ShowSettings()
    {
        if (form != null) { form.Activate(); return; }
        form = new SettingsForm(settings, Ddc.List());
        form.Icon = tray.Icon;
        form.ShowDialog();
        form.Dispose();
        form = null;
        if (L.English != settings.English)
        {
            L.English = settings.English;
            ContextMenuStrip old = tray.ContextMenuStrip;
            tray.ContextMenuStrip = BuildMenu();
            tray.Text = L.AppName;
            old.Dispose();
        }
        // Önizlemeden sonra o saatin seviyesine dön.
        settings.Applied.Clear();
        TrySave();
        Check();
    }

    void TrySave()
    {
        try { settings.Save(); }
        catch (Exception e)
        {
            tray.ShowBalloonTip(5000, L.T("Ayarlar kaydedilemedi", "Settings could not be saved"), e.Message, ToolTipIcon.Error);
        }
    }

    static Icon SunIcon()
    {
        using (Bitmap b = new Bitmap(32, 32))
        using (Graphics g = Graphics.FromImage(b))
        using (Pen pen = new Pen(Color.Orange, 3))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.FillEllipse(Brushes.Gold, 9, 9, 14, 14);
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4;
                g.DrawLine(pen, (float)(16 + 10 * Math.Cos(a)), (float)(16 + 10 * Math.Sin(a)),
                                (float)(16 + 15 * Math.Cos(a)), (float)(16 + 15 * Math.Sin(a)));
            }
            return Icon.FromHandle(b.GetHicon());
        }
    }
}

public static class Program
{
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    public static void Main(string[] args)
    {
        bool first;
        using (EventWaitHandle signal = new EventWaitHandle(false, EventResetMode.AutoReset, "AutoMonitorBrightness.Show", out first))
        {
            if (!first) { signal.Set(); return; } // Zaten çalışıyor: ayarlarını açtır.
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool quiet = Array.IndexOf(args, "--sessiz") >= 0;
            Application.Run(new TrayApp(signal, !quiet));
        }
    }
}
