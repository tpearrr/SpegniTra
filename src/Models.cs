using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace SpegniTra
{
    public enum PowerAction
    {
        Shutdown = 0,
        Restart = 1,
        Sleep = 2,
        Hibernate = 3,
        LogOff = 4,
        Lock = 5
    }

    public enum TimerMode
    {
        Countdown = 0,
        ExactTime = 1
    }

    public sealed class ActionMeta
    {
        public PowerAction Action { get; private set; }
        public string ShortTitle { get; private set; }
        public string Noun { get; private set; }
        public string UpperNoun { get; private set; }
        public string CtaVerb { get; private set; }
        public string Description { get; private set; }
        public string AccentHex { get; private set; }
        public string AccentSoftHex { get; private set; }
        public string AccentEndHex { get; private set; }
        public bool SupportsNativeTimer { get; private set; }
        public bool SupportsForce { get; private set; }
        public string IconData { get; private set; }

        private ActionMeta(
            PowerAction action,
            string shortTitle,
            string noun,
            string upperNoun,
            string ctaVerb,
            string description,
            string accentHex,
            string accentSoftHex,
            string accentEndHex,
            bool supportsNativeTimer,
            bool supportsForce,
            string iconData)
        {
            Action = action;
            ShortTitle = shortTitle;
            Noun = noun;
            UpperNoun = upperNoun;
            CtaVerb = ctaVerb;
            Description = description;
            AccentHex = accentHex;
            AccentSoftHex = accentSoftHex;
            AccentEndHex = accentEndHex;
            SupportsNativeTimer = supportsNativeTimer;
            SupportsForce = supportsForce;
            IconData = iconData;
        }

        private static readonly ActionMeta[] _all = new ActionMeta[]
        {
            new ActionMeta(
                PowerAction.Shutdown,
                "Spegni",
                "spegnimento",
                "SPEGNIMENTO",
                "Avvia spegnimento",
                "Spegne completamente il computer",
                "#FF5D6C",
                "#26FF5D6C",
                "#FF8A5B",
                true,
                true,
                "M12,2.5 L12,11.5 M6.6,5.8 A8.2,8.2 0 1 0 17.4,5.8"),
            new ActionMeta(
                PowerAction.Restart,
                "Riavvia",
                "riavvio",
                "RIAVVIO",
                "Avvia riavvio",
                "Chiude la sessione e riavvia Windows",
                "#38BDF8",
                "#2438BDF8",
                "#60A5FA",
                true,
                true,
                "M19.2,8.2 A8,8 0 1 0 19.8,14 M19.2,3.5 L19.2,8.3 L14.4,8.3"),
            new ActionMeta(
                PowerAction.Sleep,
                "Sospendi",
                "sospensione",
                "SOSPENSIONE",
                "Avvia sospensione",
                "Mette il PC in modalità risparmio energetico",
                "#818CF8",
                "#24818CF8",
                "#A78BFA",
                false,
                false,
                "M19.5,14.6 A8.2,8.2 0 1 1 9.4,4.5 A6.6,6.6 0 0 0 19.5,14.6 Z"),
            new ActionMeta(
                PowerAction.Hibernate,
                "Iberna",
                "ibernazione",
                "IBERNAZIONE",
                "Avvia ibernazione",
                "Salva la sessione su disco e spegne il PC",
                "#34D399",
                "#2434D399",
                "#2DD4BF",
                false,
                false,
                "M12,3 L12,21 M4.2,7.5 L19.8,16.5 M19.8,7.5 L4.2,16.5 M9.6,4.8 L12,7.2 L14.4,4.8 M9.6,19.2 L12,16.8 L14.4,19.2"),
            new ActionMeta(
                PowerAction.LogOff,
                "Disconnetti",
                "disconnessione",
                "DISCONNESSIONE",
                "Avvia disconnessione",
                "Chiude la sessione utente corrente",
                "#FBBF24",
                "#24FBBF24",
                "#FB923C",
                false,
                true,
                "M10,4 L5.5,4 A1.5,1.5 0 0 0 4,5.5 L4,18.5 A1.5,1.5 0 0 0 5.5,20 L10,20 M14.8,7.5 L19.5,12 L14.8,16.5 M9,12 L19.3,12"),
            new ActionMeta(
                PowerAction.Lock,
                "Blocca",
                "blocco",
                "BLOCCO SCHERMO",
                "Avvia blocco",
                "Blocca la schermata (come Win+L)",
                "#93C5FD",
                "#2493C5FD",
                "#67E8F9",
                false,
                false,
                "M7,10.5 L17,10.5 A2,2 0 0 1 19,12.5 L19,18.5 A2,2 0 0 1 17,20.5 L7,20.5 A2,2 0 0 1 5,18.5 L5,12.5 A2,2 0 0 1 7,10.5 Z M8.5,10.5 L8.5,7.5 A3.5,3.5 0 0 1 15.5,7.5 L15.5,10.5 M12,14.5 L12,16.8")
        };

        public static ActionMeta[] All
        {
            get { return _all; }
        }

        public static ActionMeta Get(PowerAction action)
        {
            for (int i = 0; i < _all.Length; i++)
            {
                if (_all[i].Action == action)
                {
                    return _all[i];
                }
            }
            return _all[0];
        }
    }

    public sealed class AppSettings
    {
        public PowerAction LastAction { get; set; }
        public TimerMode LastMode { get; set; }
        public int CountdownSeconds { get; set; }
        public int ExactHour { get; set; }
        public int ExactMinute { get; set; }
        public bool ForceCloseApps { get; set; }
        public bool WarnBeforeAction { get; set; }
        public bool MinimizeToTrayOnStart { get; set; }
        public bool UseNativeWindowsTimer { get; set; }
        public bool AlwaysOnTop { get; set; }
        public int TimerDial { get; set; } // 0 = anello, 1..3 = quadranti da lontano

        public bool NativeTimerActive { get; set; }
        public PowerAction NativeTimerAction { get; set; }
        public long NativeTimerTargetUtcTicks { get; set; }
        public long NativeTimerStartedUtcTicks { get; set; }
        public int NativeTimerTotalSeconds { get; set; }

        public AppSettings()
        {
            LastAction = PowerAction.Shutdown;
            LastMode = TimerMode.Countdown;
            CountdownSeconds = 1800; // 30 minuti
            ExactHour = 2;
            ExactMinute = 0;
            ForceCloseApps = false;
            WarnBeforeAction = true;
            MinimizeToTrayOnStart = false;
            UseNativeWindowsTimer = false;
            AlwaysOnTop = false;
            TimerDial = 0;
            NativeTimerActive = false;
            NativeTimerAction = PowerAction.Shutdown;
            NativeTimerTargetUtcTicks = 0;
            NativeTimerStartedUtcTicks = 0;
            NativeTimerTotalSeconds = 0;
        }

        public void ClearNativeTimer()
        {
            NativeTimerActive = false;
            NativeTimerTargetUtcTicks = 0;
            NativeTimerStartedUtcTicks = 0;
            NativeTimerTotalSeconds = 0;
        }
    }

    public static class SettingsStore
    {
        private static string GetSettingsPath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "SpegniTra", "settings.ini");
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                string path = GetSettingsPath();
                if (!File.Exists(path))
                {
                    return s;
                }

                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                    {
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq <= 0)
                    {
                        continue;
                    }
                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();
                    map[key] = val;
                }

                s.LastAction = ParseEnum(map, "LastAction", s.LastAction);
                s.LastMode = ParseEnum(map, "LastMode", s.LastMode);
                s.CountdownSeconds = Clamp(ParseInt(map, "CountdownSeconds", s.CountdownSeconds), 0, 359999);
                s.ExactHour = Clamp(ParseInt(map, "ExactHour", s.ExactHour), 0, 23);
                s.ExactMinute = Clamp(ParseInt(map, "ExactMinute", s.ExactMinute), 0, 59);
                s.ForceCloseApps = ParseBool(map, "ForceCloseApps", s.ForceCloseApps);
                s.WarnBeforeAction = ParseBool(map, "WarnBeforeAction", s.WarnBeforeAction);
                s.MinimizeToTrayOnStart = ParseBool(map, "MinimizeToTrayOnStart", s.MinimizeToTrayOnStart);
                s.UseNativeWindowsTimer = ParseBool(map, "UseNativeWindowsTimer", s.UseNativeWindowsTimer);
                s.AlwaysOnTop = ParseBool(map, "AlwaysOnTop", s.AlwaysOnTop);
                s.TimerDial = Clamp(ParseInt(map, "TimerDial", s.TimerDial), 0, 3);

                s.NativeTimerActive = ParseBool(map, "NativeTimerActive", false);
                s.NativeTimerAction = ParseEnum(map, "NativeTimerAction", PowerAction.Shutdown);
                s.NativeTimerTargetUtcTicks = ParseLong(map, "NativeTimerTargetUtcTicks", 0);
                s.NativeTimerStartedUtcTicks = ParseLong(map, "NativeTimerStartedUtcTicks", 0);
                s.NativeTimerTotalSeconds = Clamp(ParseInt(map, "NativeTimerTotalSeconds", 0), 0, 315360000);
            }
            catch
            {
                // Se il file di configurazione e corrotto, si usano i valori predefiniti.
            }
            return s;
        }

        public static void Save(AppSettings s)
        {
            if (s == null)
            {
                return;
            }
            try
            {
                string path = GetSettingsPath();
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# Configurazione SpegniTra");
                sb.AppendLine("LastAction=" + s.LastAction.ToString());
                sb.AppendLine("LastMode=" + s.LastMode.ToString());
                sb.AppendLine("CountdownSeconds=" + s.CountdownSeconds.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("ExactHour=" + s.ExactHour.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("ExactMinute=" + s.ExactMinute.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("ForceCloseApps=" + (s.ForceCloseApps ? "1" : "0"));
                sb.AppendLine("WarnBeforeAction=" + (s.WarnBeforeAction ? "1" : "0"));
                sb.AppendLine("MinimizeToTrayOnStart=" + (s.MinimizeToTrayOnStart ? "1" : "0"));
                sb.AppendLine("UseNativeWindowsTimer=" + (s.UseNativeWindowsTimer ? "1" : "0"));
                sb.AppendLine("AlwaysOnTop=" + (s.AlwaysOnTop ? "1" : "0"));
                sb.AppendLine("TimerDial=" + s.TimerDial.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("NativeTimerActive=" + (s.NativeTimerActive ? "1" : "0"));
                sb.AppendLine("NativeTimerAction=" + s.NativeTimerAction.ToString());
                sb.AppendLine("NativeTimerTargetUtcTicks=" + s.NativeTimerTargetUtcTicks.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("NativeTimerStartedUtcTicks=" + s.NativeTimerStartedUtcTicks.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("NativeTimerTotalSeconds=" + s.NativeTimerTotalSeconds.ToString(CultureInfo.InvariantCulture));

                string tmp = path + ".tmp";
                File.WriteAllText(tmp, sb.ToString(), new UTF8Encoding(false));
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
                File.Move(tmp, path);
            }
            catch
            {
                // Ignora errori di scrittura non critici.
            }
        }

        private static int Clamp(int val, int min, int max)
        {
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }

        private static int ParseInt(Dictionary<string, string> map, string key, int fallback)
        {
            string raw;
            int val;
            if (map.TryGetValue(key, out raw) && int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out val))
            {
                return val;
            }
            return fallback;
        }

        private static long ParseLong(Dictionary<string, string> map, string key, long fallback)
        {
            string raw;
            long val;
            if (map.TryGetValue(key, out raw) && long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out val))
            {
                return val;
            }
            return fallback;
        }

        private static bool ParseBool(Dictionary<string, string> map, string key, bool fallback)
        {
            string raw;
            if (map.TryGetValue(key, out raw))
            {
                if (raw == "1" || string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase)) return true;
                if (raw == "0" || string.Equals(raw, "false", StringComparison.OrdinalIgnoreCase)) return false;
            }
            return fallback;
        }

        private static T ParseEnum<T>(Dictionary<string, string> map, string key, T fallback) where T : struct
        {
            string raw;
            T val;
            if (map.TryGetValue(key, out raw) && Enum.TryParse<T>(raw, true, out val))
            {
                return val;
            }
            return fallback;
        }
    }

    public static class TimeFormatHelper
    {
        private static readonly CultureInfo _it = new CultureInfo("it-IT");

        public static string FormatClock(TimeSpan span)
        {
            if (span.TotalSeconds < 0)
            {
                span = TimeSpan.Zero;
            }
            int totalHours = (int)Math.Floor(span.TotalHours);
            return string.Format(CultureInfo.InvariantCulture, "{0:00}:{1:00}:{2:00}", totalHours, span.Minutes, span.Seconds);
        }

        public static string FormatHuman(TimeSpan span)
        {
            if (span.TotalSeconds <= 0)
            {
                return "adesso";
            }
            int totalSeconds = (int)Math.Ceiling(span.TotalSeconds);
            int hours = totalSeconds / 3600;
            int minutes = (totalSeconds % 3600) / 60;
            int seconds = totalSeconds % 60;

            if (hours > 0 && minutes > 0)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0}h {1}m", hours, minutes);
            }
            if (hours > 0)
            {
                return hours == 1 ? "1 ora" : string.Format(CultureInfo.InvariantCulture, "{0} ore", hours);
            }
            if (minutes > 0 && seconds > 0 && totalSeconds < 600)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0}m {1}s", minutes, seconds);
            }
            if (minutes > 0)
            {
                return string.Format(CultureInfo.InvariantCulture, "{0} min", minutes);
            }
            return string.Format(CultureInfo.InvariantCulture, "{0} sec", seconds);
        }

        public static DateTimeOffset ResolveNextExactTime(int hour, int minute, DateTimeOffset nowLocal)
        {
            DateTime candidateDate = new DateTime(nowLocal.Year, nowLocal.Month, nowLocal.Day, hour, minute, 0, DateTimeKind.Unspecified);
            DateTimeOffset candidate = new DateTimeOffset(candidateDate, nowLocal.Offset);
            if (candidate <= nowLocal.AddSeconds(1))
            {
                candidateDate = candidateDate.AddDays(1);
                candidate = new DateTimeOffset(candidateDate, nowLocal.Offset);
            }
            return candidate;
        }

        public static string FormatDayAndTime(DateTimeOffset targetLocal, DateTimeOffset nowLocal)
        {
            string dayPrefix;
            if (targetLocal.Date == nowLocal.Date)
            {
                dayPrefix = "Oggi";
            }
            else if (targetLocal.Date == nowLocal.Date.AddDays(1))
            {
                dayPrefix = "Domani";
            }
            else
            {
                dayPrefix = targetLocal.ToString("ddd d MMM", _it);
                if (dayPrefix.Length > 0)
                {
                    dayPrefix = char.ToUpper(dayPrefix[0], _it) + dayPrefix.Substring(1);
                }
            }
            return string.Format(CultureInfo.InvariantCulture, "{0}, {1:00}:{2:00}", dayPrefix, targetLocal.Hour, targetLocal.Minute);
        }
    }
}
