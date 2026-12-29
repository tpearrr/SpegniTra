using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Shell;
using System.Windows.Threading;
using Button = System.Windows.Controls.Button;
using Color = System.Windows.Media.Color;
using Cursors = System.Windows.Input.Cursors;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using Orientation = System.Windows.Controls.Orientation;
using Path = System.IO.Path;
using Point = System.Windows.Point;
using TextBox = System.Windows.Controls.TextBox;

namespace SpegniTra
{
    public sealed class MainWindow : Window
    {
        private const double AdjustFraction = 0.10;
        // -10% non scende mai sotto questa soglia: evita di far scattare l'azione con un clic.
        private const int MinRemainingAfterShortenSeconds = 60;
        private const int DialCount = 4; // anello + 3 quadranti da lontano

        private readonly AppSettings _settings;
        private readonly TrayService _tray;
        private readonly DispatcherTimer _tickTimer;

        // Chrome / titlebar
        private Border _brandBadge;
        private Border _topAmbient;
        private Button _backBtn;
        private Button _pinBtn;
        private System.Windows.Shapes.Path _pinIcon;

        // Views
        private Grid _setupView;
        private Grid _activeView;
        private UIElement _currentView;

        // Setup controls
        private TextBlock _actionDescBlock;
        private readonly List<ActionTile> _actionTiles;
        private Button _modeCountdownBtn;
        private Button _modeExactBtn;
        private StackPanel _countdownPanel;
        private StackPanel _exactTimePanel;
        private TimeUnitSpinner _cdHours;
        private TimeUnitSpinner _cdMinutes;
        private TimeUnitSpinner _cdSeconds;
        private readonly List<KeyValuePair<int, Button>> _cdPresetButtons;
        private TimeUnitSpinner _exHours;
        private TimeUnitSpinner _exMinutes;
        private TextBlock _exactPreviewText;
        private Border _exactPreviewPill;
        private OptionCard _optForce;
        private OptionCard _optWarn;
        private OptionCard _optTray;
        private OptionCard _optNative;
        private Button _startBtn;
        private Button _abortWinFooterBtn;

        // Active controls
        private Border _bannerBorder;
        private System.Windows.Shapes.Path _bannerIcon;
        private TextBlock _bannerText;
        private Button _bannerActionBtn;
        private RadialProgressRing _ring;
        private Grid _ringHost;
        private DistanceDial _distanceDial;
        private Grid _dialHost;
        private TranslateTransform _dialSlide;
        private readonly Ellipse[] _dialDots = new Ellipse[DialCount];
        private double _dialDragStartX = double.NaN;
        private DateTime _lastDialWheelUtc = DateTime.MinValue;
        private Border _activeActionBadge;
        private System.Windows.Shapes.Path _activeActionIcon;
        private TextBlock _activeActionLabel;
        private TextBlock _activeCountdownText;
        private TextBlock _activeTargetText;
        private Ellipse _liveDot;
        private TextBlock _liveStatusText;
        private TextBlock _activeMetaText;
        private Grid _quickAdjustRow;
        private Button _minusPercentBtn;
        private Button _plusPercentBtn;
        private Button _cancelTimerBtn;
        private Button _executeNowBtn;
        private MiniFlag _flagForce;
        private MiniFlag _flagWarn;
        private MiniFlag _flagTray;
        private MiniFlag _flagNative;

        // Footer
        private TextBlock _footerStatusText;

        // State
        private PowerAction _selectedAction;
        private TimerMode _selectedMode;
        private bool _timerActive;
        private bool _timerIsNative;
        private bool _homeWhileActive; // home aperta con la freccia mentre il timer continua
        private bool _warningFired;
        private bool _wakeMissed;
        private bool _forceExit;
        private PowerAction _activeAction;
        private DateTimeOffset _activeStartedUtc;
        private DateTimeOffset _activeTargetUtc;
        private int _activeTotalSeconds;
        private int _activeBaseSeconds; // durata impostata all'avvio, base fissa per +/-10%
        private bool _activeForce;
        private bool _activeWarn;
        private int _lastDisplayedSecond = -1;
        private int _pulsePhase;

        public MainWindow(AppSettings settings)
        {
            _settings = settings;
            _actionTiles = new List<ActionTile>();
            _cdPresetButtons = new List<KeyValuePair<int, Button>>();
            _selectedAction = settings.LastAction;
            _selectedMode = settings.LastMode;

            ConfigureWindow();
            BuildLayout();

            _tray = new TrayService();
            WireTrayEvents();

            _tickTimer = new DispatcherTimer(DispatcherPriority.Normal, Dispatcher);
            _tickTimer.Interval = TimeSpan.FromMilliseconds(250);
            _tickTimer.Tick += OnTick;

            LoadInitialValues();
            ApplyActionTheme();
            UpdateModeUI();
            UpdateStartButtonText();
            UpdateOptionStates();

            // Ripristina un eventuale timer nativo di Windows gia avviato da SpegniTra.
            RestoreNativeTimerIfPending();
        }

        private void ConfigureWindow()
        {
            Title = "SpegniTra";
            Width = 484;
            Height = 656;
            MinWidth = 484;
            MinHeight = 656;
            ResizeMode = ResizeMode.CanMinimize;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = false;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Theme.BgWindow;
            FontFamily = Theme.BodyFont;
            Topmost = _settings.AlwaysOnTop;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            Resources.Add(typeof(System.Windows.Controls.ToolTip), Theme.CreateDarkToolTipStyle());

            WindowChrome chrome = new WindowChrome();
            chrome.GlassFrameThickness = new Thickness(0, 0, 0, 1);
            chrome.CaptionHeight = 0;
            chrome.CornerRadius = new CornerRadius(0);
            chrome.ResizeBorderThickness = new Thickness(0);
            WindowChrome.SetWindowChrome(this, chrome);

            try
            {
                string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets", "SpegniTra.ico");
                if (File.Exists(icoPath))
                {
                    Icon = BitmapFrame.Create(new Uri(icoPath, UriKind.Absolute));
                }
            }
            catch
            {
                // Ignora se non disponibile.
            }

            SourceInitialized += delegate(object s, EventArgs e)
            {
                NativeMethods.ApplyModernWindowFrame(this, Theme.BorderWindowColor, Theme.BgWindowColor);
            };

            KeyDown += OnWindowKeyDown;
            Closing += OnWindowClosing;
            Closed += OnWindowClosed;
        }

