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
//
// Screen capture uses DXGI desktop duplication with a GPU downscale, and GDI where duplication is not
// available (RDP, lock screen / UAC prompt, unsupported drivers). CTRL_CAPTURE=gdi forces GDI.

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
            if (cmd.StartsWith("apps.", StringComparison.Ordinal))
            {
                // Shell work (listing the Start menu, icons) is slow and wants an STA thread of its own.
                Apps.Enqueue(id, cmd, argv);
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
    //
    // Two backends produce the same frames:
    //   DXGI desktop duplication (preferred): the GPU keeps a copy of the desktop image up to date (only the
    //     areas that changed are copied), a pixel shader area-averages the requested region down to the
    //     frame size, and only that small image is read back. "Nothing changed" comes from the duplication
    //     API itself (no new frame, or no dirty rectangle inside the region), so a still screen costs next
    //     to nothing; a frame that still comes out identical to the last one sent (apps re-presenting
    //     unchanged windows) is caught by comparing the small image.
    //   GDI StretchBlt (fallback): RDP sessions, drivers without duplication, the lock screen / UAC prompt,
    //     displays switched off, the moment around a mode change, or CTRL_CAPTURE=gdi. Change detection is
    //     a memcmp.

    internal static class Capture
    {
        private sealed class Request
        {
            public int Id;
            public string[] Args;
        }

        // One capture request, resolved against the current monitor layout.
        private sealed class Job
        {
            public int Id, Quality;
            public bool Force;
            public DisplayInfo Monitor;
            public int X, Y, W, H; // captured region, monitor pixels
            public int OutW, OutH; // frame size

            public bool SameShape(Job other)
            {
                return other != null && other.Monitor.Name == Monitor.Name && other.X == X && other.Y == Y
                    && other.W == W && other.H == H && other.OutW == OutW && other.OutH == OutH;
            }
        }

        // The pointer as drawn into a frame; Handle is zero when it is hidden or outside the frame.
        private struct CursorMark
        {
            public IntPtr Handle;
            public int X, Y, Size;

            public bool Same(CursorMark o)
            {
                return o.Handle == Handle && o.X == X && o.Y == Y && o.Size == Size;
            }
        }

        private const int IdleReleaseMs = 15000; // free the duplication, GPU textures and DIBs when nobody watches
        private const int MaxRetryMs = 30000;    // longest GDI-only stretch while duplication keeps failing
        private const int StableMs = 2000;       // a duplication working this long ends a failure streak

        private static readonly object Gate = new object();
        private static readonly AutoResetEvent Signal = new AutoResetEvent(false);
        private static Request _pending;
        private static volatile bool _stopping;
        private static Thread _thread;
        private static bool _gdiOnly;

        // DXGI path. Owned by the capture thread, like everything below.
        private static Duplication _dup;
        private static string _dupFailedFor;  // monitor whose duplication failed last
        private static int _dupFailures;      // consecutive failures, for the retry backoff
        private static long _dupRetryAt;      // Clock time (ms) before which GDI is used for _dupFailedFor
        private static long _dupOpenedAt;     // Clock time (ms) the current duplication was (re)opened
        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static Job _sentJob;          // shape of the last duplication frame the phone got (null = send one)
        private static CursorMark _sentCursor;

        // Two reusable DIB sections: _current receives the new frame (GDI StretchBlts the screen straight
        // into it, the duplication path reads its GPU result back into it), _previous keeps the last frame
        // sent, i.e. what the phone shows. Nothing is allocated per frame.
        private static DibBuffer _current, _previous;
        private static readonly MemoryStream Jpeg = new MemoryStream(512 * 1024);
        private static ImageCodecInfo _jpegCodec;
        private static EncoderParameters _encoderParams;
        private static int _encoderQuality = -1;

        public static void Start()
        {
            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders())
                if (c.FormatID == ImageFormat.Jpeg.Guid) _jpegCodec = c;
            _gdiOnly = string.Equals(Environment.GetEnvironmentVariable("CTRL_CAPTURE"), "gdi", StringComparison.OrdinalIgnoreCase);
            if (_gdiOnly) Program.Log("CTRL_CAPTURE=gdi: desktop duplication disabled");
            else DisplayPower.Start();
            _thread = new Thread(Loop);
            _thread.IsBackground = true;
            _thread.Name = "capture";
            _thread.Start();
        }

        public static void Stop()
        {
            _stopping = true;
            Signal.Set();
            // The capture thread releases its GPU and GDI resources itself on the way out.
            if (_thread != null) _thread.Join(2000);
            DisplayPower.Stop();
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
            try
            {
                while (true)
                {
                    bool holding = _dup != null || _current != null || _previous != null;
                    if (!Signal.WaitOne(holding ? IdleReleaseMs : Timeout.Infinite))
                    {
                        ReleaseAll("idle");
                        continue;
                    }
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
                        _sentJob = null;
                        if (req.Id != 0) Program.Respond(req.Id, false, Json.Str(locked ? "locked" : ex.Message));
                    }
                }
            }
            finally
            {
                // D3D objects are released by the thread that used them.
                ReleaseAll("exit");
                if (_encoderParams != null) _encoderParams.Dispose();
                _encoderParams = null;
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
            var job = new Job();
            job.Id = req.Id;
            job.Quality = quality;
            job.Force = force;
            job.Monitor = m;
            job.X = Math.Max(0, Math.Min(m.W - 16, (int)Math.Floor(rx * m.W)));
            job.Y = Math.Max(0, Math.Min(m.H - 16, (int)Math.Floor(ry * m.H)));
            job.W = Math.Max(16, Math.Min(m.W - job.X, (int)Math.Ceiling(rw * m.W)));
            job.H = Math.Max(16, Math.Min(m.H - job.Y, (int)Math.Ceiling(rh * m.H)));
            job.OutW = Math.Min(maxWidth, job.W);
            job.OutH = Math.Max(1, (int)Math.Round(job.H * (job.OutW / (double)job.W)));

            Stopwatch sw = Stopwatch.StartNew();
            if (!_gdiOnly && CaptureDuplication(job, sw)) return;
            CaptureGdi(job, sw);
        }

        // Answers the request through DXGI desktop duplication. Returns false when that is not possible
        // right now (unsupported, secure desktop, no image yet, a failure) and GDI has to take it.
        private static bool CaptureDuplication(Job job, Stopwatch sw)
        {
            DisplayInfo m = job.Monitor;
            // With the displays off DWM may stop composing, and the duplication would keep offering its
            // last image as the current one. GDI shows there whatever it always showed.
            if (DisplayPower.Off)
            {
                DropDuplication("displays off");
                return false;
            }
            bool touched = false;
            for (int attempt = 0; ; attempt++)
            {
                if (_dup != null && !_dup.Shows(m)) DropDuplication("display changed");
                if (_dup == null && !OpenDuplication(m)) return false;
                try
                {
                    if (_dup.Update(job.X, job.Y, job.W, job.H, out touched)) break;
                    // The first image did not arrive in time (DWM is not composing this output).
                    DropDuplication("no desktop image");
                    Backoff(m.Name, false);
                    return false;
                }
                catch (Exception ex)
                {
                    // ACCESS_LOST (mode change, desktop switch, full-screen app) usually recovers at once and
                    // needs only a new duplication on the same device; other losses need a new device.
                    bool now = Backoff(m.Name, IsLost(ex)) && attempt == 0;
                    if (now && IsAccessLost(ex) && ReopenDuplication(m, ex.Message)) continue;
                    DropDuplication(ex.Message);
                    if (!now) return false;
                }
            }
            long tAcquire = sw.ElapsedTicks;

            // A pointer drawn in software is already part of the duplicated image; don't add a second one.
            CursorMark cursor = _dup.PointerSeparate ? LocateCursor(job) : new CursorMark();
            if (!job.Force && !touched && job.SameShape(_sentJob) && cursor.Same(_sentCursor))
            {
                NoteSuccess();
                if (job.Id != 0) Program.Respond(job.Id, true, "{\"unchanged\":true}");
                return true;
            }

            EnsureBuffer(ref _current, job.OutW, job.OutH);
            try
            {
                _dup.Render(job.X, job.Y, job.W, job.H, _current);
            }
            catch (Exception ex)
            {
                DropDuplication(ex.Message);
                Backoff(m.Name, IsLost(ex));
                return false;
            }
            DrawCursor(_current.Hdc, cursor);
            Native.GdiFlush();
            long tCopy = sw.ElapsedTicks;
            NoteSuccess();

            // Apps that re-present a whole window make all of it "dirty" even where nothing moved. The
            // small frame is cheap to compare; an identical one is not worth encoding and sending.
            if (!job.Force && job.SameShape(_sentJob) && SameAsPrevious())
            {
                _sentCursor = cursor;
                if (job.Id != 0) Program.Respond(job.Id, true, "{\"unchanged\":true}");
                return true;
            }
            long tDiff = sw.ElapsedTicks;

            // _previous always holds the pixels the phone has, whichever backend produced them.
            DibBuffer tmp = _previous;
            _previous = _current;
            _current = tmp;
            _sentJob = null;
            SendFrame(job, _previous, sw, "dxgi", tCopy, "(acquire " + Ms(tAcquire) + "ms) diff " + Ms(tDiff - tCopy) + "ms ");
            _sentJob = job;
            _sentCursor = cursor;
            return true;
        }

        private static bool SameAsPrevious()
        {
            return _previous != null && _previous.Width == _current.Width && _previous.Height == _current.Height
                && Native.memcmp(_current.Bits, _previous.Bits, new UIntPtr((ulong)_current.ByteCount)) == 0;
        }

        private static bool OpenDuplication(DisplayInfo m)
        {
            if (m.Name == _dupFailedFor && Clock.ElapsedMilliseconds < _dupRetryAt) return false;
            // The lock screen and UAC prompts deny duplication; GDI reports "locked" for those.
            if (Native.IsLocked()) return false;
            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                _dup = Duplication.Open(m);
            }
            catch (Exception ex)
            {
                Program.Log("desktop duplication unavailable for " + m.Name + ": " + ex.Message);
                Backoff(m.Name, false);
                return false;
            }
            _sentJob = null;
            _dupOpenedAt = Clock.ElapsedMilliseconds;
            Program.Log("desktop duplication of " + m.Name + " ready in " + sw.ElapsedMilliseconds + " ms (" + _dup.Describe() + ")");
            return true;
        }

        // A new duplication on the device we already have. _sentJob stays: the first image after this
        // counts as changed everywhere, and the frame comparison still spares the phone an identical frame.
        private static bool ReopenDuplication(DisplayInfo m, string reason)
        {
            if (Native.IsLocked()) return false; // GDI reports "locked"
            Stopwatch sw = Stopwatch.StartNew();
            try
            {
                _dup.Reopen();
            }
            catch (Exception ex)
            {
                Program.Log("reopening the desktop duplication of " + m.Name + " failed: " + ex.Message);
                return false;
            }
            _dupOpenedAt = Clock.ElapsedMilliseconds;
            Program.Log("desktop duplication of " + m.Name + " reopened in " + sw.ElapsedMilliseconds + " ms after: " + reason);
            return true;
        }

        private static void DropDuplication(string reason)
        {
            if (_dup == null) return;
            Program.Log("desktop duplication released: " + reason);
            _dup.Dispose();
            _dup = null;
            _sentJob = null;
        }

        // Counts a failure and decides when duplication is tried again. GDI takes over for a while, longer
        // while duplication keeps failing (RDP, unsupported drivers) so the retries stay cheap. A lost
        // duplication may come back at once, but only twice in a row; returns whether that is now.
        private static bool Backoff(string monitor, bool immediate)
        {
            if (monitor != _dupFailedFor) _dupFailures = 0;
            _dupFailures++;
            _dupFailedFor = monitor;
            int delay = immediate && _dupFailures <= 2 ? 0 : Math.Min(MaxRetryMs, 1000 << Math.Min(5, _dupFailures - 1));
            _dupRetryAt = Clock.ElapsedMilliseconds + delay;
            if (delay > 0) Program.Log("using GDI capture for " + (delay / 1000) + " s");
            return delay == 0;
        }

        // A duplication that keeps working for a while ends the failure streak. One that is lost again
        // soon after (re)opening keeps counting, so an output that keeps flapping (full-screen toggling,
        // virtual displays) backs off to GDI instead of being rebuilt on every request.
        private static void NoteSuccess()
        {
            if (_dupFailures > 0 && Clock.ElapsedMilliseconds - _dupOpenedAt >= StableMs) _dupFailures = 0;
        }

        private static bool IsLost(Exception ex)
        {
            var dx = ex as DxgiException;
            return dx != null && dx.Lost;
        }

        private static bool IsAccessLost(Exception ex)
        {
            var dx = ex as DxgiException;
            return dx != null && dx.Code == Dx.DXGI_ERROR_ACCESS_LOST;
        }

        // GDI fallback: StretchBlt the region straight into a DIB section, memcmp against the last frame.
        private static void CaptureGdi(Job job, Stopwatch sw)
        {
            DisplayInfo m = job.Monitor;
            EnsureBuffer(ref _current, job.OutW, job.OutH);

            IntPtr screen = Native.GetDC(IntPtr.Zero);
            if (screen == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error(), "GetDC failed");
            try
            {
                bool ok;
                if (job.OutW == job.W && job.OutH == job.H)
                {
                    ok = Native.BitBlt(_current.Hdc, 0, 0, job.W, job.H, screen, m.X + job.X, m.Y + job.Y, Native.SRCCOPY);
                }
                else
                {
                    // HALFTONE averages source pixels: far more legible than nearest-neighbour when
                    // shrinking a 5K desktop, and still a single pass.
                    Native.SetStretchBltMode(_current.Hdc, Native.HALFTONE);
                    Native.SetBrushOrgEx(_current.Hdc, 0, 0, IntPtr.Zero);
                    ok = Native.StretchBlt(_current.Hdc, 0, 0, job.OutW, job.OutH, screen, m.X + job.X, m.Y + job.Y, job.W, job.H, Native.SRCCOPY);
                }
                if (!ok) throw new Win32Exception(Marshal.GetLastWin32Error(), "screen copy failed");
            }
            finally
            {
                Native.ReleaseDC(IntPtr.Zero, screen);
            }
            DrawCursor(_current.Hdc, LocateCursor(job));
            Native.GdiFlush();
            long tCopy = sw.ElapsedTicks;

            if (!job.Force && _previous != null && _previous.Width == job.OutW && _previous.Height == job.OutH
                && Native.memcmp(_current.Bits, _previous.Bits, new UIntPtr((ulong)_current.ByteCount)) == 0)
            {
                if (job.Id != 0) Program.Respond(job.Id, true, "{\"unchanged\":true}");
                return;
            }
            long tDiff = sw.ElapsedTicks;

            // Keep this capture as the reference for the next comparison.
            DibBuffer tmp = _previous;
            _previous = _current;
            _current = tmp;
            _sentJob = null; // the duplication's "unchanged" reference is stale now
            SendFrame(job, _previous, sw, "gdi", tCopy, "diff " + Ms(tDiff - tCopy) + "ms ");
        }

        private static void SendFrame(Job job, DibBuffer image, Stopwatch sw, string path, long tCopy, string detail)
        {
            if (_encoderQuality != job.Quality)
            {
                if (_encoderParams != null) _encoderParams.Dispose();
                _encoderParams = new EncoderParameters(1);
                _encoderParams.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, (long)job.Quality);
                _encoderQuality = job.Quality;
            }

            long tStart = sw.ElapsedTicks;
            Jpeg.SetLength(0);
            image.Bitmap.Save(Jpeg, _jpegCodec, _encoderParams);
            long tEncode = sw.ElapsedTicks;

            if (Program.Debug)
            {
                Program.Log("frame " + path + " " + job.W + "x" + job.H + " -> " + job.OutW + "x" + job.OutH + " " + (Jpeg.Length / 1024) + "KB"
                    + " | copy " + Ms(tCopy) + "ms " + detail + "jpeg " + Ms(tEncode - tStart) + "ms");
            }

            // frame size, captured region (monitor pixels), monitor size
            byte[] header = new byte[32];
            Program.PutInt(header, 0, job.OutW);
            Program.PutInt(header, 4, job.OutH);
            Program.PutInt(header, 8, job.X);
            Program.PutInt(header, 12, job.Y);
            Program.PutInt(header, 16, job.W);
            Program.PutInt(header, 20, job.H);
            Program.PutInt(header, 24, job.Monitor.W);
            Program.PutInt(header, 28, job.Monitor.H);
            Program.Write((byte)'F', job.Id, header, header.Length, Jpeg.GetBuffer(), (int)Jpeg.Length);
        }

        private static string Ms(long ticks)
        {
            return (ticks * 1000.0 / Stopwatch.Frequency).ToString("0.0", CultureInfo.InvariantCulture);
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        // Where the mouse pointer goes in this frame (GDI screen copies leave it out, and so does the
        // duplication image unless the pointer is drawn in software).
        private static CursorMark LocateCursor(Job job)
        {
            var mark = new CursorMark();
            var ci = new Native.CURSORINFO();
            ci.cbSize = Marshal.SizeOf(typeof(Native.CURSORINFO));
            if (!Native.GetCursorInfo(ref ci) || ci.flags != Native.CURSOR_SHOWING || ci.hCursor == IntPtr.Zero) return mark;

            Native.ICONINFO ii;
            if (!Native.GetIconInfo(ci.hCursor, out ii)) return mark;
            // GetIconInfo hands us copies of the cursor bitmaps; leaking them exhausts GDI handles.
            if (ii.hbmMask != IntPtr.Zero) Native.DeleteObject(ii.hbmMask);
            if (ii.hbmColor != IntPtr.Zero) Native.DeleteObject(ii.hbmColor);

            double scale = job.OutW / (double)job.W;
            int native = Native.GetSystemMetrics(13 /* SM_CXCURSOR */);
            // Shrink with the frame, but never below 20px so it stays findable on a phone.
            int size = Math.Max(20, (int)Math.Round(native * Math.Min(1.0, scale * 1.5)));
            double k = size / (double)native;
            int x = (int)Math.Round((ci.ptScreenPos.X - job.Monitor.X - job.X) * scale - ii.xHotspot * k);
            int y = (int)Math.Round((ci.ptScreenPos.Y - job.Monitor.Y - job.Y) * scale - ii.yHotspot * k);
            if (x >= job.OutW || y >= job.OutH || x + size <= 0 || y + size <= 0) return mark; // not in this frame

            mark.Handle = ci.hCursor;
            mark.X = x;
            mark.Y = y;
            mark.Size = size;
            return mark;
        }

        private static void DrawCursor(IntPtr hdc, CursorMark mark)
        {
            if (mark.Handle == IntPtr.Zero) return;
            Native.DrawIconEx(hdc, mark.X, mark.Y, mark.Handle, mark.Size, mark.Size, 0, IntPtr.Zero, Native.DI_NORMAL);
        }

        private static void EnsureBuffer(ref DibBuffer buffer, int width, int height)
        {
            if (buffer != null && buffer.Width == width && buffer.Height == height) return;
            DisposeBuffer(ref buffer);
            buffer = new DibBuffer(width, height);
        }

        private static void DisposeBuffer(ref DibBuffer buffer)
        {
            if (buffer != null) { buffer.Dispose(); buffer = null; }
        }

        private static void ReleaseAll(string reason)
        {
            DropDuplication(reason);
            DisposeBuffer(ref _current);
            DisposeBuffer(ref _previous);
        }
    }

    // DXGI desktop duplication of one monitor, plus the Direct3D 11 pipeline that turns its desktop image
    // into small frames: copy what changed in the new image (GPU) -> area-average the region down to the
    // frame size (pixel shader) -> staging texture -> CPU. COM objects the code calls into are runtime
    // callable wrappers; everything else is a raw interface pointer with exactly one owning field.
    // Dispose releases all of them.
    internal sealed class Duplication : IDisposable
    {
        private const int FirstFrameTimeoutMs = 250;
        private const int SdrWhiteRefreshMs = 1000; // the SDR brightness slider can move while we stream
        private const int MaxCopyRects = 128;       // more changed areas than this: one full copy instead
        private static readonly int MoveRectBytes = Marshal.SizeOf(typeof(DXGI_OUTDUPL_MOVE_RECT));
        private static readonly int RectBytes = Marshal.SizeOf(typeof(Native.RECT));
        private static readonly int[] DuplicationFormats = { Dx.DXGI_FORMAT_R16G16B16A16_FLOAT, Dx.DXGI_FORMAT_B8G8R8A8_UNORM };
        private static readonly Guid TextureIid = typeof(ID3D11Texture2D).GUID;

        public readonly string DeviceName; // GDI name of the monitor, e.g. \\.\DISPLAY1
        public readonly int Width, Height; // desktop size of the monitor (rotation applied)
        private string _adapter = "?";
        private Native.LUID _adapterLuid;
        private int _rotation;             // DXGI_MODE_ROTATION of the desktop image
        private int _outputFormat;         // image format the duplication announced (for Describe)
        private bool _hdr;                 // our desktop copy is FP16 scRGB (linear, 1.0 = 80 nits)
        private float _sdrWhite;           // brightness of SDR white on the display, in scRGB units
        private int _sdrCheckedAt;         // Environment.TickCount of the last SDR white query

        private ID3D11Device _device;
        private ID3D11DeviceContext _context;
        private IDXGIOutputDuplication _dupl;
        private IntPtr _vs, _ps, _params;               // shaders + their constant buffer
        private IntPtr _desk, _deskView;                // our copy of the desktop image + shader view
        private int _deskFormat;                        // DXGI_FORMAT of _desk, 0 while there is none
        private IntPtr _target, _targetView, _staging;  // frame-sized render target + CPU-readable copy
        private int _targetW, _targetH;
        private bool _haveImage;                        // _desk holds the duplication's latest image
        private bool _pointerSeparate = true;           // last pointer report: visible and not in the image
        private Native.RECT[] _dirty = new Native.RECT[32];
        private DXGI_OUTDUPL_MOVE_RECT[] _moves = new DXGI_OUTDUPL_MOVE_RECT[8];
        private int _dirtyCount, _moveCount;            // this frame's rectangles, desktop image texels

        private Duplication(DisplayInfo m)
        {
            DeviceName = m.Name;
            Width = m.W;
            Height = m.H;
        }

        public static Duplication Open(DisplayInfo m)
        {
            var d = new Duplication(m);
            try
            {
                d.Init();
                return d;
            }
            catch
            {
                d.Dispose();
                throw;
            }
        }

        public bool Shows(DisplayInfo m)
        {
            return m.Name == DeviceName && m.W == Width && m.H == Height;
        }

        public string Describe()
        {
            string turn = _rotation == 2 ? ", rotated 90" : _rotation == 3 ? ", rotated 180" : _rotation == 4 ? ", rotated 270" : "";
            string hdr = _outputFormat == Dx.DXGI_FORMAT_R16G16B16A16_FLOAT ? ", HDR with SDR white at " + Math.Round(_sdrWhite * 80) + " nits" : "";
            return Width + "x" + Height + turn + hdr + " on " + _adapter;
        }

        // Whether the mouse pointer is separate from the duplicated image, i.e. still has to be drawn into
        // frames. Not when Windows draws it in software (Magnifier, pointer trails, large accessibility
        // pointers, some drivers while dragging): then it is part of the image already.
        public bool PointerSeparate { get { return _pointerSeparate; } }

        // Reads the display's SDR white level (Settings > Display > HDR > SDR content brightness). Without
        // it an HDR image cannot be mapped back to what the user sees, so a first read must succeed.
        // Returns whether the level changed.
        private bool RefreshSdrWhite(bool required)
        {
            _sdrCheckedAt = Environment.TickCount;
            float level = DisplayConfig.SdrWhiteLevel(DeviceName);
            if (level > 0f)
            {
                bool changed = _sdrWhite > 0f && Math.Abs(level - _sdrWhite) > 0.001f;
                if (changed) Program.Log(DeviceName + " SDR white level now " + Math.Round(level * 80) + " nits");
                _sdrWhite = level;
                return changed;
            }
            if (required || _sdrWhite <= 0f)
                throw new DxgiException(Dx.DXGI_ERROR_UNSUPPORTED, "reading the SDR white level of HDR display " + DeviceName);
            return false;
        }

        private void Init()
        {
            IDXGIFactory1 factory = null;
            IDXGIAdapter1 adapter = null;
            IDXGIOutput output = null;
            try
            {
                LocateOutput(out factory, out adapter, out output);
                DXGI_ADAPTER_DESC1 ad;
                if (adapter.GetDesc1(out ad) >= 0)
                {
                    _adapter = ad.Description;
                    _adapterLuid = ad.AdapterLuid;
                }

                // The device must live on the adapter that drives this output, or duplication refuses.
                int level;
                Dx.Check(Dx.D3D11CreateDevice(adapter, 0 /* D3D_DRIVER_TYPE_UNKNOWN */, IntPtr.Zero, Dx.D3D11_CREATE_DEVICE_BGRA_SUPPORT,
                    Dx.FeatureLevels, Dx.FeatureLevels.Length, Dx.D3D11_SDK_VERSION, out _device, out level, out _context), "D3D11CreateDevice");
                Duplicate(output);

                byte[] vs, ps;
                ScaleShader.Get(out vs, out ps);
                Dx.Check(_device.CreateVertexShader(vs, new IntPtr(vs.Length), IntPtr.Zero, out _vs), "CreateVertexShader");
                Dx.Check(_device.CreatePixelShader(ps, new IntPtr(ps.Length), IntPtr.Zero, out _ps), "CreatePixelShader");
                var bd = new D3D11_BUFFER_DESC();
                bd.ByteWidth = Marshal.SizeOf(typeof(ScaleParams));
                bd.Usage = Dx.D3D11_USAGE_DEFAULT;
                bd.BindFlags = Dx.D3D11_BIND_CONSTANT_BUFFER;
                Dx.Check(_device.CreateBuffer(ref bd, IntPtr.Zero, out _params), "CreateBuffer");
            }
            finally
            {
                // `output` is the wrapper that was also cast to IDXGIOutput5/1; one release frees them all.
                Dx.Release(ref output);
                Dx.Release(ref adapter);
                Dx.Release(ref factory);
            }
        }

        // ACCESS_LOST (a mode change, a desktop switch, a full-screen app starting or ending) ends only the
        // duplication. The new one goes on the same device, and shaders, buffers and textures stay; our
        // desktop copy is refilled in full from the first new image.
        public void Reopen()
        {
            Dx.Release(ref _dupl);
            _haveImage = false;
            _pointerSeparate = true;
            IDXGIFactory1 factory = null;
            IDXGIAdapter1 adapter = null;
            IDXGIOutput output = null;
            try
            {
                LocateOutput(out factory, out adapter, out output);
                DXGI_ADAPTER_DESC1 ad;
                if (adapter.GetDesc1(out ad) < 0 || ad.AdapterLuid.LowPart != _adapterLuid.LowPart || ad.AdapterLuid.HighPart != _adapterLuid.HighPart)
                    throw new DxgiException(Dx.DXGI_ERROR_ACCESS_LOST, "finding " + DeviceName + " on the same graphics adapter");
                Duplicate(output);
            }
            finally
            {
                Dx.Release(ref output);
                Dx.Release(ref adapter);
                Dx.Release(ref factory);
            }
        }

        // The DXGI output that shows this monitor, at the size we expect, and its adapter. A new factory
        // every time: a factory's adapters and outputs are a snapshot of the layout when it was created.
        // The caller releases all three, also when this throws.
        private void LocateOutput(out IDXGIFactory1 factory, out IDXGIAdapter1 adapter, out IDXGIOutput output)
        {
            adapter = null;
            output = null;
            Guid iid = typeof(IDXGIFactory1).GUID;
            Dx.Check(Dx.CreateDXGIFactory1(ref iid, out factory), "CreateDXGIFactory1");
            DXGI_OUTPUT_DESC od;
            if (!FindOutput(factory, out adapter, out output, out od))
                throw new DxgiException(Dx.DXGI_ERROR_NOT_FOUND, "finding the DXGI output of " + DeviceName);
            int ow = od.DesktopCoordinates.Right - od.DesktopCoordinates.Left;
            int oh = od.DesktopCoordinates.Bottom - od.DesktopCoordinates.Top;
            if (ow != Width || oh != Height)
                throw new DxgiException(Dx.DXGI_ERROR_ACCESS_LOST, "matching " + DeviceName + " (" + ow + "x" + oh + " vs " + Width + "x" + Height + ")");
        }

        // Starts duplicating the output on our device and reads how its images are oriented and encoded.
        private void Duplicate(IDXGIOutput output)
        {
            // On an HDR display the plain DuplicateOutput image keeps the SDR brightness boost and comes
            // out washed out, so take the FP16 scRGB image (Windows 10 1703+) and convert it.
            var output5 = output as IDXGIOutput5;
            if (output5 != null)
                Dx.Check(output5.DuplicateOutput1(_device, 0, DuplicationFormats.Length, DuplicationFormats, out _dupl), "DuplicateOutput1");
            else
                Dx.Check(((IDXGIOutput1)output).DuplicateOutput(_device, out _dupl), "DuplicateOutput");
            DXGI_OUTDUPL_DESC dd;
            _dupl.GetDesc(out dd);
            _rotation = dd.Rotation;
            // What the images will most likely be. Each image's own format decides how it is read
            // (PrepareDesktopCopy sets _hdr); an HDR display needs its SDR white level either way.
            _outputFormat = dd.Format;
            if (dd.Format == Dx.DXGI_FORMAT_R16G16B16A16_FLOAT) RefreshSdrWhite(true);
        }

        private bool FindOutput(IDXGIFactory1 factory, out IDXGIAdapter1 adapter, out IDXGIOutput output, out DXGI_OUTPUT_DESC desc)
        {
            for (int a = 0; ; a++)
            {
                IDXGIAdapter1 candidate;
                if (factory.EnumAdapters1(a, out candidate) < 0) break; // DXGI_ERROR_NOT_FOUND: no more adapters
                for (int o = 0; ; o++)
                {
                    IDXGIOutput op;
                    if (candidate.EnumOutputs(o, out op) < 0) break;
                    if (op.GetDesc(out desc) >= 0 && desc.AttachedToDesktop != 0
                        && string.Equals(desc.DeviceName, DeviceName, StringComparison.OrdinalIgnoreCase))
                    {
                        adapter = candidate;
                        output = op;
                        return true;
                    }
                    Dx.Release(ref op);
                }
                Dx.Release(ref candidate);
            }
            adapter = null;
            output = null;
            desc = new DXGI_OUTPUT_DESC();
            return false;
        }

        // Pulls the newest desktop image, if there is one, into our copy. `touched` says whether anything
        // inside the region [x, x+w) x [y, y+h) changed since the previous call. Returns false only when
        // there is still no image at all.
        public bool Update(int x, int y, int w, int h, out bool touched)
        {
            touched = false;
            int start = Environment.TickCount;
            while (true)
            {
                int timeout = _haveImage ? 0 : Math.Max(0, FirstFrameTimeoutMs - unchecked(Environment.TickCount - start));
                DXGI_OUTDUPL_FRAME_INFO info;
                IntPtr resource;
                int hr = _dupl.AcquireNextFrame(timeout, out info, out resource);
                if (hr == Dx.DXGI_ERROR_WAIT_TIMEOUT) break; // nothing new on screen
                Dx.Check(hr, "AcquireNextFrame");
                try
                {
                    // A pointer that is hidden, on another monitor or drawn in software (into the image)
                    // is reported as not visible: only a visible hardware pointer is ours to draw.
                    if (info.LastMouseUpdateTime != 0 && (info.PointerVisible != 0) != _pointerSeparate)
                    {
                        _pointerSeparate = !_pointerSeparate;
                        Program.Log(DeviceName + " pointer " + (_pointerSeparate ? "visible, drawn into frames" : "hidden, elsewhere or part of the image"));
                    }
                    // LastPresentTime 0: only the pointer changed, there is no new image in this frame.
                    if (info.LastPresentTime != 0)
                    {
                        if (TakeImage(resource, ref info, x, y, w, h)) touched = true;
                        _haveImage = true;
                    }
                }
                finally
                {
                    if (resource != IntPtr.Zero) Marshal.Release(resource);
                    // Any failure here shows up again as an error from the next AcquireNextFrame.
                    _dupl.ReleaseFrame();
                }
                // Pointer-only frames can come before the first image; that one is worth waiting for.
                if (_haveImage || unchecked(Environment.TickCount - start) >= FirstFrameTimeoutMs) break;
            }
            // Checked on every request, so a still screen is redrawn when the SDR brightness changes.
            if (_hdr && unchecked(Environment.TickCount - _sdrCheckedAt) >= SdrWhiteRefreshMs && RefreshSdrWhite(false))
                touched = true;
            return _haveImage;
        }

        // Brings our desktop copy up to date with this frame's image and says whether the region changed.
        // Copied out right away so the frame can go back to DWM, and so a forced or re-zoomed request
        // still has the latest image when nothing new arrives.
        private bool TakeImage(IntPtr resource, ref DXGI_OUTDUPL_FRAME_INFO info, int x, int y, int w, int h)
        {
            IntPtr frame = IntPtr.Zero;
            try
            {
                Guid iid = TextureIid;
                Dx.Check(Marshal.QueryInterface(resource, ref iid, out frame), "QueryInterface(ID3D11Texture2D)");
                D3D11_TEXTURE2D_DESC src = Dx.GetTextureDesc(frame);
                // A new copy, or the first image of this duplication: everything has to come across.
                bool whole = PrepareDesktopCopy(ref src) || !_haveImage;
                bool known = ReadRects(ref info);
                if (whole || !known || !CopyChangedAreas(frame, src.Width, src.Height))
                    _context.CopyResource(_desk, frame);
                return whole || !known || RegionTouched(x, y, w, h);
            }
            finally
            {
                if (frame != IntPtr.Zero) Marshal.Release(frame);
            }
        }

        // Area-averages the region [x, x+w) x [y, y+h) of the desktop image into dib (whose size is the
        // frame size) on the GPU, then copies that small image into the DIB.
        public void Render(int x, int y, int w, int h, DibBuffer dib)
        {
            int outW = dib.Width, outH = dib.Height;
            EnsureTarget(outW, outH);

            var p = new ScaleParams();
            p.OriginX = x;
            p.OriginY = y;
            p.StepX = (float)(w / (double)outW);
            p.StepY = (float)(h / (double)outH);
            p.FirstX = x;
            p.FirstY = y;
            p.LastX = x + w - 1;
            p.LastY = y + h - 1;
            // texel = (Ax*px + Bx*py + Cx, Ay*px + By*py + Cy) for desktop pixel (px, py): the duplicated
            // image keeps the panel's native orientation, the desktop (and the phone) see it rotated.
            switch (_rotation)
            {
                case 2: p.Bx = 1; p.Ay = -1; p.Cy = Width - 1; break;                       // 90
                case 3: p.Ax = -1; p.Cx = Width - 1; p.By = -1; p.Cy = Height - 1; break;   // 180
                case 4: p.Bx = -1; p.Cx = Height - 1; p.Ay = 1; break;                      // 270
                default: p.Ax = 1; p.By = 1; break;
            }
            if (_hdr) p.HdrScale = 1f / _sdrWhite; // kept current by Update
            _context.UpdateSubresource(_params, 0, IntPtr.Zero, ref p, 0, 0);

            var viewport = new D3D11_VIEWPORT();
            viewport.Width = outW;
            viewport.Height = outH;
            viewport.MaxDepth = 1f;
            IntPtr rtv = _targetView, srv = _deskView, cb = _params, none = IntPtr.Zero;
            _context.OMSetRenderTargets(1, ref rtv, IntPtr.Zero);
            _context.RSSetViewports(1, ref viewport);
            _context.IASetInputLayout(IntPtr.Zero);
            _context.IASetPrimitiveTopology(Dx.D3D11_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
            _context.VSSetShader(_vs, IntPtr.Zero, 0);
            _context.PSSetShader(_ps, IntPtr.Zero, 0);
            _context.PSSetConstantBuffers(0, 1, ref cb);
            _context.PSSetShaderResources(0, 1, ref srv);
            _context.Draw(3, 0);
            // Unbind, so the next desktop copy never writes a texture that is still bound for reading.
            _context.PSSetShaderResources(0, 1, ref none);
            _context.OMSetRenderTargets(1, ref none, IntPtr.Zero);
            _context.CopyResource(_staging, _target);

            D3D11_MAPPED_SUBRESOURCE map;
            Dx.Check(_context.Map(_staging, 0, Dx.D3D11_MAP_READ, 0, out map), "Map");
            try
            {
                int row = outW * 4;
                if (map.RowPitch == row)
                {
                    Native.memcpy(dib.Bits, map.Data, new UIntPtr((ulong)row * (ulong)outH));
                }
                else
                {
                    for (int i = 0; i < outH; i++)
                        Native.memcpy(IntPtr.Add(dib.Bits, i * row), IntPtr.Add(map.Data, i * map.RowPitch), new UIntPtr((uint)row));
                }
            }
            finally
            {
                _context.Unmap(_staging, 0);
            }
        }

        // Makes our desktop copy match the frame's size and format; returns whether it is a new (empty)
        // one. Checked on every image: the format can change without ACCESS_LOST, when DWM hands over a
        // full-screen game's FP16 or RGBA8 swap chain directly, and CopyResource silently does nothing
        // between textures of different formats.
        private bool PrepareDesktopCopy(ref D3D11_TEXTURE2D_DESC src)
        {
            bool sideways = _rotation == 2 || _rotation == 4;
            int expectW = sideways ? Height : Width, expectH = sideways ? Width : Height;
            if (src.Width != expectW || src.Height != expectH)
                throw new DxgiException(Dx.DXGI_ERROR_ACCESS_LOST, "sizing the desktop image (" + src.Width + "x" + src.Height + ", expected " + expectW + "x" + expectH + ")");
            if (_desk != IntPtr.Zero && src.Format == _deskFormat) return false;

            bool hdr;
            switch (src.Format)
            {
                case Dx.DXGI_FORMAT_B8G8R8A8_UNORM:
                case Dx.DXGI_FORMAT_R8G8B8A8_UNORM:
                    hdr = false; // sRGB-encoded; the shader view reads the channels in the right order
                    break;
                case Dx.DXGI_FORMAT_R16G16B16A16_FLOAT:
                    hdr = true;  // scRGB
                    break;
                default:
                    throw new DxgiException(Dx.DXGI_ERROR_UNSUPPORTED, "reading a desktop image in DXGI format " + src.Format);
            }
            if (hdr && _sdrWhite <= 0f) RefreshSdrWhite(true);

            if (_deskFormat != 0) Program.Log(DeviceName + " desktop image format changed from " + _deskFormat + " to " + src.Format);
            Dx.Release(ref _deskView);
            Dx.Release(ref _desk);
            _deskFormat = 0;
            D3D11_TEXTURE2D_DESC desc = TextureDesc(src.Width, src.Height, src.Format);
            desc.BindFlags = Dx.D3D11_BIND_SHADER_RESOURCE;
            Dx.Check(_device.CreateTexture2D(ref desc, IntPtr.Zero, out _desk), "CreateTexture2D(desktop)");
            Dx.Check(_device.CreateShaderResourceView(_desk, IntPtr.Zero, out _deskView), "CreateShaderResourceView");
            _deskFormat = src.Format;
            _hdr = hdr;
            return true;
        }

        private void EnsureTarget(int w, int h)
        {
            if (_staging != IntPtr.Zero && _targetW == w && _targetH == h) return;
            ReleaseTarget();
            D3D11_TEXTURE2D_DESC desc = TextureDesc(w, h, Dx.DXGI_FORMAT_B8G8R8A8_UNORM);
            desc.BindFlags = Dx.D3D11_BIND_RENDER_TARGET;
            Dx.Check(_device.CreateTexture2D(ref desc, IntPtr.Zero, out _target), "CreateTexture2D(target)");
            Dx.Check(_device.CreateRenderTargetView(_target, IntPtr.Zero, out _targetView), "CreateRenderTargetView");
            desc.BindFlags = 0;
            desc.Usage = Dx.D3D11_USAGE_STAGING;
            desc.CPUAccessFlags = Dx.D3D11_CPU_ACCESS_READ;
            Dx.Check(_device.CreateTexture2D(ref desc, IntPtr.Zero, out _staging), "CreateTexture2D(staging)");
            _targetW = w;
            _targetH = h;
        }

        private void ReleaseTarget()
        {
            Dx.Release(ref _staging);
            Dx.Release(ref _targetView);
            Dx.Release(ref _target);
            _targetW = _targetH = 0;
        }

        private static D3D11_TEXTURE2D_DESC TextureDesc(int width, int height, int format)
        {
            var d = new D3D11_TEXTURE2D_DESC();
            d.Width = width;
            d.Height = height;
            d.MipLevels = 1;
            d.ArraySize = 1;
            d.Format = format;
            d.SampleCount = 1;
            d.Usage = Dx.D3D11_USAGE_DEFAULT;
            return d;
        }

        // Reads this frame's move and dirty rectangles (desktop image texels): together they cover every
        // pixel that differs from the previous image. False when they are not available; then the whole
        // image counts as changed.
        private bool ReadRects(ref DXGI_OUTDUPL_FRAME_INFO info)
        {
            _moveCount = _dirtyCount = 0;
            if (info.TotalMetadataBufferSize <= 0) return false;

            int size;
            int hr = _dupl.GetFrameMoveRects(_moves.Length * MoveRectBytes, _moves, out size);
            if (hr == Dx.DXGI_ERROR_MORE_DATA)
            {
                _moves = new DXGI_OUTDUPL_MOVE_RECT[size / MoveRectBytes + 8];
                hr = _dupl.GetFrameMoveRects(_moves.Length * MoveRectBytes, _moves, out size);
            }
            if (hr < 0) return false;
            int moves = size / MoveRectBytes;

            hr = _dupl.GetFrameDirtyRects(_dirty.Length * RectBytes, _dirty, out size);
            if (hr == Dx.DXGI_ERROR_MORE_DATA)
            {
                _dirty = new Native.RECT[size / RectBytes + 16];
                hr = _dupl.GetFrameDirtyRects(_dirty.Length * RectBytes, _dirty, out size);
            }
            if (hr < 0) return false;
            _moveCount = moves;
            _dirtyCount = size / RectBytes;
            return true;
        }

        // Copies only the moved and redrawn areas of the frame into our copy: the frame holds the complete
        // new image, so that brings the copy up to date. Returns false, having copied nothing, when the
        // areas are so many or so large that one full copy is the cheaper way.
        private bool CopyChangedAreas(IntPtr frame, int texW, int texH)
        {
            if (_moveCount + _dirtyCount > MaxCopyRects) return false;
            long area = 0;
            for (int i = 0; i < _moveCount; i++) area += Area(_moves[i].Destination);
            for (int i = 0; i < _dirtyCount; i++) area += Area(_dirty[i]);
            if (area * 2 >= (long)texW * texH) return false;
            for (int i = 0; i < _moveCount; i++) CopyArea(frame, _moves[i].Destination, texW, texH);
            for (int i = 0; i < _dirtyCount; i++) CopyArea(frame, _dirty[i], texW, texH);
            return true;
        }

        private void CopyArea(IntPtr frame, Native.RECT r, int texW, int texH)
        {
            var box = new D3D11_BOX();
            box.Left = Math.Max(0, r.Left);
            box.Top = Math.Max(0, r.Top);
            box.Right = Math.Min(texW, r.Right);
            box.Bottom = Math.Min(texH, r.Bottom);
            box.Back = 1;
            if (box.Left >= box.Right || box.Top >= box.Bottom) return;
            _context.CopySubresourceRegion(_desk, 0, box.Left, box.Top, 0, frame, 0, ref box);
        }

        private static long Area(Native.RECT r)
        {
            return r.Right > r.Left && r.Bottom > r.Top ? (long)(r.Right - r.Left) * (r.Bottom - r.Top) : 0;
        }

        // Whether this frame's move or dirty rectangles (as read by ReadRects) reach into the region
        // (desktop pixels).
        private bool RegionTouched(int x, int y, int w, int h)
        {
            Native.RECT r = ToImage(x, y, w, h);
            for (int i = 0; i < _moveCount; i++)
            {
                Native.RECT dst = _moves[i].Destination;
                Native.RECT src;
                src.Left = _moves[i].SourceX;
                src.Top = _moves[i].SourceY;
                src.Right = src.Left + (dst.Right - dst.Left);
                src.Bottom = src.Top + (dst.Bottom - dst.Top);
                if (Overlaps(dst, r) || Overlaps(src, r)) return true;
            }
            for (int i = 0; i < _dirtyCount; i++)
                if (Overlaps(_dirty[i], r)) return true;
            return false;
        }

        // Region in desktop pixels -> the same pixels in the (unrotated) desktop image; matches Render.
        private Native.RECT ToImage(int x, int y, int w, int h)
        {
            Native.RECT r;
            switch (_rotation)
            {
                case 2: r.Left = y; r.Top = Width - x - w; r.Right = y + h; r.Bottom = Width - x; break;
                case 3: r.Left = Width - x - w; r.Top = Height - y - h; r.Right = Width - x; r.Bottom = Height - y; break;
                case 4: r.Left = Height - y - h; r.Top = x; r.Right = Height - y; r.Bottom = x + w; break;
                default: r.Left = x; r.Top = y; r.Right = x + w; r.Bottom = y + h; break;
            }
            return r;
        }

        private static bool Overlaps(Native.RECT a, Native.RECT b)
        {
            return a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;
        }

        public void Dispose()
        {
            if (_context != null)
            {
                // Unbind everything first so the releases below really free the GPU memory.
                try
                {
                    _context.ClearState();
                    _context.Flush();
                }
                catch (Exception) { }
            }
            ReleaseTarget();
            Dx.Release(ref _deskView);
            Dx.Release(ref _desk);
            _deskFormat = 0;
            Dx.Release(ref _params);
            Dx.Release(ref _ps);
            Dx.Release(ref _vs);
            Dx.Release(ref _dupl);
            Dx.Release(ref _context);
            Dx.Release(ref _device);
            _haveImage = false;
        }
    }

    // The downscaler: a full-screen triangle whose pixel shader averages, for every frame pixel, all the
    // desktop pixels underneath it, partly covered ones weighted by coverage. That is a box filter, what
    // GDI's HALFTONE does, so shrunken text stays legible instead of aliasing. An HDR desktop image is
    // mapped back to the SDR picture (divided by the SDR white level, sRGB-encoded) on the way in.
    // Compiled once per process with the d3dcompiler_47.dll that ships with Windows.
    internal static class ScaleShader
    {
        private const string Source = @"
Texture2D<float4> desktop : register(t0);

cbuffer Params : register(b0)
{
    float2 origin;     // region top-left, desktop pixels
    float2 stepSize;   // desktop pixels per frame pixel
    int2 firstPixel;   // region bounds (inclusive), desktop pixels
    int2 lastPixel;
    int4 mapX;         // desktop pixel -> desktop image texel (undoes the display rotation)
    int4 mapY;
    float hdrScale;    // 0: sRGB desktop image; else scRGB (linear, 1.0 = 80 nits) and 1 / SDR white
};

// One desktop pixel, sRGB-encoded like an SDR desktop, so averaging happens in the same space either way.
float3 Fetch(int2 t)
{
    float3 c = desktop.Load(int3(t, 0)).rgb;
    if (hdrScale > 0)
    {
        c = saturate(c * hdrScale); // SDR white -> 1; brighter HDR highlights clip
        c = c <= 0.0031308 ? c * 12.92 : 1.055 * pow(c, 1.0 / 2.4) - 0.055;
    }
    return c;
}

float4 VS(uint id : SV_VertexID) : SV_Position
{
    float2 t = float2((id << 1) & 2, id & 2);
    return float4(t * float2(2, -2) + float2(-1, 1), 0, 1);
}

float4 PS(float4 pos : SV_Position) : SV_Target
{
    float2 p0 = origin + floor(pos.xy) * stepSize;
    float2 p1 = p0 + stepSize;
    int2 i0 = max(int2(floor(p0)), firstPixel);
    int2 i1 = min(int2(ceil(p1)) - 1, lastPixel);
    float3 sum = 0;
    float total = 0;
    [loop] for (int y = i0.y; y <= i1.y; y++)
    {
        float fy = y;
        float wy = min(p1.y, fy + 1) - max(p0.y, fy);
        [loop] for (int x = i0.x; x <= i1.x; x++)
        {
            float fx = x;
            float w = (min(p1.x, fx + 1) - max(p0.x, fx)) * wy;
            int2 t = int2(mapX.x * x + mapX.y * y + mapX.z, mapY.x * x + mapY.y * y + mapY.z);
            sum += Fetch(t) * w;
            total += w;
        }
    }
    return float4(sum / max(total, 1e-6), 1);
}
";

        private static byte[] _vs, _ps;

        public static void Get(out byte[] vs, out byte[] ps)
        {
            if (_vs == null || _ps == null)
            {
                _vs = Compile("VS", "vs_4_0");
                _ps = Compile("PS", "ps_4_0");
            }
            vs = _vs;
            ps = _ps;
        }

        private static byte[] Compile(string entry, string target)
        {
            byte[] source = Encoding.ASCII.GetBytes(Source);
            ID3DBlob code = null, errors = null;
            try
            {
                int hr = Dx.D3DCompile(source, new IntPtr(source.Length), "ctrl-scale.hlsl", IntPtr.Zero, IntPtr.Zero, entry, target,
                    Dx.D3DCOMPILE_OPTIMIZATION_LEVEL3 | Dx.D3DCOMPILE_ENABLE_STRICTNESS, 0, out code, out errors);
                if (hr < 0)
                {
                    string message = errors != null ? Marshal.PtrToStringAnsi(errors.GetBufferPointer(), (int)errors.GetBufferSize()) : "";
                    throw new DxgiException(hr, "compiling the " + entry + " shader: " + message.Trim());
                }
                var bytes = new byte[(int)code.GetBufferSize()];
                Marshal.Copy(code.GetBufferPointer(), bytes, 0, bytes.Length);
                return bytes;
            }
            finally
            {
                Dx.Release(ref code);
                Dx.Release(ref errors);
            }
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

    // ------------------------------------------------------------------ apps (Start menu)

    // The apps in the Start menu (shell:AppsFolder): desktop programs and Store apps alike, each with
    // an id (its parsing name: an AppUserModelID or a program path) that also launches it.
    // Commands: apps.list -> [{"id","name"}]; apps.icons <id>... -> {"<id>":"<base64 png>"};
    //           apps.launch <id> (only ids the last apps.list returned).
    internal static class Apps
    {
        private const int IconSize = 96;
        private const uint SIGDN_NORMALDISPLAY = 0;
        private const uint SIGDN_PARENTRELATIVEPARSING = 0x80018001;
        private const int SIIGBF_ICONONLY = 0x4;
        private static readonly Guid BHID_EnumItems = new Guid("94f60519-2850-4924-aa5a-d15e84868039");

        // Shortcuts in the Start menu that are documents or web links rather than apps.
        private static readonly string[] NotApps = { ".url", ".txt", ".chm", ".pdf", ".htm", ".html", ".rtf", ".log", ".ini", ".xml", ".md" };

        private struct Job { public int Id; public string Cmd; public string[] Args; }

        private static readonly Queue<Job> Jobs = new Queue<Job>();
        private static readonly HashSet<string> Known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static Thread _worker;

        public static void Enqueue(int id, string cmd, string[] args)
        {
            lock (Jobs)
            {
                if (_worker == null)
                {
                    _worker = new Thread(Work) { IsBackground = true, Name = "apps" };
                    _worker.SetApartmentState(ApartmentState.STA);
                    _worker.Start();
                }
                Jobs.Enqueue(new Job { Id = id, Cmd = cmd, Args = args });
                Monitor.Pulse(Jobs);
            }
        }

        private static void Work()
        {
            while (true)
            {
                Job job;
                lock (Jobs)
                {
                    while (Jobs.Count == 0) Monitor.Wait(Jobs);
                    job = Jobs.Dequeue();
                }
                try
                {
                    string data;
                    switch (job.Cmd)
                    {
                        case "apps.list": data = List(); break;
                        case "apps.icons": data = Icons(job.Args); break;
                        case "apps.launch": data = Launch(Commands.Arg(job.Args, 0)); break;
                        default: throw new ArgumentException("unknown command: " + job.Cmd);
                    }
                    if (job.Id != 0) Program.Respond(job.Id, true, data);
                }
                catch (Exception ex)
                {
                    Program.Log(job.Cmd + " failed: " + ex.Message);
                    if (job.Id != 0) Program.Respond(job.Id, false, Json.Str(ex.Message));
                }
            }
        }

        private static string List()
        {
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            IShellItem folder = Item("shell:AppsFolder");
            try
            {
                Guid bhid = BHID_EnumItems;
                Guid iid = typeof(IEnumShellItems).GUID;
                object found;
                folder.BindToHandler(IntPtr.Zero, ref bhid, ref iid, out found);
                var items = (IEnumShellItems)found;
                try
                {
                    var one = new IShellItem[1];
                    uint fetched;
                    while (items.Next(1, one, out fetched) == 0 && fetched == 1)
                    {
                        IShellItem item = one[0];
                        try
                        {
                            string id = Name(item, SIGDN_PARENTRELATIVEPARSING);
                            string name = Name(item, SIGDN_NORMALDISPLAY);
                            if (IsApp(id, name) && !names.ContainsKey(id)) names[id] = name.Trim();
                        }
                        catch (Exception ex) { Program.Log("apps.list skipped an item: " + ex.Message); }
                        finally { Marshal.ReleaseComObject(item); }
                    }
                }
                finally { Marshal.ReleaseComObject(items); }
            }
            finally { Marshal.ReleaseComObject(folder); }

            var sorted = new List<KeyValuePair<string, string>>(names);
            sorted.Sort((x, y) => string.Compare(x.Value, y.Value, StringComparison.CurrentCultureIgnoreCase));
            lock (Known)
            {
                Known.Clear();
                foreach (var app in sorted) Known.Add(app.Key);
            }

            var sb = new StringBuilder("[");
            foreach (var app in sorted)
            {
                if (sb.Length > 1) sb.Append(',');
                sb.Append("{\"id\":").Append(Json.Str(app.Key)).Append(",\"name\":").Append(Json.Str(app.Value)).Append('}');
            }
            Program.Log("apps.list: " + sorted.Count + " apps");
            return sb.Append(']').ToString();
        }

        private static bool IsApp(string id, string name)
        {
            if (string.IsNullOrEmpty(id) || string.IsNullOrWhiteSpace(name) || id.IndexOf('"') >= 0) return false;
            if (name.StartsWith("Uninstall", StringComparison.OrdinalIgnoreCase)) return false;
            string lower = id.ToLowerInvariant();
            if (lower.StartsWith("http:") || lower.StartsWith("https:")) return false;
            foreach (string ext in NotApps) if (lower.EndsWith(ext, StringComparison.Ordinal)) return false;
            return true;
        }

        private static string Icons(string[] ids)
        {
            var sb = new StringBuilder("{");
            foreach (string id in ids)
            {
                if (!IsKnown(id)) continue;
                try
                {
                    byte[] png = Icon(id);
                    if (png == null) continue;
                    if (sb.Length > 1) sb.Append(',');
                    sb.Append(Json.Str(id)).Append(":\"").Append(Convert.ToBase64String(png)).Append('"');
                }
                catch (Exception ex) { Program.Log("no icon for " + id + ": " + ex.Message); }
            }
            return sb.Append('}').ToString();
        }

        private static byte[] Icon(string id)
        {
            IShellItem item = Item("shell:AppsFolder\\" + id);
            IntPtr hbm = IntPtr.Zero;
            try
            {
                var factory = (IShellItemImageFactory)item;
                if (factory.GetImage(new SIZE { cx = IconSize, cy = IconSize }, SIIGBF_ICONONLY, out hbm) != 0 || hbm == IntPtr.Zero) return null;
                return Png(hbm);
            }
            finally
            {
                if (hbm != IntPtr.Zero) DeleteObject(hbm);
                Marshal.ReleaseComObject(item);
            }
        }

        // The shell hands back a 32-bit DIB with premultiplied alpha; Image.FromHbitmap would drop the
        // alpha, so the pixels are read directly (bottom-up when the height is positive).
        private static byte[] Png(IntPtr hbm)
        {
            var ds = new DIBSECTION();
            if (GetObject(hbm, Marshal.SizeOf(typeof(DIBSECTION)), ref ds) == 0) return null;
            int w = ds.dsBm.bmWidth, h = ds.dsBm.bmHeight, stride = ds.dsBm.bmWidthBytes;
            if (ds.dsBm.bmBitsPixel != 32 || ds.dsBm.bmBits == IntPtr.Zero || w <= 0 || h <= 0)
            {
                using (Bitmap opaque = Image.FromHbitmap(hbm)) return Encode(opaque);
            }
            IntPtr scan0 = ds.dsBm.bmBits;
            if (ds.dsBmih.biHeight > 0)
            {
                scan0 = new IntPtr(scan0.ToInt64() + (long)(h - 1) * stride);
                stride = -stride;
            }
            using (var view = new Bitmap(w, h, stride, PixelFormat.Format32bppPArgb, scan0))
            using (var copy = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(copy)) g.DrawImageUnscaled(view, 0, 0);
                return Encode(copy);
            }
        }

        private static byte[] Encode(Bitmap bitmap)
        {
            using (var ms = new MemoryStream())
            {
                bitmap.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }

        private static string Launch(string id)
        {
            if (!IsKnown(id)) throw new ArgumentException("unknown app");
            Program.Log("apps.launch " + id + (Program.DryRun ? " (dry run)" : ""));
            if (Program.DryRun) return "null";
            // Explorer starts it the way the Start menu would, Store apps included.
            var start = new ProcessStartInfo("explorer.exe", "\"shell:AppsFolder\\" + id + "\"") { UseShellExecute = false };
            using (Process.Start(start)) { }
            return "null";
        }

        private static bool IsKnown(string id)
        {
            lock (Known) return id != null && Known.Contains(id);
        }

        private static IShellItem Item(string path)
        {
            Guid iid = typeof(IShellItem).GUID;
            IShellItem item;
            int hr = SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out item);
            if (hr != 0) Marshal.ThrowExceptionForHR(hr);
            return item;
        }

        private static string Name(IShellItem item, uint sigdn)
        {
            IntPtr text;
            item.GetDisplayName(sigdn, out text);
            try { return Marshal.PtrToStringUni(text); }
            finally { Marshal.FreeCoTaskMem(text); }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHCreateItemFromParsingName(string path, IntPtr bindContext, [In] ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItem item);

        [DllImport("gdi32.dll")]
        private static extern int GetObject(IntPtr hgdiobj, int cbBuffer, ref DIBSECTION section);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [StructLayout(LayoutKind.Sequential)]
        private struct SIZE { public int cx; public int cy; }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAP
        {
            public int bmType, bmWidth, bmHeight, bmWidthBytes;
            public ushort bmPlanes, bmBitsPixel;
            public IntPtr bmBits;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth, biHeight;
            public ushort biPlanes, biBitCount;
            public uint biCompression, biSizeImage;
            public int biXPelsPerMeter, biYPelsPerMeter;
            public uint biClrUsed, biClrImportant;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DIBSECTION
        {
            public BITMAP dsBm;
            public BITMAPINFOHEADER dsBmih;
            public uint dsBitfield0, dsBitfield1, dsBitfield2;
            public IntPtr dshSection;
            public uint dsOffset;
        }

        [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem
        {
            void BindToHandler(IntPtr pbc, [In] ref Guid bhid, [In] ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out object ppv);
            void GetParent(out IShellItem ppsi);
            void GetDisplayName(uint sigdnName, out IntPtr ppszName);
            void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
            void Compare(IShellItem psi, uint hint, out int piOrder);
        }

        [ComImport, Guid("70629033-e363-4a28-a567-0db78006e6d7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IEnumShellItems
        {
            [PreserveSig] int Next(uint celt, [Out, MarshalAs(UnmanagedType.LPArray, ArraySubType = UnmanagedType.Interface, SizeParamIndex = 0)] IShellItem[] rgelt, out uint pceltFetched);
            [PreserveSig] int Skip(uint celt);
            [PreserveSig] int Reset();
            [PreserveSig] int Clone(out IEnumShellItems ppenum);
        }

        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItemImageFactory
        {
            [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr phbm);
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
        [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl)] public static extern IntPtr memcpy(IntPtr destination, IntPtr source, UIntPtr count);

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

    // Whether the console's displays are switched off (Screen Off, the power plan's display timeout),
    // from the power manager's GUID_CONSOLE_DISPLAY_STATE notifications. They arrive on a system thread;
    // the registration also reports the current state right away.
    internal static class DisplayPower
    {
        private static readonly Guid ConsoleDisplayState = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");
        private const int DEVICE_NOTIFY_CALLBACK = 2;
        private const int PBT_POWERSETTINGCHANGE = 0x8013;

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int NotifyCallback(IntPtr context, int type, IntPtr setting);

        private static readonly NotifyCallback Callback = OnNotify; // must outlive the registration
        private static IntPtr _subscription, _registration;         // DEVICE_NOTIFY_SUBSCRIBE_PARAMETERS, HPOWERNOTIFY
        private static volatile bool _off;

        public static bool Off { get { return _off; } }

        public static void Start()
        {
            if (_registration != IntPtr.Zero) return;
            _subscription = Marshal.AllocHGlobal(2 * IntPtr.Size);
            Marshal.WriteIntPtr(_subscription, 0, Marshal.GetFunctionPointerForDelegate(Callback));
            Marshal.WriteIntPtr(_subscription, IntPtr.Size, IntPtr.Zero);
            int rc;
            try
            {
                Guid setting = ConsoleDisplayState;
                rc = PowerSettingRegisterNotification(ref setting, DEVICE_NOTIFY_CALLBACK, _subscription, out _registration);
            }
            catch (EntryPointNotFoundException)
            {
                rc = -1; // before Windows 8
            }
            if (rc != 0)
            {
                Program.Log("display power notifications unavailable (" + rc + ")");
                _registration = IntPtr.Zero;
                Stop();
            }
        }

        public static void Stop()
        {
            if (_registration != IntPtr.Zero)
            {
                PowerSettingUnregisterNotification(_registration);
                _registration = IntPtr.Zero;
            }
            if (_subscription != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(_subscription);
                _subscription = IntPtr.Zero;
            }
        }

        // setting: POWERBROADCAST_SETTING { GUID PowerSetting; DWORD DataLength; DWORD state }, state
        // 0 = off, 1 = on, 2 = dimmed.
        private static int OnNotify(IntPtr context, int type, IntPtr setting)
        {
            try
            {
                if (type != PBT_POWERSETTINGCHANGE || setting == IntPtr.Zero) return 0;
                var guid = (Guid)Marshal.PtrToStructure(setting, typeof(Guid));
                if (guid != ConsoleDisplayState || Marshal.ReadInt32(setting, 16) < 4) return 0;
                int state = Marshal.ReadInt32(setting, 20);
                _off = state == 0;
                Program.Log("displays " + (state == 0 ? "off" : state == 2 ? "dimmed" : "on"));
            }
            catch (Exception) { } // never let an exception escape into the system's thread
            return 0;
        }

        [DllImport("powrprof.dll")]
        private static extern int PowerSettingRegisterNotification(ref Guid settingGuid, int flags, IntPtr recipient, out IntPtr registration);

        [DllImport("powrprof.dll")]
        private static extern int PowerSettingUnregisterNotification(IntPtr registration);
    }

    // ------------------------------------------------------------------ Direct3D 11 / DXGI interop
    //
    // Declared by hand. A [ComImport] interface must list every method of the native vtable in order,
    // inherited ones included, so methods this file never calls are kept as placeholders (their
    // signatures do not matter, only their position). Slot numbers are from the Windows SDK headers.
    // Every called method is [PreserveSig] with its exact native return type (void methods must not be
    // treated as HRESULTs). Arrays are passed as C arrays (LPArray), never as SAFEARRAYs.

    internal sealed class DxgiException : Exception
    {
        public readonly int Code;

        public DxgiException(int code, string what)
            : base(what + " failed: " + Dx.Describe(code))
        {
            Code = code;
        }

        // Failures after which a fresh duplication is expected to work straight away.
        public bool Lost
        {
            get
            {
                return Code == Dx.DXGI_ERROR_ACCESS_LOST || Code == Dx.DXGI_ERROR_DEVICE_REMOVED
                    || Code == Dx.DXGI_ERROR_DEVICE_RESET || Code == Dx.DXGI_ERROR_DEVICE_HUNG
                    || Code == Dx.DXGI_ERROR_INVALID_CALL;
            }
        }
    }

    internal static class Dx
    {
        public const int E_ACCESSDENIED = unchecked((int)0x80070005);
        public const int DXGI_ERROR_INVALID_CALL = unchecked((int)0x887A0001);
        public const int DXGI_ERROR_NOT_FOUND = unchecked((int)0x887A0002);
        public const int DXGI_ERROR_MORE_DATA = unchecked((int)0x887A0003);
        public const int DXGI_ERROR_UNSUPPORTED = unchecked((int)0x887A0004);
        public const int DXGI_ERROR_DEVICE_REMOVED = unchecked((int)0x887A0005);
        public const int DXGI_ERROR_DEVICE_HUNG = unchecked((int)0x887A0006);
        public const int DXGI_ERROR_DEVICE_RESET = unchecked((int)0x887A0007);
        public const int DXGI_ERROR_NOT_CURRENTLY_AVAILABLE = unchecked((int)0x887A0022);
        public const int DXGI_ERROR_ACCESS_LOST = unchecked((int)0x887A0026);
        public const int DXGI_ERROR_WAIT_TIMEOUT = unchecked((int)0x887A0027);
        public const int DXGI_ERROR_SESSION_DISCONNECTED = unchecked((int)0x887A0028);

        public const int DXGI_FORMAT_R16G16B16A16_FLOAT = 10, DXGI_FORMAT_R8G8B8A8_UNORM = 28, DXGI_FORMAT_B8G8R8A8_UNORM = 87;
        public const int D3D11_USAGE_DEFAULT = 0, D3D11_USAGE_STAGING = 3;
        public const int D3D11_BIND_CONSTANT_BUFFER = 0x4, D3D11_BIND_SHADER_RESOURCE = 0x8, D3D11_BIND_RENDER_TARGET = 0x20;
        public const int D3D11_CPU_ACCESS_READ = 0x20000;
        public const int D3D11_MAP_READ = 1;
        public const int D3D11_PRIMITIVE_TOPOLOGY_TRIANGLELIST = 4;
        public const int D3D11_CREATE_DEVICE_BGRA_SUPPORT = 0x20;
        public const int D3D11_SDK_VERSION = 7;
        public const int D3DCOMPILE_ENABLE_STRICTNESS = 1 << 11, D3DCOMPILE_OPTIMIZATION_LEVEL3 = 1 << 15;
        public static readonly int[] FeatureLevels = { 0xb100, 0xb000, 0xa100, 0xa000 }; // 11_1, 11_0, 10_1, 10_0

        [DllImport("dxgi.dll")]
        public static extern int CreateDXGIFactory1(ref Guid riid, out IDXGIFactory1 factory);

        [DllImport("d3d11.dll")]
        public static extern int D3D11CreateDevice(IDXGIAdapter1 adapter, int driverType, IntPtr software, int flags,
            int[] featureLevels, int featureLevelCount, int sdkVersion,
            out ID3D11Device device, out int featureLevel, out ID3D11DeviceContext context);

        [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)]
        public static extern int D3DCompile(byte[] source, IntPtr sourceSize, string sourceName, IntPtr defines, IntPtr include,
            string entryPoint, string target, int flags1, int flags2, out ID3DBlob code, out ID3DBlob errors);

        public static void Check(int hr, string what)
        {
            if (hr < 0) throw new DxgiException(hr, what);
        }

        public static string Describe(int hr)
        {
            string name;
            switch (hr)
            {
                case E_ACCESSDENIED: name = "access denied"; break;
                case DXGI_ERROR_NOT_FOUND: name = "not found"; break;
                case DXGI_ERROR_UNSUPPORTED: name = "unsupported"; break;
                case DXGI_ERROR_DEVICE_REMOVED: name = "device removed"; break;
                case DXGI_ERROR_NOT_CURRENTLY_AVAILABLE: name = "not currently available"; break;
                case DXGI_ERROR_ACCESS_LOST: name = "access lost"; break;
                case DXGI_ERROR_SESSION_DISCONNECTED: name = "session disconnected"; break;
                default: name = null; break;
            }
            string code = "0x" + hr.ToString("X8", CultureInfo.InvariantCulture);
            return name != null ? name + " (" + code + ")" : code;
        }

        // Size and format of a texture held as a raw pointer, through a wrapper that is released at once.
        public static D3D11_TEXTURE2D_DESC GetTextureDesc(IntPtr texture)
        {
            D3D11_TEXTURE2D_DESC desc;
            object wrapper = Marshal.GetObjectForIUnknown(texture);
            try
            {
                ((ID3D11Texture2D)wrapper).GetDesc(out desc);
            }
            finally
            {
                Marshal.ReleaseComObject(wrapper);
            }
            return desc;
        }

        // Releases a runtime callable wrapper (and with it every interface pointer it holds).
        public static void Release<T>(ref T wrapper) where T : class
        {
            if (wrapper == null) return;
            Marshal.ReleaseComObject(wrapper);
            wrapper = null;
        }

        // Releases a raw interface pointer.
        public static void Release(ref IntPtr pointer)
        {
            if (pointer == IntPtr.Zero) return;
            Marshal.Release(pointer);
            pointer = IntPtr.Zero;
        }
    }

    // The display configuration (CCD) API: the only place Windows reports the SDR white level of an
    // HDR display.
    internal static class DisplayConfig
    {
        private const int QDC_ONLY_ACTIVE_PATHS = 0x2;
        private const int DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME = 1;
        private const int DISPLAYCONFIG_DEVICE_INFO_GET_SDR_WHITE_LEVEL = 11;
        private const int ERROR_INSUFFICIENT_BUFFER = 122;

        // SDR white of the display showing `gdiDeviceName`, in scRGB units (1.0 = 80 nits); 0 if unknown.
        public static float SdrWhiteLevel(string gdiDeviceName)
        {
            for (int attempt = 0; attempt < 3; attempt++) // the layout can change between the two calls
            {
                int pathCount, modeCount;
                if (GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out pathCount, out modeCount) != 0) return 0f;
                var paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
                var modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
                int rc = QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero);
                if (rc == ERROR_INSUFFICIENT_BUFFER) continue;
                if (rc != 0) return 0f;

                for (int i = 0; i < pathCount; i++)
                {
                    var source = new DISPLAYCONFIG_SOURCE_DEVICE_NAME();
                    source.Header.Type = DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME;
                    source.Header.Size = Marshal.SizeOf(typeof(DISPLAYCONFIG_SOURCE_DEVICE_NAME));
                    source.Header.AdapterId = paths[i].SourceAdapterId;
                    source.Header.Id = paths[i].SourceId;
                    if (GetSourceName(ref source) != 0) continue;
                    if (!string.Equals(source.ViewGdiDeviceName, gdiDeviceName, StringComparison.OrdinalIgnoreCase)) continue;

                    var white = new DISPLAYCONFIG_SDR_WHITE_LEVEL();
                    white.Header.Type = DISPLAYCONFIG_DEVICE_INFO_GET_SDR_WHITE_LEVEL;
                    white.Header.Size = Marshal.SizeOf(typeof(DISPLAYCONFIG_SDR_WHITE_LEVEL));
                    white.Header.AdapterId = paths[i].TargetAdapterId;
                    white.Header.Id = paths[i].TargetId;
                    if (GetSdrWhiteLevel(ref white) != 0) return 0f;
                    return white.SdrWhiteLevel / 1000f; // fixed point, 1000 = 80 nits
                }
                return 0f;
            }
            return 0f;
        }

        [DllImport("user32.dll")]
        private static extern int GetDisplayConfigBufferSizes(int flags, out int pathCount, out int modeCount);

        [DllImport("user32.dll")]
        private static extern int QueryDisplayConfig(int flags, ref int pathCount, [Out] DISPLAYCONFIG_PATH_INFO[] paths,
            ref int modeCount, [Out] DISPLAYCONFIG_MODE_INFO[] modes, IntPtr currentTopologyId);

        [DllImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo")]
        private static extern int GetSourceName(ref DISPLAYCONFIG_SOURCE_DEVICE_NAME info);

        [DllImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo")]
        private static extern int GetSdrWhiteLevel(ref DISPLAYCONFIG_SDR_WHITE_LEVEL info);
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DISPLAYCONFIG_DEVICE_INFO_HEADER
    {
        public int Type, Size;
        public Native.LUID AdapterId;
        public int Id;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct DISPLAYCONFIG_SOURCE_DEVICE_NAME
    {
        public DISPLAYCONFIG_DEVICE_INFO_HEADER Header;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string ViewGdiDeviceName;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DISPLAYCONFIG_SDR_WHITE_LEVEL
    {
        public DISPLAYCONFIG_DEVICE_INFO_HEADER Header;
        public uint SdrWhiteLevel;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DISPLAYCONFIG_PATH_INFO
    {
        public Native.LUID SourceAdapterId;   // DISPLAYCONFIG_PATH_SOURCE_INFO
        public int SourceId, SourceModeInfoIdx, SourceStatusFlags;
        public Native.LUID TargetAdapterId;   // DISPLAYCONFIG_PATH_TARGET_INFO
        public int TargetId, TargetModeInfoIdx, OutputTechnology, Rotation, Scaling;
        public int RefreshNumerator, RefreshDenominator, ScanLineOrdering, TargetAvailable, TargetStatusFlags;
        public int Flags;
    }

    // Only passed through; the union that follows the header is not read.
    [StructLayout(LayoutKind.Sequential, Size = 64)]
    internal struct DISPLAYCONFIG_MODE_INFO
    {
        public int InfoType, Id;
        public Native.LUID AdapterId;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct DXGI_OUTPUT_DESC
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        public Native.RECT DesktopCoordinates;
        public int AttachedToDesktop;
        public int Rotation;
        public IntPtr Monitor;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    internal struct DXGI_ADAPTER_DESC1
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public int VendorId, DeviceId, SubSysId, Revision;
        public UIntPtr DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
        public Native.LUID AdapterLuid;
        public int Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DXGI_OUTDUPL_DESC
    {
        public int Width, Height, RefreshNumerator, RefreshDenominator, Format, ScanlineOrdering, Scaling; // DXGI_MODE_DESC
        public int Rotation;
        public int DesktopImageInSystemMemory;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DXGI_OUTDUPL_FRAME_INFO
    {
        public long LastPresentTime;
        public long LastMouseUpdateTime;
        public int AccumulatedFrames;
        public int RectsCoalesced;
        public int ProtectedContentMaskedOut;
        public int PointerX, PointerY, PointerVisible; // DXGI_OUTDUPL_POINTER_POSITION
        public int TotalMetadataBufferSize;
        public int PointerShapeBufferSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DXGI_OUTDUPL_MOVE_RECT
    {
        public int SourceX, SourceY;
        public Native.RECT Destination;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct D3D11_TEXTURE2D_DESC
    {
        public int Width, Height, MipLevels, ArraySize, Format, SampleCount, SampleQuality, Usage, BindFlags, CPUAccessFlags, MiscFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct D3D11_BUFFER_DESC
    {
        public int ByteWidth, Usage, BindFlags, CPUAccessFlags, MiscFlags, StructureByteStride;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct D3D11_BOX
    {
        public int Left, Top, Front, Right, Bottom, Back;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct D3D11_MAPPED_SUBRESOURCE
    {
        public IntPtr Data;
        public int RowPitch, DepthPitch;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct D3D11_VIEWPORT
    {
        public float TopLeftX, TopLeftY, Width, Height, MinDepth, MaxDepth;
    }

    // Constant buffer of the scale shader; mirrors `cbuffer Params` (16-byte rows).
    [StructLayout(LayoutKind.Sequential)]
    internal struct ScaleParams
    {
        public float OriginX, OriginY, StepX, StepY;
        public int FirstX, FirstY, LastX, LastY;
        public int Ax, Bx, Cx, PadX;
        public int Ay, By, Cy, PadY;
        public float HdrScale, Pad0, Pad1, Pad2;
    }

    [ComImport, Guid("770aae78-f26f-4dba-a829-253c83d1b387"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDXGIFactory1
    {
        void _SetPrivateData(); void _SetPrivateDataInterface(); void _GetPrivateData(); void _GetParent();      // 3-6 IDXGIObject
        void _EnumAdapters(); void _MakeWindowAssociation(); void _GetWindowAssociation();                         // 7-9 IDXGIFactory
        void _CreateSwapChain(); void _CreateSoftwareAdapter();                                                    // 10-11
        [PreserveSig] int EnumAdapters1(int index, out IDXGIAdapter1 adapter);                                     // 12
    }

    [ComImport, Guid("29038f61-3839-4626-91fd-086879011a05"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDXGIAdapter1
    {
        void _SetPrivateData(); void _SetPrivateDataInterface(); void _GetPrivateData(); void _GetParent();      // 3-6 IDXGIObject
        [PreserveSig] int EnumOutputs(int index, out IDXGIOutput output);                                          // 7 IDXGIAdapter
        void _GetDesc(); void _CheckInterfaceSupport();                                                            // 8-9
        [PreserveSig] int GetDesc1(out DXGI_ADAPTER_DESC1 desc);                                                   // 10 IDXGIAdapter1
    }

    [ComImport, Guid("ae02eedb-c735-4690-8d52-5a8dc20213aa"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDXGIOutput
    {
        void _SetPrivateData(); void _SetPrivateDataInterface(); void _GetPrivateData(); void _GetParent();      // 3-6 IDXGIObject
        [PreserveSig] int GetDesc(out DXGI_OUTPUT_DESC desc);                                                      // 7 IDXGIOutput
    }

    [ComImport, Guid("00cddea8-939b-4b83-a340-a685226666cc"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDXGIOutput1
    {
        void _SetPrivateData(); void _SetPrivateDataInterface(); void _GetPrivateData(); void _GetParent();      // 3-6 IDXGIObject
        void _GetDesc(); void _GetDisplayModeList(); void _FindClosestMatchingMode(); void _WaitForVBlank();      // 7-10 IDXGIOutput
        void _TakeOwnership(); void _ReleaseOwnership(); void _GetGammaControlCapabilities();                     // 11-13
        void _SetGammaControl(); void _GetGammaControl(); void _SetDisplaySurface();                               // 14-16
        void _GetDisplaySurfaceData(); void _GetFrameStatistics();                                                 // 17-18
        void _GetDisplayModeList1(); void _FindClosestMatchingMode1(); void _GetDisplaySurfaceData1();           // 19-21 IDXGIOutput1
        [PreserveSig] int DuplicateOutput([MarshalAs(UnmanagedType.IUnknown)] object device, out IDXGIOutputDuplication duplication); // 22
    }

    [ComImport, Guid("80a07424-ab52-42eb-833c-0c42fd282d98"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDXGIOutput5
    {
        void _SetPrivateData(); void _SetPrivateDataInterface(); void _GetPrivateData(); void _GetParent();      // 3-6 IDXGIObject
        void _GetDesc(); void _GetDisplayModeList(); void _FindClosestMatchingMode(); void _WaitForVBlank();      // 7-10 IDXGIOutput
        void _TakeOwnership(); void _ReleaseOwnership(); void _GetGammaControlCapabilities();                     // 11-13
        void _SetGammaControl(); void _GetGammaControl(); void _SetDisplaySurface();                               // 14-16
        void _GetDisplaySurfaceData(); void _GetFrameStatistics();                                                 // 17-18
        void _GetDisplayModeList1(); void _FindClosestMatchingMode1(); void _GetDisplaySurfaceData1();           // 19-21 IDXGIOutput1
        void _DuplicateOutput();                                                                                   // 22
        void _SupportsOverlays(); void _CheckOverlaySupport(); void _CheckOverlayColorSpaceSupport();             // 23-25 IDXGIOutput2-4
        [PreserveSig] int DuplicateOutput1([MarshalAs(UnmanagedType.IUnknown)] object device, int flags, int formatCount,
            [MarshalAs(UnmanagedType.LPArray)] int[] formats, out IDXGIOutputDuplication duplication);             // 26 IDXGIOutput5
    }

    [ComImport, Guid("191cfac3-a341-470d-b26e-a864f428319c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDXGIOutputDuplication
    {
        void _SetPrivateData(); void _SetPrivateDataInterface(); void _GetPrivateData(); void _GetParent();      // 3-6 IDXGIObject
        [PreserveSig] void GetDesc(out DXGI_OUTDUPL_DESC desc);                                                    // 7
        [PreserveSig] int AcquireNextFrame(int timeoutMs, out DXGI_OUTDUPL_FRAME_INFO info, out IntPtr resource);  // 8
        [PreserveSig] int GetFrameDirtyRects(int bufferSize, [Out, MarshalAs(UnmanagedType.LPArray)] Native.RECT[] rects, out int bufferSizeRequired); // 9
        [PreserveSig] int GetFrameMoveRects(int bufferSize, [Out, MarshalAs(UnmanagedType.LPArray)] DXGI_OUTDUPL_MOVE_RECT[] rects, out int bufferSizeRequired); // 10
        void _GetFramePointerShape(); void _MapDesktopSurface(); void _UnMapDesktopSurface();                     // 11-13
        [PreserveSig] int ReleaseFrame();                                                                          // 14
    }

    [ComImport, Guid("db6f6ddb-ac77-4e88-8253-819df9bbf140"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ID3D11Device
    {
        [PreserveSig] int CreateBuffer(ref D3D11_BUFFER_DESC desc, IntPtr initialData, out IntPtr buffer);         // 3
        void _CreateTexture1D();                                                                                   // 4
        [PreserveSig] int CreateTexture2D(ref D3D11_TEXTURE2D_DESC desc, IntPtr initialData, out IntPtr texture);  // 5
        void _CreateTexture3D();                                                                                   // 6
        [PreserveSig] int CreateShaderResourceView(IntPtr resource, IntPtr desc, out IntPtr view);                 // 7
        void _CreateUnorderedAccessView();                                                                         // 8
        [PreserveSig] int CreateRenderTargetView(IntPtr resource, IntPtr desc, out IntPtr view);                   // 9
        void _CreateDepthStencilView(); void _CreateInputLayout();                                                 // 10-11
        [PreserveSig] int CreateVertexShader([MarshalAs(UnmanagedType.LPArray)] byte[] bytecode, IntPtr length, IntPtr classLinkage, out IntPtr shader); // 12
        void _CreateGeometryShader(); void _CreateGeometryShaderWithStreamOutput();                                // 13-14
        [PreserveSig] int CreatePixelShader([MarshalAs(UnmanagedType.LPArray)] byte[] bytecode, IntPtr length, IntPtr classLinkage, out IntPtr shader);  // 15
    }

    [ComImport, Guid("c0bfa96c-e089-44fb-8eaf-26f8796190da"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ID3D11DeviceContext
    {
        void _GetDevice(); void _GetPrivateData(); void _SetPrivateData(); void _SetPrivateDataInterface();       // 3-6 ID3D11DeviceChild
        void _VSSetConstantBuffers();                                                                              // 7
        [PreserveSig] void PSSetShaderResources(int startSlot, int count, ref IntPtr views);                       // 8
        [PreserveSig] void PSSetShader(IntPtr shader, IntPtr classInstances, int classInstanceCount);              // 9
        void _PSSetSamplers();                                                                                     // 10
        [PreserveSig] void VSSetShader(IntPtr shader, IntPtr classInstances, int classInstanceCount);              // 11
        void _DrawIndexed();                                                                                       // 12
        [PreserveSig] void Draw(int vertexCount, int startVertex);                                                 // 13
        [PreserveSig] int Map(IntPtr resource, int subresource, int mapType, int mapFlags, out D3D11_MAPPED_SUBRESOURCE mapped); // 14
        [PreserveSig] void Unmap(IntPtr resource, int subresource);                                                // 15
        [PreserveSig] void PSSetConstantBuffers(int startSlot, int count, ref IntPtr buffers);                     // 16
        [PreserveSig] void IASetInputLayout(IntPtr layout);                                                        // 17
        void _IASetVertexBuffers(); void _IASetIndexBuffer(); void _DrawIndexedInstanced(); void _DrawInstanced(); // 18-21
        void _GSSetConstantBuffers(); void _GSSetShader();                                                         // 22-23
        [PreserveSig] void IASetPrimitiveTopology(int topology);                                                   // 24
        void _VSSetShaderResources(); void _VSSetSamplers(); void _Begin(); void _End(); void _GetData();          // 25-29
        void _SetPredication(); void _GSSetShaderResources(); void _GSSetSamplers();                                // 30-32
        [PreserveSig] void OMSetRenderTargets(int count, ref IntPtr views, IntPtr depthStencilView);               // 33
        void _OMSetRenderTargetsAndUnorderedAccessViews(); void _OMSetBlendState(); void _OMSetDepthStencilState(); // 34-36
        void _SOSetTargets(); void _DrawAuto(); void _DrawIndexedInstancedIndirect(); void _DrawInstancedIndirect(); // 37-40
        void _Dispatch(); void _DispatchIndirect(); void _RSSetState();                                            // 41-43
        [PreserveSig] void RSSetViewports(int count, ref D3D11_VIEWPORT viewport);                                 // 44
        void _RSSetScissorRects();                                                                                 // 45
        [PreserveSig] void CopySubresourceRegion(IntPtr destination, int dstSubresource, int dstX, int dstY, int dstZ,
            IntPtr source, int srcSubresource, ref D3D11_BOX sourceBox);                                           // 46
        [PreserveSig] void CopyResource(IntPtr destination, IntPtr source);                                        // 47
        [PreserveSig] void UpdateSubresource(IntPtr destination, int subresource, IntPtr box, ref ScaleParams data, int rowPitch, int depthPitch); // 48
        void _CopyStructureCount(); void _ClearRenderTargetView(); void _ClearUnorderedAccessViewUint();          // 49-51
        void _ClearUnorderedAccessViewFloat(); void _ClearDepthStencilView(); void _GenerateMips();                 // 52-54
        void _SetResourceMinLOD(); void _GetResourceMinLOD(); void _ResolveSubresource(); void _ExecuteCommandList(); // 55-58
        void _HSSetShaderResources(); void _HSSetShader(); void _HSSetSamplers(); void _HSSetConstantBuffers();   // 59-62
        void _DSSetShaderResources(); void _DSSetShader(); void _DSSetSamplers(); void _DSSetConstantBuffers();   // 63-66
        void _CSSetShaderResources(); void _CSSetUnorderedAccessViews(); void _CSSetShader(); void _CSSetSamplers(); // 67-70
        void _CSSetConstantBuffers(); void _VSGetConstantBuffers(); void _PSGetShaderResources(); void _PSGetShader(); // 71-74
        void _PSGetSamplers(); void _VSGetShader(); void _PSGetConstantBuffers(); void _IAGetInputLayout();        // 75-78
        void _IAGetVertexBuffers(); void _IAGetIndexBuffer(); void _GSGetConstantBuffers(); void _GSGetShader();   // 79-82
        void _IAGetPrimitiveTopology(); void _VSGetShaderResources(); void _VSGetSamplers(); void _GetPredication(); // 83-86
        void _GSGetShaderResources(); void _GSGetSamplers(); void _OMGetRenderTargets();                           // 87-89
        void _OMGetRenderTargetsAndUnorderedAccessViews(); void _OMGetBlendState(); void _OMGetDepthStencilState(); // 90-92
        void _SOGetTargets(); void _RSGetState(); void _RSGetViewports(); void _RSGetScissorRects();               // 93-96
        void _HSGetShaderResources(); void _HSGetShader(); void _HSGetSamplers(); void _HSGetConstantBuffers();   // 97-100
        void _DSGetShaderResources(); void _DSGetShader(); void _DSGetSamplers(); void _DSGetConstantBuffers();   // 101-104
        void _CSGetShaderResources(); void _CSGetUnorderedAccessViews(); void _CSGetShader(); void _CSGetSamplers(); // 105-108
        void _CSGetConstantBuffers();                                                                              // 109
        [PreserveSig] void ClearState();                                                                           // 110
        [PreserveSig] void Flush();                                                                                // 111
    }

    [ComImport, Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ID3D11Texture2D
    {
        void _GetDevice(); void _GetPrivateData(); void _SetPrivateData(); void _SetPrivateDataInterface();       // 3-6 ID3D11DeviceChild
        void _GetType(); void _SetEvictionPriority(); void _GetEvictionPriority();                                 // 7-9 ID3D11Resource
        [PreserveSig] void GetDesc(out D3D11_TEXTURE2D_DESC desc);                                                 // 10
    }

    [ComImport, Guid("8ba5fb08-5195-40e2-ac58-0d989c3a0102"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ID3DBlob
    {
        [PreserveSig] IntPtr GetBufferPointer();                                                                   // 3
        [PreserveSig] IntPtr GetBufferSize();                                                                      // 4
    }
}
