using System;
using System.Drawing;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Shell;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using Cursors = System.Windows.Input.Cursors;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using KeyEventArgs = System.Windows.Input.KeyEventArgs;
using MouseEventArgs = System.Windows.Input.MouseEventArgs;
using Point = System.Windows.Point;
using Rectangle = System.Drawing.Rectangle;
using TextBox = System.Windows.Controls.TextBox;

namespace SpegniTra
{
    public sealed class ActionTile : Border
    {
        public ActionMeta Meta { get; private set; }
        public event EventHandler Clicked;

        private readonly Border _iconBadge;
        private readonly Path _iconPath;
        private readonly TextBlock _titleBlock;
        private readonly Ellipse _activeDot;
        private readonly Color _accentColor;
        private readonly Color _accentSoftColor;
        private readonly DropShadowEffect _glowEffect;
        private bool _isSelected;
        private bool _isHovered;

        public ActionTile(ActionMeta meta)
        {
            Meta = meta;
            _accentColor = Theme.ParseHex(meta.AccentHex);
            _accentSoftColor = Theme.ParseHex(meta.AccentSoftHex);

            CornerRadius = new CornerRadius(12);
            BorderThickness = new Thickness(1);
            Height = 64;
            Cursor = Cursors.Hand;
            ToolTip = meta.Description;
            SnapsToDevicePixels = true;

            _glowEffect = new DropShadowEffect();
            _glowEffect.Color = _accentColor;
            _glowEffect.BlurRadius = 16;
            _glowEffect.ShadowDepth = 0;
            _glowEffect.Opacity = 0;
            Effect = _glowEffect;

            Grid root = new Grid();

            _activeDot = new Ellipse();
            _activeDot.Width = 6;
            _activeDot.Height = 6;
            _activeDot.Fill = new SolidColorBrush(_accentColor);
            _activeDot.HorizontalAlignment = HorizontalAlignment.Right;
            _activeDot.VerticalAlignment = VerticalAlignment.Top;
            _activeDot.Margin = new Thickness(0, 8, 8, 0);
            _activeDot.Opacity = 0;
            root.Children.Add(_activeDot);

            StackPanel stack = new StackPanel();
            stack.VerticalAlignment = VerticalAlignment.Center;
            stack.HorizontalAlignment = HorizontalAlignment.Center;

            _iconBadge = new Border();
            _iconBadge.Width = 28;
            _iconBadge.Height = 28;
            _iconBadge.CornerRadius = new CornerRadius(8);
            _iconBadge.HorizontalAlignment = HorizontalAlignment.Center;
            _iconBadge.Margin = new Thickness(0, 0, 0, 5);

            _iconPath = Theme.CreateIcon(meta.IconData, 15, Theme.TextSecondary, 1.9, false);
            _iconPath.HorizontalAlignment = HorizontalAlignment.Center;
            _iconPath.VerticalAlignment = VerticalAlignment.Center;
            _iconBadge.Child = _iconPath;

            _titleBlock = new TextBlock();
            _titleBlock.Text = meta.ShortTitle;
            _titleBlock.FontFamily = Theme.BodyFont;
            _titleBlock.FontSize = 11.8;
            _titleBlock.FontWeight = FontWeights.SemiBold;
            _titleBlock.Foreground = Theme.TextSecondary;
            _titleBlock.HorizontalAlignment = HorizontalAlignment.Center;

            stack.Children.Add(_iconBadge);
            stack.Children.Add(_titleBlock);
            root.Children.Add(stack);

            Child = root;

            MouseEnter += delegate(object s, MouseEventArgs e)
            {
                _isHovered = true;
                UpdateVisualState();
            };
            MouseLeave += delegate(object s, MouseEventArgs e)
            {
                _isHovered = false;
                UpdateVisualState();
            };
            MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (Clicked != null)
                {
                    Clicked(this, EventArgs.Empty);
                }
            };

            UpdateVisualState();
        }

        public bool IsSelected
        {
            get { return _isSelected; }
            set
            {
                _isSelected = value;
                UpdateVisualState();
            }
        }

