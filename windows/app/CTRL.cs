// CTRL for Windows: the tray app that keeps the CTRL agent running, and its installer.
//
// One source file, compiled twice by ../build.ps1:
//   CTRL.exe        The tray app. Runs the agent (node\node.exe agent\src\index.js, next to it) hidden,
//                   restarts it if it stops, and offers "Pair a phone", "Start when I sign in", "Open log"
//                   and "Quit" in the tray menu. Clicking the tray icon opens the pairing page.
//   CTRL-Setup.exe  The installer: this code built with SETUP defined, plus payload.zip (CTRL.exe, Node.js
//                   and the agent). It installs for the current Windows user, so it needs no admin rights:
//                   unpacks into %LOCALAPPDATA%\Programs\CTRL, adds CTRL to the Start menu, starts it when
//                   the user signs in (HKCU Run key, a checkbox), lists it in Settings > Apps and starts it.
//
// Command line:
//   CTRL.exe                  start CTRL (already running: open the pairing page)
//   CTRL.exe --background     how Windows starts it at sign-in: nothing pops up
//   CTRL.exe --first-run      after setup: the pairing page and a note about the tray icon
//   CTRL.exe --uninstall      remove CTRL (Settings > Apps runs this); add --quiet to skip the questions
//   CTRL-Setup.exe --quiet    install without asking (starts at sign-in)
//
// C# 5 on purpose: build.ps1 uses the C# compiler that comes with .NET Framework 4.x on every Windows 10/11
// PC, so building needs no SDK.

using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyProduct("CTRL")]
[assembly: AssemblyCompany("CTRL")]
#if SETUP
[assembly: AssemblyTitle("CTRL Setup")]
#else
[assembly: AssemblyTitle("CTRL")]
#endif

static class Program
{
    // Development switch: true writes what the tray app does to agent.log and runs the agent with debug
    // output. Setting CTRL_DEBUG=1 in the environment does the same without rebuilding.
    const bool DebugBuild = false;
    public static readonly bool Debug = DebugBuild || Environment.GetEnvironmentVariable("CTRL_DEBUG") == "1";

    public const string AppName = "CTRL";
    public const string SiteUrl = "https://heyjeay.github.io/ctrl-public/";
    public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\CTRL";
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string StartupApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    const string QuitEventName = @"Local\CTRL-Quit";
    const string TrayMutexName = @"Local\CTRL-Tray";