        private void BuildLayout()
        {
            Border outerFrame = new Border();
            outerFrame.Background = Theme.BgWindow;
            outerFrame.BorderBrush = new SolidColorBrush(Theme.BorderWindowColor);
            outerFrame.BorderThickness = new Thickness(1);

            Grid shell = new Grid();
            shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(44) }); // Titlebar
            shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Body
            shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(32) }); // Footer

            // Subtle ambient top glow inside window
            _topAmbient = new Border();
            _topAmbient.Height = 150;
            _topAmbient.VerticalAlignment = VerticalAlignment.Top;
            _topAmbient.IsHitTestVisible = false;
            _topAmbient.Background = new LinearGradientBrush(
                Color.FromArgb(16, 255, 93, 108),
                Color.FromArgb(0, 11, 14, 20),
                new Point(0.5, 0),
                new Point(0.5, 1));
            Grid.SetRowSpan(_topAmbient, 2);
            shell.Children.Add(_topAmbient);

            UIElement titleBar = BuildTitleBar();
            Grid.SetRow(titleBar, 0);
            shell.Children.Add(titleBar);

            Grid bodyHost = new Grid();
            bodyHost.Margin = new Thickness(22, 4, 22, 8);
            Grid.SetRow(bodyHost, 1);

            _setupView = BuildSetupView();
            _activeView = BuildActiveView();
            _activeView.Visibility = Visibility.Collapsed;
            _activeView.Opacity = 0;
            _currentView = _setupView;

            bodyHost.Children.Add(_setupView);
            bodyHost.Children.Add(_activeView);
            shell.Children.Add(bodyHost);

            UIElement footer = BuildFooter();
            Grid.SetRow(footer, 2);
            shell.Children.Add(footer);

            outerFrame.Child = shell;
            Content = outerFrame;
        }

        private UIElement BuildTitleBar()
        {
            Grid bar = new Grid();
            bar.Background = Brushes.Transparent;
            bar.Margin = new Thickness(16, 0, 10, 0);
            bar.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { DragMove(); } catch { }
                }
            };

            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel brand = new StackPanel();
            brand.Orientation = Orientation.Horizontal;
            brand.VerticalAlignment = VerticalAlignment.Center;

            _brandBadge = new Border();
            _brandBadge.Width = 22;
            _brandBadge.Height = 22;
            _brandBadge.CornerRadius = new CornerRadius(7);
            _brandBadge.Margin = new Thickness(0, 0, 9, 0);
            System.Windows.Shapes.Path brandIcon = Theme.CreateIcon(ActionMeta.Get(PowerAction.Shutdown).IconData, 12.5, Theme.TextPrimary, 2.1, false);
            brandIcon.HorizontalAlignment = HorizontalAlignment.Center;
            brandIcon.VerticalAlignment = VerticalAlignment.Center;
            _brandBadge.Child = brandIcon;

            TextBlock titleText = new TextBlock();
            titleText.Text = "SpegniTra";
            titleText.FontFamily = Theme.DisplayFont;
            titleText.FontSize = 13.5;
            titleText.FontWeight = FontWeights.Bold;
            titleText.Foreground = Theme.TextPrimary;
            titleText.VerticalAlignment = VerticalAlignment.Center;

            Border tagPill = new Border();
            tagPill.Background = Theme.BgElevated;
            tagPill.BorderBrush = Theme.BorderSubtle;
            tagPill.BorderThickness = new Thickness(1);
            tagPill.CornerRadius = new CornerRadius(5);
            tagPill.Padding = new Thickness(6, 1, 6, 1);
            tagPill.Margin = new Thickness(8, 1, 0, 0);
            tagPill.VerticalAlignment = VerticalAlignment.Center;
            TextBlock tagText = new TextBlock();
            tagText.Text = "TIMER PC";
            tagText.FontSize = 9;
            tagText.FontWeight = FontWeights.Bold;
            tagText.Foreground = Theme.TextMuted;
            tagPill.Child = tagText;

            _backBtn = Theme.CreateIconButton(Theme.IconBack, 14, "Torna alla home (il timer continua)", Theme.BgCardHover, Theme.TextPrimary);
            _backBtn.Margin = new Thickness(-6, 0, 8, 0);
            _backBtn.Visibility = Visibility.Collapsed;
            _backBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                ShowHomeKeepingTimer();
            };

            brand.Children.Add(_backBtn);
            brand.Children.Add(_brandBadge);
            brand.Children.Add(titleText);
            brand.Children.Add(tagPill);
            Grid.SetColumn(brand, 0);
            bar.Children.Add(brand);

            StackPanel windowBtns = new StackPanel();
            windowBtns.Orientation = Orientation.Horizontal;
            windowBtns.VerticalAlignment = VerticalAlignment.Center;

            _pinIcon = Theme.CreateIcon(Theme.IconPin, 12.5, Theme.TextSecondary, 1.5, true);
            _pinBtn = new Button();
            _pinBtn.Width = 32;
            _pinBtn.Height = 28;
            _pinBtn.Background = Theme.Transparent;
            _pinBtn.BorderBrush = Theme.Transparent;
            _pinBtn.BorderThickness = new Thickness(0);
            _pinBtn.Cursor = Cursors.Hand;
            _pinBtn.Focusable = false;
            _pinBtn.ToolTip = "Sempre in primo piano";
            _pinBtn.Content = _pinIcon;
            _pinBtn.HorizontalContentAlignment = HorizontalAlignment.Center;
            _pinBtn.VerticalContentAlignment = VerticalAlignment.Center;
            _pinBtn.Template = Theme.CreateRoundedButtonTemplate(7, Theme.BgCardHover, Theme.BrushFromHex("#28354B"), null);
            _pinBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                _settings.AlwaysOnTop = !_settings.AlwaysOnTop;
                Topmost = _settings.AlwaysOnTop;
                UpdatePinVisual();
                SettingsStore.Save(_settings);
            };
            UpdatePinVisual();

            Button trayBtn = Theme.CreateIconButton(Theme.IconTray, 13, "Riduci nella barra di sistema (tray)", Theme.BgCardHover, Theme.TextSecondary);
            trayBtn.Margin = new Thickness(2, 0, 0, 0);
            trayBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                HideToTray(_timerActive);
            };

            Button minBtn = Theme.CreateIconButton(Theme.IconMinimize, 11.5, "Riduci a icona", Theme.BgCardHover, Theme.TextSecondary);
            minBtn.Margin = new Thickness(2, 0, 0, 0);
            minBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                WindowState = WindowState.Minimized;
            };

            Button closeBtn = Theme.CreateIconButton(Theme.IconClose, 11.5, "Chiudi", Theme.BrushFromHex("#C42B39"), Theme.TextSecondary);
            closeBtn.Margin = new Thickness(2, 0, 0, 0);
            closeBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                Close();
            };

            windowBtns.Children.Add(_pinBtn);
            windowBtns.Children.Add(trayBtn);
            windowBtns.Children.Add(minBtn);
            windowBtns.Children.Add(closeBtn);
            Grid.SetColumn(windowBtns, 1);
            bar.Children.Add(windowBtns);

            return bar;
        }

        private Grid BuildSetupView()
        {
            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(18) }); // label
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(6) });  // gap
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(136) }); // 3x2 tiles (64+8+64)
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) }); // gap
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) }); // segmented switcher
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) }); // gap
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(172) }); // time picker card
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(12) }); // gap
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(100) }); // 2x2 options (46+8+46)
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // flexible spacer
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) }); // hero CTA

            // Row 0: Section Header
            Grid actionHeader = new Grid();
            TextBlock actionLbl = new TextBlock();
            actionLbl.Text = "AZIONE";
            actionLbl.FontSize = 10.2;
            actionLbl.FontWeight = FontWeights.Bold;
            actionLbl.Foreground = Theme.TextMuted;
            actionLbl.VerticalAlignment = VerticalAlignment.Center;

            _actionDescBlock = new TextBlock();
            _actionDescBlock.FontSize = 10.8;
            _actionDescBlock.Foreground = Theme.TextSecondary;
            _actionDescBlock.HorizontalAlignment = HorizontalAlignment.Right;
            _actionDescBlock.VerticalAlignment = VerticalAlignment.Center;

            actionHeader.Children.Add(actionLbl);
            actionHeader.Children.Add(_actionDescBlock);
            Grid.SetRow(actionHeader, 0);
            root.Children.Add(actionHeader);

            // Row 2: Action Grid (3x2)
            UniformGrid tileGrid = new UniformGrid();
            tileGrid.Columns = 3;
            tileGrid.Rows = 2;
            tileGrid.Margin = new Thickness(-4, -4, -4, -4);

            ActionMeta[] metas = ActionMeta.All;
            for (int i = 0; i < metas.Length; i++)
            {
                ActionTile tile = new ActionTile(metas[i]);
                tile.Margin = new Thickness(4);
                PowerAction captured = metas[i].Action;
                tile.Clicked += delegate(object s, EventArgs e)
                {
                    SelectAction(captured);
                };
                _actionTiles.Add(tile);
                tileGrid.Children.Add(tile);
            }
            Grid.SetRow(tileGrid, 2);
            root.Children.Add(tileGrid);

            // Row 4: Segmented Mode Switcher
            Border switcherTrack = new Border();
            switcherTrack.Background = Theme.BgRecessed;
            switcherTrack.BorderBrush = Theme.BorderSubtle;
            switcherTrack.BorderThickness = new Thickness(1);
            switcherTrack.CornerRadius = new CornerRadius(11);
            switcherTrack.Padding = new Thickness(3);

            Grid switcherGrid = new Grid();
            switcherGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            switcherGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _modeCountdownBtn = CreateModeButton("Countdown");
            _modeCountdownBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                SelectMode(TimerMode.Countdown);
            };
            _modeExactBtn = CreateModeButton("Orario preciso");
            _modeExactBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                SelectMode(TimerMode.ExactTime);
            };

            Grid.SetColumn(_modeCountdownBtn, 0);
            Grid.SetColumn(_modeExactBtn, 1);
            switcherGrid.Children.Add(_modeCountdownBtn);
            switcherGrid.Children.Add(_modeExactBtn);
            switcherTrack.Child = switcherGrid;
            Grid.SetRow(switcherTrack, 4);
            root.Children.Add(switcherTrack);

            // Row 6: Time Picker Card
            Border timeCard = new Border();
            timeCard.Background = Theme.BgCard;
            timeCard.BorderBrush = Theme.BorderSubtle;
            timeCard.BorderThickness = new Thickness(1);
            timeCard.CornerRadius = new CornerRadius(14);
            timeCard.Padding = new Thickness(14, 10, 14, 12);

            Grid timeHost = new Grid();
            _countdownPanel = BuildCountdownPanel();
            _exactTimePanel = BuildExactTimePanel();
            timeHost.Children.Add(_countdownPanel);
            timeHost.Children.Add(_exactTimePanel);
            timeCard.Child = timeHost;
            Grid.SetRow(timeCard, 6);
            root.Children.Add(timeCard);

            // Row 8: Options 2x2 Grid
            UniformGrid optGrid = new UniformGrid();
            optGrid.Columns = 2;
            optGrid.Rows = 2;
            optGrid.Margin = new Thickness(-4, -4, -4, -4);

            Color initialAccent = Theme.ParseHex(ActionMeta.Get(_selectedAction).AccentHex);

            _optForce = new OptionCard(
                "Forza app",
                "Chiude programmi aperti",
                initialAccent,
                "Forza la chiusura delle applicazioni ancora aperte prima di eseguire l'azione.");
            _optForce.Margin = new Thickness(4);
            _optForce.Toggled += delegate(object s, EventArgs e)
            {
                _settings.ForceCloseApps = _optForce.IsChecked;
                _activeForce = _optForce.IsChecked;
                SettingsStore.Save(_settings);
            };

            _optWarn = new OptionCard(
                "Avviso 60s",
                "Notifica e suono prima",
                initialAccent,
                "Mostra un avviso discreto e un suono 60 secondi prima della scadenza (solo timer interno).");
            _optWarn.Margin = new Thickness(4);
            _optWarn.Toggled += delegate(object s, EventArgs e)
            {
                _settings.WarnBeforeAction = _optWarn.IsChecked;
                _activeWarn = _optWarn.IsChecked;
                SettingsStore.Save(_settings);
            };

            _optTray = new OptionCard(
                "Riduci in tray",
                "Nascondi all'avvio",
                initialAccent,
                "Quando avvii il timer, riduce automaticamente SpegniTra nella barra di sistema.");
            _optTray.Margin = new Thickness(4);
            _optTray.Toggled += delegate(object s, EventArgs e)
            {
                _settings.MinimizeToTrayOnStart = _optTray.IsChecked;
                SettingsStore.Save(_settings);
            };

            _optNative = new OptionCard(
                "Modalità Windows",
                "Usa shutdown.exe",
                initialAccent,
                "Registra il timer direttamente in Windows (continua anche se chiudi l'app). Solo per Spegnimento e Riavvio.");
            _optNative.Margin = new Thickness(4);
            _optNative.Toggled += delegate(object s, EventArgs e)
            {
                _settings.UseNativeWindowsTimer = _optNative.IsChecked;
                UpdateOptionStates();
                SettingsStore.Save(_settings);
            };

            optGrid.Children.Add(_optForce);
            optGrid.Children.Add(_optWarn);
            optGrid.Children.Add(_optTray);
            optGrid.Children.Add(_optNative);
            Grid.SetRow(optGrid, 8);
            root.Children.Add(optGrid);

            // Row 10: Hero CTA Button
            _startBtn = Theme.CreateGradientButton("Avvia spegnimento", 48, initialAccent, Theme.Lighten(initialAccent, 0.1));
            _startBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                StartOrReturnToTimer();
            };
            Grid.SetRow(_startBtn, 10);
            root.Children.Add(_startBtn);

            return root;
        }

        private StackPanel BuildCountdownPanel()
        {
            StackPanel stack = new StackPanel();
            stack.VerticalAlignment = VerticalAlignment.Center;

            StackPanel spinners = new StackPanel();
            spinners.Orientation = Orientation.Horizontal;
            spinners.HorizontalAlignment = HorizontalAlignment.Center;
            spinners.Margin = new Thickness(0, 0, 0, 10);

            _cdHours = new TimeUnitSpinner("ORE", 0, 99, false);
            _cdMinutes = new TimeUnitSpinner("MIN", 0, 59, true);
            _cdSeconds = new TimeUnitSpinner("SEC", 0, 59, true);

            EventHandler onChanged = delegate(object s, EventArgs e)
            {
                _settings.CountdownSeconds = GetConfiguredCountdownSeconds();
                UpdatePresetChipHighlights();
                UpdateStartButtonText();
                SettingsStore.Save(_settings);
            };
            _cdHours.ValueChanged += onChanged;
            _cdMinutes.ValueChanged += onChanged;
            _cdSeconds.ValueChanged += onChanged;

            spinners.Children.Add(_cdHours);
            spinners.Children.Add(CreateColonSeparator(true));
            spinners.Children.Add(_cdMinutes);
            spinners.Children.Add(CreateColonSeparator(true));
            spinners.Children.Add(_cdSeconds);

            stack.Children.Add(spinners);

            UniformGrid presets = new UniformGrid();
            presets.Columns = 6;
            presets.Margin = new Thickness(-3, 0, -3, 0);

            int[] secs = new int[] { 900, 1800, 2700, 3600, 7200, 10800 };
            string[] labels = new string[] { "15m", "30m", "45m", "1h", "2h", "3h" };
            for (int i = 0; i < secs.Length; i++)
            {
                Button chip = Theme.CreateChipButton(labels[i]);
                chip.Margin = new Thickness(3, 0, 3, 0);
                int captured = secs[i];
                chip.Click += delegate(object s, RoutedEventArgs e)
                {
                    SetCountdownSeconds(captured);
                };
                _cdPresetButtons.Add(new KeyValuePair<int, Button>(captured, chip));
                presets.Children.Add(chip);
            }
            stack.Children.Add(presets);

            return stack;
        }

        private StackPanel BuildExactTimePanel()
        {
            StackPanel stack = new StackPanel();
            stack.VerticalAlignment = VerticalAlignment.Center;

            _exactPreviewPill = new Border();
            _exactPreviewPill.CornerRadius = new CornerRadius(10);
            _exactPreviewPill.Padding = new Thickness(10, 3, 10, 3);
            _exactPreviewPill.HorizontalAlignment = HorizontalAlignment.Center;
            _exactPreviewPill.Margin = new Thickness(0, 0, 0, 4);
            _exactPreviewPill.BorderThickness = new Thickness(1);

            _exactPreviewText = new TextBlock();
            _exactPreviewText.FontSize = 11;
            _exactPreviewText.FontWeight = FontWeights.SemiBold;
            _exactPreviewText.HorizontalAlignment = HorizontalAlignment.Center;
            _exactPreviewPill.Child = _exactPreviewText;
            stack.Children.Add(_exactPreviewPill);

            StackPanel spinners = new StackPanel();
            spinners.Orientation = Orientation.Horizontal;
            spinners.HorizontalAlignment = HorizontalAlignment.Center;
            spinners.Margin = new Thickness(0, 0, 0, 8);

            _exHours = new TimeUnitSpinner(null, 0, 23, true);
            _exMinutes = new TimeUnitSpinner(null, 0, 59, true);

            EventHandler onChanged = delegate(object s, EventArgs e)
            {
                _settings.ExactHour = _exHours.Value;
                _settings.ExactMinute = _exMinutes.Value;
                UpdateExactPreview();
                UpdateStartButtonText();
                SettingsStore.Save(_settings);
            };
            _exHours.ValueChanged += onChanged;
            _exMinutes.ValueChanged += onChanged;

            spinners.Children.Add(_exHours);
            spinners.Children.Add(CreateColonSeparator(false));
            spinners.Children.Add(_exMinutes);
            stack.Children.Add(spinners);

            UniformGrid quickGrid = new UniformGrid();
            quickGrid.Columns = 6;
            quickGrid.Margin = new Thickness(-3, 0, -3, 0);

            AddExactQuickRelative(quickGrid, "+30m", 30);
            AddExactQuickRelative(quickGrid, "+1h", 60);
            AddExactQuickClock(quickGrid, "00:00", 0, 0);
            AddExactQuickClock(quickGrid, "01:00", 1, 0);
            AddExactQuickClock(quickGrid, "02:00", 2, 0);
            AddExactQuickClock(quickGrid, "03:00", 3, 0);

            stack.Children.Add(quickGrid);
            return stack;
        }

        private void AddExactQuickRelative(UniformGrid parent, string label, int addMinutes)
        {
            Button chip = Theme.CreateChipButton(label);
            chip.Margin = new Thickness(3, 0, 3, 0);
            chip.Click += delegate(object s, RoutedEventArgs e)
            {
                DateTimeOffset target = DateTimeOffset.Now.AddMinutes(addMinutes);
                _exHours.SetValueSilent(target.Hour);
                _exMinutes.SetValueSilent(target.Minute);
                _settings.ExactHour = target.Hour;
                _settings.ExactMinute = target.Minute;
                UpdateExactPreview();
                UpdateStartButtonText();
                SettingsStore.Save(_settings);
            };
            parent.Children.Add(chip);
        }

        private void AddExactQuickClock(UniformGrid parent, string label, int hour, int minute)
        {
            Button chip = Theme.CreateChipButton(label);
            chip.Margin = new Thickness(3, 0, 3, 0);
            chip.Click += delegate(object s, RoutedEventArgs e)
            {
                _exHours.SetValueSilent(hour);
                _exMinutes.SetValueSilent(minute);
                _settings.ExactHour = hour;
                _settings.ExactMinute = minute;
                UpdateExactPreview();
                UpdateStartButtonText();
                SettingsStore.Save(_settings);
            };
            parent.Children.Add(chip);
        }

        private Grid BuildActiveView()
        {
            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star), MinHeight = 52 }); // top spacer / banner
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // ring
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(20) }); // meta
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(14) }); // puntini quadranti
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // quick adjust
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) }); // gap
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(40) }); // buttons
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(8) }); // gap
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(24) }); // flags
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // bottom spacer

            // Top Banner (warning / native)
            _bannerBorder = new Border();
            _bannerBorder.CornerRadius = new CornerRadius(11);
            _bannerBorder.BorderThickness = new Thickness(1);
            _bannerBorder.Padding = new Thickness(12, 8, 10, 8);
            _bannerBorder.VerticalAlignment = VerticalAlignment.Center;
            _bannerBorder.Visibility = Visibility.Collapsed;

            Grid bannerGrid = new Grid();
            bannerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            bannerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            bannerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _bannerIcon = Theme.CreateIcon(Theme.IconAlert, 16, Theme.Warning, 1.9, false);
            _bannerIcon.Margin = new Thickness(0, 0, 9, 0);
            _bannerIcon.VerticalAlignment = VerticalAlignment.Center;

            _bannerText = new TextBlock();
            _bannerText.FontSize = 11.8;
            _bannerText.FontWeight = FontWeights.SemiBold;
            _bannerText.Foreground = Theme.TextPrimary;
            _bannerText.TextWrapping = TextWrapping.Wrap;
            _bannerText.VerticalAlignment = VerticalAlignment.Center;

            _bannerActionBtn = Theme.CreateChipButton("+10 min");
            _bannerActionBtn.Margin = new Thickness(8, 0, 0, 0);
            _bannerActionBtn.Padding = new Thickness(10, 0, 10, 0);
            _bannerActionBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                AddSecondsToActiveTimer(600);
            };

            Grid.SetColumn(_bannerIcon, 0);
            Grid.SetColumn(_bannerText, 1);
            Grid.SetColumn(_bannerActionBtn, 2);
            bannerGrid.Children.Add(_bannerIcon);
            bannerGrid.Children.Add(_bannerText);
            bannerGrid.Children.Add(_bannerActionBtn);
            _bannerBorder.Child = bannerGrid;
            Grid.SetRow(_bannerBorder, 0);
            root.Children.Add(_bannerBorder);

            // Ring Center
            _ringHost = new Grid();
            _ringHost.HorizontalAlignment = HorizontalAlignment.Center;
            _ringHost.VerticalAlignment = VerticalAlignment.Center;

            _ring = new RadialProgressRing();
            _ringHost.Children.Add(_ring);

            StackPanel centerText = new StackPanel();
            centerText.HorizontalAlignment = HorizontalAlignment.Center;
            centerText.VerticalAlignment = VerticalAlignment.Center;

            _activeActionBadge = new Border();
            _activeActionBadge.CornerRadius = new CornerRadius(10);
            _activeActionBadge.BorderThickness = new Thickness(1);
            _activeActionBadge.Padding = new Thickness(9, 3, 9, 3);
            _activeActionBadge.HorizontalAlignment = HorizontalAlignment.Center;
            _activeActionBadge.Margin = new Thickness(0, 0, 0, 8);

            StackPanel badgeInner = new StackPanel();
            badgeInner.Orientation = Orientation.Horizontal;
            _activeActionIcon = Theme.CreateIcon(ActionMeta.Get(PowerAction.Shutdown).IconData, 12, Theme.Danger, 2.0, false);
            _activeActionIcon.Margin = new Thickness(0, 0, 6, 0);
            _activeActionIcon.VerticalAlignment = VerticalAlignment.Center;
            _activeActionLabel = new TextBlock();
            _activeActionLabel.FontSize = 10;
            _activeActionLabel.FontWeight = FontWeights.Bold;
            _activeActionLabel.VerticalAlignment = VerticalAlignment.Center;
            badgeInner.Children.Add(_activeActionIcon);
            badgeInner.Children.Add(_activeActionLabel);
            _activeActionBadge.Child = badgeInner;

            _activeCountdownText = new TextBlock();
            _activeCountdownText.Text = "00:00:00";
            _activeCountdownText.FontFamily = Theme.DisplayFont;
            _activeCountdownText.FontSize = 64;
            _activeCountdownText.FontWeight = FontWeights.SemiBold;
            _activeCountdownText.Foreground = Theme.TextPrimary;
            _activeCountdownText.HorizontalAlignment = HorizontalAlignment.Center;
            System.Windows.Documents.Typography.SetNumeralAlignment(_activeCountdownText, FontNumeralAlignment.Tabular);

            // Riduce il testo solo se non entra nell'anello (es. oltre 99 ore).
            Viewbox countdownFit = new Viewbox();
            countdownFit.StretchDirection = StretchDirection.DownOnly;
            countdownFit.MaxWidth = 260;
            countdownFit.HorizontalAlignment = HorizontalAlignment.Center;
            countdownFit.Child = _activeCountdownText;

            _activeTargetText = new TextBlock();
            _activeTargetText.FontSize = 12;
            _activeTargetText.Foreground = Theme.TextSecondary;
            _activeTargetText.HorizontalAlignment = HorizontalAlignment.Center;
            _activeTargetText.Margin = new Thickness(0, 4, 0, 10);

            StackPanel statusLine = new StackPanel();
            statusLine.Orientation = Orientation.Horizontal;
            statusLine.HorizontalAlignment = HorizontalAlignment.Center;

            _liveDot = new Ellipse();
            _liveDot.Width = 7;
            _liveDot.Height = 7;
            _liveDot.Margin = new Thickness(0, 0, 6, 0);
            _liveDot.VerticalAlignment = VerticalAlignment.Center;

            _liveStatusText = new TextBlock();
            _liveStatusText.FontSize = 9.8;
            _liveStatusText.FontWeight = FontWeights.Bold;
            _liveStatusText.Foreground = Theme.TextMuted;
            _liveStatusText.VerticalAlignment = VerticalAlignment.Center;

            statusLine.Children.Add(_liveDot);
            statusLine.Children.Add(_liveStatusText);

            centerText.Children.Add(_activeActionBadge);
            centerText.Children.Add(countdownFit);
            centerText.Children.Add(_activeTargetText);
            centerText.Children.Add(statusLine);
            _ringHost.Children.Add(centerText);

            BuildDialHost();
            Grid.SetRow(_dialHost, 1);
            root.Children.Add(_dialHost);

            // Meta line
            _activeMetaText = new TextBlock();
            _activeMetaText.FontSize = 11.6;
            _activeMetaText.Foreground = Theme.TextMuted;
            _activeMetaText.HorizontalAlignment = HorizontalAlignment.Center;
            _activeMetaText.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetRow(_activeMetaText, 2);
            root.Children.Add(_activeMetaText);
            AddDialNavigation(root);
            ApplyDial();

            // Due pulsanti grandi: accorcia / allunga il timer del 10% della durata impostata
            _quickAdjustRow = new Grid();
            _quickAdjustRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _quickAdjustRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            _quickAdjustRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _minusPercentBtn = CreateAdjustButton("−10%");
            _minusPercentBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                ShortenActiveTimer();
            };

            _plusPercentBtn = CreateAdjustButton("+10%");
            _plusPercentBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                AddSecondsToActiveTimer(GetAdjustStepSeconds());
            };

            Grid.SetColumn(_minusPercentBtn, 0);
            Grid.SetColumn(_plusPercentBtn, 2);
            _quickAdjustRow.Children.Add(_minusPercentBtn);
            _quickAdjustRow.Children.Add(_plusPercentBtn);
            Grid.SetRow(_quickAdjustRow, 4);
            root.Children.Add(_quickAdjustRow);

            // Annulla a tutta larghezza; "Esegui ora" compare accanto solo se il timer e scaduto in sospensione
            Grid ctrlGrid = new Grid();
            ctrlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            ctrlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            ctrlGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _executeNowBtn = Theme.CreateGradientButton("Esegui ora", 40, Theme.DangerColor, Theme.ParseHex("#FF8A5B"));
            _executeNowBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                ExecuteActiveNow();
            };

            _cancelTimerBtn = Theme.CreateDangerOutlineButton("Annulla", 40);
            _cancelTimerBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                CancelActiveTimer(true);
            };

            Grid.SetColumn(_executeNowBtn, 0);
            SetExecuteNowVisible(false);

            ctrlGrid.Children.Add(_executeNowBtn);
            ctrlGrid.Children.Add(_cancelTimerBtn);
            Grid.SetRow(ctrlGrid, 6);
            root.Children.Add(ctrlGrid);

            StackPanel flagsRow = BuildActiveFlagsRow();
            Grid.SetRow(flagsRow, 8);
            root.Children.Add(flagsRow);

            return root;
        }

        // Contenitore scorrevole: rotella, trascinamento, frecce a schermo o tasti sinistra/destra.
        private void BuildDialHost()
        {
            _distanceDial = new DistanceDial();
            _distanceDial.HorizontalAlignment = HorizontalAlignment.Center;
            _distanceDial.VerticalAlignment = VerticalAlignment.Center;

            _dialSlide = new TranslateTransform();
            Grid slider = new Grid();
            slider.RenderTransform = _dialSlide;
            slider.Children.Add(_ringHost);
            slider.Children.Add(_distanceDial);

            _dialHost = new Grid();
            _dialHost.Background = Brushes.Transparent; // riceve il mouse anche negli spazi vuoti
            _dialHost.Children.Add(slider);

            _dialHost.MouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                e.Handled = true;
                DateTime now = DateTime.UtcNow;
                if ((now - _lastDialWheelUtc).TotalMilliseconds < 250) return; // un quadrante per scatto
                _lastDialWheelUtc = now;
                ChangeDial(e.Delta > 0 ? -1 : 1);
            };
            _dialHost.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                _dialDragStartX = e.GetPosition(_dialHost).X;
                _dialHost.CaptureMouse();
            };
            _dialHost.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                double dx = e.GetPosition(_dialHost).X - _dialDragStartX;
                _dialDragStartX = double.NaN;
                _dialHost.ReleaseMouseCapture();
                if (Math.Abs(dx) >= 40) ChangeDial(dx > 0 ? -1 : 1);
            };
        }

        private void AddDialNavigation(Grid root)
        {
            Button prev = Theme.CreateIconButton(Theme.IconChevronLeft, 13, "Quadrante precedente", Theme.BgCardHover, Theme.TextSecondary);
            Button next = Theme.CreateIconButton(Theme.IconChevronRight, 13, "Quadrante successivo", Theme.BgCardHover, Theme.TextSecondary);
            prev.Width = next.Width = 44;
            prev.HorizontalAlignment = HorizontalAlignment.Left;
            next.HorizontalAlignment = HorizontalAlignment.Right;
            prev.Click += delegate(object s, RoutedEventArgs e) { ChangeDial(-1); };
            next.Click += delegate(object s, RoutedEventArgs e) { ChangeDial(1); };
            Button[] buttons = new Button[] { prev, next };
            foreach (Button b in buttons)
            {
                Grid.SetRow(b, 2);
                Grid.SetRowSpan(b, 2);
                root.Children.Add(b);
            }

            StackPanel dots = new StackPanel();
            dots.Orientation = Orientation.Horizontal;
            dots.HorizontalAlignment = HorizontalAlignment.Center;
            dots.VerticalAlignment = VerticalAlignment.Center;
            dots.IsHitTestVisible = false;
            for (int i = 0; i < DialCount; i++)
            {
                Ellipse dot = new Ellipse();
                dot.Width = 5;
                dot.Height = 5;
                dot.Margin = new Thickness(3, 0, 3, 0);
                _dialDots[i] = dot;
                dots.Children.Add(dot);
            }
            Grid.SetRow(dots, 3);
            root.Children.Add(dots);
        }

        private void ChangeDial(int direction)
        {
            _settings.TimerDial = (_settings.TimerDial + direction + DialCount) % DialCount;
            SettingsStore.Save(_settings);
            ApplyDial();
            RenderActiveTick(true);

            CubicEase ease = new CubicEase();
            ease.EasingMode = EasingMode.EaseOut;
            DoubleAnimation slide = new DoubleAnimation(direction * 60, 0, TimeSpan.FromMilliseconds(180));
            slide.EasingFunction = ease;
            _dialSlide.BeginAnimation(TranslateTransform.XProperty, slide);
            _dialHost.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(180)));
        }

        private void ApplyDial()
        {
            int dial = _settings.TimerDial;
            _ringHost.Visibility = dial == 0 ? Visibility.Visible : Visibility.Collapsed;
            _distanceDial.Visibility = dial == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (dial > 0) _distanceDial.SetStyle((DistanceDialStyle)(dial - 1));

            for (int i = 0; i < DialCount; i++)
            {
                _dialDots[i].Fill = i == dial ? Theme.TextPrimary : Theme.BorderHover;
            }
        }

        private StackPanel BuildActiveFlagsRow()
        {
            StackPanel row = new StackPanel();
            row.Orientation = Orientation.Horizontal;
            row.HorizontalAlignment = HorizontalAlignment.Center;

            Color accent = Theme.ParseHex(ActionMeta.Get(_selectedAction).AccentHex);

            _flagForce = new MiniFlag("Forza app", accent);
            _flagForce.ToolTip = "Forza la chiusura delle applicazioni ancora aperte prima di eseguire l'azione.";
            _flagForce.Toggled += delegate(object s, EventArgs e)
            {
                _activeForce = _flagForce.IsChecked;
                _settings.ForceCloseApps = _flagForce.IsChecked;
                _optForce.SetChecked(_flagForce.IsChecked, false);
                SettingsStore.Save(_settings);
            };

            _flagWarn = new MiniFlag("Avviso 60s", accent);
            _flagWarn.ToolTip = "Mostra un avviso e un suono 60 secondi prima della scadenza (solo timer interno).";
            _flagWarn.Toggled += delegate(object s, EventArgs e)
            {
                _activeWarn = _flagWarn.IsChecked;
                _settings.WarnBeforeAction = _flagWarn.IsChecked;
                _optWarn.SetChecked(_flagWarn.IsChecked, false);
                SettingsStore.Save(_settings);
                RenderActiveTick(true);
            };

            _flagTray = new MiniFlag("Riduci in tray", accent);
            _flagTray.ToolTip = "Riduce SpegniTra nella barra di sistema all'avvio del timer (vale dal prossimo avvio).";
            _flagTray.Toggled += delegate(object s, EventArgs e)
            {
                _settings.MinimizeToTrayOnStart = _flagTray.IsChecked;
                _optTray.SetChecked(_flagTray.IsChecked, false);
                SettingsStore.Save(_settings);
            };

            _flagNative = new MiniFlag("Modalità Windows", accent);
            _flagNative.ToolTip = "Si sceglie prima dell'avvio: non modificabile a timer in corso.";
            _flagNative.IsEnabled = false;

            row.Children.Add(_flagForce);
            row.Children.Add(_flagWarn);
            row.Children.Add(_flagTray);
            row.Children.Add(_flagNative);
            return row;
        }

        private void SyncActiveFlags(ActionMeta meta, Color accent)
        {
            _flagForce.SetAccent(accent);
            _flagWarn.SetAccent(accent);
            _flagTray.SetAccent(accent);
            _flagNative.SetAccent(accent);

            // Con shutdown.exe /t > 0 la chiusura forzata e implicita e l'avviso e gestito da Windows.
            _flagForce.SetChecked(meta.SupportsForce && (_timerIsNative || _activeForce));
            _flagForce.IsEnabled = meta.SupportsForce && !_timerIsNative;
            _flagWarn.SetChecked(!_timerIsNative && _activeWarn);
            _flagWarn.IsEnabled = !_timerIsNative;
            _flagTray.SetChecked(_settings.MinimizeToTrayOnStart);
            _flagNative.SetChecked(_timerIsNative);
        }

        private void SetExecuteNowVisible(bool visible)
        {
            _executeNowBtn.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            Grid.SetColumn(_cancelTimerBtn, visible ? 2 : 0);
            Grid.SetColumnSpan(_cancelTimerBtn, visible ? 1 : 3);
        }

        private UIElement BuildFooter()
        {
            Border footer = new Border();
            footer.BorderBrush = Theme.BrushFromHex("#161D2B");
            footer.BorderThickness = new Thickness(0, 1, 0, 0);
            footer.Padding = new Thickness(18, 0, 18, 0);

            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel btnContent = new StackPanel();
            btnContent.Orientation = Orientation.Horizontal;
            btnContent.VerticalAlignment = VerticalAlignment.Center;
            System.Windows.Shapes.Path shIcon = Theme.CreateIcon(Theme.IconShieldOff, 11.5, Theme.TextMuted, 1.8, false);
            shIcon.Margin = new Thickness(0, 0, 5, 0);
            shIcon.VerticalAlignment = VerticalAlignment.Center;
            TextBlock shTxt = new TextBlock();
            shTxt.Text = "Annulla timer Windows";
            shTxt.FontSize = 10.6;
            shTxt.FontWeight = FontWeights.Medium;
            shTxt.Foreground = Theme.TextMuted;
            shTxt.VerticalAlignment = VerticalAlignment.Center;
            btnContent.Children.Add(shIcon);
            btnContent.Children.Add(shTxt);

            _abortWinFooterBtn = new Button();
            _abortWinFooterBtn.Content = btnContent;
            _abortWinFooterBtn.Background = Theme.Transparent;
            _abortWinFooterBtn.BorderThickness = new Thickness(0);
            _abortWinFooterBtn.Padding = new Thickness(6, 3, 6, 3);
            _abortWinFooterBtn.Cursor = Cursors.Hand;
            _abortWinFooterBtn.Focusable = false;
            _abortWinFooterBtn.VerticalAlignment = VerticalAlignment.Center;
            _abortWinFooterBtn.ToolTip = "Esegue 'shutdown /a' per annullare eventuali timer di spegnimento di Windows esterni.";
            _abortWinFooterBtn.Template = Theme.CreateRoundedButtonTemplate(6, Theme.BgCardHover, Theme.BgElevated, null);
            _abortWinFooterBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                ConfirmAndAbortExternalWindowsTimer();
            };

            _footerStatusText = new TextBlock();
            _footerStatusText.Text = "SpegniTra v1.1";
            _footerStatusText.FontSize = 10.5;
            _footerStatusText.Foreground = Theme.BrushFromHex("#4B5972");
            _footerStatusText.HorizontalAlignment = HorizontalAlignment.Right;
            _footerStatusText.VerticalAlignment = VerticalAlignment.Center;

            Grid.SetColumn(_abortWinFooterBtn, 0);
            Grid.SetColumn(_footerStatusText, 1);
            g.Children.Add(_abortWinFooterBtn);
            g.Children.Add(_footerStatusText);
            footer.Child = g;
            return footer;
        }

        private static Button CreateModeButton(string label)
        {
            Button btn = new Button();
            btn.Content = label;
            btn.Height = 28;
            btn.Background = Theme.Transparent;
            btn.BorderBrush = Theme.Transparent;
            btn.BorderThickness = new Thickness(1);
            btn.Foreground = Theme.TextSecondary;
            btn.FontFamily = Theme.BodyFont;
            btn.FontSize = 12;
            btn.FontWeight = FontWeights.SemiBold;
            btn.Cursor = Cursors.Hand;
            btn.Focusable = false;
            btn.HorizontalContentAlignment = HorizontalAlignment.Center;
            btn.VerticalContentAlignment = VerticalAlignment.Center;
            btn.Template = Theme.CreateRoundedButtonTemplate(8, Theme.BrushFromHex("#182132"), Theme.BrushFromHex("#1E293D"), null);
            return btn;
        }

        private static Button CreateAdjustButton(string label)
        {
            Button btn = Theme.CreateSecondaryButton(label, 64);
            btn.FontFamily = Theme.DisplayFont;
            btn.FontSize = 26;
            ToolTipService.SetShowOnDisabled(btn, true);
            return btn;
        }

        private static TextBlock CreateColonSeparator(bool hasCaption)
        {
            TextBlock tb = new TextBlock();
            tb.Text = ":";
            tb.FontFamily = Theme.DisplayFont;
            tb.FontSize = 34;
            tb.FontWeight = FontWeights.SemiBold;
            tb.Foreground = Theme.BrushFromHex("#475569");
            tb.Width = 18;
            tb.TextAlignment = TextAlignment.Center;
            tb.VerticalAlignment = VerticalAlignment.Center;
            tb.Margin = new Thickness(0, 0, 0, hasCaption ? 16 : 3);
            return tb;
        }

        private void WireTrayEvents()
        {
            _tray.OpenRequested += delegate(object s, EventArgs e)
            {
                RestoreFromTray();
            };
            _tray.Add10MinutesRequested += delegate(object s, EventArgs e)
            {
                AddSecondsToActiveTimer(600);
            };
            _tray.CancelTimerRequested += delegate(object s, EventArgs e)
            {
                CancelActiveTimer(true);
            };
            _tray.AbortWindowsTimerRequested += delegate(object s, EventArgs e)
            {
                RestoreFromTray();
                ConfirmAndAbortExternalWindowsTimer();
            };
            _tray.QuickShutdownRequested += delegate(int seconds)
            {
                StartQuickShutdownFromTray(seconds);
            };
            _tray.ExitRequested += delegate(object s, EventArgs e)
            {
                RequestFullExit();
            };
        }

        private void LoadInitialValues()
        {
            int total = _settings.CountdownSeconds;
            if (total < 0) total = 1800;
            if (total > 359999) total = 359999;

            _cdHours.SetValueSilent(total / 3600);
            _cdMinutes.SetValueSilent((total % 3600) / 60);
            _cdSeconds.SetValueSilent(total % 60);

            _exHours.SetValueSilent(_settings.ExactHour);
            _exMinutes.SetValueSilent(_settings.ExactMinute);

            _optForce.SetChecked(_settings.ForceCloseApps, false);
            _optWarn.SetChecked(_settings.WarnBeforeAction, false);
            _optTray.SetChecked(_settings.MinimizeToTrayOnStart, false);
            _optNative.SetChecked(_settings.UseNativeWindowsTimer, false);

            UpdatePresetChipHighlights();
            UpdateExactPreview();
        }

        private void RestoreNativeTimerIfPending()
        {
            if (!_settings.NativeTimerActive || _settings.NativeTimerTargetUtcTicks <= 0)
            {
                return;
            }

            try
            {
                DateTimeOffset targetUtc = new DateTimeOffset(_settings.NativeTimerTargetUtcTicks, TimeSpan.Zero);
                if (targetUtc <= DateTimeOffset.UtcNow.AddSeconds(1))
                {
                    _settings.ClearNativeTimer();
                    SettingsStore.Save(_settings);
                    return;
                }

                _timerActive = true;
                _timerIsNative = true;
                _warningFired = false;
                _wakeMissed = false;
                _activeAction = _settings.NativeTimerAction;
                _activeTargetUtc = targetUtc;
                _activeStartedUtc = _settings.NativeTimerStartedUtcTicks > 0
                    ? new DateTimeOffset(_settings.NativeTimerStartedUtcTicks, TimeSpan.Zero)
                    : DateTimeOffset.UtcNow;
                _activeTotalSeconds = Math.Max(1, _settings.NativeTimerTotalSeconds);
                _lastDisplayedSecond = -1;

                ShowActiveView(false);
                _tickTimer.Start();
                RenderActiveTick(true);
            }
            catch
            {
                _settings.ClearNativeTimer();
                SettingsStore.Save(_settings);
            }
        }

        private void SelectAction(PowerAction action)
        {
            _selectedAction = action;
            _settings.LastAction = action;
            ApplyActionTheme();
            UpdateOptionStates();
            UpdateStartButtonText();
            SettingsStore.Save(_settings);
        }

        private void SelectMode(TimerMode mode)
        {
            _selectedMode = mode;
            _settings.LastMode = mode;
            UpdateModeUI();
            UpdateExactPreview();
            UpdateStartButtonText();
            SettingsStore.Save(_settings);
        }

        private void ApplyActionTheme()
        {
            ActionMeta meta = ActionMeta.Get(_selectedAction);
            Color accent = Theme.ParseHex(meta.AccentHex);
            Color accentEnd = Theme.ParseHex(meta.AccentEndHex);

            for (int i = 0; i < _actionTiles.Count; i++)
            {
                _actionTiles[i].IsSelected = (_actionTiles[i].Meta.Action == _selectedAction);
            }

            _actionDescBlock.Text = meta.Description;
            _brandBadge.Background = new LinearGradientBrush(accent, accentEnd, new Point(0, 0), new Point(1, 1));
            _topAmbient.Background = new LinearGradientBrush(
                Theme.WithAlpha(accent, 20),
                Theme.WithAlpha(Theme.BgWindowColor, 0),
                new Point(0.5, 0),
                new Point(0.5, 1));

            _cdHours.SetAccent(accent);
            _cdMinutes.SetAccent(accent);
            _cdSeconds.SetAccent(accent);
            _exHours.SetAccent(accent);
            _exMinutes.SetAccent(accent);

            _optForce.SetAccent(accent);
            _optWarn.SetAccent(accent);
            _optTray.SetAccent(accent);
            _optNative.SetAccent(accent);

            _exactPreviewPill.Background = new SolidColorBrush(Theme.WithAlpha(accent, 28));
            _exactPreviewPill.BorderBrush = new SolidColorBrush(Theme.WithAlpha(accent, 80));
            _exactPreviewText.Foreground = new SolidColorBrush(Theme.Lighten(accent, 0.25));

            LinearGradientBrush grad = new LinearGradientBrush(accent, accentEnd, new Point(0, 0), new Point(1, 1));
            LinearGradientBrush hoverGrad = new LinearGradientBrush(Theme.Lighten(accent, 0.14), Theme.Lighten(accentEnd, 0.14), new Point(0, 0), new Point(1, 1));
            _startBtn.Background = grad;
            _startBtn.Template = Theme.CreateRoundedButtonTemplate(12, hoverGrad, grad, new SolidColorBrush(Theme.WithAlpha(Colors.White, 75)));

            UpdatePresetChipHighlights();
        }

        private void UpdateModeUI()
        {
            bool isCd = (_selectedMode == TimerMode.Countdown);
            _countdownPanel.Visibility = isCd ? Visibility.Visible : Visibility.Collapsed;
            _exactTimePanel.Visibility = isCd ? Visibility.Collapsed : Visibility.Visible;

            if (isCd)
            {
                _modeCountdownBtn.Background = Theme.BgCardHover;
                _modeCountdownBtn.BorderBrush = Theme.BorderHover;
                _modeCountdownBtn.Foreground = Theme.TextPrimary;
                _modeExactBtn.Background = Theme.Transparent;
                _modeExactBtn.BorderBrush = Theme.Transparent;
                _modeExactBtn.Foreground = Theme.TextSecondary;
            }
            else
            {
                _modeExactBtn.Background = Theme.BgCardHover;
                _modeExactBtn.BorderBrush = Theme.BorderHover;
                _modeExactBtn.Foreground = Theme.TextPrimary;
                _modeCountdownBtn.Background = Theme.Transparent;
                _modeCountdownBtn.BorderBrush = Theme.Transparent;
                _modeCountdownBtn.Foreground = Theme.TextSecondary;
                UpdateExactPreview();
            }
        }

        private void UpdateOptionStates()
        {
            ActionMeta meta = ActionMeta.Get(_selectedAction);

            _optNative.IsEnabled = meta.SupportsNativeTimer;
            bool effectiveNative = meta.SupportsNativeTimer && _settings.UseNativeWindowsTimer;

            _optForce.IsEnabled = meta.SupportsForce;
            if (!meta.SupportsForce)
            {
                _optForce.SetSubtitle("Non previsto per questa azione");
            }
            else if (effectiveNative)
            {
                _optForce.SetSubtitle("Automatico con /t > 0");
            }
            else
            {
                _optForce.SetSubtitle("Chiude programmi aperti");
            }

            _optWarn.IsEnabled = !effectiveNative;
            _optWarn.SetSubtitle(effectiveNative ? "Gestito da Windows" : "Notifica e suono prima");

            _optNative.SetSubtitle(meta.SupportsNativeTimer ? "Usa shutdown.exe" : "Solo Spegni/Riavvia");
        }

        private void UpdatePinVisual()
        {
            if (_settings.AlwaysOnTop)
            {
                _pinBtn.Background = Theme.BrushFromHex("#24314A");
                _pinIcon.Fill = Theme.BrushFromHex("#38BDF8");
                _pinBtn.ToolTip = "Sempre in primo piano: ATTIVO";
            }
            else
            {
                _pinBtn.Background = Theme.Transparent;
                _pinIcon.Fill = Theme.TextSecondary;
                _pinBtn.ToolTip = "Sempre in primo piano";
            }
        }

        private void SetCountdownSeconds(int seconds)
        {
            if (seconds < 0) seconds = 0;
            if (seconds > 359999) seconds = 359999;
            _cdHours.SetValueSilent(seconds / 3600);
            _cdMinutes.SetValueSilent((seconds % 3600) / 60);
            _cdSeconds.SetValueSilent(seconds % 60);
            _settings.CountdownSeconds = seconds;
            UpdatePresetChipHighlights();
            UpdateStartButtonText();
            SettingsStore.Save(_settings);
        }

        private int GetConfiguredCountdownSeconds()
        {
            return (_cdHours.Value * 3600) + (_cdMinutes.Value * 60) + _cdSeconds.Value;
        }

        private void UpdatePresetChipHighlights()
        {
            int cur = GetConfiguredCountdownSeconds();
            Color accent = Theme.ParseHex(ActionMeta.Get(_selectedAction).AccentHex);

            for (int i = 0; i < _cdPresetButtons.Count; i++)
            {
                KeyValuePair<int, Button> pair = _cdPresetButtons[i];
                bool match = (pair.Key == cur);
                if (match)
                {
                    pair.Value.Background = new SolidColorBrush(Theme.WithAlpha(accent, 34));
                    pair.Value.BorderBrush = new SolidColorBrush(Theme.WithAlpha(accent, 145));
                    pair.Value.Foreground = new SolidColorBrush(Theme.Lighten(accent, 0.25));
                }
                else
                {
                    pair.Value.Background = Theme.BgElevated;
                    pair.Value.BorderBrush = Theme.BorderSubtle;
                    pair.Value.Foreground = Theme.TextSecondary;
                }
            }
        }

        private void UpdateExactPreview()
        {
            DateTimeOffset now = DateTimeOffset.Now;
            DateTimeOffset target = TimeFormatHelper.ResolveNextExactTime(_exHours.Value, _exMinutes.Value, now);
            TimeSpan delta = target - now;
            _exactPreviewText.Text = string.Format(
                "{0}  ·  tra {1}",
                TimeFormatHelper.FormatDayAndTime(target, now),
                TimeFormatHelper.FormatHuman(delta));
        }

        private void UpdateStartButtonText()
        {
            if (_timerActive)
            {
                TimeSpan remaining = _wakeMissed ? TimeSpan.Zero : (_activeTargetUtc - DateTimeOffset.UtcNow);
                _startBtn.Content = "Torna al timer  ·  " + TimeFormatHelper.FormatClock(TimeSpan.FromSeconds(Math.Max(0, Math.Ceiling(remaining.TotalSeconds))));
                return;
            }

            ActionMeta meta = ActionMeta.Get(_selectedAction);
            if (_selectedMode == TimerMode.Countdown)
            {
                int sec = GetConfiguredCountdownSeconds();
                if (sec <= 0)
                {
                    _startBtn.Content = string.Format("Esegui {0} adesso", meta.Noun);
                }
                else
                {
                    _startBtn.Content = string.Format("{0}  ·  {1}", meta.CtaVerb, TimeFormatHelper.FormatClock(TimeSpan.FromSeconds(sec)));
                }
            }
            else
            {
                DateTimeOffset target = TimeFormatHelper.ResolveNextExactTime(_exHours.Value, _exMinutes.Value, DateTimeOffset.Now);
                _startBtn.Content = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}  ·  alle {1:00}:{2:00}",
                    meta.CtaVerb,
                    target.Hour,
                    target.Minute);
            }
        }

        private void StartOrReturnToTimer()
        {
            if (_timerActive)
            {
                ShowActiveView(true);
                RenderActiveTick(true);
            }
            else
            {
                StartConfiguredTimer();
            }
        }

        private void StartConfiguredTimer()
        {
            ActionMeta meta = ActionMeta.Get(_selectedAction);
            Color accent = Theme.ParseHex(meta.AccentHex);

            int seconds;
            DateTimeOffset nowUtc = DateTimeOffset.UtcNow;
            DateTimeOffset targetUtc;

            if (_selectedMode == TimerMode.Countdown)
            {
                seconds = GetConfiguredCountdownSeconds();
                targetUtc = nowUtc.AddSeconds(seconds);
            }
            else
            {
                DateTimeOffset nowLocal = DateTimeOffset.Now;
                DateTimeOffset targetLocal = TimeFormatHelper.ResolveNextExactTime(_exHours.Value, _exMinutes.Value, nowLocal);
                seconds = (int)Math.Ceiling((targetLocal - nowLocal).TotalSeconds);
                targetUtc = targetLocal.ToUniversalTime();
            }

            if (seconds <= 0)
            {
                bool confirmed = ModernConfirmDialog.ShowConfirm(
                    this,
                    "Conferma esecuzione immediata",
                    string.Format("Il timer è impostato a 00:00:00.\nVuoi avviare subito {0} del computer?", meta.Noun),
                    "Esegui adesso",
                    "Annulla",
                    accent,
                    meta.IconData);
                if (!confirmed) return;

                PowerResult imm = PowerController.ExecuteImmediate(_selectedAction, _settings.ForceCloseApps);
                if (!imm.Success)
                {
                    ModernConfirmDialog.ShowInfo(this, "Errore", imm.Message, Theme.DangerColor, Theme.IconAlert);
                }
                return;
            }

            bool useNative = meta.SupportsNativeTimer && _settings.UseNativeWindowsTimer;
            StartTimerInternal(_selectedAction, seconds, targetUtc, useNative, _settings.ForceCloseApps, _settings.WarnBeforeAction, _settings.MinimizeToTrayOnStart);
        }

        private void StartQuickShutdownFromTray(int seconds)
        {
            if (_timerActive)
            {
                RestoreFromTray();
                return;
            }
            DateTimeOffset targetUtc = DateTimeOffset.UtcNow.AddSeconds(seconds);
            StartTimerInternal(PowerAction.Shutdown, seconds, targetUtc, false, _settings.ForceCloseApps, _settings.WarnBeforeAction, true);
            _tray.ShowNotification(
                "SpegniTra avviato",
                string.Format("Spegnimento programmato tra {0}.", TimeFormatHelper.FormatHuman(TimeSpan.FromSeconds(seconds))),
                ToolTipIcon.Info);
        }

        private void StartTimerInternal(
            PowerAction action,
            int totalSeconds,
            DateTimeOffset targetUtc,
            bool useNative,
            bool force,
            bool warn,
            bool hideToTray)
        {
            ActionMeta meta = ActionMeta.Get(action);

            if (useNative)
            {
                PowerResult res = PowerController.ScheduleNativeWindowsTimer(action, totalSeconds, force);
                if (!res.Success)
                {
                    ModernConfirmDialog.ShowInfo(this, "Impossibile avviare il timer Windows", res.Message, Theme.DangerColor, Theme.IconAlert);
                    return;
                }

                _settings.NativeTimerActive = true;
                _settings.NativeTimerAction = action;
                _settings.NativeTimerStartedUtcTicks = DateTimeOffset.UtcNow.Ticks;
                _settings.NativeTimerTargetUtcTicks = targetUtc.Ticks;
                _settings.NativeTimerTotalSeconds = totalSeconds;
                SettingsStore.Save(_settings);
            }

            _timerActive = true;
            _timerIsNative = useNative;
            _warningFired = (totalSeconds <= 60); // Evita avviso istantaneo se il timer parte gia sotto 60s.
            _wakeMissed = false;
            _activeAction = action;
            _activeStartedUtc = DateTimeOffset.UtcNow;
            _activeTargetUtc = targetUtc;
            _activeTotalSeconds = Math.Max(1, totalSeconds);
            _activeBaseSeconds = _activeTotalSeconds;
            _activeForce = force;
            _activeWarn = warn;
            _lastDisplayedSecond = -1;

            ShowActiveView(true);
            _tickTimer.Start();
            RenderActiveTick(true);

            if (hideToTray)
            {
                HideToTray(true);
            }
        }

        private void ShowActiveView(bool animate)
        {
            ActionMeta meta = ActionMeta.Get(_activeAction);
            Color accent = Theme.ParseHex(meta.AccentHex);
            Color accentEnd = Theme.ParseHex(meta.AccentEndHex);

            _ring.SetAccent(accent, accentEnd);
            _distanceDial.SetAccent(accent, accentEnd);
            _brandBadge.Background = new LinearGradientBrush(accent, accentEnd, new Point(0, 0), new Point(1, 1));
            _topAmbient.Background = new LinearGradientBrush(
                Theme.WithAlpha(accent, 22),
                Theme.WithAlpha(Theme.BgWindowColor, 0),
                new Point(0.5, 0),
                new Point(0.5, 1));
            _activeActionBadge.Background = new SolidColorBrush(Theme.WithAlpha(accent, 30));
            _activeActionBadge.BorderBrush = new SolidColorBrush(Theme.WithAlpha(accent, 95));
            _activeActionIcon.Data = Geometry.Parse(meta.IconData);
            _activeActionIcon.Stroke = new SolidColorBrush(accent);
            _activeActionLabel.Text = meta.UpperNoun;
            _activeActionLabel.Foreground = new SolidColorBrush(Theme.Lighten(accent, 0.25));
            _liveDot.Fill = new SolidColorBrush(accent);

            _quickAdjustRow.Visibility = _timerIsNative ? Visibility.Collapsed : Visibility.Visible;
            SetExecuteNowVisible(_wakeMissed);
            SyncActiveFlags(meta, accent);
            _homeWhileActive = false;
            _backBtn.Visibility = Visibility.Visible;
            _cancelTimerBtn.Content = _timerIsNative ? "Annulla (Win)" : "Annulla";
            _footerStatusText.Text = _timerIsNative ? "Timer Windows nativo" : "Timer interno attivo";

            UpdateBannerState(TimeSpan.FromSeconds(_activeTotalSeconds));

            SwitchView(_activeView, animate);
        }

        private void ShowSetupView(bool animate)
        {
            _timerActive = false;
            _timerIsNative = false;
            _wakeMissed = false;
            _warningFired = false;
            _homeWhileActive = false;
            _tickTimer.Stop();

            _footerStatusText.Text = "SpegniTra v1.1";
            _tray.UpdateState(false, false, false, string.Empty, TimeSpan.Zero);

            RefreshHome();
            SwitchView(_setupView, animate);
        }

        private void ShowHomeKeepingTimer()
        {
            if (!_timerActive) return;

            _homeWhileActive = true;
            RefreshHome();
            SwitchView(_setupView, true);
        }

        private void RefreshHome()
        {
            _backBtn.Visibility = Visibility.Collapsed;
            ApplyActionTheme();
            UpdateExactPreview();
            UpdateStartButtonText();
        }

        private void SwitchView(UIElement show, bool animate)
        {
            if (show == _currentView) return;

            UIElement hide = _currentView;
            _currentView = show;
            show.Visibility = Visibility.Visible;

            if (!animate)
            {
                // Rimuove le animazioni precedenti: il loro valore finale prevarrebbe su Opacity.
                hide.BeginAnimation(UIElement.OpacityProperty, null);
                show.BeginAnimation(UIElement.OpacityProperty, null);
                hide.Visibility = Visibility.Collapsed;
                hide.Opacity = 0;
                show.Opacity = 1;
                return;
            }

            DoubleAnimation fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(140));
            fadeOut.Completed += delegate(object s, EventArgs e)
            {
                // Se nel frattempo si e tornati su questa vista, non nasconderla.
                if (hide != _currentView) hide.Visibility = Visibility.Collapsed;
            };
            hide.BeginAnimation(UIElement.OpacityProperty, fadeOut);

            CubicEase ease = new CubicEase();
            ease.EasingMode = EasingMode.EaseOut;
            DoubleAnimation fadeIn = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220));
            fadeIn.BeginTime = TimeSpan.FromMilliseconds(60);
            fadeIn.EasingFunction = ease;
            show.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (!_timerActive) return;

            _pulsePhase = (_pulsePhase + 1) % 8;
            if (!_wakeMissed)
            {
                _liveDot.Opacity = (_pulsePhase < 4) ? 1.0 : 0.35;
            }
            else
            {
                _liveDot.Opacity = 0.9;
            }

            RenderActiveTick(false);
        }

        private void RenderActiveTick(bool forceRefresh)
        {
            if (!_timerActive) return;

            TimeSpan remaining;
            if (_wakeMissed)
            {
                remaining = TimeSpan.Zero;
            }
            else
            {
                remaining = _activeTargetUtc - DateTimeOffset.UtcNow;
                if (remaining.TotalSeconds <= 0)
                {
                    if (_timerIsNative)
                    {
                        // Windows esegue autonomamente il timer nativo.
                        _settings.ClearNativeTimer();
                        SettingsStore.Save(_settings);
                        ShowSetupView(true);
                        return;
                    }

                    // Se il PC si e risvegliato molto dopo la scadenza, evita lo spegnimento improvviso.
                    if (remaining.TotalSeconds < -120)
                    {
                        _wakeMissed = true;
                        if (_homeWhileActive) ShowActiveView(false);
                        SetExecuteNowVisible(true);
                        _quickAdjustRow.Visibility = Visibility.Visible;
                        _liveStatusText.Text = "SCADUTO";
                        _liveDot.Fill = Theme.Warning;
                        UpdateBannerState(TimeSpan.Zero);
                        RestoreFromTray();
                        _tray.ShowNotification("SpegniTra — Timer scaduto", "Il computer era in sospensione oltre la scadenza prevista.", ToolTipIcon.Warning);
                        return;
                    }

                    TriggerLocalExecution();
                    return;
                }
            }

            int wholeSec = (int)Math.Ceiling(remaining.TotalSeconds);
            if (!forceRefresh && wholeSec == _lastDisplayedSecond)
            {
                return;
            }
            _lastDisplayedSecond = wholeSec;

            // Avviso 60s prima (solo modalita interna)
            if (!_timerIsNative && !_wakeMissed && _activeWarn && !_warningFired && wholeSec <= 60)
            {
                _warningFired = true;
                if (_homeWhileActive) ShowActiveView(false);
                ActionMeta warnMeta = ActionMeta.Get(_activeAction);
                try { SystemSounds.Exclamation.Play(); } catch { }
                RestoreFromTray();
                _tray.ShowNotification(
                    "SpegniTra — Avviso imminente",
                    string.Format("Previsto {0} tra {1} secondi.", warnMeta.Noun, wholeSec),
                    ToolTipIcon.Warning);
            }

            TimeSpan displaySpan = TimeSpan.FromSeconds(Math.Max(0, wholeSec));
            string clock = TimeFormatHelper.FormatClock(displaySpan);
            _activeCountdownText.Text = clock;
            UpdateAdjustButtons(remaining);
            if (_homeWhileActive) UpdateStartButtonText();

            double progress = Math.Max(0.0, Math.Min(1.0, remaining.TotalSeconds / _activeTotalSeconds));
            _ring.SetProgress(progress);
            _distanceDial.SetTime(wholeSec, progress);

            if (_wakeMissed)
            {
                _activeTargetText.Text = "Scaduto in sospensione";
                _liveStatusText.Text = "IN ATTESA";
                _liveDot.Fill = Theme.Warning;
            }
            else
            {
                DateTimeOffset localTarget = _activeTargetUtc.ToLocalTime();
                _activeTargetText.Text = string.Format(
                    CultureInfo.InvariantCulture,
                    "Previsto · {0:00}:{1:00}",
                    localTarget.Hour,
                    localTarget.Minute);
                _liveStatusText.Text = _timerIsNative ? "WINDOWS NATIVO" : "IN CORSO";
                _liveDot.Fill = new SolidColorBrush(Theme.ParseHex(ActionMeta.Get(_activeAction).AccentHex));
            }

            DateTimeOffset localStart = _activeStartedUtc.ToLocalTime();
            _activeMetaText.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Avviato alle {0:00}:{1:00}  ·  Totale {2}",
                localStart.Hour,
                localStart.Minute,
                TimeFormatHelper.FormatHuman(TimeSpan.FromSeconds(_activeTotalSeconds)));
            if (_settings.TimerDial > 0)
            {
                // I quadranti da lontano non mostrano azione e orario: li riporta questa riga.
                DateTimeOffset end = _activeTargetUtc.ToLocalTime();
                _activeMetaText.Text = _wakeMissed
                    ? "Scaduto in sospensione"
                    : string.Format(CultureInfo.InvariantCulture, "{0} alle {1:00}:{2:00}", CapFirst(ActionMeta.Get(_activeAction).Noun), end.Hour, end.Minute);
            }

            UpdateBannerState(displaySpan);

            ActionMeta meta = ActionMeta.Get(_activeAction);
            _tray.UpdateState(true, _timerIsNative, _wakeMissed, meta.Noun, displaySpan);
        }

        private void UpdateBannerState(TimeSpan remaining)
        {
            if (_wakeMissed)
            {
                ApplyBannerStyle(Theme.WarningColor, Theme.IconAlert, "Timer scaduto mentre il PC era in sospensione.", true);
                return;
            }

            if (!_timerIsNative && _activeWarn && remaining.TotalSeconds <= 60)
            {
                ActionMeta meta = ActionMeta.Get(_activeAction);
                ApplyBannerStyle(
                    Theme.DangerColor,
                    Theme.IconAlert,
                    string.Format("{0} imminente tra {1}s. Puoi posticipare o annullare.", CapFirst(meta.Noun), (int)Math.Ceiling(remaining.TotalSeconds)),
                    true);
                return;
            }

            if (_timerIsNative)
            {
                ApplyBannerStyle(Theme.ParseHex("#38BDF8"), Theme.IconClock, "Registrato in Windows: attivo anche se chiudi l'app.", false);
                return;
            }

            _bannerBorder.Visibility = Visibility.Collapsed;
        }

        private void ApplyBannerStyle(Color color, string iconData, string text, bool showPostpone)
        {
            _bannerBorder.Background = new SolidColorBrush(Theme.WithAlpha(color, 26));
            _bannerBorder.BorderBrush = new SolidColorBrush(Theme.WithAlpha(color, 95));
            _bannerIcon.Data = Geometry.Parse(iconData);
            _bannerIcon.Stroke = new SolidColorBrush(color);
            _bannerText.Text = text;
            _bannerActionBtn.Visibility = showPostpone ? Visibility.Visible : Visibility.Collapsed;
            _bannerBorder.Visibility = Visibility.Visible;
        }

        private void TriggerLocalExecution()
        {
            PowerAction act = _activeAction;
            bool force = _activeForce;

            _timerActive = false;
            _tickTimer.Stop();

            PowerResult res = PowerController.ExecuteImmediate(act, force);
            ShowSetupView(false);

            if (!res.Success)
            {
                RestoreFromTray();
                ModernConfirmDialog.ShowInfo(this, "Esecuzione non riuscita", res.Message, Theme.DangerColor, Theme.IconAlert);
            }
            else if (act == PowerAction.Lock || act == PowerAction.Sleep)
            {
                _tray.ShowNotification("SpegniTra", res.Message, ToolTipIcon.Info);
            }
        }

        private void ExecuteActiveNow()
        {
            ActionMeta meta = ActionMeta.Get(_activeAction);
            bool ok = ModernConfirmDialog.ShowConfirm(
                this,
                "Conferma esecuzione",
                string.Format("Vuoi eseguire subito {0} del computer?", meta.Noun),
                "Esegui ora",
                "Annulla",
                Theme.ParseHex(meta.AccentHex),
                meta.IconData);
            if (!ok) return;

            TriggerLocalExecution();
        }

        private int GetAdjustStepSeconds()
        {
            return Math.Max(1, (int)Math.Round(_activeBaseSeconds * AdjustFraction));
        }

        private int GetShortenSeconds(TimeSpan remaining)
        {
            int available = (int)Math.Floor(remaining.TotalSeconds) - MinRemainingAfterShortenSeconds;
            return Math.Max(0, Math.Min(GetAdjustStepSeconds(), available));
        }

        private void ShortenActiveTimer()
        {
            if (!_timerActive || _timerIsNative || _wakeMissed) return;

            int seconds = GetShortenSeconds(_activeTargetUtc - DateTimeOffset.UtcNow);
            if (seconds > 0)
            {
                AddSecondsToActiveTimer(-seconds);
            }
        }

        private void UpdateAdjustButtons(TimeSpan remaining)
        {
            int shorten = _wakeMissed ? 0 : GetShortenSeconds(remaining);
            _minusPercentBtn.IsEnabled = shorten > 0;
            _minusPercentBtn.ToolTip = shorten > 0
                ? string.Format("Toglie {0}", TimeFormatHelper.FormatHuman(TimeSpan.FromSeconds(shorten)))
                : "Non disponibile nell'ultimo minuto";
            _plusPercentBtn.ToolTip = string.Format("Aggiunge {0}", TimeFormatHelper.FormatHuman(TimeSpan.FromSeconds(GetAdjustStepSeconds())));
        }

        private void AddSecondsToActiveTimer(int addSeconds)
        {
            if (!_timerActive || _timerIsNative) return;

            if (_wakeMissed)
            {
                _wakeMissed = false;
                SetExecuteNowVisible(false);
                _activeTargetUtc = DateTimeOffset.UtcNow.AddSeconds(addSeconds);
                _activeTotalSeconds = Math.Max(addSeconds, 1);
            }
            else
            {
                _activeTargetUtc = _activeTargetUtc.AddSeconds(addSeconds);
                int newRem = (int)Math.Ceiling((_activeTargetUtc - DateTimeOffset.UtcNow).TotalSeconds);
                if (newRem > _activeTotalSeconds)
                {
                    _activeTotalSeconds = newRem;
                }
                if (newRem > 60)
                {
                    _warningFired = false;
                }
            }

            _lastDisplayedSecond = -1;
            RenderActiveTick(true);
        }

        private void CancelActiveTimer(bool showFeedback)
        {
            if (!_timerActive) return;

            if (_timerIsNative)
            {
                PowerResult res = PowerController.AbortNativeWindowsTimer();
                if (!res.Success && res.ExitCode != 1116)
                {
                    ModernConfirmDialog.ShowInfo(this, "Errore annullamento", res.Message, Theme.DangerColor, Theme.IconAlert);
                    return;
                }
                _settings.ClearNativeTimer();
                SettingsStore.Save(_settings);

                if (showFeedback)
                {
                    _tray.ShowNotification("SpegniTra", res.Success ? "Timer di Windows annullato." : "Nessun timer di Windows era più attivo.", ToolTipIcon.Info);
                }
            }
            else if (showFeedback)
            {
                _tray.ShowNotification("SpegniTra", "Timer annullato.", ToolTipIcon.Info);
            }

            ShowSetupView(true);
        }

        private void ConfirmAndAbortExternalWindowsTimer()
        {
            bool confirmed = ModernConfirmDialog.ShowConfirm(
                this,
                "Annullare timer di Windows?",
                "Verrà eseguito il comando 'shutdown /a' per annullare qualsiasi spegnimento o riavvio programmato in Windows (anche creato da altri programmi o dal prompt).\n\nVuoi continuare?",
                "Annulla timer",
                "Chiudi",
                Theme.WarningColor,
                Theme.IconShieldOff);
            if (!confirmed) return;

            PowerResult res = PowerController.AbortNativeWindowsTimer();
            if (res.Success)
            {
                if (_timerActive && _timerIsNative)
                {
                    _settings.ClearNativeTimer();
                    SettingsStore.Save(_settings);
                    ShowSetupView(true);
                }
                ModernConfirmDialog.ShowInfo(this, "Timer annullato", res.Message, Theme.SuccessColor, Theme.IconClock);
            }
            else
            {
                ModernConfirmDialog.ShowInfo(this, "Nessuna modifica", res.Message, Theme.WarningColor, Theme.IconAlert);
            }
        }

        private void HideToTray(bool notify)
        {
            Hide();
            ShowInTaskbar = false;
            if (notify && _timerActive)
            {
                ActionMeta meta = ActionMeta.Get(_activeAction);
                TimeSpan rem = _activeTargetUtc - DateTimeOffset.UtcNow;
                _tray.ShowNotification(
                    "SpegniTra è in esecuzione",
                    string.Format("{0} programmato tra {1}. Clicca l'icona nella tray per riaprire.", CapFirst(meta.Noun), TimeFormatHelper.FormatHuman(rem)),
                    ToolTipIcon.Info);
            }
        }

        public void RestoreFromTray()
        {
            if (!IsVisible)
            {
                Show();
            }
            ShowInTaskbar = true;
            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }
            Activate();
            Focus();
        }

        private void RequestFullExit()
        {
            if (_timerActive && !_timerIsNative)
            {
                RestoreFromTray();
                bool ok = ModernConfirmDialog.ShowConfirm(
                    this,
                    "Uscire da SpegniTra?",
                    "Hai un timer interno attivo. Uscendo dall'app il conto alla rovescia verrà annullato.\n\nVuoi uscire davvero?",
                    "Esci e annulla",
                    "Resta attivo",
                    Theme.DangerColor,
                    Theme.IconAlert);
                if (!ok) return;
                CancelActiveTimer(false);
            }

            _forceExit = true;
            Close();
        }

        private void OnWindowKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.FocusedElement is TextBox)
            {
                return;
            }

            if (e.Key == Key.Enter && (!_timerActive || _homeWhileActive))
            {
                StartOrReturnToTimer();
                e.Handled = true;
            }
            else if ((e.Key == Key.Left || e.Key == Key.Right) && _timerActive && !_homeWhileActive)
            {
                ChangeDial(e.Key == Key.Left ? -1 : 1);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape && _timerActive)
            {
                HideToTray(true);
                e.Handled = true;
            }
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_forceExit && _timerActive && !_timerIsNative)
            {
                e.Cancel = true;
                HideToTray(true);
            }
        }

        private void OnWindowClosed(object sender, EventArgs e)
        {
            _tickTimer.Stop();
            _tray.Dispose();
        }

        private static string CapFirst(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            if (s.Length == 1) return s.ToUpper();
            return char.ToUpper(s[0]) + s.Substring(1);
        }
    }
}
