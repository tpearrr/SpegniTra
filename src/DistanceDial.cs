using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace SpegniTra
{
    public enum DistanceDialStyle
    {
        Row,     // ore e minuti affiancati (min e sec nell'ultima ora)
        Stacked, // come Row, ma su due righe
        Single   // solo i minuti totali (secondi nell'ultimo minuto)
    }

    // Quadranti a cifre giganti, pensati per essere letti da circa 3 metri.
    // Le cifre sono disegnate come geometrie: riempiono lo spazio in base alla loro
    // altezza reale, senza i margini di riga del font.
    public sealed class DistanceDial : FrameworkElement
    {
        private const double DialWidth = 436;
        private const double DialHeight = 330;
        private const double MaxDigitsWidth = 428;
        private const double ColonRatio = 0.26; // larghezza dei due punti rispetto all'altezza cifra
        private const double LabelHeight = 24;
        private const double BarThickness = 16;

        private static readonly Typeface DigitTypeface = new Typeface(Theme.DisplayFont, FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        private static readonly Typeface LabelTypeface = new Typeface(Theme.BodyFont, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        private static readonly Brush TrackBrush = Theme.BrushFromHex("#1A2333");

        private static readonly Geometry[] DigitShapes = new Geometry[10];
        private static readonly double[] DigitAdvances = new double[10];
        private static readonly double DigitTop;
        private static readonly double DigitHeight;
        private static readonly double CellRatio; // larghezza cella rispetto all'altezza cifra

        private DistanceDialStyle _style;
        private int _totalSeconds;
        private double _progress = 1.0;
        private Brush _accentBrush = Theme.Danger;

        static DistanceDial()
        {
            double maxAdvance = 0;
            for (int i = 0; i < 10; i++)
            {
                FormattedText ft = CreateText(i.ToString(CultureInfo.InvariantCulture), DigitTypeface, 100, Theme.TextPrimary);
                Geometry shape = ft.BuildGeometry(new Point(0, 0));
                shape.Freeze();
                DigitShapes[i] = shape;
                DigitAdvances[i] = ft.WidthIncludingTrailingWhitespace;
                maxAdvance = Math.Max(maxAdvance, DigitAdvances[i]);
            }
            DigitTop = DigitShapes[0].Bounds.Top;
            DigitHeight = DigitShapes[0].Bounds.Height;
            CellRatio = maxAdvance / DigitHeight;
        }

        public DistanceDial()
        {
            Width = DialWidth;
            Height = DialHeight;
        }

        public void SetStyle(DistanceDialStyle style)
        {
            _style = style;
            InvalidateVisual();
        }

        public void SetAccent(Color start, Color end)
        {
            LinearGradientBrush brush = new LinearGradientBrush(start, end, new Point(0, 0), new Point(1, 1));
            brush.Freeze();
            _accentBrush = brush;
            InvalidateVisual();
        }

        public void SetTime(int totalSeconds, double progress)
        {
            _totalSeconds = Math.Max(0, totalSeconds);
            _progress = Math.Max(0.0, Math.Min(1.0, progress));
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (_style == DistanceDialStyle.Single)
            {
                DrawSingle(dc);
                return;
            }

            bool showHours = _totalSeconds >= 3600;
            string first = TwoDigits(showHours ? _totalSeconds / 3600 : _totalSeconds / 60);
            string second = TwoDigits(showHours ? (_totalSeconds % 3600) / 60 : _totalSeconds % 60);
            string firstLabel = showHours ? "ORE" : "MIN";
            string secondLabel = showHours ? "MIN" : "SEC";

            if (_style == DistanceDialStyle.Row)
            {
                DrawRow(dc, first, second, firstLabel, secondLabel);
            }
            else
            {
                DrawStacked(dc, first, second, firstLabel, secondLabel);
            }
        }

        private void DrawRow(DrawingContext dc, string first, string second, string firstLabel, string secondLabel)
        {
            double h = MaxDigitsWidth / ((first.Length + second.Length) * CellRatio + ColonRatio);
            double firstWidth = first.Length * CellRatio * h;
            double secondWidth = second.Length * CellRatio * h;
            double colonWidth = ColonRatio * h;

            double x = (DialWidth - firstWidth - colonWidth - secondWidth) / 2.0;
            double y = (DialHeight - (h + 18 + LabelHeight + 26 + BarThickness)) / 2.0;

            DrawDigits(dc, first, x, y, h);
            double colonX = x + firstWidth + colonWidth / 2.0;
            double dot = h * 0.075;
            dc.DrawEllipse(Theme.TextPrimary, null, new Point(colonX, y + h * 0.30), dot, dot);
            dc.DrawEllipse(Theme.TextPrimary, null, new Point(colonX, y + h * 0.74), dot, dot);
            double secondX = x + firstWidth + colonWidth;
            DrawDigits(dc, second, secondX, y, h);

            double labelY = y + h + 18;
            DrawLabel(dc, firstLabel, x + firstWidth / 2.0, labelY);
            DrawLabel(dc, secondLabel, secondX + secondWidth / 2.0, labelY);
            DrawHorizontalBar(dc, labelY + LabelHeight + 26);
        }

        private void DrawStacked(DrawingContext dc, string first, string second, string firstLabel, string secondLabel)
        {
            const double gap = 26;
            const double barX = 12;
            const double digitsLeft = barX + BarThickness + 24;
            const double labelWidth = 60;

            int columns = Math.Max(first.Length, second.Length);
            double available = DialWidth - digitsLeft - labelWidth - 14;
            double h = Math.Min((DialHeight - gap - 8) / 2.0, available / (columns * CellRatio));
            double blockWidth = columns * CellRatio * h;

            double x = digitsLeft + (available - blockWidth) / 2.0;
            double top = (DialHeight - (2 * h + gap)) / 2.0;
            double secondTop = top + h + gap;

            DrawDigits(dc, first, x + blockWidth - first.Length * CellRatio * h, top, h);
            DrawDigits(dc, second, x + blockWidth - second.Length * CellRatio * h, secondTop, h);

            double labelX = x + blockWidth + 14 + labelWidth / 2.0;
            DrawLabel(dc, firstLabel, labelX, top + h - LabelHeight);
            DrawLabel(dc, secondLabel, labelX, secondTop + h - LabelHeight);

            double barHeight = 2 * h + gap;
            double filled = barHeight * _progress;
            double r = BarThickness / 2.0;
            dc.DrawRoundedRectangle(TrackBrush, null, new Rect(barX, top, BarThickness, barHeight), r, r);
            if (_progress > 0)
            {
                filled = Math.Max(BarThickness, filled);
                dc.DrawRoundedRectangle(_accentBrush, null, new Rect(barX, top + barHeight - filled, BarThickness, filled), r, r);
            }
        }

        private void DrawSingle(DrawingContext dc)
        {
            bool lastMinute = _totalSeconds <= 60;
            int value = lastMinute ? _totalSeconds : (_totalSeconds + 59) / 60;
            string text = value.ToString(CultureInfo.InvariantCulture);
            string label = lastMinute
                ? (value == 1 ? "SECONDO" : "SECONDI")
                : "MINUTI";

            const double below = 18 + LabelHeight + 22 + BarThickness;
            double h = Math.Min(DialHeight - below - 12, MaxDigitsWidth / (text.Length * CellRatio));
            double y = (DialHeight - h - below) / 2.0;

            DrawDigits(dc, text, (DialWidth - text.Length * CellRatio * h) / 2.0, y, h);
            DrawLabel(dc, label, DialWidth / 2.0, y + h + 18);
            DrawHorizontalBar(dc, y + h + 18 + LabelHeight + 22);
        }

        private static void DrawDigits(DrawingContext dc, string digits, double x, double y, double height)
        {
            double scale = height / DigitHeight;
            double cell = CellRatio * height;
            for (int i = 0; i < digits.Length; i++)
            {
                int d = digits[i] - '0';
                double offsetX = x + i * cell + (cell - DigitAdvances[d] * scale) / 2.0;
                dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, offsetX, y - DigitTop * scale));
                dc.DrawGeometry(Theme.TextPrimary, null, DigitShapes[d]);
                dc.Pop();
            }
        }

        private static void DrawLabel(DrawingContext dc, string text, double centerX, double top)
        {
            FormattedText ft = CreateText(text, LabelTypeface, LabelHeight, Theme.TextSecondary);
            dc.DrawText(ft, new Point(centerX - ft.Width / 2.0, top + (LabelHeight - ft.Height) / 2.0));
        }

        private void DrawHorizontalBar(DrawingContext dc, double y)
        {
            const double x = 12;
            const double width = DialWidth - 24;
            double r = BarThickness / 2.0;
            dc.DrawRoundedRectangle(TrackBrush, null, new Rect(x, y, width, BarThickness), r, r);
            if (_progress > 0)
            {
                dc.DrawRoundedRectangle(_accentBrush, null, new Rect(x, y, Math.Max(BarThickness, width * _progress), BarThickness), r, r);
            }
        }

        private static FormattedText CreateText(string text, Typeface typeface, double size, Brush brush)
        {
            return new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, size, brush, 1.0);
        }

        private static string TwoDigits(int value)
        {
            return value.ToString("00", CultureInfo.InvariantCulture);
        }
    }
}
