using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

// Session-only Windows taskbar presentation for Engarde forms. All application
// input still goes through the desktop tool and its normal window selection.
sealed class EngardeWindowMode : Form
{
    const string Marker = "EngardeWindowMode.AddedTaskbarStyle.1";
    const int ExtendedStyle = -20, AppWindow = 0x40000, ToolWindow = 0x80;
    static readonly IntPtr Added = new IntPtr(1);
    readonly Process target;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly Label status = new Label();
    int changes;

    delegate bool Visit(IntPtr window, IntPtr unused);
    [DllImport("user32")] static extern bool EnumWindows(Visit visit, IntPtr unused);
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(IntPtr w, out uint pid);
    [DllImport("user32")] static extern IntPtr GetWindow(IntPtr w, uint relation);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr w);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr w, StringBuilder name, int size);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern int GetWindowTextLength(IntPtr w);
    [DllImport("user32", EntryPoint="GetWindowLongW")] static extern int GetStyle(IntPtr w, int index);
    [DllImport("user32", EntryPoint="SetWindowLongW")] static extern int SetStyle(IntPtr w, int index, int style);
    [DllImport("user32")] static extern bool SetWindowPos(IntPtr w, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern bool SetProp(IntPtr w, string key, IntPtr value);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern IntPtr GetProp(IntPtr w, string key);
    [DllImport("user32", CharSet=CharSet.Unicode)] static extern IntPtr RemoveProp(IntPtr w, string key);

    EngardeWindowMode(Process process)
    {
        target = process;
        Text = "Engarde 窗口兼容模式";
        ClientSize = new Size(385,112);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        status.SetBounds(16,13,353,48);
        var stop = new Button { Text = "停止并还原", Width = 110 };
        stop.Location = new Point(259,72);
        stop.Click += delegate { Close(); };
        Controls.Add(status);
        Controls.Add(stop);
        timer.Interval = 500;
        timer.Tick += delegate { RefreshForms(); };
        WindowState = FormWindowState.Minimized;
        Shown += delegate { timer.Start(); RefreshForms(); };
        FormClosed += delegate {
            timer.Stop();
            if (!target.HasExited) Scan(true);
            timer.Dispose();
        };
    }

    void RefreshForms()
    {
        if (target.HasExited) { Close(); return; }
        int failures = Scan(false);
        status.Text = String.Format("兼容模式已开启，本次已调整 {0} 个窗口。\n{1}",
            changes, failures == 0 ? "可最小化此面板，继续使用 Engarde。" : "部分窗口暂时无法调整。");
    }

    static bool IsCompetitionForm(IntPtr w, int style)
    {
        if (!IsWindowVisible(w) || (style & ToolWindow) != 0 ||
            GetWindow(w,4) == IntPtr.Zero || GetWindowTextLength(w) == 0) return false;
        var cls = new StringBuilder(256);
        GetClassName(w,cls,cls.Capacity);
        string name = cls.ToString();
        return name == "#32770" || (name.StartsWith("T",StringComparison.Ordinal) &&
            name != "TApplication" && name != "TPUtilWindow");
    }

    int Scan(bool restore)
    {
        int failures = 0;
        EnumWindows(delegate(IntPtr w, IntPtr unused) {
            uint pid;
            GetWindowThreadProcessId(w,out pid);
            if (pid != (uint)target.Id) return true;
            int style = GetStyle(w,ExtendedStyle);
            bool marked = GetProp(w,Marker) == Added;
            if (restore) {
                if (!marked) return true;
                SetStyle(w,ExtendedStyle,style & ~AppWindow);
                RemoveProp(w,Marker);
            } else {
                if ((style & AppWindow) != 0 || !IsCompetitionForm(w,style)) return true;
                if (!marked && !SetProp(w,Marker,Added)) { failures++; return true; }
                SetStyle(w,ExtendedStyle,style | AppWindow);
                if ((GetStyle(w,ExtendedStyle) & AppWindow) == 0) {
                    RemoveProp(w,Marker);
                    failures++;
                    return true;
                }
                changes++;
            }
            // Recalculate the frame without changing focus, z-order, size or position.
            SetWindowPos(w,IntPtr.Zero,0,0,0,0,0x4037);
            return true;
        },IntPtr.Zero);
        return failures;
    }

    internal static Process GetOrStartEngarde(string programPath)
    {
        Process running = null;
        try {
            int session;
            using (var current = Process.GetCurrentProcess()) session = current.SessionId;
            string programName = Path.GetFileNameWithoutExtension(programPath);
            foreach (var process in Process.GetProcessesByName(programName)) {
                try {
                    if (process.HasExited || process.SessionId != session ||
                        !String.Equals(process.MainModule.FileName, programPath, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (running != null)
                        throw new InvalidOperationException("检测到多个 Engarde 实例，请只保留一个后再启动。");
                    running = process;
                } catch (System.ComponentModel.Win32Exception) {
                    if (!process.HasExited) throw;
                } finally {
                    if (running != process) process.Dispose();
                }
            }
            if (running != null && !running.HasExited) {
                var result = running;
                running = null;
                return result;
            }
            if (!File.Exists(programPath))
                throw new FileNotFoundException("找不到 Engarde，请检查安装路径。", programPath);
            return Process.Start(new ProcessStartInfo {
                FileName = programPath,
                WorkingDirectory = Path.GetDirectoryName(programPath),
                UseShellExecute = false
            });
        } finally {
            if (running != null) running.Dispose();
        }
    }

    internal static bool IsInstalledProgram(string path)
    {
        return !String.IsNullOrWhiteSpace(path) && Path.IsPathRooted(path) &&
            String.Equals(Path.GetFileName(path), "Engarde.exe", StringComparison.OrdinalIgnoreCase) &&
            File.Exists(path);
    }

    static string SelectInstallation(bool chooseAgain)
    {
        string config = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "EngardeMeet", "engarde-path.txt");
        string previous = File.Exists(config) ? File.ReadAllText(config) : null;
        if (!chooseAgain && IsInstalledProgram(previous)) return previous;

        using (var dialog = new OpenFileDialog {
            Title = "选择已安装的 Engarde.exe",
            Filter = "Engarde 程序 (Engarde.exe)|Engarde.exe",
            FileName = "Engarde.exe",
            CheckFileExists = true,
            Multiselect = false
        }) {
            if (IsInstalledProgram(previous)) dialog.InitialDirectory = Path.GetDirectoryName(previous);
            if (dialog.ShowDialog() != DialogResult.OK) return null;
            string chosen = dialog.FileName;
            if (!IsInstalledProgram(chosen))
                throw new InvalidOperationException("请选择已安装的 Engarde.exe。");
            Directory.CreateDirectory(Path.GetDirectoryName(config));
            File.WriteAllText(config, chosen);
            return chosen;
        }
    }

    [STAThread] static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        bool first;
        using (var one = new Mutex(true,@"Local\EngardeWindowMode.1",out first)) {
            if (!first) return;
            try {
                string programPath = SelectInstallation(Array.IndexOf(args, "--choose") >= 0);
                if (programPath == null) return;
                using (Process p = GetOrStartEngarde(programPath))
                using (var panel = new EngardeWindowMode(p)) Application.Run(panel);
            } catch (Exception error) { MessageBox.Show(error.Message,"Engarde 窗口兼容模式"); }
        }
    }
}
