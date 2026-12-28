using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace SpegniTra
{
    public sealed class TrayService : IDisposable
    {
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _menu;
        private readonly ToolStripMenuItem _statusItem;
        private readonly ToolStripMenuItem _openItem;
        private readonly ToolStripMenuItem _pauseItem;
        private readonly ToolStripMenuItem _add10Item;
        private readonly ToolStripMenuItem _cancelItem;
        private readonly ToolStripMenuItem _quickMenu;
        private readonly ToolStripMenuItem _abortWindowsItem;
        private readonly ToolStripMenuItem _exitItem;
        private Icon _ownedIcon;
        private bool _disposed;

        public event EventHandler OpenRequested;
        public event EventHandler TogglePauseRequested;
        public event EventHandler Add10MinutesRequested;
        public event EventHandler CancelTimerRequested;
        public event EventHandler AbortWindowsTimerRequested;
        public event EventHandler ExitRequested;
        public event Action<int> QuickShutdownRequested;

        public TrayService()
        {
            _menu = new ContextMenuStrip();
            _menu.Renderer = new DarkMenuRenderer();
            _menu.ShowImageMargin = false;
            _menu.BackColor = Color.FromArgb(16, 21, 31);
            _menu.ForeColor = Color.FromArgb(241, 245, 249);
            _menu.Font = new Font("Segoe UI", 9.5f);

            _statusItem = new ToolStripMenuItem("SpegniTra — Pronto");
            _statusItem.Enabled = false;
            _menu.Items.Add(_statusItem);

            _menu.Items.Add(new ToolStripSeparator());

            _openItem = new ToolStripMenuItem("Apri SpegniTra");
            _openItem.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            _openItem.Click += delegate(object s, EventArgs e)
            {
                if (OpenRequested != null) OpenRequested(this, EventArgs.Empty);
            };
            _menu.Items.Add(_openItem);

            _quickMenu = new ToolStripMenuItem("Spegnimento rapido");
            _quickMenu.DropDown.BackColor = Color.FromArgb(16, 21, 31);
            _quickMenu.DropDown.ForeColor = Color.FromArgb(241, 245, 249);
            _quickMenu.DropDown.Renderer = new DarkMenuRenderer();
            ((ToolStripDropDownMenu)_quickMenu.DropDown).ShowImageMargin = false;

            AddQuickItem("Tra 15 minuti", 900);
            AddQuickItem("Tra 30 minuti", 1800);
            AddQuickItem("Tra 1 ora", 3600);
            AddQuickItem("Tra 2 ore", 7200);
            _menu.Items.Add(_quickMenu);

            _pauseItem = new ToolStripMenuItem("Pausa");
            _pauseItem.Visible = false;
            _pauseItem.Click += delegate(object s, EventArgs e)
            {
                if (TogglePauseRequested != null) TogglePauseRequested(this, EventArgs.Empty);
            };
            _menu.Items.Add(_pauseItem);

            _add10Item = new ToolStripMenuItem("Posticipa +10 min");
            _add10Item.Visible = false;
            _add10Item.Click += delegate(object s, EventArgs e)
            {
                if (Add10MinutesRequested != null) Add10MinutesRequested(this, EventArgs.Empty);
            };
            _menu.Items.Add(_add10Item);

            _cancelItem = new ToolStripMenuItem("Annulla timer attivo");
            _cancelItem.Visible = false;
            _cancelItem.Click += delegate(object s, EventArgs e)
            {
                if (CancelTimerRequested != null) CancelTimerRequested(this, EventArgs.Empty);
            };
            _menu.Items.Add(_cancelItem);

            _menu.Items.Add(new ToolStripSeparator());

            _abortWindowsItem = new ToolStripMenuItem("Annulla timer Windows (shutdown /a)");
            _abortWindowsItem.Click += delegate(object s, EventArgs e)
            {
                if (AbortWindowsTimerRequested != null) AbortWindowsTimerRequested(this, EventArgs.Empty);
            };
            _menu.Items.Add(_abortWindowsItem);

            _exitItem = new ToolStripMenuItem("Esci");
            _exitItem.Click += delegate(object s, EventArgs e)
            {
                if (ExitRequested != null) ExitRequested(this, EventArgs.Empty);
            };
            _menu.Items.Add(_exitItem);

            _notifyIcon = new NotifyIcon();
            _notifyIcon.Text = "SpegniTra — Pronto";
            _notifyIcon.ContextMenuStrip = _menu;
            _notifyIcon.Icon = LoadTrayIcon();
            _notifyIcon.Visible = true;
            _notifyIcon.MouseClick += delegate(object s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left && OpenRequested != null)
                {
                    OpenRequested(this, EventArgs.Empty);
                }
            };
            _notifyIcon.DoubleClick += delegate(object s, EventArgs e)
            {
                if (OpenRequested != null) OpenRequested(this, EventArgs.Empty);
            };
        }

        private void AddQuickItem(string label, int seconds)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(label);
            item.Click += delegate(object s, EventArgs e)
            {
                if (QuickShutdownRequested != null) QuickShutdownRequested(seconds);
            };
            _quickMenu.DropDownItems.Add(item);
        }

        private Icon LoadTrayIcon()
        {
            try
            {
                string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                if (!string.IsNullOrEmpty(exePath) && File.Exists(exePath))
                {
                    Icon extracted = Icon.ExtractAssociatedIcon(exePath);
                    if (extracted != null)
                    {
                        _ownedIcon = extracted;
                        return extracted;
                    }
                }
            }
            catch
            {
                // Fallback sotto.
            }

            try
            {
                string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "SpegniTra.ico");
                if (File.Exists(icoPath))
                {
                    _ownedIcon = new Icon(icoPath);
                    return _ownedIcon;
                }
            }
            catch
            {
                // Fallback di sistema.
            }

            return SystemIcons.Application;
        }

        public void UpdateState(bool active, bool isNative, bool isPaused, string actionNoun, TimeSpan remaining)
        {
            if (_disposed) return;

            if (!active)
            {
                _statusItem.Text = "SpegniTra — Nessun timer attivo";
                SetTooltip("SpegniTra — Nessun timer attivo");
                _pauseItem.Visible = false;
                _add10Item.Visible = false;
                _cancelItem.Visible = false;
                _quickMenu.Visible = true;
                return;
            }

            string clock = TimeFormatHelper.FormatClock(remaining);
            string stateTag = isPaused ? " (pausa)" : (isNative ? " (Win)" : string.Empty);
            string line = string.Format("{0}{1} — {2}", CapFirst(actionNoun), stateTag, clock);

            _statusItem.Text = line;
            SetTooltip("SpegniTra: " + line);

            _quickMenu.Visible = false;
            _cancelItem.Visible = true;
            _pauseItem.Visible = !isNative;
            _pauseItem.Text = isPaused ? "Riprendi timer" : "Metti in pausa";
            _add10Item.Visible = !isNative;
        }

        public void ShowNotification(string title, string message, ToolTipIcon icon)
        {
            if (_disposed) return;
            try
            {
                _notifyIcon.BalloonTipTitle = title;
                _notifyIcon.BalloonTipText = message;
                _notifyIcon.BalloonTipIcon = icon;
                _notifyIcon.ShowBalloonTip(4000);
            }
            catch
            {
                // Ignora se le notifiche sono disattivate.
            }
        }

        private void SetTooltip(string text)
        {
            if (text.Length > 63)
            {
                text = text.Substring(0, 63);
            }
            _notifyIcon.Text = text;
        }

        private static string CapFirst(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            if (s.Length == 1) return s.ToUpper();
            return char.ToUpper(s[0]) + s.Substring(1);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try
            {
                _notifyIcon.Visible = false;
                _notifyIcon.Dispose();
            }
            catch { }
            try { _menu.Dispose(); } catch { }
            try
            {
                if (_ownedIcon != null) _ownedIcon.Dispose();
            }
            catch { }
        }
    }
}