    /// Where setup installs CTRL: per user, so no admin rights are needed.
    public static readonly string InstallDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "CTRL");

    /// The folder this exe runs from. The tray app finds node\ and agent\ here.
    public static readonly string AppDir = Path.GetDirectoryName(Application.ExecutablePath);

    public static string ShortcutPath
    {
        get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "CTRL.lnk"); }
    }

    public static string Version
    {
        get
        {
            var attribute = (AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(
                Assembly.GetExecutingAssembly(), typeof(AssemblyInformationalVersionAttribute));
            return attribute != null ? attribute.InformationalVersion : "0.0.0";
        }
    }

    [STAThread]
    static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool quiet = Has(args, "--quiet");
        try
        {
#if SETUP
            return Setup.Run(quiet);
#else
            if (Has(args, "--uninstall")) return Uninstall(quiet);
            return RunTray(Has(args, "--background") ? Launch.Background
                : Has(args, "--first-run") ? Launch.FirstRun
                : Launch.Normal);
#endif
        }
        catch (Exception ex)
        {
            Log.Write("error: " + ex);
            if (!quiet) MessageBox.Show(ex.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

#if !SETUP
    static int RunTray(Launch launch)
    {
        bool created;
        using (var mutex = new Mutex(true, TrayMutexName, out created))
        {
            if (!created)
            {
                // Already running, e.g. opened again from the Start menu: show the pairing page.
                if (launch != Launch.Background) OpenUrl(PairingUrl());
                return 0;
            }
            try
            {
                using (var app = new TrayApp(launch, QuitEventName)) Application.Run(app);
            }
            finally
            {
                mutex.ReleaseMutex();
            }
            return 0;
        }
    }

    static int Uninstall(bool quiet)
    {
        if (!quiet && MessageBox.Show(
                "Remove CTRL from this PC?\n\nYour phone won't be able to control this PC anymore.",
                "Uninstall CTRL", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2)
            != DialogResult.Yes)
        {
            return 1;
        }

        StopRunningCopies();
        SetStartAtSignIn(false, null);
        Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
        if (File.Exists(ShortcutPath)) File.Delete(ShortcutPath);

        if (!quiet) MessageBox.Show("CTRL was removed from this PC.", AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        DeleteInstallFolderAfterExit();
        return 0;
    }

    /// This exe lives in the install folder and can't delete itself, so a hidden cmd.exe keeps trying for
    /// about half a minute after it exits. Only ever the fixed per-user install folder.
    static void DeleteInstallFolderAfterExit()
    {
        string folder = Quote(InstallDir);
        var psi = new ProcessStartInfo(
            Path.Combine(Environment.SystemDirectory, "cmd.exe"),
            "/d /c for /l %i in (1,1,30) do (ping -n 2 127.0.0.1 >nul & rmdir /s /q " + folder + " 2>nul & if not exist " + folder + " exit)")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetTempPath(),
        };
        using (Process.Start(psi)) { }
    }
#endif

    /// Asks a running CTRL to quit (setup does this before updating), then ends anything still running from
    /// the install folder.
    public static void StopRunningCopies()
    {
        EventWaitHandle quit;
        if (EventWaitHandle.TryOpenExisting(QuitEventName, out quit))
        {
            using (quit) quit.Set();
        }
        for (int i = 0; i < 50 && IsRunning(TrayMutexName); i++) Thread.Sleep(100);

        string folder = InstallDir + Path.DirectorySeparatorChar;
        int self;
        using (var me = Process.GetCurrentProcess()) self = me.Id;
        foreach (var name in new[] { "CTRL", "node", "CtrlHelper" })
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                using (process)
                {
                    try
                    {
                        if (process.Id == self) continue;
                        if (!process.MainModule.FileName.StartsWith(folder, StringComparison.OrdinalIgnoreCase)) continue;
                        process.Kill();
                        process.WaitForExit(5000);
                    }
                    catch (Exception ex) // another user's process, or one that just exited
                    {
                        Log.Verbose("could not stop " + name + ": " + ex.Message);
                    }
                }
            }
        }
    }

    static bool IsRunning(string mutexName)
    {
        Mutex mutex;
        if (!Mutex.TryOpenExisting(mutexName, out mutex)) return false;
        mutex.Dispose();
        return true;
    }

    public static bool StartsAtSignIn()
    {
        using (var run = Registry.CurrentUser.OpenSubKey(RunKey))
        {
            if (run == null || run.GetValue(AppName) == null) return false;
        }
        // Task Manager's Startup apps page can switch it off without removing it (odd first byte = off).
        using (var approved = Registry.CurrentUser.OpenSubKey(StartupApprovedKey))
        {
            var state = approved == null ? null : approved.GetValue(AppName) as byte[];
            return state == null || state.Length == 0 || (state[0] & 1) == 0;
        }
    }

    public static void SetStartAtSignIn(bool on, string exe)
    {
        using (var run = Registry.CurrentUser.CreateSubKey(RunKey))
        {
            if (on) run.SetValue(AppName, Quote(exe) + " --background");
            else run.DeleteValue(AppName, false);
        }
        // Forget an "off" from Task Manager, so the choice made here is the one that counts.
        using (var approved = Registry.CurrentUser.OpenSubKey(StartupApprovedKey, true))
        {
            if (approved != null) approved.DeleteValue(AppName, false);
        }
    }

    /// The agent's port: CTRL_PORT, else agent\config.json, else the default.
    public static int AgentPort()
    {
        int port;
        if (int.TryParse(Environment.GetEnvironmentVariable("CTRL_PORT"), out port) && port > 0 && port < 65536) return port;
        try
        {
            string json = File.ReadAllText(Path.Combine(AppDir, "agent", "config.json"));
            var match = Regex.Match(json, "\"port\"\\s*:\\s*(\\d+)");
            if (match.Success && int.TryParse(match.Groups[1].Value, out port)) return port;
        }
        catch (IOException) { } // no config yet: the agent writes it on its first start
        catch (UnauthorizedAccessException) { }
        return 47800;
    }

    public static string PairingUrl()
    {
        return "http://localhost:" + AgentPort() + "/pair";
    }

    public static void OpenUrl(string url)
    {
        try
        {
            using (Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })) { }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Couldn't open " + url + "\n\n" + ex.Message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    static bool Has(string[] args, string flag)
    {
        foreach (var arg in args)
        {
            if (string.Equals(arg, flag, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    public static string Quote(string text)
    {
        return "\"" + text + "\"";
    }
}

/// agent.log next to CTRL.exe (setup.log for setup): the agent's output and CTRL's own notes, kept small.
static class Log
{
#if SETUP
    public static readonly string FilePath = Path.Combine(Program.InstallDir, "setup.log");
#else
    public static readonly string FilePath = Path.Combine(Program.AppDir, "agent.log");
#endif
    const long MaxBytes = 1024 * 1024;
    static readonly object Gate = new object();
    static int writes;

    /// A note from CTRL itself.
    public static void Write(string message)
    {
        Append(DateTime.Now.ToString("yyyy-MM-dd [HH:mm:ss] ") + "ctrl: " + message);
    }

    /// A note only worth keeping while debugging.
    public static void Verbose(string message)
    {
        if (Program.Debug) Write(message);
    }

    /// A line the agent printed; it starts with its own [HH:mm:ss].
    public static void Agent(string line)
    {
        Append(DateTime.Now.ToString("yyyy-MM-dd ") + line);
    }

    static void Append(string line)
    {
        lock (Gate)
        {
            try
            {
                if (writes++ % 100 == 0) Rotate();
                File.AppendAllText(FilePath, line + Environment.NewLine);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    /// Past 1 MB the log becomes agent.old.log (replacing the previous one), so it never grows without limit.
    static void Rotate()
    {
        var info = new FileInfo(FilePath);
        if (!info.Exists || info.Length < MaxBytes) return;
        string old = Path.ChangeExtension(FilePath, ".old.log");
        File.Delete(old);
        File.Move(FilePath, old);
    }
}

#if SETUP
/// CTRL-Setup.exe: installs CTRL for the current user from the embedded payload.zip.
static class Setup
{
    const string MutexName = @"Local\CTRL-Setup";

    // Replaced on every install. agent\config.json (the pairing with the phone), agent\pins.json (the
    // pinned apps) and the logs stay.
    static readonly string[] ProgramFolders = { "node", @"agent\src", @"agent\native", @"agent\assets", @"agent\node_modules" };

    public static int Run(bool quiet)
    {
        bool created;
        using (var mutex = new Mutex(true, MutexName, out created))
        {
            if (!created) return 1; // already running: double-clicked twice
            try
            {
                if (quiet)
                {
                    Install(true, null);
                    StartCtrl("--background");
                    return 0;
                }
                using (var form = new SetupForm(LoadLogo()))
                {
                    Application.Run(form);
                    return form.Installed ? 0 : 1;
                }
            }
            finally
            {
                mutex.ReleaseMutex();
            }
        }
    }

    /// Unpacks CTRL and registers it with Windows. Runs on a worker thread; progress gets 0 to 100.
    public static void Install(bool startAtSignIn, Action<int> progress)
    {
        if (progress == null) progress = delegate { };
        string dir = Program.InstallDir;
        string exe = Path.Combine(dir, "CTRL.exe");

        Program.StopRunningCopies();
        Directory.CreateDirectory(dir);
        foreach (var folder in ProgramFolders)
        {
            string path = Path.Combine(dir, folder);
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
        Extract(dir, progress);
        Log.Write("installed CTRL " + Program.Version + " in " + dir);

        try
        {
            CreateShortcut(Program.ShortcutPath, exe, "Control this PC from the CTRL app on your phone");
        }
        catch (Exception ex) // CTRL still works without it
        {
            Log.Write("could not add CTRL to the Start menu: " + ex.Message);
        }
        Program.SetStartAtSignIn(startAtSignIn, exe);
        using (var key = Registry.CurrentUser.CreateSubKey(Program.UninstallKey))
        {
            key.SetValue("DisplayName", "CTRL");
            key.SetValue("DisplayVersion", Program.Version);
            key.SetValue("Publisher", "CTRL");
            key.SetValue("DisplayIcon", exe + ",0");
            key.SetValue("InstallLocation", dir);
            key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
            key.SetValue("URLInfoAbout", Program.SiteUrl);
            key.SetValue("HelpLink", Program.SiteUrl + "support/");
            key.SetValue("UninstallString", Program.Quote(exe) + " --uninstall");
            key.SetValue("QuietUninstallString", Program.Quote(exe) + " --uninstall --quiet");
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            key.SetValue("EstimatedSize", (int)(FolderSize(dir) / 1024), RegistryValueKind.DWord);
        }
        progress(100);
    }

    public static void StartCtrl(string args)
    {
        string exe = Path.Combine(Program.InstallDir, "CTRL.exe");
        using (Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, WorkingDirectory = Program.InstallDir })) { }
    }

    static void Extract(string dir, Action<int> progress)
    {
        using (var zip = new ZipArchive(OpenPayload(), ZipArchiveMode.Read))
        {
            string root = Path.GetFullPath(dir).TrimEnd('\\') + "\\";
            long total = 0, done = 0;
            foreach (var entry in zip.Entries) total += entry.Length;
            int shown = -1;
            var buffer = new byte[1 << 16];
            foreach (var entry in zip.Entries)
            {
                string path = Path.GetFullPath(Path.Combine(root, entry.FullName.Replace('/', '\\')));
                if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("The setup file contains an unexpected path: " + entry.FullName);
                }
                if (entry.FullName.EndsWith("/"))
                {
                    Directory.CreateDirectory(path);
                    continue;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var input = entry.Open())
                using (var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    int read;
                    while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, read);
                        done += read;
                        int percent = (int)(95 * done / Math.Max(1L, total));
                        if (percent != shown)
                        {
                            shown = percent;
                            progress(percent);
                        }
                    }
                }
            }
        }
    }

    static Stream OpenPayload()
    {
        var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip");
        if (stream == null) throw new InvalidDataException("This setup file is damaged. Download it again from " + Program.SiteUrl);
        return stream;
    }

    static Image LoadLogo()
    {
        try
        {
            using (var zip = new ZipArchive(OpenPayload(), ZipArchiveMode.Read))
            {
                var entry = zip.GetEntry("agent/assets/logo.png");
                if (entry == null) return null;
                using (var input = entry.Open())
                using (var copy = new MemoryStream())
                {
                    input.CopyTo(copy);
                    copy.Position = 0;
                    using (var image = Image.FromStream(copy)) return new Bitmap(image); // independent of the stream
                }
            }
        }
        catch (Exception ex)
        {
            Log.Verbose("no logo: " + ex.Message);
            return null;
        }
    }

    static void CreateShortcut(string path, string target, string description)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        object shell = Activator.CreateInstance(shellType);
        object link = null;
        try
        {
            link = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path });
            var linkType = link.GetType();
            linkType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { target });
            linkType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { Path.GetDirectoryName(target) });
            linkType.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { description });
            linkType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { target + ",0" });
            linkType.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
        }
        finally
        {
            if (link != null) Marshal.FinalReleaseComObject(link);
            Marshal.FinalReleaseComObject(shell);
        }
    }

    static long FolderSize(string dir)
    {
        long total = 0;
        foreach (var file in new DirectoryInfo(dir).EnumerateFiles("*", SearchOption.AllDirectories)) total += file.Length;
        return total;
    }
}

