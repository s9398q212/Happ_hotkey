using System;
using System.Diagnostics;
using System.Drawing;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("Happ VPN Hotkey")]
[assembly: System.Reflection.AssemblyDescription("Global hotkey for the Happ VPN client")]
[assembly: System.Reflection.AssemblyProduct("Happ VPN Hotkey")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

namespace HappVpnHotkey
{
    internal static class Program
    {
        internal const string AppName = "Happ VPN Hotkey";
        private const string MutexName = @"Local\HappVpnHotkey.SingleInstance";

        [STAThread]
        private static void Main(string[] args)
        {
            if (args != null && args.Length > 0 && RunCommand(args[0]))
            {
                return;
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show(
                        "Happ VPN Hotkey уже запущен.\n\n" +
                        "Значок программы находится в области уведомлений (возле часов).\n" +
                        "Если значка не видно, нажмите стрелку «^» на панели задач.",
                        AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new TrayContext());
            }
        }

        private static bool RunCommand(string raw)
        {
            switch ((raw ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "--toggle":
                case "/toggle":
                    RunUri("happ://toggle");
                    return true;
                case "--connect":
                case "/connect":
                    RunUri("happ://connect");
                    return true;
                case "--disconnect":
                case "/disconnect":
                    RunUri("happ://disconnect");
                    return true;
                case "--open":
                case "/open":
                    RunUri("happ://open");
                    return true;
                case "--autostart-on":
                    Autostart.Set(true);
                    return true;
                case "--autostart-off":
                    Autostart.Set(false);
                    return true;
                default:
                    return false;
            }
        }

        private static void RunUri(string uri)
        {
            string error;
            if (!SendUri(uri, out error))
            {
                ShowSendError(error);
            }
        }

        internal static bool SendUri(string uri, out string error)
        {
            error = null;
            try
            {
                ProcessStartInfo info = new ProcessStartInfo(uri);
                info.UseShellExecute = true;
                Process.Start(info);
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        internal static void ShowSendError(string error)
        {
            MessageBox.Show(
                "Не удалось передать команду приложению Happ.\n\n" + error +
                "\n\nПроверьте, что Happ установлен и зарегистрировал ссылки happ://",
                AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    internal static class Autostart
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "HappVpnHotkey";

        internal static bool IsEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    string value = key.GetValue(ValueName) as string;
                    return !string.IsNullOrEmpty(value);
                }
            }
            catch
            {
                return false;
            }
        }

        internal static void Set(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (key == null)
                    {
                        return;
                    }

                    if (enabled)
                    {
                        key.SetValue(ValueName, "\"" + Application.ExecutablePath + "\"",
                            RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(ValueName, false);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось изменить автозапуск:\n" + ex.Message,
                    Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }

    internal static class VpnStatus
    {
        // Returns a human readable state and sets "up" to true when either the
        // Happ TUN adapter is active or Happ has enabled the Windows system proxy.
        internal static string Describe(out bool up)
        {
            bool tun = false;
            try
            {
                NetworkInterface[] adapters = NetworkInterface.GetAllNetworkInterfaces();
                for (int i = 0; i < adapters.Length; i++)
                {
                    NetworkInterface adapter = adapters[i];
                    if (adapter.OperationalStatus != OperationalStatus.Up)
                    {
                        continue;
                    }

                    string name = adapter.Name ?? string.Empty;
                    string description = adapter.Description ?? string.Empty;
                    if (name.IndexOf("happ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        description.IndexOf("happ", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        tun = true;
                        break;
                    }
                }
            }
            catch
            {
            }

            bool proxy = false;
            if (!tun)
            {
                try
                {
                    using (RegistryKey key = Registry.CurrentUser.OpenSubKey(
                        @"Software\Microsoft\Windows\CurrentVersion\Internet Settings", false))
                    {
                        if (key != null)
                        {
                            object enabledValue = key.GetValue("ProxyEnable");
                            object serverValue = key.GetValue("ProxyServer");
                            bool enabled = enabledValue != null &&
                                           Convert.ToInt32(enabledValue) == 1;
                            string server = serverValue as string ?? string.Empty;

                            if (enabled &&
                                (server.IndexOf("127.0.0.1", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                 server.IndexOf("localhost", StringComparison.OrdinalIgnoreCase) >= 0))
                            {
                                proxy = true;
                            }
                        }
                    }
                }
                catch
                {
                }
            }

            up = tun || proxy;
            if (tun)
            {
                return "подключён (TUN)";
            }

            if (proxy)
            {
                return "подключён (прокси)";
            }

            return "отключён";
        }

        internal static bool IsUp()
        {
            bool up;
            Describe(out up);
            return up;
        }
    }

    internal sealed class HotkeyEventArgs : EventArgs
    {
        internal int Id { get; private set; }

        internal HotkeyEventArgs(int id)
        {
            Id = id;
        }
    }

    internal sealed class HotkeyWindow : NativeWindow
    {
        internal event EventHandler<HotkeyEventArgs> HotkeyPressed;

        internal HotkeyWindow()
        {
            CreateParams parameters = new CreateParams();
            parameters.Caption = "HappVpnHotkeyMessageWindow";
            CreateHandle(parameters);
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 0x0312) // WM_HOTKEY
            {
                EventHandler<HotkeyEventArgs> handler = HotkeyPressed;
                if (handler != null)
                {
                    handler(this, new HotkeyEventArgs(message.WParam.ToInt32()));
                }
            }

            base.WndProc(ref message);
        }
    }

    internal static class NativeMethods
    {
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool RegisterHotKey(IntPtr window, int id, int modifiers, uint key);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool UnregisterHotKey(IntPtr window, int id);
    }

    internal sealed class TrayContext : ApplicationContext
    {
        private const int MOD_ALT = 0x0001;
        private const int MOD_WIN = 0x0008;
        private const int MOD_NOREPEAT = 0x4000;

        private const int HOTKEY_ID = 1;
        private const int HOTKEY_MODIFIERS = MOD_WIN | MOD_ALT | MOD_NOREPEAT;
        private const uint HOTKEY_KEY = 0x56; // V
        private const string HOTKEY_DISPLAY = "Win+Alt+V";

        private readonly NotifyIcon tray;
        private readonly ContextMenuStrip menu;
        private readonly ToolStripMenuItem statusItem;
        private readonly ToolStripMenuItem autostartItem;
        private readonly System.Windows.Forms.Timer statusTimer;
        private readonly HotkeyWindow hotkeyWindow;
        private readonly Icon appIcon;
        private bool hotkeyRegistered;
        private DateTime lastActionUtc = DateTime.MinValue;

        internal TrayContext()
        {
            appIcon = LoadAppIcon();

            menu = new ContextMenuStrip();
            menu.ShowImageMargin = false;

            ToolStripMenuItem titleItem = new ToolStripMenuItem(Program.AppName);
            titleItem.Enabled = false;
            titleItem.Font = new Font(menu.Font, FontStyle.Bold);
            menu.Items.Add(titleItem);

            statusItem = new ToolStripMenuItem("Статус: …");
            statusItem.Enabled = false;
            menu.Items.Add(statusItem);
            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem toggleItem = new ToolStripMenuItem(
                "Переключить VPN", null, delegate { OnToggle(); });
            toggleItem.ShortcutKeyDisplayString = HOTKEY_DISPLAY;
            menu.Items.Add(toggleItem);

            menu.Items.Add(new ToolStripMenuItem(
                "Включить VPN", null, delegate { OnConnect(); }));
            menu.Items.Add(new ToolStripMenuItem(
                "Выключить VPN", null, delegate { OnDisconnect(); }));

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem(
                "Открыть окно Happ", null, delegate { OpenHapp(); }));

            autostartItem = new ToolStripMenuItem("Запускать при входе в Windows");
            autostartItem.Click += delegate { Autostart.Set(autostartItem.Checked); };
            menu.Items.Add(autostartItem);

            menu.Items.Add(new ToolStripMenuItem(
                "Горячая клавиша…", null, delegate { ShowHelp(); }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem(
                "Выход", null, delegate { ExitApp(); }));

            menu.Opening += delegate
            {
                RefreshStatus();
                autostartItem.Checked = Autostart.IsEnabled();
            };

            tray = new NotifyIcon();
            tray.Icon = appIcon;
            tray.Text = "Happ VPN";
            tray.ContextMenuStrip = menu;
            tray.Visible = true;
            tray.DoubleClick += delegate { OnToggle(); };

            hotkeyWindow = new HotkeyWindow();
            hotkeyWindow.HotkeyPressed += delegate(object sender, HotkeyEventArgs e)
            {
                if (e.Id == HOTKEY_ID)
                {
                    OnToggle();
                }
            };

            hotkeyRegistered = NativeMethods.RegisterHotKey(
                hotkeyWindow.Handle, HOTKEY_ID, HOTKEY_MODIFIERS, HOTKEY_KEY);

            statusTimer = new System.Windows.Forms.Timer();
            statusTimer.Interval = 3000;
            statusTimer.Tick += delegate { RefreshStatus(); };
            statusTimer.Start();

            RefreshStatus();

            if (!hotkeyRegistered)
            {
                tray.ShowBalloonTip(6000, Program.AppName,
                    "Не удалось назначить " + HOTKEY_DISPLAY +
                    ": комбинация занята другой программой.\n" +
                    "Пользуйтесь меню значка в трее.",
                    ToolTipIcon.Warning);
            }
            else
            {
                tray.ShowBalloonTip(4000, Program.AppName,
                    HOTKEY_DISPLAY + " — переключить VPN.\n" +
                    "Значок программы находится в трее.",
                    ToolTipIcon.Info);
            }
        }

        private static Icon LoadAppIcon()
        {
            try
            {
                Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (icon != null)
                {
                    return icon;
                }
            }
            catch
            {
            }

            return SystemIcons.Shield;
        }

        private bool CanAct()
        {
            DateTime now = DateTime.UtcNow;
            if ((now - lastActionUtc).TotalMilliseconds < 1500)
            {
                return false;
            }

            lastActionUtc = now;
            return true;
        }

        private void OnToggle()
        {
            if (!CanAct())
            {
                return;
            }

            string error;
            if (!Program.SendUri("happ://toggle", out error))
            {
                Notify("Не удалось запустить Happ:\n" + error, ToolTipIcon.Error);
                return;
            }

            Notify("Переключаю VPN…");
        }

        private void OnConnect()
        {
            if (!CanAct())
            {
                return;
            }

            if (VpnStatus.IsUp())
            {
                Notify("VPN уже подключён.");
                return;
            }

            string error;
            if (!Program.SendUri("happ://connect", out error))
            {
                Notify("Не удалось запустить Happ:\n" + error, ToolTipIcon.Error);
                return;
            }

            Notify("Включаю VPN…");
        }

        private void OnDisconnect()
        {
            if (!CanAct())
            {
                return;
            }

            if (!VpnStatus.IsUp())
            {
                Notify("VPN уже отключён.");
                return;
            }

            string error;
            if (!Program.SendUri("happ://disconnect", out error))
            {
                Notify("Не удалось запустить Happ:\n" + error, ToolTipIcon.Error);
                return;
            }

            Notify("Выключаю VPN…");
        }

        private void OpenHapp()
        {
            string error;
            if (!Program.SendUri("happ://open", out error))
            {
                Notify("Не удалось открыть Happ:\n" + error, ToolTipIcon.Error);
            }
        }

        private void RefreshStatus()
        {
            bool up;
            string state = VpnStatus.Describe(out up);

            statusItem.Text = "Статус: " + state;

            string tip = "Happ VPN: " + state + "  ·  " + HOTKEY_DISPLAY;
            if (tip.Length > 63)
            {
                tip = tip.Substring(0, 63);
            }

            tray.Text = tip;
        }

        private void Notify(string message)
        {
            Notify(message, ToolTipIcon.Info);
        }

        private void Notify(string message, ToolTipIcon icon)
        {
            try
            {
                tray.ShowBalloonTip(2500, Program.AppName, message, icon);
            }
            catch
            {
            }
        }

        private void ShowHelp()
        {
            MessageBox.Show(
                "Глобальная горячая клавиша:\n\n" +
                HOTKEY_DISPLAY + " — переключить VPN (вкл/выкл).\n\n" +
                "Двойной щелчок по значку в трее делает то же самое.\n\n" +
                "В меню значка также есть «Включить VPN», «Выключить VPN» " +
                "и «Открыть окно Happ».\n\n" +
                "Программа использует официальные ссылки Happ:\n" +
                "happ://toggle, happ://connect, happ://disconnect, happ://open.\n\n" +
                "Если " + HOTKEY_DISPLAY + " занята другой программой, " +
                "пользуйтесь меню в трее.",
                Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void ExitApp()
        {
            try
            {
                statusTimer.Stop();
                tray.Visible = false;

                if (hotkeyRegistered)
                {
                    NativeMethods.UnregisterHotKey(hotkeyWindow.Handle, HOTKEY_ID);
                    hotkeyRegistered = false;
                }

                hotkeyWindow.DestroyHandle();
                tray.Dispose();
                menu.Dispose();
            }
            catch
            {
            }

            ExitThread();
        }
    }
}
