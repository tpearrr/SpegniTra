using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace SpegniTra
{
    public sealed class PowerResult
    {
        public bool Success { get; private set; }
        public string Message { get; private set; }
        public int ExitCode { get; private set; }

        public PowerResult(bool success, string message, int exitCode)
        {
            Success = success;
            Message = message;
            ExitCode = exitCode;
        }
    }

    public static class NativeMethods
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWCP_ROUND = 2;

        private const uint EWX_LOGOFF = 0x00000000u;
        private const uint EWX_FORCE = 0x00000004u;

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int SetCurrentProcessExplicitAppUserModelID(string appID);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool LockWorkStation();

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ExitWindowsEx(uint uFlags, uint dwReason);

        public static void SetAppUserModelId(string appId)
        {
            try
            {
                SetCurrentProcessExplicitAppUserModelID(appId);
            }
            catch
            {
                // Non critico se non supportato.
            }
        }

        public static bool ForceLogOff()
        {
            return ExitWindowsEx(EWX_LOGOFF | EWX_FORCE, 0u);
        }

        public static void ApplyModernWindowFrame(Window window, Color borderColor, Color captionColor)
        {
            try
            {
                WindowInteropHelper helper = new WindowInteropHelper(window);
                IntPtr hwnd = helper.Handle;
                if (hwnd == IntPtr.Zero)
                {
                    return;
                }

                int darkMode = 1;
                DwmSetWindowAttribute(hwnd, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkMode, sizeof(int));

                int cornerPref = DWMWCP_ROUND;
                DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref cornerPref, sizeof(int));

                int borderRef = ToColorRef(borderColor);
                DwmSetWindowAttribute(hwnd, DWMWA_BORDER_COLOR, ref borderRef, sizeof(int));

                int captionRef = ToColorRef(captionColor);
                DwmSetWindowAttribute(hwnd, DWMWA_CAPTION_COLOR, ref captionRef, sizeof(int));
            }
            catch
            {
                // Su Windows 10 alcuni attributi DWM non sono disponibili: degrada senza errori.
            }
        }

        private static int ToColorRef(Color c)
        {
            return c.R | (c.G << 8) | (c.B << 16);
        }
    }

    public static class PowerController
    {
        private const int MaxNativeSeconds = 315360000;

        public static PowerResult ScheduleNativeWindowsTimer(PowerAction action, int seconds, bool force)
        {
            if (action != PowerAction.Shutdown && action != PowerAction.Restart)
            {
                return new PowerResult(false, "La modalità Windows nativa supporta solo Spegnimento e Riavvio.", -1);
            }

            if (seconds < 0) seconds = 0;
            if (seconds > MaxNativeSeconds) seconds = MaxNativeSeconds;

            string flag = (action == PowerAction.Shutdown) ? "/s" : "/r";
            string forceFlag = force ? " /f" : string.Empty;
            string args = string.Format("{0}{1} /t {2}", flag, forceFlag, seconds);

            PowerResult res = RunShutdownExe(args);
            if (res.Success)
            {
                return new PowerResult(true, "Timer registrato in Windows.", 0);
            }

            if (res.ExitCode == 1190)
            {
                return new PowerResult(
                    false,
                    "Esiste già un timer di spegnimento attivo in Windows.\n\nUsa 'Annulla timer Windows' oppure disattiva 'Modalità Windows' per usare il timer interno.",
                    res.ExitCode);
            }

            string detail = string.IsNullOrWhiteSpace(res.Message)
                ? string.Format("Impossibile avviare il timer di Windows (codice {0}).", res.ExitCode)
                : res.Message;
            return new PowerResult(false, detail, res.ExitCode);
        }

        public static PowerResult AbortNativeWindowsTimer()
        {
            PowerResult res = RunShutdownExe("/a");
            if (res.Success)
            {
                return new PowerResult(true, "Timer di Windows annullato correttamente.", 0);
            }
            if (res.ExitCode == 1116)
            {
                return new PowerResult(false, "Nessun timer di spegnimento Windows attivo da annullare.", 1116);
            }
            string detail = string.IsNullOrWhiteSpace(res.Message)
                ? string.Format("Impossibile annullare il timer di Windows (codice {0}).", res.ExitCode)
                : res.Message;
            return new PowerResult(false, detail, res.ExitCode);
        }

        public static PowerResult ExecuteImmediate(PowerAction action, bool force)
        {
            try
            {
                switch (action)
                {
                    case PowerAction.Shutdown:
                        return RunShutdownExe(force ? "/s /f /t 0" : "/s /t 0");

                    case PowerAction.Restart:
                        return RunShutdownExe(force ? "/r /f /t 0" : "/r /t 0");

                    case PowerAction.Sleep:
                        bool sleepOk = System.Windows.Forms.Application.SetSuspendState(
                            System.Windows.Forms.PowerState.Suspend,
                            false,
                            false);
                        return sleepOk
                            ? new PowerResult(true, "Sospensione avviata.", 0)
                            : new PowerResult(false, "Impossibile sospendere il computer. Verifica le impostazioni di risparmio energia di Windows.", -1);

                    case PowerAction.Hibernate:
                        PowerResult hib = RunShutdownExe("/h");
                        if (!hib.Success)
                        {
                            string msg = "Impossibile ibernare il computer.\nVerifica che l'ibernazione sia attiva (comando: powercfg /hibernate on).";
                            if (!string.IsNullOrWhiteSpace(hib.Message))
                            {
                                msg = msg + "\n\nDettaglio: " + hib.Message;
                            }
                            return new PowerResult(false, msg, hib.ExitCode);
                        }
                        return hib;

                    case PowerAction.LogOff:
                        if (force)
                        {
                            bool logOffOk = NativeMethods.ForceLogOff();
                            return logOffOk
                                ? new PowerResult(true, "Disconnessione avviata.", 0)
                                : new PowerResult(false, "Impossibile forzare la disconnessione della sessione.", Marshal.GetLastWin32Error());
                        }
                        return RunShutdownExe("/l");

                    case PowerAction.Lock:
                        bool lockOk = NativeMethods.LockWorkStation();
                        return lockOk
                            ? new PowerResult(true, "Schermo bloccato.", 0)
                            : new PowerResult(false, "Impossibile bloccare la schermata di Windows.", Marshal.GetLastWin32Error());

                    default:
                        return new PowerResult(false, "Azione non riconosciuta.", -1);
                }
            }
            catch (Exception ex)
            {
                return new PowerResult(false, "Errore durante l'esecuzione: " + ex.Message, -1);
            }
        }

        private static PowerResult RunShutdownExe(string arguments)
        {
            string exePath = Path.Combine(Environment.SystemDirectory, "shutdown.exe");
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = exePath;
            psi.Arguments = arguments;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;

            StringBuilder output = new StringBuilder();
            StringBuilder error = new StringBuilder();
            object sync = new object();

            try
            {
                using (Process proc = new Process())
                {
                    proc.StartInfo = psi;
                    proc.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
                    {
                        if (!string.IsNullOrEmpty(e.Data))
                        {
                            lock (sync) { output.AppendLine(e.Data); }
                        }
                    };
                    proc.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e)
                    {
                        if (!string.IsNullOrEmpty(e.Data))
                        {
                            lock (sync) { error.AppendLine(e.Data); }
                        }
                    };

                    if (!proc.Start())
                    {
                        return new PowerResult(false, "Impossibile avviare shutdown.exe.", -1);
                    }

                    proc.BeginOutputReadLine();
                    proc.BeginErrorReadLine();

                    if (!proc.WaitForExit(8000))
                    {
                        try { proc.Kill(); } catch { }
                        return new PowerResult(false, "Timeout durante la comunicazione con shutdown.exe.", -1);
                    }

                    proc.WaitForExit();

                    string combined;
                    lock (sync)
                    {
                        combined = error.Length > 0 ? error.ToString().Trim() : output.ToString().Trim();
                    }

                    return new PowerResult(proc.ExitCode == 0, combined, proc.ExitCode);
                }
            }
            catch (Exception ex)
            {
                return new PowerResult(false, "Errore di avvio di shutdown.exe: " + ex.Message, -1);
            }
        }
    }
}