/// The setup window: what CTRL is, the start-at-sign-in choice, then a progress bar.
sealed class SetupForm : Form
{
    readonly PictureBox logo = new PictureBox();
    readonly Label heading = new Label();
    readonly Label message = new Label();
    readonly CheckBox startAtSignIn = new CheckBox();
    readonly ProgressBar progress = new ProgressBar();
    readonly Button installButton = new Button();
    readonly Button cancelButton = new Button();
    readonly Font headingFont = new Font("Segoe UI Semibold", 15F);
    bool busy;

    public bool Installed { get; private set; }

    public SetupForm(Image logoImage)
    {
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9F);
        Text = "CTRL Setup";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(520, 216);
        BackColor = Color.White;
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
        catch (Exception) { } // keep the default icon

        logo.SetBounds(28, 28, 64, 64);
        logo.SizeMode = PictureBoxSizeMode.Zoom;
        logo.Image = logoImage;

        heading.SetBounds(112, 24, 380, 34);
        heading.Font = headingFont;
        heading.Text = "Install CTRL";

        message.SetBounds(112, 62, 380, 58);
        message.Text = "CTRL lets the CTRL app on your phone control this PC over your local network. "
            + "It installs for your Windows account only, so it doesn't need admin rights.";

        startAtSignIn.SetBounds(112, 124, 380, 24);
        startAtSignIn.Text = "Start CTRL when I sign in to Windows";
        startAtSignIn.Checked = true;

