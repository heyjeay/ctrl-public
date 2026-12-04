// CtrlHelper - Windows-side worker for the CTRL agent.
//
// Compiled by agent/src/build-helper.js with the C# compiler that ships with
// .NET Framework 4.x (csc.exe, C# 5 syntax), so nothing extra has to be installed.
//
// Protocol (the Node agent owns this process; it exits when stdin closes):
//   stdin : one command per line   "<id> <command> <arg> <arg> ..."
//           every argument is percent-encoded (encodeURIComponent).
//           id 0 = fire-and-forget, no response is written.
//   stdout: binary messages         [type:1][id:int32 LE][length:int32 LE][payload]
//           'R' response  payload = UTF-8 JSON {"ok":true,"data":...} | {"ok":false,"error":"..."}
//           'F' frame     payload = 8 x int32 LE header (frameW, frameH, regionX, regionY, regionW, regionH, monitorW, monitorH) + JPEG
//   stderr: debug log lines (only with --debug)
//
// Flags: --debug     verbose logging to stderr
//        --dry-run   validate and log side-effecting commands instead of executing them

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Ctrl
{
    internal static class Program
    {
        internal static bool Debug = false;
        internal static bool DryRun = false;

        private static Stream _stdout;
        private static readonly object OutLock = new object();
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

        [MTAThread]
        private static int Main(string[] args)
        {
            foreach (string a in args)
            {
                if (a == "--debug") Debug = true;
                else if (a == "--dry-run") DryRun = true;
            }

            Native.MakeDpiAware();
            _stdout = new BufferedStream(Console.OpenStandardOutput(), 1 << 16);
            Capture.Start();
            Log("helper started (dryRun=" + DryRun + ")");

            using (var stdin = new StreamReader(Console.OpenStandardInput(), Utf8))
            {
                string line;
                while ((line = stdin.ReadLine()) != null)
                {
                    if (line.Length == 0) continue;
                    HandleLine(line);
                }
            }

            // stdin closed: the agent went away, so do we (no orphaned helpers).
            Capture.Stop();
            Log("stdin closed, exiting");
            return 0;
        }

        internal static void Log(string message)
        {
            if (!Debug) return;
            try { Console.Error.WriteLine("[helper] " + message); } catch { }
        }

        private static void HandleLine(string line)
        {
            string[] parts = line.Split(' ');
            int id;
            if (parts.Length < 2 || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out id))
            {
                Log("malformed line ignored");
                return;
            }

            string cmd = parts[1];
            string[] argv = new string[parts.Length - 2];
            for (int i = 0; i < argv.Length; i++) argv[i] = Uri.UnescapeDataString(parts[i + 2]);

            if (cmd == "capture")
            {
                // Runs on the capture thread so input commands are never stuck behind a frame.
                Capture.Enqueue(id, argv);
                return;
            }

            try
            {
                string data = Commands.Run(cmd, argv);
                if (id != 0) Respond(id, true, data);
            }
            catch (Exception ex)
            {
                Log(cmd + " failed: " + ex.Message);
                if (id != 0) Respond(id, false, Json.Str(ex.Message));
            }
        }

        internal static void Respond(int id, bool ok, string jsonData)
        {
            string body = ok
                ? "{\"ok\":true,\"data\":" + (jsonData ?? "null") + "}"
                : "{\"ok\":false,\"error\":" + (jsonData ?? "\"error\"") + "}";
            byte[] payload = Utf8.GetBytes(body);
            Write((byte)'R', id, payload, payload.Length, null, 0);
        }

        internal static void Write(byte type, int id, byte[] a, int aLen, byte[] b, int bLen)
        {
            byte[] header = new byte[9];
            header[0] = type;
            PutInt(header, 1, id);
            PutInt(header, 5, aLen + bLen);
            lock (OutLock)
            {
                try
                {
                    _stdout.Write(header, 0, header.Length);
                    if (aLen > 0) _stdout.Write(a, 0, aLen);
                    if (bLen > 0) _stdout.Write(b, 0, bLen);
                    _stdout.Flush();
                }
                catch (IOException)
                {
                    // The agent closed the pipe; nothing left to talk to.
                    Environment.Exit(0);
                }
            }
        }

        internal static void PutInt(byte[] buf, int offset, int value)
        {
            buf[offset] = (byte)value;
            buf[offset + 1] = (byte)(value >> 8);
            buf[offset + 2] = (byte)(value >> 16);
            buf[offset + 3] = (byte)(value >> 24);
        }
    }

    // ------------------------------------------------------------------ commands

    internal static class Commands
    {
        public static string Run(string cmd, string[] a)
        {
            switch (cmd)
            {
                case "ping": return "\"pong\"";
                case "state": return "{\"locked\":" + Json.Bool(Native.IsLocked()) + "}";
                case "monitors": return Monitors.ToJson(Monitors.List());

                case "volume.get": return Volume.Get();
                case "volume.set": return Volume.Set(ParseFloat(a, 0));
                case "volume.mute": return Volume.Mute(Arg(a, 0) == "1");

                case "key.text": Input.Text(Arg(a, 0)); return "null";
                case "key.combo": Input.Combo(Arg(a, 0), Arg(a, 1), a.Length > 2 ? ParseInt(a, 2) : 1); return "null";
                case "key.down": Input.KeyEdge(Arg(a, 0), false); return "null";
                case "key.up": Input.KeyEdge(Arg(a, 0), true); return "null";

                case "mouse.move": Input.MoveRelative(ParseInt(a, 0), ParseInt(a, 1)); return "null";
                case "mouse.to": Input.MoveTo(ParseInt(a, 0), ParseFloat(a, 1), ParseFloat(a, 2)); return "null";
                case "mouse.button": Input.Button(Arg(a, 0), Arg(a, 1)); return "null";
                case "mouse.scroll": Input.Scroll(ParseInt(a, 0), ParseInt(a, 1)); return "null";

                case "power.lock": return Power.Lock();
                case "power.sleep": return Power.Sleep();
                case "power.shutdown": return Power.Shutdown(false);
                case "power.restart": return Power.Shutdown(true);
                case "display.off": return Power.DisplayOff();
                case "display.wake": return Power.DisplayWake();

                default: throw new ArgumentException("unknown command: " + cmd);
            }
        }

        internal static string Arg(string[] a, int i)
        {
            if (i >= a.Length) throw new ArgumentException("missing argument " + i);
            return a[i];
        }

        internal static int ParseInt(string[] a, int i)
        {
            return int.Parse(Arg(a, i), NumberStyles.Integer, CultureInfo.InvariantCulture);
        }

        internal static float ParseFloat(string[] a, int i)
        {
            float f = float.Parse(Arg(a, i), NumberStyles.Float, CultureInfo.InvariantCulture);
            if (float.IsNaN(f) || float.IsInfinity(f)) throw new ArgumentException("bad number");
            return f;
        }
    }

    // ------------------------------------------------------------------ keyboard + mouse

    internal static class Input
    {
        private static readonly Dictionary<string, ushort> Keys = BuildKeyMap();

        // Keys that need KEYEVENTF_EXTENDEDKEY, otherwise e.g. arrows arrive as numpad keys.
        private static readonly HashSet<ushort> Extended = new HashSet<ushort>(new ushort[] {
            0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28, 0x2C, 0x2D, 0x2E,
            0x5B, 0x5C, 0x5D, 0x6F, 0x90, 0xA3, 0xA5,
            0xA6, 0xA7, 0xA8, 0xA9, 0xAA, 0xAB, 0xAC, 0xAD, 0xAE, 0xAF,
            0xB0, 0xB1, 0xB2, 0xB3, 0xB4, 0xB5, 0xB6, 0xB7
        });

        private static Dictionary<string, ushort> BuildKeyMap()
        {
            var m = new Dictionary<string, ushort>(StringComparer.OrdinalIgnoreCase);
            m["backspace"] = 0x08; m["tab"] = 0x09; m["enter"] = 0x0D; m["shift"] = 0x10;
            m["ctrl"] = 0x11; m["alt"] = 0x12; m["pause"] = 0x13; m["capslock"] = 0x14;
            m["escape"] = 0x1B; m["space"] = 0x20; m["pageup"] = 0x21; m["pagedown"] = 0x22;
            m["end"] = 0x23; m["home"] = 0x24; m["left"] = 0x25; m["up"] = 0x26;
            m["right"] = 0x27; m["down"] = 0x28; m["printscreen"] = 0x2C; m["insert"] = 0x2D;
            m["delete"] = 0x2E; m["win"] = 0x5B; m["menu"] = 0x5D;
            m["numlock"] = 0x90; m["scrolllock"] = 0x91;
            m["volume_mute"] = 0xAD; m["volume_down"] = 0xAE; m["volume_up"] = 0xAF;
            m["media_next"] = 0xB0; m["media_prev"] = 0xB1; m["media_stop"] = 0xB2; m["media_play_pause"] = 0xB3;
            m["browser_back"] = 0xA6; m["browser_forward"] = 0xA7; m["browser_refresh"] = 0xA8;
            for (int i = 1; i <= 24; i++) m["f" + i] = (ushort)(0x70 + i - 1);
            for (char c = 'a'; c <= 'z'; c++) m[c.ToString()] = (ushort)char.ToUpperInvariant(c);
            for (char c = '0'; c <= '9'; c++) m[c.ToString()] = (ushort)c;
            return m;
        }

        private static readonly Dictionary<string, ushort> Modifiers = new Dictionary<string, ushort>(StringComparer.OrdinalIgnoreCase)
        {
            { "ctrl", 0x11 }, { "alt", 0x12 }, { "shift", 0x10 }, { "win", 0x5B }
        };

        // Resolves a key name or a single character to a virtual-key code. Characters that need
        // Shift/Ctrl/Alt on the current keyboard layout report them through extraMods.
        private static ushort Resolve(string key, List<ushort> extraMods)
        {
            ushort vk;
            if (Keys.TryGetValue(key, out vk)) return vk;
            if (key.Length == 1)
            {
                short scan = Native.VkKeyScanW(key[0]);
                if (scan != -1)
                {
                    int shiftState = (scan >> 8) & 0xFF;
                    if (extraMods != null)
                    {
                        if ((shiftState & 1) != 0) extraMods.Add(0x10);
                        if ((shiftState & 2) != 0) extraMods.Add(0x11);
                        if ((shiftState & 4) != 0) extraMods.Add(0x12);
                    }
                    return (ushort)(scan & 0xFF);
                }
            }
            throw new ArgumentException("unknown key: " + key);
        }

        private static Native.INPUT KeyInput(ushort vk, bool up)
        {
            var input = new Native.INPUT();
            input.type = Native.INPUT_KEYBOARD;
            input.U.ki.wVk = vk;
            input.U.ki.wScan = (ushort)Native.MapVirtualKeyW(vk, 0);
            uint flags = up ? Native.KEYEVENTF_KEYUP : 0;
            if (Extended.Contains(vk)) flags |= Native.KEYEVENTF_EXTENDEDKEY;
            input.U.ki.dwFlags = flags;
            return input;
        }

        private static Native.INPUT UnicodeInput(char c, bool up)
        {
            var input = new Native.INPUT();
            input.type = Native.INPUT_KEYBOARD;
            input.U.ki.wVk = 0;
            input.U.ki.wScan = c;
            input.U.ki.dwFlags = Native.KEYEVENTF_UNICODE | (up ? Native.KEYEVENTF_KEYUP : 0);
            return input;
        }

        public static void Text(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (text.Length > 4000) throw new ArgumentException("text too long");
            var inputs = new List<Native.INPUT>(text.Length * 2);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '\r') continue;
                if (c == '\n') { inputs.Add(KeyInput(0x0D, false)); inputs.Add(KeyInput(0x0D, true)); continue; }
                if (c == '\t') { inputs.Add(KeyInput(0x09, false)); inputs.Add(KeyInput(0x09, true)); continue; }
                inputs.Add(UnicodeInput(c, false));
                inputs.Add(UnicodeInput(c, true));
            }
            Send(inputs, "text(" + text.Length + " chars)");
        }

        // combo: key name plus comma separated modifiers, e.g. ("c", "ctrl") or ("tab", "alt"),
        // pressed `count` times (holding backspace on the phone arrives as one combo with a count)
        public static void Combo(string key, string mods, int count)
        {
            var modList = new List<ushort>();
            if (!string.IsNullOrEmpty(mods) && mods != "-")
            {
                foreach (string m in mods.Split(','))
                {
                    ushort vk;
                    if (!Modifiers.TryGetValue(m.Trim(), out vk)) throw new ArgumentException("unknown modifier: " + m);
                    if (!modList.Contains(vk)) modList.Add(vk);
                }
            }

            var extra = new List<ushort>();
            ushort main = Resolve(key, extra);
            foreach (ushort e in extra) if (!modList.Contains(e)) modList.Add(e);

            count = Math.Max(1, Math.Min(100, count));
            var inputs = new List<Native.INPUT>();
            foreach (ushort m in modList) inputs.Add(KeyInput(m, false));
            for (int n = 0; n < count; n++)
            {
                inputs.Add(KeyInput(main, false));
                inputs.Add(KeyInput(main, true));
            }
            for (int i = modList.Count - 1; i >= 0; i--) inputs.Add(KeyInput(modList[i], true));
            Send(inputs, "combo " + mods + "+" + key + (count > 1 ? " x" + count : ""));
        }

        public static void KeyEdge(string key, bool up)
        {
            ushort vk = Resolve(key, null);
            Send(new List<Native.INPUT> { KeyInput(vk, up) }, (up ? "keyup " : "keydown ") + key);
        }

        public static void MoveRelative(int dx, int dy)
        {
            dx = Clamp(dx, -2000, 2000);
            dy = Clamp(dy, -2000, 2000);
            var input = new Native.INPUT();
            input.type = Native.INPUT_MOUSE;
            input.U.mi.dx = dx;
            input.U.mi.dy = dy;
            input.U.mi.dwFlags = Native.MOUSEEVENTF_MOVE;
            Send(new List<Native.INPUT> { input }, Program.DryRun ? "move " + dx + "," + dy : null);
        }

        // Absolute move inside one monitor; nx/ny are 0..1 across that monitor.
        public static void MoveTo(int monitor, float nx, float ny)
        {
            DisplayInfo m = Monitors.Get(monitor);
            nx = Math.Max(0f, Math.Min(1f, nx));
            ny = Math.Max(0f, Math.Min(1f, ny));
            int x = m.X + (int)Math.Round(nx * (m.W - 1));
            int y = m.Y + (int)Math.Round(ny * (m.H - 1));
            if (Program.DryRun) { Program.Log("[dry-run] mouse to " + x + "," + y); return; }
            if (!Native.SetCursorPos(x, y)) throw new Win32Exception(Marshal.GetLastWin32Error(), "SetCursorPos failed (PC locked?)");
        }

        public static void Button(string button, string action)
        {
            uint down, up;
            switch (button)
            {
                case "left": down = Native.MOUSEEVENTF_LEFTDOWN; up = Native.MOUSEEVENTF_LEFTUP; break;
                case "right": down = Native.MOUSEEVENTF_RIGHTDOWN; up = Native.MOUSEEVENTF_RIGHTUP; break;
                case "middle": down = Native.MOUSEEVENTF_MIDDLEDOWN; up = Native.MOUSEEVENTF_MIDDLEUP; break;
                default: throw new ArgumentException("unknown button: " + button);
            }

            var inputs = new List<Native.INPUT>();
            switch (action)
            {
                case "down": inputs.Add(MouseFlag(down)); break;
                case "up": inputs.Add(MouseFlag(up)); break;
                case "click": inputs.Add(MouseFlag(down)); inputs.Add(MouseFlag(up)); break;
                case "double":
                    inputs.Add(MouseFlag(down)); inputs.Add(MouseFlag(up));
                    inputs.Add(MouseFlag(down)); inputs.Add(MouseFlag(up));
                    break;
                default: throw new ArgumentException("unknown action: " + action);
            }
            Send(inputs, "mouse " + button + " " + action);
        }

        public static void Scroll(int dy, int dx)
        {
            var inputs = new List<Native.INPUT>();
            if (dy != 0)
            {
                var v = MouseFlag(Native.MOUSEEVENTF_WHEEL);
                v.U.mi.mouseData = unchecked((uint)Clamp(dy, -2400, 2400));
                inputs.Add(v);
            }
            if (dx != 0)
            {
                var h = MouseFlag(Native.MOUSEEVENTF_HWHEEL);
                h.U.mi.mouseData = unchecked((uint)Clamp(dx, -2400, 2400));
                inputs.Add(h);
            }
            if (inputs.Count > 0) Send(inputs, Program.DryRun ? "scroll " + dy + "," + dx : null);
        }

        private static Native.INPUT MouseFlag(uint flag)
        {
            var input = new Native.INPUT();
            input.type = Native.INPUT_MOUSE;
            input.U.mi.dwFlags = flag;
            return input;
        }

        private static int Clamp(int v, int min, int max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        private static void Send(List<Native.INPUT> inputs, string what)
        {
            if (Program.DryRun)
            {
                if (what != null) Program.Log("[dry-run] " + what);
                return;
            }
            Native.INPUT[] arr = inputs.ToArray();
            uint sent = Native.SendInput((uint)arr.Length, arr, Marshal.SizeOf(typeof(Native.INPUT)));
            if (sent != arr.Length)
            {
                // Happens on the lock screen / UAC secure desktop, or when an elevated window has focus.
                throw new Win32Exception(Marshal.GetLastWin32Error(), "input was blocked (PC locked, or an admin window is focused)");
            }
        }
    }

    // ------------------------------------------------------------------ volume (Core Audio)

    internal static class Volume
    {
        public static string Get()
        {
            return With(delegate(IAudioEndpointVolume v) { return Describe(v); });
        }

        public static string Set(float level)
        {
            level = Math.Max(0f, Math.Min(1f, level));
            return With(delegate(IAudioEndpointVolume v)
            {
                if (Program.DryRun) { Program.Log("[dry-run] volume " + level); return Describe(v); }
                Guid ctx = Guid.Empty;
                Marshal.ThrowExceptionForHR(v.SetMasterVolumeLevelScalar(level, ref ctx));
                // Moving the slider up should also unmute, like the Windows flyout does.
                if (level > 0f) Marshal.ThrowExceptionForHR(v.SetMute(false, ref ctx));
                return Describe(v);
            });
        }

        public static string Mute(bool muted)
        {
            return With(delegate(IAudioEndpointVolume v)
            {
                if (Program.DryRun) { Program.Log("[dry-run] mute " + muted); return Describe(v); }
                Guid ctx = Guid.Empty;
                Marshal.ThrowExceptionForHR(v.SetMute(muted, ref ctx));
                return Describe(v);
            });
        }

        private static string Describe(IAudioEndpointVolume v)
        {
            float level;
            bool muted;
            Marshal.ThrowExceptionForHR(v.GetMasterVolumeLevelScalar(out level));
            Marshal.ThrowExceptionForHR(v.GetMute(out muted));
            return "{\"level\":" + Json.Num(level) + ",\"muted\":" + Json.Bool(muted) + "}";
        }

        private delegate string VolumeFn(IAudioEndpointVolume v);

        // Resolves the current default output device on every call so switching speakers/headphones
        // just works, and releases every COM object it touched (no RCW leaks).
        private static string With(VolumeFn fn)
        {
            IMMDeviceEnumerator enumerator = null;
            IMMDevice device = null;
            object endpoint = null;
            try
            {
                enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                int hr = enumerator.GetDefaultAudioEndpoint(0 /* eRender */, 1 /* eMultimedia */, out device);
                if (hr == unchecked((int)0x80070490)) throw new InvalidOperationException("no audio output device");
                Marshal.ThrowExceptionForHR(hr);
                Guid iid = typeof(IAudioEndpointVolume).GUID;
                Marshal.ThrowExceptionForHR(device.Activate(ref iid, 23 /* CLSCTX_ALL */, IntPtr.Zero, out endpoint));
                return fn((IAudioEndpointVolume)endpoint);
            }
            finally
            {
                if (endpoint != null) Marshal.ReleaseComObject(endpoint);
                if (device != null) Marshal.ReleaseComObject(device);
                if (enumerator != null) Marshal.ReleaseComObject(enumerator);
            }
        }
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumeratorComObject { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object anInterface);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float levelDb, ref Guid eventContext);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid eventContext);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float levelDb, ref Guid eventContext);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid eventContext);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float levelDb);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid eventContext);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    // ------------------------------------------------------------------ power + display

    internal static class Power
    {
        public static string Lock()
        {
            if (Program.DryRun) { Program.Log("[dry-run] lock"); return "null"; }
            if (!Native.LockWorkStation()) throw new Win32Exception(Marshal.GetLastWin32Error(), "LockWorkStation failed");
            return "null";
        }

        public static string Sleep()
        {
            if (Program.DryRun) { Program.Log("[dry-run] sleep"); return "null"; }
            Native.EnablePrivilege("SeShutdownPrivilege");
            // Runs on a worker so the response still reaches the phone before the PC suspends.
            ThreadPool.QueueUserWorkItem(delegate
            {
                Thread.Sleep(400);
                if (!Native.SetSuspendState(false, false, false))
                    Program.Log("SetSuspendState failed: " + Marshal.GetLastWin32Error());
            });
            return "null";
        }

        // No /f: apps with unsaved work may still veto the shutdown, which protects open documents.
        public static string Shutdown(bool restart)
        {
            string args = restart ? "/r /t 0" : "/s /t 0";
            if (Program.DryRun) { Program.Log("[dry-run] shutdown " + args); return "null"; }
            var psi = new ProcessStartInfo("shutdown.exe", args);
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            using (Process.Start(psi)) { }
            return "null";
        }

        public static string DisplayOff()
        {
            if (Program.DryRun) { Program.Log("[dry-run] display off"); return "null"; }
            // Posted asynchronously; SendMessage to HWND_BROADCAST can hang on an unresponsive window.
            Native.PostMessageW(Native.HWND_BROADCAST, Native.WM_SYSCOMMAND, new IntPtr(Native.SC_MONITORPOWER), new IntPtr(2));
            return "null";
        }

        public static string DisplayWake()
        {
            if (!Program.DryRun)
            {
                Native.SetThreadExecutionState(Native.ES_DISPLAY_REQUIRED);
                Native.PostMessageW(Native.HWND_BROADCAST, Native.WM_SYSCOMMAND, new IntPtr(Native.SC_MONITORPOWER), new IntPtr(-1));
                // A tiny mouse nudge is the most reliable way to wake monitors on Windows 10/11.
                try { Input.MoveRelative(1, 0); Input.MoveRelative(-1, 0); } catch (Win32Exception) { /* locked: the lock screen still wakes */ }
            }
            else
            {
                Program.Log("[dry-run] display wake");
            }
            return "{\"locked\":" + Json.Bool(Native.IsLocked()) + "}";
        }
    }

    // ------------------------------------------------------------------ monitors

    internal struct DisplayInfo
    {
        public int X, Y, W, H;
        public bool Primary;
        public string Name;
    }

    internal static class Monitors
    {
        public static List<DisplayInfo> List()
        {
            var list = new List<DisplayInfo>();
            Native.MonitorEnumProc proc = delegate(IntPtr hMon, IntPtr hdc, ref Native.RECT rc, IntPtr data)
            {
                var info = new Native.MONITORINFOEX();
                info.cbSize = Marshal.SizeOf(typeof(Native.MONITORINFOEX));
                if (Native.GetMonitorInfoW(hMon, ref info))
                {
                    var m = new DisplayInfo();
                    m.X = info.rcMonitor.Left;
                    m.Y = info.rcMonitor.Top;
                    m.W = info.rcMonitor.Right - info.rcMonitor.Left;
                    m.H = info.rcMonitor.Bottom - info.rcMonitor.Top;
                    m.Primary = (info.dwFlags & 1) != 0;
                    m.Name = info.szDevice;
                    list.Add(m);
                }
                return true;
            };
            Native.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, proc, IntPtr.Zero);
            GC.KeepAlive(proc);
            // Primary first, then left to right, so "Display 1" is what people expect.
            list.Sort(delegate(DisplayInfo a, DisplayInfo b)
            {
                if (a.Primary != b.Primary) return a.Primary ? -1 : 1;
                return a.X != b.X ? a.X.CompareTo(b.X) : a.Y.CompareTo(b.Y);
            });
            return list;
        }

        public static DisplayInfo Get(int index)
        {
            List<DisplayInfo> list = List();
            if (list.Count == 0) throw new InvalidOperationException("no monitors found");
            if (index < 0 || index >= list.Count) index = 0;
            return list[index];
        }

        public static string ToJson(List<DisplayInfo> list)
        {
            var sb = new StringBuilder("[");
            for (int i = 0; i < list.Count; i++)
            {
                DisplayInfo m = list[i];
                if (i > 0) sb.Append(',');
                sb.Append("{\"index\":").Append(i)
                  .Append(",\"x\":").Append(m.X).Append(",\"y\":").Append(m.Y)
                  .Append(",\"w\":").Append(m.W).Append(",\"h\":").Append(m.H)
                  .Append(",\"primary\":").Append(Json.Bool(m.Primary))
                  .Append(",\"name\":").Append(Json.Str(m.Name)).Append('}');
            }
            return sb.Append(']').ToString();
        }
    }

    // ------------------------------------------------------------------ screen capture

    internal static class Capture
    {
        private sealed class Request
        {
            public int Id;
            public string[] Args;
        }

        private static readonly object Gate = new object();
        private static readonly AutoResetEvent Signal = new AutoResetEvent(false);
        private static Request _pending;
        private static volatile bool _stopping;
        private static Thread _thread;

        // Two reusable DIB sections (current + previous for change detection). The screen is
        // StretchBlt-ed straight into them, so capture and downscale happen in one GDI pass and
        // nothing is allocated per frame.
        private static DibBuffer _current, _previous;
        private static readonly MemoryStream Jpeg = new MemoryStream(512 * 1024);
        private static ImageCodecInfo _jpegCodec;
        private static EncoderParameters _encoderParams;
        private static int _encoderQuality = -1;

        public static void Start()
        {
            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders())
                if (c.FormatID == ImageFormat.Jpeg.Guid) _jpegCodec = c;
            _thread = new Thread(Loop);
            _thread.IsBackground = true;
            _thread.Name = "capture";
            _thread.Start();
        }

        public static void Stop()
        {
            _stopping = true;
            Signal.Set();
            if (_thread != null) _thread.Join(2000);
            DisposeBuffer(ref _current);
            DisposeBuffer(ref _previous);
            if (_encoderParams != null) _encoderParams.Dispose();
        }

        public static void Enqueue(int id, string[] args)
        {
            Request superseded;
            lock (Gate)
            {
                superseded = _pending;
                _pending = new Request { Id = id, Args = args };
            }
            if (superseded != null && superseded.Id != 0) Program.Respond(superseded.Id, false, Json.Str("superseded"));
            Signal.Set();
        }

        private static void Loop()
        {
            while (true)
            {
                Signal.WaitOne();
                if (_stopping) return;
                Request req;
                lock (Gate)
                {
                    req = _pending;
                    _pending = null;
                }
                if (req == null) continue;

                try
                {
                    Process(req);
                }
                catch (Exception ex)
                {
                    bool locked = Native.IsLocked();
                    Program.Log("capture failed: " + ex.Message + (locked ? " (locked)" : ""));
                    // The next frame must be a full one again.
                    DisposeBuffer(ref _previous);
                    if (req.Id != 0) Program.Respond(req.Id, false, Json.Str(locked ? "locked" : ex.Message));
                }
            }
        }

        // args: monitor maxWidth quality force(0|1) [rx ry rw rh]
        // The optional region (0..1 of the monitor) lets the phone stream just the part it is zoomed
        // into: sharper text, and a much cheaper capture on big or ultrawide displays.
        private static void Process(Request req)
        {
            int monitorIndex = Commands.ParseInt(req.Args, 0);
            int maxWidth = Math.Max(320, Math.Min(3840, Commands.ParseInt(req.Args, 1)));
            int quality = Math.Max(10, Math.Min(95, Commands.ParseInt(req.Args, 2)));
            bool force = Commands.Arg(req.Args, 3) == "1";
            bool hasRegion = req.Args.Length >= 8;
            float rx = hasRegion ? Clamp01(Commands.ParseFloat(req.Args, 4)) : 0f;
            float ry = hasRegion ? Clamp01(Commands.ParseFloat(req.Args, 5)) : 0f;
            float rw = hasRegion ? Clamp01(Commands.ParseFloat(req.Args, 6)) : 1f;
            float rh = hasRegion ? Clamp01(Commands.ParseFloat(req.Args, 7)) : 1f;

            DisplayInfo m = Monitors.Get(monitorIndex);
            int cx = Math.Max(0, Math.Min(m.W - 16, (int)Math.Floor(rx * m.W)));
            int cy = Math.Max(0, Math.Min(m.H - 16, (int)Math.Floor(ry * m.H)));
            int cw = Math.Max(16, Math.Min(m.W - cx, (int)Math.Ceiling(rw * m.W)));
            int ch = Math.Max(16, Math.Min(m.H - cy, (int)Math.Ceiling(rh * m.H)));
            int outW = Math.Min(maxWidth, cw);
            int outH = Math.Max(1, (int)Math.Round(ch * (outW / (double)cw)));

            Stopwatch sw = Stopwatch.StartNew();
            if (_current == null || _current.Width != outW || _current.Height != outH)
            {
                DisposeBuffer(ref _current);
                _current = new DibBuffer(outW, outH);
            }

            IntPtr screen = Native.GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "GetDC failed");
            try
            {
                bool ok;
                if (outW == cw && outH == ch)
                {
                    ok = Native.BitBlt(_current.Hdc, 0, 0, cw, ch, screen, m.X + cx, m.Y + cy, Native.SRCCOPY);
                }
                else
                {
                    // HALFTONE averages source pixels: far more legible than nearest-neighbour when
                    // shrinking a 5K desktop, and still a single pass.
                    Native.SetStretchBltMode(_current.Hdc, Native.HALFTONE);
                    Native.SetBrushOrgEx(_current.Hdc, 0, 0, IntPtr.Zero);
                    ok = Native.StretchBlt(_current.Hdc, 0, 0, outW, outH, screen, m.X + cx, m.Y + cy, cw, ch, Native.SRCCOPY);
                }
                if (!ok) throw new Win32Exception(Marshal.GetLastWin32Error(), "screen copy failed");
            }
            finally
            {
                Native.ReleaseDC(IntPtr.Zero, screen);
            }
            DrawCursor(_current.Hdc, m.X + cx, m.Y + cy, outW / (double)cw);
            Native.GdiFlush();
            long tCopy = sw.ElapsedMilliseconds;

            if (!force && _previous != null && _previous.Width == outW && _previous.Height == outH
                && Native.memcmp(_current.Bits, _previous.Bits, new UIntPtr((ulong)_current.ByteCount)) == 0)
            {
                if (req.Id != 0) Program.Respond(req.Id, true, "{\"unchanged\":true}");
                return;
            }
            long tDiff = sw.ElapsedMilliseconds;

            // Keep this capture as the reference for the next comparison.
            DibBuffer tmp = _previous;
            _previous = _current;
            _current = tmp;

            if (_encoderQuality != quality)
            {
                if (_encoderParams != null) _encoderParams.Dispose();
                _encoderParams = new EncoderParameters(1);
                _encoderParams.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)quality);
                _encoderQuality = quality;
            }

            Jpeg.SetLength(0);
            _previous.Bitmap.Save(Jpeg, _jpegCodec, _encoderParams);
            long tEncode = sw.ElapsedMilliseconds;

            if (Program.Debug)
            {
                Program.Log("frame " + cw + "x" + ch + " -> " + outW + "x" + outH + " " + (Jpeg.Length / 1024) + "KB"
                    + " | copy " + tCopy + "ms diff " + (tDiff - tCopy) + "ms jpeg " + (tEncode - tDiff) + "ms");
            }

            // frame size, captured region (monitor pixels), monitor size
            byte[] header = new byte[32];
            Program.PutInt(header, 0, outW);
            Program.PutInt(header, 4, outH);
            Program.PutInt(header, 8, cx);
            Program.PutInt(header, 12, cy);
            Program.PutInt(header, 16, cw);
            Program.PutInt(header, 20, ch);
            Program.PutInt(header, 24, m.W);
            Program.PutInt(header, 28, m.H);
            Program.Write((byte)'F', req.Id, header, header.Length, Jpeg.GetBuffer(), (int)Jpeg.Length);
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        // Draws the mouse pointer into the frame (GDI screen copies never include it).
        private static void DrawCursor(IntPtr hdc, int originX, int originY, double scale)
        {
            var ci = new Native.CURSORINFO();
            ci.cbSize = Marshal.SizeOf(typeof(Native.CURSORINFO));
            if (!Native.GetCursorInfo(ref ci) || ci.flags != Native.CURSOR_SHOWING || ci.hCursor == IntPtr.Zero) return;

            Native.ICONINFO ii;
            if (!Native.GetIconInfo(ci.hCursor, out ii)) return;
            try
            {
                int native = Native.GetSystemMetrics(13 /* SM_CXCURSOR */);
                // Shrink with the frame, but never below 20px so it stays findable on a phone.
                int size = Math.Max(20, (int)Math.Round(native * Math.Min(1.0, scale * 1.5)));
                double k = size / (double)native;
                int x = (int)Math.Round((ci.ptScreenPos.X - originX) * scale - ii.xHotspot * k);
                int y = (int)Math.Round((ci.ptScreenPos.Y - originY) * scale - ii.yHotspot * k);
                Native.DrawIconEx(hdc, x, y, ci.hCursor, size, size, 0, IntPtr.Zero, Native.DI_NORMAL);
            }
            finally
            {
                // GetIconInfo hands us copies of the cursor bitmaps; leaking them exhausts GDI handles.
                if (ii.hbmMask != IntPtr.Zero) Native.DeleteObject(ii.hbmMask);
                if (ii.hbmColor != IntPtr.Zero) Native.DeleteObject(ii.hbmColor);
            }
        }

        private static void DisposeBuffer(ref DibBuffer buffer)
        {
            if (buffer != null) { buffer.Dispose(); buffer = null; }
        }
    }

    // A top-down 32bpp DIB section selected into a memory DC, also exposed as a GDI+ Bitmap that
    // shares the same pixels (zero-copy JPEG encoding). Dispose releases every GDI handle.
    internal sealed class DibBuffer : IDisposable
    {
        public readonly int Width, Height;
        public readonly IntPtr Hdc, Bits;
        public readonly Bitmap Bitmap;
        private readonly IntPtr _hBitmap, _oldObject;
        private bool _disposed;

        public DibBuffer(int width, int height)
        {
            Width = width;
            Height = height;
            var bi = new Native.BITMAPINFOHEADER();
            bi.biSize = Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
            bi.biWidth = width;
            bi.biHeight = -height; // top-down rows, matching GDI+ scan order
            bi.biPlanes = 1;
            bi.biBitCount = 32;

            Hdc = Native.CreateCompatibleDC(IntPtr.Zero);
            if (Hdc == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "CreateCompatibleDC failed");
            IntPtr bits;
            _hBitmap = Native.CreateDIBSection(Hdc, ref bi, 0, out bits, IntPtr.Zero, 0);
            if (_hBitmap == IntPtr.Zero)
            {
                Native.DeleteDC(Hdc);
                throw new Win32Exception(Marshal.GetLastWin32Error(), "CreateDIBSection failed");
            }
            Bits = bits;
            _oldObject = Native.SelectObject(Hdc, _hBitmap);
            Bitmap = new Bitmap(width, height, width * 4, PixelFormat.Format32bppRgb, bits);
        }

        public long ByteCount { get { return (long)Width * Height * 4; } }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Bitmap.Dispose();
            Native.SelectObject(Hdc, _oldObject);
            Native.DeleteObject(_hBitmap);
            Native.DeleteDC(Hdc);
        }
    }

    // ------------------------------------------------------------------ JSON helpers

    internal static class Json
    {
        public static string Bool(bool b) { return b ? "true" : "false"; }

        public static string Num(float f) { return f.ToString("0.####", CultureInfo.InvariantCulture); }

        public static string Str(string s)
        {
            if (s == null) return "null";
            var sb = new StringBuilder(s.Length + 2);
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }
    }

    // ------------------------------------------------------------------ Win32

    internal static class Native
    {
        public const uint INPUT_MOUSE = 0, INPUT_KEYBOARD = 1;
        public const uint KEYEVENTF_EXTENDEDKEY = 0x0001, KEYEVENTF_KEYUP = 0x0002, KEYEVENTF_UNICODE = 0x0004;
        public const uint MOUSEEVENTF_MOVE = 0x0001, MOUSEEVENTF_LEFTDOWN = 0x0002, MOUSEEVENTF_LEFTUP = 0x0004,
            MOUSEEVENTF_RIGHTDOWN = 0x0008, MOUSEEVENTF_RIGHTUP = 0x0010, MOUSEEVENTF_MIDDLEDOWN = 0x0020,
            MOUSEEVENTF_MIDDLEUP = 0x0040, MOUSEEVENTF_WHEEL = 0x0800, MOUSEEVENTF_HWHEEL = 0x1000;
        public static readonly IntPtr HWND_BROADCAST = new IntPtr(0xFFFF);
        public const uint WM_SYSCOMMAND = 0x0112;
        public const int SC_MONITORPOWER = 0xF170;
        public const uint ES_DISPLAY_REQUIRED = 0x00000002;
        public const int CURSOR_SHOWING = 0x00000001;
        public const int DI_NORMAL = 0x0003;
        public const uint SRCCOPY = 0x00CC0020;
        public const int HALFTONE = 4;

        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER
        {
            public int biSize; public int biWidth; public int biHeight; public short biPlanes; public short biBitCount;
            public int biCompression; public int biSizeImage; public int biXPelsPerMeter; public int biYPelsPerMeter;
            public int biClrUsed; public int biClrImportant;
        }

        [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr hWnd, IntPtr hdc);
        [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);
        [DllImport("gdi32.dll", SetLastError = true)] public static extern bool BitBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, uint rop);
        [DllImport("gdi32.dll", SetLastError = true)] public static extern bool StretchBlt(IntPtr dst, int x, int y, int w, int h, IntPtr src, int sx, int sy, int sw, int sh, uint rop);
        [DllImport("gdi32.dll")] public static extern int SetStretchBltMode(IntPtr hdc, int mode);
        [DllImport("gdi32.dll")] public static extern bool SetBrushOrgEx(IntPtr hdc, int x, int y, IntPtr prev);
        [DllImport("gdi32.dll", SetLastError = true)] public static extern IntPtr CreateCompatibleDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr hdc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr hdc, IntPtr obj);
        [DllImport("gdi32.dll", SetLastError = true)] public static extern IntPtr CreateDIBSection(IntPtr hdc, ref BITMAPINFOHEADER bmi, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll")] public static extern bool GdiFlush();

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT { public uint type; public InputUnion U; }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT { public int dx; public int dy; public uint mouseData; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT { public ushort wVk; public ushort wScan; public uint dwFlags; public uint time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct MONITORINFOEX
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct CURSORINFO { public int cbSize; public int flags; public IntPtr hCursor; public POINT ptScreenPos; }

        [StructLayout(LayoutKind.Sequential)]
        public struct ICONINFO { public bool fIcon; public int xHotspot; public int yHotspot; public IntPtr hbmMask; public IntPtr hbmColor; }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        public struct LUID { public uint LowPart; public int HighPart; }

        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        public struct TOKEN_PRIVILEGES { public int PrivilegeCount; public LUID Luid; public uint Attributes; }

        public delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdc, ref RECT rect, IntPtr data);

        [DllImport("user32.dll", SetLastError = true)] public static extern uint SendInput(uint count, INPUT[] inputs, int size);
        [DllImport("user32.dll")] public static extern uint MapVirtualKeyW(uint code, uint mapType);
        [DllImport("user32.dll")] public static extern short VkKeyScanW(char ch);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool LockWorkStation();
        [DllImport("user32.dll")] public static extern bool PostMessageW(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc proc, IntPtr data);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool GetMonitorInfoW(IntPtr hMonitor, ref MONITORINFOEX info);
        [DllImport("user32.dll")] public static extern bool GetCursorInfo(ref CURSORINFO info);
        [DllImport("user32.dll")] public static extern bool GetIconInfo(IntPtr hIcon, out ICONINFO info);
        [DllImport("user32.dll")] public static extern bool DrawIconEx(IntPtr hdc, int x, int y, IntPtr hIcon, int cx, int cy, int step, IntPtr brush, int flags);
        [DllImport("user32.dll")] public static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
        [DllImport("user32.dll")] public static extern bool CloseDesktop(IntPtr desktop);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool GetUserObjectInformationW(IntPtr obj, int index, StringBuilder info, int length, out int needed);
        [DllImport("user32.dll")] private static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] private static extern bool SetProcessDpiAwarenessContext(IntPtr value);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);
        [DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint flags);
        [DllImport("kernel32.dll")] private static extern IntPtr GetCurrentProcess();
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
        [DllImport("powrprof.dll", SetLastError = true)] public static extern bool SetSuspendState(bool hibernate, bool force, bool wakeupEventsDisabled);
        [DllImport("advapi32.dll", SetLastError = true)] private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);
        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)] private static extern bool LookupPrivilegeValueW(string system, string name, out LUID luid);
        [DllImport("advapi32.dll", SetLastError = true)] private static extern bool AdjustTokenPrivileges(IntPtr token, bool disableAll, ref TOKEN_PRIVILEGES state, int length, IntPtr previous, IntPtr returnLength);
        [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] public static extern int memcmp(IntPtr a, IntPtr b, UIntPtr count);

        public static void MakeDpiAware()
        {
            // Per-monitor v2 so capture, cursor and SetCursorPos all use physical pixels.
            try
            {
                if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return;
            }
            catch (EntryPointNotFoundException) { }
            SetProcessDPIAware();
        }

        // The lock screen, UAC prompts and the screensaver run on a different input desktop
        // that a normal user process cannot open.
        public static bool IsLocked()
        {
            IntPtr desk = OpenInputDesktop(0, false, 0x0001 /* DESKTOP_READOBJECTS */);
            if (desk == IntPtr.Zero) return true;
            try
            {
                var name = new StringBuilder(256);
                int needed;
                if (!GetUserObjectInformationW(desk, 2 /* UOI_NAME */, name, name.Capacity * 2, out needed)) return false;
                return !string.Equals(name.ToString(), "Default", StringComparison.OrdinalIgnoreCase);
            }
            finally { CloseDesktop(desk); }
        }

        public static void EnablePrivilege(string privilege)
        {
            IntPtr token;
            if (!OpenProcessToken(GetCurrentProcess(), 0x0020 /* ADJUST_PRIVILEGES */ | 0x0008 /* QUERY */, out token))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                var tp = new TOKEN_PRIVILEGES();
                tp.PrivilegeCount = 1;
                tp.Attributes = 0x00000002; // SE_PRIVILEGE_ENABLED
                if (!LookupPrivilegeValueW(null, privilege, out tp.Luid)) throw new Win32Exception(Marshal.GetLastWin32Error());
                if (!AdjustTokenPrivileges(token, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero)) throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            finally { CloseHandle(token); }
        }
    }
}