        private void UpdateVisualState()
        {
            if (_isSelected)
            {
                Background = new SolidColorBrush(Color.FromArgb(255,
                    (byte)(19 + (_accentColor.R - 19) * 0.14),
                    (byte)(25 + (_accentColor.G - 25) * 0.14),
                    (byte)(36 + (_accentColor.B - 36) * 0.14)));
                BorderBrush = new SolidColorBrush(Theme.WithAlpha(_accentColor, 175));
                _iconBadge.Background = new SolidColorBrush(_accentSoftColor);
                _iconPath.Stroke = new SolidColorBrush(_accentColor);
                _titleBlock.Foreground = Theme.TextPrimary;
                _activeDot.Opacity = 1;
                _glowEffect.Opacity = 0.22;
            }
            else if (_isHovered)
            {
                Background = Theme.BgCardHover;
                BorderBrush = Theme.BorderHover;
                _iconBadge.Background = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255));
                _iconPath.Stroke = Theme.TextPrimary;
                _titleBlock.Foreground = Theme.TextPrimary;
                _activeDot.Opacity = 0;
                _glowEffect.Opacity = 0;
            }
            else
            {
                Background = Theme.BgCard;
                BorderBrush = Theme.BorderSubtle;
                _iconBadge.Background = Theme.BgElevated;
                _iconPath.Stroke = Theme.TextSecondary;
                _titleBlock.Foreground = Theme.TextSecondary;
                _activeDot.Opacity = 0;
                _glowEffect.Opacity = 0;
            }
        }
    }

    public sealed class ToggleSwitch : Border
    {
        private readonly Border _thumb;
        private readonly TranslateTransform _thumbTransform;
        private bool _isChecked;
        private Color _accentColor;

        public ToggleSwitch(Color accentColor)
        {
            _accentColor = accentColor;
            Width = 36;
            Height = 20;
            CornerRadius = new CornerRadius(10);
            Background = Theme.BrushFromHex("#283347");
            VerticalAlignment = VerticalAlignment.Center;
            HorizontalAlignment = HorizontalAlignment.Right;

            Grid host = new Grid();
            _thumbTransform = new TranslateTransform(2, 0);

            _thumb = new Border();
            _thumb.Width = 16;
            _thumb.Height = 16;
            _thumb.CornerRadius = new CornerRadius(8);
            _thumb.Background = Theme.BrushFromHex("#F1F5F9");
            _thumb.HorizontalAlignment = HorizontalAlignment.Left;
            _thumb.VerticalAlignment = VerticalAlignment.Center;
            _thumb.RenderTransform = _thumbTransform;

            host.Children.Add(_thumb);
            Child = host;
        }

        public bool IsChecked
        {
            get { return _isChecked; }
            set { SetChecked(value, true); }
        }

        public void SetAccent(Color accent)
        {
            _accentColor = accent;
            ApplyTrackColor();
        }

        public void SetChecked(bool value, bool animate)
        {
            _isChecked = value;
            ApplyTrackColor();
            double targetX = _isChecked ? 18 : 2;
            if (animate)
            {
                CubicEase ease = new CubicEase();
                ease.EasingMode = EasingMode.EaseOut;
                DoubleAnimation anim = new DoubleAnimation(targetX, TimeSpan.FromMilliseconds(150));
                anim.EasingFunction = ease;
                _thumbTransform.BeginAnimation(TranslateTransform.XProperty, anim);
            }
            else
            {
                _thumbTransform.BeginAnimation(TranslateTransform.XProperty, null);
                _thumbTransform.X = targetX;
            }
        }

        private void ApplyTrackColor()
        {
            Background = _isChecked
                ? new SolidColorBrush(_accentColor)
                : Theme.BrushFromHex("#283347");
        }
    }

    public sealed class OptionCard : Border
    {
        public event EventHandler Toggled;

        private readonly ToggleSwitch _switch;
        private readonly TextBlock _titleBlock;
        private readonly TextBlock _subtitleBlock;
        private bool _isHovered;

        public OptionCard(string title, string subtitle, Color accent, string tooltip)
        {
            CornerRadius = new CornerRadius(11);
            BorderThickness = new Thickness(1);
            Height = 46;
            Padding = new Thickness(12, 0, 10, 0);
            Cursor = Cursors.Hand;
            ToolTip = tooltip;
            Background = Theme.BgCard;
            BorderBrush = Theme.BorderSubtle;
            SnapsToDevicePixels = true;

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            StackPanel textStack = new StackPanel();
            textStack.VerticalAlignment = VerticalAlignment.Center;
            textStack.Margin = new Thickness(0, 0, 8, 0);

            _titleBlock = new TextBlock();
            _titleBlock.Text = title;
            _titleBlock.FontFamily = Theme.BodyFont;
            _titleBlock.FontSize = 11.8;
            _titleBlock.FontWeight = FontWeights.SemiBold;
            _titleBlock.Foreground = Theme.TextPrimary;
            _titleBlock.TextTrimming = TextTrimming.CharacterEllipsis;

            _subtitleBlock = new TextBlock();
            _subtitleBlock.Text = subtitle;
            _subtitleBlock.FontFamily = Theme.BodyFont;
            _subtitleBlock.FontSize = 10.2;
            _subtitleBlock.Foreground = Theme.TextMuted;
            _subtitleBlock.TextTrimming = TextTrimming.CharacterEllipsis;
            _subtitleBlock.Margin = new Thickness(0, 1, 0, 0);

            textStack.Children.Add(_titleBlock);
            textStack.Children.Add(_subtitleBlock);

            _switch = new ToggleSwitch(accent);

            Grid.SetColumn(textStack, 0);
            Grid.SetColumn(_switch, 1);
            grid.Children.Add(textStack);
            grid.Children.Add(_switch);
            Child = grid;

            MouseEnter += delegate(object s, MouseEventArgs e)
            {
                _isHovered = true;
                UpdateBorder();
            };
            MouseLeave += delegate(object s, MouseEventArgs e)
            {
                _isHovered = false;
                UpdateBorder();
            };
            MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                if (!IsEnabled) return;
                _switch.SetChecked(!_switch.IsChecked, true);
                if (Toggled != null)
                {
                    Toggled(this, EventArgs.Empty);
                }
            };
            IsEnabledChanged += delegate(object s, DependencyPropertyChangedEventArgs e)
            {
                Opacity = IsEnabled ? 1.0 : 0.44;
                Cursor = IsEnabled ? Cursors.Hand : Cursors.Arrow;
                UpdateBorder();
            };
        }

        public bool IsChecked
        {
            get { return _switch.IsChecked; }
        }

        public void SetChecked(bool value, bool animate)
        {
            _switch.SetChecked(value, animate);
        }

        public void SetAccent(Color accent)
        {
            _switch.SetAccent(accent);
        }

        public void SetSubtitle(string text)
        {
            _subtitleBlock.Text = text;
        }

        private void UpdateBorder()
        {
            if (_isHovered && IsEnabled)
            {
                Background = Theme.BgCardHover;
                BorderBrush = Theme.BorderHover;
            }
            else
            {
                Background = Theme.BgCard;
                BorderBrush = Theme.BorderSubtle;
            }
        }
    }

    // Versione compatta di OptionCard: casella + etichetta su una riga.
    public sealed class MiniFlag : Border
    {
        public event EventHandler Toggled;

        private readonly Border _box;
        private readonly Path _check;
        private readonly TextBlock _label;
        private Color _accentColor;
        private bool _isChecked;

        public MiniFlag(string label, Color accent)
        {
            _accentColor = accent;
            Background = Brushes.Transparent;
            Padding = new Thickness(7, 4, 7, 4);
            Cursor = Cursors.Hand;
            VerticalAlignment = VerticalAlignment.Center;
            ToolTipService.SetShowOnDisabled(this, true);

            _check = Theme.CreateIcon(Theme.IconCheck, 8, Theme.BgWindow, 2.0, false);
            _check.HorizontalAlignment = HorizontalAlignment.Center;
            _check.VerticalAlignment = VerticalAlignment.Center;

            _box = new Border();
            _box.Width = 14;
            _box.Height = 14;
            _box.CornerRadius = new CornerRadius(4);
            _box.BorderThickness = new Thickness(1);
            _box.Margin = new Thickness(0, 0, 6, 0);
            _box.VerticalAlignment = VerticalAlignment.Center;
            _box.Child = _check;

            _label = new TextBlock();
            _label.Text = label;
            _label.FontFamily = Theme.BodyFont;
            _label.FontSize = 11;
            _label.Foreground = Theme.TextSecondary;
            _label.VerticalAlignment = VerticalAlignment.Center;

            StackPanel row = new StackPanel();
            row.Orientation = System.Windows.Controls.Orientation.Horizontal;
            row.Children.Add(_box);
            row.Children.Add(_label);
            Child = row;

            MouseEnter += delegate(object s, MouseEventArgs e)
            {
                _label.Foreground = Theme.TextPrimary;
            };
            MouseLeave += delegate(object s, MouseEventArgs e)
            {
                _label.Foreground = Theme.TextSecondary;
            };
            MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                SetChecked(!_isChecked);
                if (Toggled != null)
                {
                    Toggled(this, EventArgs.Empty);
                }
            };
            IsEnabledChanged += delegate(object s, DependencyPropertyChangedEventArgs e)
            {
                Opacity = IsEnabled ? 1.0 : 0.44;
            };

            ApplyVisual();
        }

        public bool IsChecked
        {
            get { return _isChecked; }
        }

        public void SetChecked(bool value)
        {
            _isChecked = value;
            ApplyVisual();
        }

        public void SetAccent(Color accent)
        {
            _accentColor = accent;
            ApplyVisual();
        }

        private void ApplyVisual()
        {
            _check.Visibility = _isChecked ? Visibility.Visible : Visibility.Collapsed;
            _box.Background = _isChecked ? new SolidColorBrush(_accentColor) : Theme.BgCard;
            _box.BorderBrush = _isChecked ? new SolidColorBrush(_accentColor) : Theme.BorderHover;
        }
    }

    public sealed class TimeUnitSpinner : Grid
    {
        public event EventHandler ValueChanged;

        private readonly int _min;
        private readonly int _max;
        private readonly bool _wrap;
        private readonly TextBlock _valueBlock;
        private readonly TextBox _editBox;
        private int _value;
        private bool _isEditing;

        public TimeUnitSpinner(string caption, int min, int max, bool wrap)
        {
            _min = min;
            _max = max;
            _wrap = wrap;
            Width = 74;
            Background = Brushes.Transparent;

            RowDefinitions.Add(new RowDefinition { Height = new GridLength(22) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
            RowDefinitions.Add(new RowDefinition { Height = new GridLength(22) });
            if (!string.IsNullOrEmpty(caption))
            {
                RowDefinitions.Add(new RowDefinition { Height = new GridLength(14) });
            }

            RepeatButton upBtn = CreateStepButton(Theme.IconChevronUp, "Aumenta (rotella mouse supportata)");
            upBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                Step(1);
            };
            Grid.SetRow(upBtn, 0);
            Children.Add(upBtn);

            Grid digitHost = new Grid();
            _valueBlock = new TextBlock();
            _valueBlock.FontFamily = Theme.DisplayFont;
            _valueBlock.FontSize = 39;
            _valueBlock.FontWeight = FontWeights.SemiBold;
            _valueBlock.Foreground = Theme.TextPrimary;
            _valueBlock.HorizontalAlignment = HorizontalAlignment.Center;
            _valueBlock.VerticalAlignment = VerticalAlignment.Center;
            _valueBlock.Cursor = Cursors.IBeam;
            _valueBlock.ToolTip = "Clicca per scrivere il valore o usa la rotella del mouse";
            System.Windows.Documents.Typography.SetNumeralAlignment(_valueBlock, FontNumeralAlignment.Tabular);
            _valueBlock.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                EnterEditMode();
            };

            _editBox = new TextBox();
            _editBox.FontFamily = Theme.DisplayFont;
            _editBox.FontSize = 35;
            _editBox.FontWeight = FontWeights.SemiBold;
            _editBox.Foreground = Theme.TextPrimary;
            _editBox.Background = Theme.BgElevated;
            _editBox.BorderBrush = Theme.BorderHover;
            _editBox.BorderThickness = new Thickness(1);
            _editBox.CaretBrush = Theme.TextPrimary;
            _editBox.TextAlignment = TextAlignment.Center;
            _editBox.VerticalContentAlignment = VerticalAlignment.Center;
            _editBox.MaxLength = 2;
            _editBox.Width = 64;
            _editBox.Height = 44;
            _editBox.Visibility = Visibility.Collapsed;
            _editBox.KeyDown += OnEditKeyDown;
            _editBox.LostFocus += delegate(object s, RoutedEventArgs e)
            {
                CommitEdit();
            };

            digitHost.Children.Add(_valueBlock);
            digitHost.Children.Add(_editBox);
            Grid.SetRow(digitHost, 1);
            Children.Add(digitHost);

            RepeatButton downBtn = CreateStepButton(Theme.IconChevronDown, "Diminuisci (rotella mouse supportata)");
            downBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                Step(-1);
            };
            Grid.SetRow(downBtn, 2);
            Children.Add(downBtn);

            if (!string.IsNullOrEmpty(caption))
            {
                TextBlock cap = new TextBlock();
                cap.Text = caption;
                cap.FontFamily = Theme.BodyFont;
                cap.FontSize = 9.5;
                cap.FontWeight = FontWeights.SemiBold;
                cap.Foreground = Theme.TextMuted;
                cap.HorizontalAlignment = HorizontalAlignment.Center;
                cap.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetRow(cap, 3);
                Children.Add(cap);
            }

            PreviewMouseWheel += delegate(object s, MouseWheelEventArgs e)
            {
                int mult = (Keyboard.Modifiers & ModifierKeys.Shift) != 0 ? 5 : 1;
                Step(e.Delta > 0 ? mult : -mult);
                e.Handled = true;
            };

            SetValueSilent(min);
        }

        public int Value
        {
            get { return _value; }
        }

        public void SetValueSilent(int val)
        {
            _value = Normalize(val);
            _valueBlock.Text = _value.ToString("00", CultureInfo.InvariantCulture);
        }

        public void SetAccent(Color accent)
        {
            _editBox.BorderBrush = new SolidColorBrush(Theme.WithAlpha(accent, 190));
            _editBox.CaretBrush = new SolidColorBrush(accent);
        }

        private void Step(int delta)
        {
            if (_isEditing)
            {
                CommitEdit();
            }
            int next = Normalize(_value + delta);
            if (next != _value)
            {
                _value = next;
                _valueBlock.Text = _value.ToString("00", CultureInfo.InvariantCulture);
                if (ValueChanged != null)
                {
                    ValueChanged(this, EventArgs.Empty);
                }
            }
        }

        private int Normalize(int val)
        {
            int range = _max - _min + 1;
            if (_wrap && range > 0)
            {
                int offset = (val - _min) % range;
                if (offset < 0) offset += range;
                return _min + offset;
            }
            if (val < _min) return _min;
            if (val > _max) return _max;
            return val;
        }

        private void EnterEditMode()
        {
            _isEditing = true;
            _editBox.Text = _value.ToString("00", CultureInfo.InvariantCulture);
            _valueBlock.Visibility = Visibility.Collapsed;
            _editBox.Visibility = Visibility.Visible;
            _editBox.Focus();
            _editBox.SelectAll();
        }

        private void OnEditKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                CommitEdit();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                _isEditing = false;
                _editBox.Visibility = Visibility.Collapsed;
                _valueBlock.Visibility = Visibility.Visible;
                e.Handled = true;
            }
            else if (e.Key == Key.Up)
            {
                CommitEdit();
                Step(1);
                e.Handled = true;
            }
            else if (e.Key == Key.Down)
            {
                CommitEdit();
                Step(-1);
                e.Handled = true;
            }
        }

        private void CommitEdit()
        {
            if (!_isEditing) return;
            _isEditing = false;

            int parsed;
            bool changed = false;
            if (int.TryParse(_editBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                if (parsed < _min) parsed = _min;
                if (parsed > _max) parsed = _max;
                if (parsed != _value)
                {
                    _value = parsed;
                    changed = true;
                }
            }

            _valueBlock.Text = _value.ToString("00", CultureInfo.InvariantCulture);
            _editBox.Visibility = Visibility.Collapsed;
            _valueBlock.Visibility = Visibility.Visible;

            if (changed && ValueChanged != null)
            {
                ValueChanged(this, EventArgs.Empty);
            }
        }

        private static RepeatButton CreateStepButton(string pathData, string tooltip)
        {
            RepeatButton btn = new RepeatButton();
            btn.Delay = 380;
            btn.Interval = 70;
            btn.Width = 44;
            btn.Height = 20;
            btn.Background = Theme.Transparent;
            btn.BorderBrush = Theme.Transparent;
            btn.BorderThickness = new Thickness(0);
            btn.Padding = new Thickness(0);
            btn.Cursor = Cursors.Hand;
            btn.Focusable = false;
            btn.ToolTip = tooltip;
            btn.HorizontalContentAlignment = HorizontalAlignment.Center;
            btn.VerticalContentAlignment = VerticalAlignment.Center;
            btn.Content = Theme.CreateIcon(pathData, 11, Theme.TextMuted, 2.0, false);
            btn.Template = Theme.CreateRoundedButtonTemplate(6, Theme.BgCardHover, Theme.BrushFromHex("#243044"), null);
            return btn;
        }
    }

    public sealed class RadialProgressRing : Canvas
    {
        private const double RingSize = 330;
        private const double StrokeThickness = 11.0;
        private const double Radius = 150.0;
        private const double Center = RingSize / 2.0;

        private readonly Ellipse _ambientHalo;
        private readonly Ellipse _trackCircle;
        private readonly System.Windows.Shapes.Path _glowArc;
        private readonly System.Windows.Shapes.Path _mainArc;
        private readonly Ellipse _thumbHalo;
        private readonly Ellipse _thumbCore;

        private readonly BlurEffect _glowBlur;
        private Color _accentStart;
        private Color _accentEnd;
        private double _progress;

        public RadialProgressRing()
        {
            Width = RingSize;
            Height = RingSize;
            ClipToBounds = false;

            _accentStart = Theme.ParseHex("#FF5D6C");
            _accentEnd = Theme.ParseHex("#FF8A5B");
            _progress = 1.0;

            _ambientHalo = new Ellipse();
            _ambientHalo.Width = RingSize - 10;
            _ambientHalo.Height = RingSize - 10;
            Canvas.SetLeft(_ambientHalo, 5);
            Canvas.SetTop(_ambientHalo, 5);
            Children.Add(_ambientHalo);

            _trackCircle = new Ellipse();
            _trackCircle.Width = Radius * 2.0;
            _trackCircle.Height = Radius * 2.0;
            _trackCircle.Stroke = Theme.BrushFromHex("#1A2333");
            _trackCircle.StrokeThickness = StrokeThickness;
            Canvas.SetLeft(_trackCircle, Center - Radius);
            Canvas.SetTop(_trackCircle, Center - Radius);
            Children.Add(_trackCircle);

            _glowBlur = new BlurEffect();
            _glowBlur.Radius = 15;

            _glowArc = new System.Windows.Shapes.Path();
            _glowArc.StrokeThickness = StrokeThickness + 5.0;
            _glowArc.StrokeStartLineCap = PenLineCap.Round;
            _glowArc.StrokeEndLineCap = PenLineCap.Round;
            _glowArc.Opacity = 0.50;
            _glowArc.Effect = _glowBlur;
            Children.Add(_glowArc);

            _mainArc = new System.Windows.Shapes.Path();
            _mainArc.StrokeThickness = StrokeThickness;
            _mainArc.StrokeStartLineCap = PenLineCap.Round;
            _mainArc.StrokeEndLineCap = PenLineCap.Round;
            Children.Add(_mainArc);

            _thumbHalo = new Ellipse();
            _thumbHalo.Width = 22;
            _thumbHalo.Height = 22;
            _thumbHalo.Opacity = 0.45;
            Children.Add(_thumbHalo);

            _thumbCore = new Ellipse();
            _thumbCore.Width = 11;
            _thumbCore.Height = 11;
            _thumbCore.Fill = Theme.BrushFromHex("#F8FAFC");
            Children.Add(_thumbCore);

            ApplyAccentBrushes();
            UpdateArc();
        }

        public void SetAccent(Color start, Color end)
        {
            _accentStart = start;
            _accentEnd = end;
            ApplyAccentBrushes();
        }

        public void SetProgress(double progress)
        {
            if (double.IsNaN(progress) || double.IsInfinity(progress)) progress = 0;
            if (progress < 0) progress = 0;
            if (progress > 1) progress = 1;
            _progress = progress;
            UpdateArc();
        }

        private void ApplyAccentBrushes()
        {
            RadialGradientBrush halo = new RadialGradientBrush();
            halo.GradientStops.Add(new GradientStop(Theme.WithAlpha(_accentStart, 36), 0.0));
            halo.GradientStops.Add(new GradientStop(Theme.WithAlpha(_accentStart, 16), 0.65));
            halo.GradientStops.Add(new GradientStop(Theme.WithAlpha(_accentStart, 0), 1.0));
            _ambientHalo.Fill = halo;

            LinearGradientBrush grad = new LinearGradientBrush(_accentStart, _accentEnd, new Point(0, 0), new Point(1, 1));
            _mainArc.Stroke = grad;
            _glowArc.Stroke = grad;
            _thumbHalo.Fill = new SolidColorBrush(_accentEnd);
        }

        private void UpdateArc()
        {
            if (_progress <= 0.001)
            {
                _mainArc.Visibility = Visibility.Collapsed;
                _glowArc.Visibility = Visibility.Collapsed;
                _thumbHalo.Visibility = Visibility.Collapsed;
                _thumbCore.Visibility = Visibility.Collapsed;
                return;
            }

            double clamped = _progress >= 0.999 ? 0.9994 : _progress;
            double angleDeg = clamped * 360.0;
            double rad = (angleDeg - 90.0) * Math.PI / 180.0;

            Point startPoint = new Point(Center, Center - Radius);
            Point endPoint = new Point(Center + Radius * Math.Cos(rad), Center + Radius * Math.Sin(rad));
            bool isLargeArc = angleDeg > 180.0;

            PathFigure fig = new PathFigure();
            fig.StartPoint = startPoint;
            fig.IsClosed = false;
            fig.Segments.Add(new ArcSegment(
                endPoint,
                new System.Windows.Size(Radius, Radius),
                0.0,
                isLargeArc,
                SweepDirection.Clockwise,
                true));

            PathGeometry geom = new PathGeometry();
            geom.Figures.Add(fig);

            _glowArc.Data = geom;
            _mainArc.Data = geom;
            _glowArc.Visibility = Visibility.Visible;
            _mainArc.Visibility = Visibility.Visible;

            Canvas.SetLeft(_thumbHalo, endPoint.X - (_thumbHalo.Width / 2.0));
            Canvas.SetTop(_thumbHalo, endPoint.Y - (_thumbHalo.Height / 2.0));
            Canvas.SetLeft(_thumbCore, endPoint.X - (_thumbCore.Width / 2.0));
            Canvas.SetTop(_thumbCore, endPoint.Y - (_thumbCore.Height / 2.0));
            _thumbHalo.Visibility = Visibility.Visible;
            _thumbCore.Visibility = Visibility.Visible;
        }
    }

    public sealed class ModernConfirmDialog : Window
    {
        public static bool ShowConfirm(
            Window owner,
            string title,
            string message,
            string confirmLabel,
            string cancelLabel,
            Color accentColor,
            string iconData)
        {
            ModernConfirmDialog dlg = new ModernConfirmDialog(owner, title, message, confirmLabel, cancelLabel, accentColor, iconData, true);
            bool? res = dlg.ShowDialog();
            return res.HasValue && res.Value;
        }

        public static void ShowInfo(
            Window owner,
            string title,
            string message,
            Color accentColor,
            string iconData)
        {
            ModernConfirmDialog dlg = new ModernConfirmDialog(owner, title, message, "OK", null, accentColor, iconData, false);
            dlg.ShowDialog();
        }

        private ModernConfirmDialog(
            Window owner,
            string title,
            string message,
            string confirmLabel,
            string cancelLabel,
            Color accentColor,
            string iconData,
            bool isConfirm)
        {
            Title = title;
            Width = 396;
            SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = false;
            ResizeMode = ResizeMode.NoResize;
            Background = Theme.BgWindow;
            ShowInTaskbar = false;
            Topmost = (owner != null && owner.Topmost);
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            if (owner != null && owner.IsVisible)
            {
                Owner = owner;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            WindowChrome chrome = new WindowChrome();
            chrome.GlassFrameThickness = new Thickness(0, 0, 0, 1);
            chrome.CaptionHeight = 0;
            chrome.CornerRadius = new CornerRadius(0);
            chrome.ResizeBorderThickness = new Thickness(0);
            WindowChrome.SetWindowChrome(this, chrome);

            SourceInitialized += delegate(object s, EventArgs e)
            {
                NativeMethods.ApplyModernWindowFrame(this, Theme.BorderWindowColor, Theme.BgWindowColor);
            };

            Border outer = new Border();
            outer.Background = Theme.BgWindow;
            outer.BorderBrush = new SolidColorBrush(Theme.BorderWindowColor);
            outer.BorderThickness = new Thickness(1);
            outer.Padding = new Thickness(22, 20, 22, 20);
            outer.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    try { DragMove(); } catch { }
                }
            };

            StackPanel root = new StackPanel();

            // Header row with icon badge and title
            Grid header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border iconBadge = new Border();
            iconBadge.Width = 38;
            iconBadge.Height = 38;
            iconBadge.CornerRadius = new CornerRadius(11);
            iconBadge.Background = new SolidColorBrush(Theme.WithAlpha(accentColor, 34));
            iconBadge.BorderBrush = new SolidColorBrush(Theme.WithAlpha(accentColor, 95));
            iconBadge.BorderThickness = new Thickness(1);
            iconBadge.Margin = new Thickness(0, 0, 12, 0);
            System.Windows.Shapes.Path badgeIcon = Theme.CreateIcon(iconData, 19, new SolidColorBrush(accentColor), 1.9, false);
            badgeIcon.HorizontalAlignment = HorizontalAlignment.Center;
            badgeIcon.VerticalAlignment = VerticalAlignment.Center;
            iconBadge.Child = badgeIcon;

            TextBlock titleBlock = new TextBlock();
            titleBlock.Text = title;
            titleBlock.FontFamily = Theme.DisplayFont;
            titleBlock.FontSize = 15.5;
            titleBlock.FontWeight = FontWeights.Bold;
            titleBlock.Foreground = Theme.TextPrimary;
            titleBlock.VerticalAlignment = VerticalAlignment.Center;
            titleBlock.TextWrapping = TextWrapping.Wrap;

            Grid.SetColumn(iconBadge, 0);
            Grid.SetColumn(titleBlock, 1);
            header.Children.Add(iconBadge);
            header.Children.Add(titleBlock);
            root.Children.Add(header);

            TextBlock body = new TextBlock();
            body.Text = message;
            body.FontFamily = Theme.BodyFont;
            body.FontSize = 12.6;
            body.Foreground = Theme.TextSecondary;
            body.LineHeight = 19;
            body.TextWrapping = TextWrapping.Wrap;
            body.Margin = new Thickness(0, 14, 0, 20);
            root.Children.Add(body);

            StackPanel buttons = new StackPanel();
            buttons.Orientation = System.Windows.Controls.Orientation.Horizontal;
            buttons.HorizontalAlignment = HorizontalAlignment.Right;

            if (isConfirm && !string.IsNullOrEmpty(cancelLabel))
            {
                System.Windows.Controls.Button cancelBtn = Theme.CreateSecondaryButton(cancelLabel, 36);
                cancelBtn.MinWidth = 96;
                cancelBtn.Margin = new Thickness(0, 0, 10, 0);
                cancelBtn.Click += delegate(object s, RoutedEventArgs e)
                {
                    DialogResult = false;
                    Close();
                };
                buttons.Children.Add(cancelBtn);
            }

            System.Windows.Controls.Button confirmBtn = Theme.CreateGradientButton(
                confirmLabel,
                36,
                accentColor,
                Theme.Lighten(accentColor, 0.12));
            confirmBtn.MinWidth = isConfirm ? 110 : 96;
            confirmBtn.Padding = new Thickness(18, 0, 18, 0);
            confirmBtn.Click += delegate(object s, RoutedEventArgs e)
            {
                DialogResult = true;
                Close();
            };
            buttons.Children.Add(confirmBtn);
            root.Children.Add(buttons);

            outer.Child = root;
            Content = outer;

            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.Key == Key.Escape)
                {
                    DialogResult = false;
                    Close();
                }
                else if (e.Key == Key.Enter)
                {
                    DialogResult = true;
                    Close();
                }
            };
        }
    }

    public sealed class DarkColorTable : ProfessionalColorTable
    {
        public override System.Drawing.Color MenuItemSelected { get { return System.Drawing.Color.FromArgb(30, 41, 59); } }
        public override System.Drawing.Color MenuItemBorder { get { return System.Drawing.Color.FromArgb(48, 62, 86); } }
        public override System.Drawing.Color MenuBorder { get { return System.Drawing.Color.FromArgb(38, 49, 68); } }
        public override System.Drawing.Color ToolStripDropDownBackground { get { return System.Drawing.Color.FromArgb(16, 21, 31); } }
        public override System.Drawing.Color ImageMarginGradientBegin { get { return System.Drawing.Color.FromArgb(16, 21, 31); } }
        public override System.Drawing.Color ImageMarginGradientMiddle { get { return System.Drawing.Color.FromArgb(16, 21, 31); } }
        public override System.Drawing.Color ImageMarginGradientEnd { get { return System.Drawing.Color.FromArgb(16, 21, 31); } }
        public override System.Drawing.Color SeparatorDark { get { return System.Drawing.Color.FromArgb(36, 46, 64); } }
        public override System.Drawing.Color SeparatorLight { get { return System.Drawing.Color.FromArgb(16, 21, 31); } }
    }

    public sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable())
        {
            RoundedEdges = true;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled
                ? System.Drawing.Color.FromArgb(241, 245, 249)
                : System.Drawing.Color.FromArgb(100, 116, 139);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected && e.Item.Enabled)
            {
                Rectangle r = new Rectangle(4, 2, e.Item.Width - 8, e.Item.Height - 4);
                using (SolidBrush b = new SolidBrush(System.Drawing.Color.FromArgb(34, 45, 66)))
                {
                    e.Graphics.FillRectangle(b, r);
                }
            }
            else
            {
                base.OnRenderMenuItemBackground(e);
            }
        }
    }
}