        progress.SetBounds(112, 128, 380, 14);
        progress.Visible = false;

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = SystemColors.Control };
        cancelButton.SetBounds(520 - 28 - 96 - 10 - 96, 14, 96, 28);
        cancelButton.Text = "Cancel";
        cancelButton.Click += delegate { Close(); };
        installButton.SetBounds(520 - 28 - 96, 14, 96, 28);
        installButton.Text = "Install";
        installButton.Click += delegate { BeginInstall(); };
        footer.Controls.Add(cancelButton);
        footer.Controls.Add(installButton);

        Controls.Add(logo);
        Controls.Add(heading);
        Controls.Add(message);
        Controls.Add(startAtSignIn);
        Controls.Add(progress);
        Controls.Add(footer);
        AcceptButton = installButton;
        CancelButton = cancelButton;
        ResumeLayout(false);
        PerformLayout();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (busy) e.Cancel = true; // let the install finish
        base.OnFormClosing(e);
    }

    void BeginInstall()
    {
        busy = true;
        installButton.Enabled = false;
        cancelButton.Enabled = false;
        startAtSignIn.Visible = false;
        progress.Visible = true;
        heading.Text = "Installing CTRL…";
        message.Text = "This takes a few seconds.";
        bool autoStart = startAtSignIn.Checked;

        var worker = new Thread(delegate ()
        {
            Exception error = null;
            try { Setup.Install(autoStart, ShowProgress); }
            catch (Exception ex) { error = ex; }
            Post(delegate { Finish(error); });
        });
        worker.IsBackground = true;
        worker.Name = "CTRL setup";
        worker.SetApartmentState(ApartmentState.STA); // the Start menu shortcut is made through COM
        worker.Start();
    }

    void ShowProgress(int percent)
    {
        Post(delegate { progress.Value = Math.Max(progress.Minimum, Math.Min(progress.Maximum, percent)); });
    }

    void Post(MethodInvoker action)
    {
        try { BeginInvoke(action); }
        catch (InvalidOperationException) { } // the window is gone
    }

    void Finish(Exception error)
    {
        busy = false;
        if (error != null)
        {
            Log.Write("setup failed: " + error);
            MessageBox.Show(this, "CTRL couldn't be installed.\n\n" + error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
            return;
        }
        Installed = true;
        try
        {
            Setup.StartCtrl("--first-run");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "CTRL is installed but didn't start: " + ex.Message + "\n\nStart it from the Start menu.",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        Close();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (logo.Image != null) logo.Image.Dispose();
            headingFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
#else
enum Launch { Normal, Background, FirstRun }

/// The tray icon and its menu, and the agent (node.exe) it keeps running.
sealed class TrayApp : ApplicationContext
{
    static readonly int[] RestartDelaysMs = { 2000, 5000, 15000, 30000 };
    const int ReadyTimeoutSeconds = 30;

    readonly NotifyIcon tray = new NotifyIcon();
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly ToolStripMenuItem startAtSignIn = new ToolStripMenuItem("Start when I sign in");
    readonly System.Windows.Forms.Timer restartTimer = new System.Windows.Forms.Timer();
    readonly System.Windows.Forms.Timer readyTimer = new System.Windows.Forms.Timer { Interval = 500 };
    readonly Control ui = new Control();
    readonly AgentJob job = new AgentJob();
    readonly EventWaitHandle quitEvent;
    readonly Thread quitWatcher;
    readonly Icon icon;
    Process agent;
    DateTime agentStartedUtc;
    DateTime readyDeadlineUtc;
    int failures;
    volatile string lastError;
    Launch pending; // what to show once the agent is listening
    volatile bool quitting;

    public TrayApp(Launch launch, string quitEventName)
    {
        GC.KeepAlive(ui.Handle); // creates the hidden window that Post() hands work to
        pending = launch;
        Log.Write("CTRL " + Program.Version + " started");

        var pair = new ToolStripMenuItem("Pair a phone…", null, delegate { Program.OpenUrl(Program.PairingUrl()); });
        pair.Font = new Font(pair.Font, FontStyle.Bold);
        startAtSignIn.Click += delegate { ToggleStartAtSignIn(); };
        menu.Items.Add(pair);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(startAtSignIn);
        menu.Items.Add(new ToolStripMenuItem("Open log", null, delegate { Program.OpenUrl(Log.FilePath); }));
        menu.Items.Add(new ToolStripMenuItem("Help and website", null, delegate { Program.OpenUrl(Program.SiteUrl); }));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Quit CTRL", null, delegate { ExitThread(); }));
        menu.Opening += delegate { startAtSignIn.Checked = Program.StartsAtSignIn(); };

        icon = LoadTrayIcon();
        tray.Icon = icon;
        tray.Text = "CTRL";
        tray.ContextMenuStrip = menu;
        tray.MouseClick += (sender, e) =>
        {
            if (e.Button == MouseButtons.Left) Program.OpenUrl(Program.PairingUrl());
        };
        tray.Visible = true;

        restartTimer.Tick += delegate
        {
            restartTimer.Stop();
            StartAgent();
        };
        readyTimer.Tick += delegate { CheckReady(); };

        // Setup asks a running CTRL to quit (before updating it) through this named event.
        quitEvent = new EventWaitHandle(false, EventResetMode.ManualReset, quitEventName);
        quitWatcher = new Thread(WatchQuitEvent) { IsBackground = true, Name = "CTRL quit event" };
        quitWatcher.Start();

        StartAgent();
    }

    static Icon LoadTrayIcon()
    {
        string path = Path.Combine(Program.AppDir, "agent", "assets", "ctrl.ico");
        try
        {
            if (File.Exists(path)) return new Icon(path, SystemInformation.SmallIconSize);
        }
        catch (Exception ex)
        {
            Log.Verbose("tray icon: " + ex.Message);
        }
        return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    }

    void StartAgent()
    {
        if (quitting) return;
        string agentDir = Path.Combine(Program.AppDir, "agent");
        var psi = new ProcessStartInfo(
            Path.Combine(Program.AppDir, "node", "node.exe"),
            Program.Quote(Path.Combine(agentDir, "src", "index.js")))
        {
            WorkingDirectory = agentDir,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        if (Program.Debug) psi.EnvironmentVariables["CTRL_DEBUG"] = "1";

        var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        process.OutputDataReceived += (sender, e) =>
        {
            if (e.Data != null) Log.Agent(e.Data);
        };
        process.ErrorDataReceived += (sender, e) =>
        {
            if (e.Data == null) return;
            Log.Agent(e.Data);
            int at = e.Data.IndexOf("error: ", StringComparison.Ordinal);
            if (at >= 0) lastError = e.Data.Substring(at + 7);
        };
        process.Exited += delegate { Post(delegate { OnAgentExited(process); }); };
        try
        {
            process.Start();
        }
        catch (Exception ex)
        {
            process.Dispose();
            lastError = "Couldn't start Node.js (" + ex.Message + ").";
            Log.Write(lastError);
            ScheduleRestart();
            return;
        }
        job.Add(process);
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        agent = process;
        agentStartedUtc = DateTime.UtcNow;
        tray.Text = "CTRL is running";
        Log.Verbose("agent started, pid " + process.Id);

        if (pending != Launch.Background)
        {
            readyDeadlineUtc = DateTime.UtcNow.AddSeconds(ReadyTimeoutSeconds);
            readyTimer.Start();
        }
    }

    /// Opens the pairing page once the agent accepts connections (after setup, or when started by hand).
    void CheckReady()
    {
        bool listening = AgentListening(Program.AgentPort());
        if (!listening && DateTime.UtcNow < readyDeadlineUtc) return;
        readyTimer.Stop();
        Launch launch = pending;
        pending = Launch.Background; // only once
        if (!listening) return; // the "keeps stopping" note explains

        Program.OpenUrl(Program.PairingUrl());
        if (launch == Launch.FirstRun)
        {
            tray.ShowBalloonTip(10000, "CTRL is running",
                "Scan the code in your browser with the CTRL app on your phone. "
                + (Program.StartsAtSignIn() ? "CTRL starts with Windows and lives here in the tray." : "CTRL lives here in the tray."),
                ToolTipIcon.None);
        }
    }

    static bool AgentListening(int port)
    {
        try
        {
            using (var client = new TcpClient(AddressFamily.InterNetwork))
            {
                var attempt = client.BeginConnect(IPAddress.Loopback, port, null, null);
                if (!attempt.AsyncWaitHandle.WaitOne(250)) return false;
                client.EndConnect(attempt);
                return true;
            }
        }
        catch (SocketException)
        {
            return false;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
    }

    void OnAgentExited(Process process)
    {
        if (process != agent)
        {
            process.Dispose(); // StopAgent already took care of it
            return;
        }
        agent = null;
        int code = -1;
        try { code = process.ExitCode; }
        catch (InvalidOperationException) { }
        process.Dispose();
        if (quitting) return;

        Log.Write("the agent stopped (exit code " + code + ")");
        if ((DateTime.UtcNow - agentStartedUtc).TotalSeconds > 60) failures = 0; // it had been running fine
        ScheduleRestart();
    }

    void ScheduleRestart()
    {
        int delay = RestartDelaysMs[Math.Min(failures, RestartDelaysMs.Length - 1)];
        failures++;
        tray.Text = "CTRL is restarting…";
        Log.Write("restarting the agent in " + delay / 1000 + " s");
        if (failures == 3)
        {
            string reason = lastError ?? "It stopped unexpectedly.";
            tray.ShowBalloonTip(10000, "CTRL keeps stopping",
                Clip(reason, 160) + " Right-click the CTRL icon and choose Open log for details.",
                ToolTipIcon.Warning);
        }
        restartTimer.Interval = delay;
        restartTimer.Start();
    }

    void ToggleStartAtSignIn()
    {
        try
        {
            Program.SetStartAtSignIn(!Program.StartsAtSignIn(), Application.ExecutablePath);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        startAtSignIn.Checked = Program.StartsAtSignIn();
    }

    void WatchQuitEvent()
    {
        try { quitEvent.WaitOne(); }
        catch (ObjectDisposedException) { return; }
        if (!quitting) Post(ExitThread);
    }

    void Post(MethodInvoker action)
    {
        try { ui.BeginInvoke(action); }
        catch (InvalidOperationException) { } // shutting down: the window is gone (ObjectDisposedException too)
    }

    protected override void ExitThreadCore()
    {
        quitting = true;
        restartTimer.Stop();
        readyTimer.Stop();
        StopAgent();
        tray.Visible = false;
        Log.Write("CTRL quit");
        base.ExitThreadCore();
    }

    void StopAgent()
    {
        var process = agent;
        agent = null;
        if (process == null) return;
        try
        {
            // The helper (CtrlHelper.exe) exits by itself once node's pipe to it closes.
            if (!process.HasExited)
            {
                process.Kill();
                process.WaitForExit(3000);
            }
        }
        catch (Exception ex)
        {
            Log.Verbose("stopping the agent: " + ex.Message);
        }
        process.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            quitting = true;
            StopAgent();
            job.Dispose(); // ends anything the agent left behind
            try { quitEvent.Set(); } // wakes the watcher thread so it can end
            catch (ObjectDisposedException) { }
            quitWatcher.Join(1000);
            quitEvent.Dispose();
            tray.Dispose();
            menu.Dispose();
            if (icon != null) icon.Dispose();
            restartTimer.Dispose();
            readyTimer.Dispose();
            ui.Dispose();
        }
        base.Dispose(disposing);
    }

    static string Clip(string text, int max)
    {
        return text.Length <= max ? text : text.Substring(0, max - 1) + "…";
    }
}

/// A Windows job object that ends the agent (and the helper it starts) when the tray app goes away, even
/// if it crashes or is ended from Task Manager, so nothing keeps running in the background by accident.
sealed class AgentJob : IDisposable
{
    const int JobObjectExtendedLimitInformation = 9;
    const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x2000;

    IntPtr handle;

    public AgentJob()
    {
        handle = CreateJobObject(IntPtr.Zero, null);
        if (handle == IntPtr.Zero) return;
        var info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
        info.BasicLimitInformation.LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;
        if (!SetInformationJobObject(handle, JobObjectExtendedLimitInformation, ref info,
                Marshal.SizeOf(typeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION))))
        {
            CloseHandle(handle);
            handle = IntPtr.Zero;
        }
    }

    public void Add(Process process)
    {
        if (handle != IntPtr.Zero && !AssignProcessToJobObject(handle, process.Handle))
        {
            Log.Verbose("could not add the agent to the job object: error " + Marshal.GetLastWin32Error());
        }
    }

    public void Dispose()
    {
        if (handle == IntPtr.Zero) return;
        CloseHandle(handle);
        handle = IntPtr.Zero;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public UIntPtr MinimumWorkingSetSize;
        public UIntPtr MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct IO_COUNTERS
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public UIntPtr ProcessMemoryLimit;
        public UIntPtr JobMemoryLimit;
        public UIntPtr PeakProcessMemoryUsed;
        public UIntPtr PeakJobMemoryUsed;
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern IntPtr CreateJobObject(IntPtr attributes, string name);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SetInformationJobObject(IntPtr job, int infoClass, ref JOBOBJECT_EXTENDED_LIMIT_INFORMATION info, int length);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool CloseHandle(IntPtr handle);
}
#endif
