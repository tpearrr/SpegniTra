using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace SpegniTra
{
    public static class Theme
    {
        public static readonly Color BgWindowColor = Color.FromRgb(11, 14, 20);       // #0B0E14
        public static readonly Color BgCardColor = Color.FromRgb(19, 25, 36);         // #131924
        public static readonly Color BgCardHoverColor = Color.FromRgb(26, 34, 50);    // #1A2232
        public static readonly Color BgRecessedColor = Color.FromRgb(15, 20, 30);     // #0F141E
        public static readonly Color BgElevatedColor = Color.FromRgb(23, 30, 44);     // #171E2C
        public static readonly Color BorderSubtleColor = Color.FromRgb(31, 41, 59);   // #1F293B
        public static readonly Color BorderHoverColor = Color.FromRgb(48, 62, 86);    // #303E56
        public static readonly Color BorderWindowColor = Color.FromRgb(34, 43, 59);   // #222B3B
        public static readonly Color TextPrimaryColor = Color.FromRgb(241, 245, 249); // #F1F5F9
        public static readonly Color TextSecondaryColor = Color.FromRgb(148, 163, 184); // #94A3B8
        public static readonly Color TextMutedColor = Color.FromRgb(100, 116, 139);   // #64748B
        public static readonly Color DangerColor = Color.FromRgb(255, 93, 108);       // #FF5D6C
        public static readonly Color WarningColor = Color.FromRgb(251, 191, 36);      // #FBBF24
        public static readonly Color SuccessColor = Color.FromRgb(52, 211, 153);      // #34D399

        public static readonly SolidColorBrush BgWindow = Freeze(new SolidColorBrush(BgWindowColor));
        public static readonly SolidColorBrush BgCard = Freeze(new SolidColorBrush(BgCardColor));
        public static readonly SolidColorBrush BgCardHover = Freeze(new SolidColorBrush(BgCardHoverColor));
        public static readonly SolidColorBrush BgRecessed = Freeze(new SolidColorBrush(BgRecessedColor));
        public static readonly SolidColorBrush BgElevated = Freeze(new SolidColorBrush(BgElevatedColor));
        public static readonly SolidColorBrush BorderSubtle = Freeze(new SolidColorBrush(BorderSubtleColor));
        public static readonly SolidColorBrush BorderHover = Freeze(new SolidColorBrush(BorderHoverColor));
        public static readonly SolidColorBrush TextPrimary = Freeze(new SolidColorBrush(TextPrimaryColor));
        public static readonly SolidColorBrush TextSecondary = Freeze(new SolidColorBrush(TextSecondaryColor));
        public static readonly SolidColorBrush TextMuted = Freeze(new SolidColorBrush(TextMutedColor));
        public static readonly SolidColorBrush Danger = Freeze(new SolidColorBrush(DangerColor));
        public static readonly SolidColorBrush Warning = Freeze(new SolidColorBrush(WarningColor));
        public static readonly SolidColorBrush Success = Freeze(new SolidColorBrush(SuccessColor));
        public static readonly SolidColorBrush Transparent = Freeze(new SolidColorBrush(Colors.Transparent));

        public static readonly FontFamily BodyFont = new FontFamily("Segoe UI Variable Text, Segoe UI");
        public static readonly FontFamily DisplayFont = new FontFamily("Segoe UI Variable Display, Segoe UI Variable Text, Segoe UI");

        // Vector icon paths (24x24 viewbox)
        public const string IconChevronUp = "M6,15 L12,9 L18,15";
        public const string IconChevronDown = "M6,9 L12,15 L18,9";
        public const string IconChevronLeft = "M15,6 L9,12 L15,18";
        public const string IconChevronRight = "M9,6 L15,12 L9,18";
        public const string IconClose = "M6.5,6.5 L17.5,17.5 M17.5,6.5 L6.5,17.5";
        public const string IconMinimize = "M6,12.5 L18,12.5";
        public const string IconTray = "M5,14 L5,18 A1.5,1.5 0 0 0 6.5,19.5 L17.5,19.5 A1.5,1.5 0 0 0 19,18 L19,14 M12,4.5 L12,14 M8,10.5 L12,14.5 L16,10.5";
        public const string IconPin = "M9,4 L15,4 L14,10 L17,13 L17,14.5 L12.8,14.5 L12.8,20 L11.2,20 L11.2,14.5 L7,14.5 L7,13 L10,10 Z";
        public const string IconBack = "M19,12 L5,12 M11,6 L5,12 L11,18";
        public const string IconCheck = "M5,12.5 L10,17.5 L19,7";
        public const string IconPlay = "M8,5.5 L18.5,12 L8,18.5 Z";
        public const string IconStop = "M6.5,6.5 L17.5,6.5 L17.5,17.5 L6.5,17.5 Z";
        public const string IconAlert = "M12,3.5 L21,19.5 L3,19.5 Z M12,10 L12,14.2 M12,16.8 L12,17.1";
        public const string IconClock = "M12,4 A8,8 0 1 0 12,20 A8,8 0 1 0 12,4 Z M12,7.5 L12,12.2 L15.2,14";
        public const string IconShieldOff = "M12,3 L19,6 L19,12 C19,16.2 15.8,19.7 12,21 C8.2,19.7 5,16.2 5,12 L5,6 Z M9.5,9.5 L14.5,14.5 M14.5,9.5 L9.5,14.5";

        private static SolidColorBrush Freeze(SolidColorBrush brush)
        {
            if (brush.CanFreeze) brush.Freeze();
            return brush;
        }

        public static Color ParseHex(string hex)
        {
            return (Color)ColorConverter.ConvertFromString(hex);
        }

        public static SolidColorBrush BrushFromHex(string hex)
        {
            return Freeze(new SolidColorBrush(ParseHex(hex)));
        }

        public static Color WithAlpha(Color c, byte alpha)
        {
            return Color.FromArgb(alpha, c.R, c.G, c.B);
        }

        public static Path CreateIcon(string pathData, double size, Brush stroke, double thickness, bool fillMode)
        {
            Path p = new Path();
            p.Data = Geometry.Parse(pathData);
            p.Stretch = Stretch.Uniform;
            p.Width = size;
            p.Height = size;
            p.SnapsToDevicePixels = false;
            if (fillMode)
            {
                p.Fill = stroke;
                p.StrokeThickness = 0;
            }
            else
            {
                p.Stroke = stroke;
                p.StrokeThickness = thickness;
                p.StrokeStartLineCap = PenLineCap.Round;
                p.StrokeEndLineCap = PenLineCap.Round;
                p.StrokeLineJoin = PenLineJoin.Round;
            }
            return p;
        }

        public static Style CreateDarkToolTipStyle()
        {
            Style style = new Style(typeof(ToolTip));
            style.Setters.Add(new Setter(Control.BackgroundProperty, BrushFromHex("#1A2333")));
            style.Setters.Add(new Setter(Control.ForegroundProperty, TextPrimary));
            style.Setters.Add(new Setter(Control.BorderBrushProperty, BrushFromHex("#2E3C54")));
            style.Setters.Add(new Setter(Control.BorderThicknessProperty, new Thickness(1)));
            style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(10, 6, 10, 6)));
            style.Setters.Add(new Setter(Control.FontFamilyProperty, BodyFont));
            style.Setters.Add(new Setter(Control.FontSizeProperty, 11.5));

            ControlTemplate tpl = new ControlTemplate(typeof(ToolTip));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));

            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            border.AppendChild(cp);
            tpl.VisualTree = border;

            style.Setters.Add(new Setter(Control.TemplateProperty, tpl));
            return style;
        }

        public static ControlTemplate CreateRoundedButtonTemplate(
            double cornerRadius,
            Brush hoverBg,
            Brush pressedBg,
            Brush hoverBorder)
        {
            ControlTemplate tpl = new ControlTemplate(typeof(ButtonBase));

            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.Name = "bd";
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
            border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
            border.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(Control.BorderThicknessProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(cornerRadius));
            border.SetValue(Border.PaddingProperty, new TemplateBindingExtension(Control.PaddingProperty));
            border.SetValue(UIElement.SnapsToDevicePixelsProperty, true);

            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, new TemplateBindingExtension(Control.HorizontalContentAlignmentProperty));
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, new TemplateBindingExtension(Control.VerticalContentAlignmentProperty));
            cp.SetValue(ContentPresenter.RecognizesAccessKeyProperty, false);
            border.AppendChild(cp);

            tpl.VisualTree = border;

            Trigger hover = new Trigger();
            hover.Property = UIElement.IsMouseOverProperty;
            hover.Value = true;
            if (hoverBg != null)
            {
                hover.Setters.Add(new Setter(Border.BackgroundProperty, hoverBg, "bd"));
            }
            if (hoverBorder != null)
            {
                hover.Setters.Add(new Setter(Border.BorderBrushProperty, hoverBorder, "bd"));
            }
            tpl.Triggers.Add(hover);

            Trigger pressed = new Trigger();
            pressed.Property = ButtonBase.IsPressedProperty;
            pressed.Value = true;
            if (pressedBg != null)
            {
                pressed.Setters.Add(new Setter(Border.BackgroundProperty, pressedBg, "bd"));
            }
            pressed.Setters.Add(new Setter(UIElement.OpacityProperty, 0.86, "bd"));
            tpl.Triggers.Add(pressed);

            Trigger disabled = new Trigger();
            disabled.Property = UIElement.IsEnabledProperty;
            disabled.Value = false;
            disabled.Setters.Add(new Setter(UIElement.OpacityProperty, 0.38, "bd"));
            tpl.Triggers.Add(disabled);

            return tpl;
        }

        public static Button CreateIconButton(string pathData, double iconSize, string tooltip, Brush hoverBg, Brush iconBrush)
        {
            Button btn = new Button();
            btn.Width = 32;
            btn.Height = 28;
            btn.Background = Transparent;
            btn.BorderBrush = Transparent;
            btn.BorderThickness = new Thickness(0);
            btn.Padding = new Thickness(0);
            btn.Cursor = Cursors.Hand;
            btn.Focusable = false;
            btn.HorizontalContentAlignment = HorizontalAlignment.Center;
            btn.VerticalContentAlignment = VerticalAlignment.Center;
            btn.ToolTip = tooltip;
            btn.Content = CreateIcon(pathData, iconSize, iconBrush, 1.7, false);
            btn.Template = CreateRoundedButtonTemplate(7, hoverBg, BrushFromHex("#28354B"), null);
            return btn;
        }

        public static Button CreateChipButton(string label)
        {
            Button btn = new Button();
            btn.Content = label;
            btn.Height = 28;
            btn.Background = BgElevated;
            btn.BorderBrush = BorderSubtle;
            btn.BorderThickness = new Thickness(1);
            btn.Foreground = TextSecondary;
            btn.FontFamily = BodyFont;
            btn.FontSize = 11.5;
            btn.FontWeight = FontWeights.SemiBold;
            btn.Cursor = Cursors.Hand;
            btn.Focusable = false;
            btn.Padding = new Thickness(6, 0, 6, 0);
            btn.HorizontalContentAlignment = HorizontalAlignment.Center;
            btn.VerticalContentAlignment = VerticalAlignment.Center;
            btn.Template = CreateRoundedButtonTemplate(8, BgCardHover, BrushFromHex("#243044"), BorderHover);
            return btn;
        }

        public static Button CreateSecondaryButton(string label, double height)
        {
            Button btn = new Button();
            btn.Content = label;
            btn.Height = height;
            btn.Background = BgCard;
            btn.BorderBrush = BorderSubtle;
            btn.BorderThickness = new Thickness(1);
            btn.Foreground = TextPrimary;
            btn.FontFamily = BodyFont;
            btn.FontSize = 12.5;
            btn.FontWeight = FontWeights.SemiBold;
            btn.Cursor = Cursors.Hand;
            btn.Focusable = false;
            btn.Padding = new Thickness(14, 0, 14, 0);
            btn.HorizontalContentAlignment = HorizontalAlignment.Center;
            btn.VerticalContentAlignment = VerticalAlignment.Center;
            btn.Template = CreateRoundedButtonTemplate(11, BgCardHover, BrushFromHex("#243044"), BorderHover);
            return btn;
        }

        public static Button CreateDangerOutlineButton(string label, double height)
        {
            Button btn = new Button();
            btn.Content = label;
            btn.Height = height;
            btn.Background = BrushFromHex("#18FF5D6C");
            btn.BorderBrush = BrushFromHex("#55FF5D6C");
            btn.BorderThickness = new Thickness(1);
            btn.Foreground = BrushFromHex("#FF8A95");
            btn.FontFamily = BodyFont;
            btn.FontSize = 12.5;
            btn.FontWeight = FontWeights.SemiBold;
            btn.Cursor = Cursors.Hand;
            btn.Focusable = false;
            btn.Padding = new Thickness(14, 0, 14, 0);
            btn.HorizontalContentAlignment = HorizontalAlignment.Center;
            btn.VerticalContentAlignment = VerticalAlignment.Center;
            btn.Template = CreateRoundedButtonTemplate(11, BrushFromHex("#2CFF5D6C"), BrushFromHex("#3DFF5D6C"), BrushFromHex("#99FF5D6C"));
            return btn;
        }

        public static Button CreateGradientButton(string label, double height, Color cStart, Color cEnd)
        {
            Button btn = new Button();
            btn.Content = label;
            btn.Height = height;
            LinearGradientBrush grad = new LinearGradientBrush(cStart, cEnd, new Point(0, 0), new Point(1, 1));
            btn.Background = grad;
            btn.BorderBrush = Freeze(new SolidColorBrush(WithAlpha(Colors.White, 38)));
            btn.BorderThickness = new Thickness(1);
            btn.Foreground = Freeze(new SolidColorBrush(Color.FromRgb(10, 13, 20)));
            btn.FontFamily = DisplayFont;
            btn.FontSize = 13.5;
            btn.FontWeight = FontWeights.Bold;
            btn.Cursor = Cursors.Hand;
            btn.Focusable = false;
            btn.HorizontalContentAlignment = HorizontalAlignment.Center;
            btn.VerticalContentAlignment = VerticalAlignment.Center;

            Color hoverStart = Lighten(cStart, 0.14);
            Color hoverEnd = Lighten(cEnd, 0.14);
            LinearGradientBrush hoverGrad = new LinearGradientBrush(hoverStart, hoverEnd, new Point(0, 0), new Point(1, 1));
            btn.Template = CreateRoundedButtonTemplate(12, hoverGrad, grad, Freeze(new SolidColorBrush(WithAlpha(Colors.White, 75))));
            return btn;
        }

        public static Color Lighten(Color c, double amount)
        {
            byte r = (byte)Math.Min(255, (int)Math.Round(c.R + (255 - c.R) * amount));
            byte g = (byte)Math.Min(255, (int)Math.Round(c.G + (255 - c.G) * amount));
            byte b = (byte)Math.Min(255, (int)Math.Round(c.B + (255 - c.B) * amount));
            return Color.FromArgb(c.A, r, g, b);
        }
    }
}
