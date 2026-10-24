using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using TabunganCeritanya.Helpers;

namespace TabunganCeritanya.Controls;

public sealed class LineChart : FrameworkElement
{
    private const double PlotLeft = 64;
    private const double PlotRight = 16;
    private const double PlotTop = 16;
    private const double PlotBottom = 36;
    private const int GridIntervals = 4;

    private int _hoverIndex = -1;

    private static DependencyProperty Register<T>(string name, T? defaultValue = default) =>
        DependencyProperty.Register(name, typeof(T), typeof(LineChart),
            new FrameworkPropertyMetadata(defaultValue, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty IncomeProperty = Register<IReadOnlyList<double>>(nameof(Income));
    public static readonly DependencyProperty ExpenseProperty = Register<IReadOnlyList<double>>(nameof(Expense));
    public static readonly DependencyProperty LabelsProperty = Register<IReadOnlyList<string>>(nameof(Labels));

    public static readonly DependencyProperty IncomeBrushProperty = Register<Brush>(nameof(IncomeBrush), Brushes.SeaGreen);
    public static readonly DependencyProperty ExpenseBrushProperty = Register<Brush>(nameof(ExpenseBrush), Brushes.Crimson);
    public static readonly DependencyProperty GridBrushProperty = Register<Brush>(nameof(GridBrush), Brushes.LightGray);
    public static readonly DependencyProperty AxisTextBrushProperty = Register<Brush>(nameof(AxisTextBrush), Brushes.Gray);
    public static readonly DependencyProperty PointFillBrushProperty = Register<Brush>(nameof(PointFillBrush), Brushes.White);
    public static readonly DependencyProperty TooltipBackgroundProperty = Register<Brush>(nameof(TooltipBackground), Brushes.Black);
    public static readonly DependencyProperty TooltipForegroundProperty = Register<Brush>(nameof(TooltipForeground), Brushes.White);

    public IReadOnlyList<double>? Income { get => (IReadOnlyList<double>?)GetValue(IncomeProperty); set => SetValue(IncomeProperty, value); }
    public IReadOnlyList<double>? Expense { get => (IReadOnlyList<double>?)GetValue(ExpenseProperty); set => SetValue(ExpenseProperty, value); }
    public IReadOnlyList<string>? Labels { get => (IReadOnlyList<string>?)GetValue(LabelsProperty); set => SetValue(LabelsProperty, value); }

    public Brush IncomeBrush { get => (Brush)GetValue(IncomeBrushProperty); set => SetValue(IncomeBrushProperty, value); }
    public Brush ExpenseBrush { get => (Brush)GetValue(ExpenseBrushProperty); set => SetValue(ExpenseBrushProperty, value); }
    public Brush GridBrush { get => (Brush)GetValue(GridBrushProperty); set => SetValue(GridBrushProperty, value); }
    public Brush AxisTextBrush { get => (Brush)GetValue(AxisTextBrushProperty); set => SetValue(AxisTextBrushProperty, value); }
    public Brush PointFillBrush { get => (Brush)GetValue(PointFillBrushProperty); set => SetValue(PointFillBrushProperty, value); }
    public Brush TooltipBackground { get => (Brush)GetValue(TooltipBackgroundProperty); set => SetValue(TooltipBackgroundProperty, value); }
    public Brush TooltipForeground { get => (Brush)GetValue(TooltipForegroundProperty); set => SetValue(TooltipForegroundProperty, value); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        int count = Labels?.Count ?? 0;
        var plot = GetPlotRect();
        int index = -1;

        if (count > 0 && plot.Width > 0)
        {
            var position = e.GetPosition(this);
            if (position.X >= plot.Left && position.X <= plot.Right &&
                position.Y >= plot.Top && position.Y <= plot.Bottom)
            {
                index = (int)Math.Floor((position.X - plot.Left) / plot.Width * count);
                index = Math.Clamp(index, 0, count - 1);
            }
        }

        if (index == _hoverIndex) return;

        _hoverIndex = index;
        InvalidateVisual();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);

        if (_hoverIndex == -1) return;

        _hoverIndex = -1;
        InvalidateVisual();
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        InvalidateVisual();
    }

    private Rect GetPlotRect() =>
        new(PlotLeft, PlotTop,
            Math.Max(0, ActualWidth - PlotLeft - PlotRight),
            Math.Max(0, ActualHeight - PlotTop - PlotBottom));

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, ActualWidth, ActualHeight));

        var labels = Labels;
        int count = labels?.Count ?? 0;
        var plot = GetPlotRect();

        if (count == 0 || plot.Width < 80 || plot.Height < 60) return;

        var income = Income ?? Array.Empty<double>();
        var expense = Expense ?? Array.Empty<double>();

        double dataMax = Math.Max(MaxOf(income), MaxOf(expense));
        double step = NiceStep(dataMax);
        double axisMax = step * GridIntervals;

        double X(int i) => plot.Left + plot.Width * (i + 0.5) / count;
        double Y(double v) => plot.Bottom - plot.Height * Math.Min(Math.Max(v, 0), axisMax) / axisMax;

        DrawGridAndAxes(dc, plot, labels!, step, X);

        if (dataMax <= 0)
        {
            DrawCenteredText(dc, "No transactions this year",
                new Point(plot.Left + plot.Width / 2, plot.Top + plot.Height / 2), 13, AxisTextBrush);
            return;
        }

        var incomePoints = BuildPoints(income, count, X, Y);
        var expensePoints = BuildPoints(expense, count, X, Y);

        DrawSeries(dc, expensePoints, plot.Bottom, ExpenseBrush);
        DrawSeries(dc, incomePoints, plot.Bottom, IncomeBrush);

        if (_hoverIndex >= 0 && _hoverIndex < count)
            DrawHover(dc, plot, labels!, income, expense, incomePoints, expensePoints);
    }

    private void DrawGridAndAxes(DrawingContext dc, Rect plot, IReadOnlyList<string> labels, double step, Func<int, double> x)
    {
        var dashed = new Pen(GridBrush, 1) { DashStyle = new DashStyle(new double[] { 3, 4 }, 0) };
        var solid = new Pen(GridBrush, 1);

        for (int i = 0; i <= GridIntervals; i++)
        {
            double y = Math.Round(plot.Bottom - plot.Height * i / GridIntervals) + 0.5;
            dc.DrawLine(i == 0 ? solid : dashed, new Point(plot.Left, y), new Point(plot.Right, y));

            var text = CreateText(Formatters.Short(step * i), 11.5, AxisTextBrush);
            dc.DrawText(text, new Point(plot.Left - 12 - text.Width, y - text.Height / 2));
        }

        for (int i = 0; i < labels.Count; i++)
        {
            var text = CreateText(labels[i], 11.5, AxisTextBrush);
            dc.DrawText(text, new Point(x(i) - text.Width / 2, plot.Bottom + 12));
        }
    }

    private void DrawSeries(DrawingContext dc, Point[] points, double baseline, Brush brush)
    {
        if (points.Length == 0) return;

        var color = (brush as SolidColorBrush)?.Color ?? Colors.Gray;

        if (points.Length > 1)
        {
            var areaBrush = new LinearGradientBrush(
                Color.FromArgb(70, color.R, color.G, color.B),
                Color.FromArgb(0, color.R, color.G, color.B),
                new Point(0, 0), new Point(0, 1));
            areaBrush.Freeze();

            dc.DrawGeometry(areaBrush, null, BuildGeometry(points, baseline, asArea: true));

            var linePen = new Pen(brush, 2.75)
            {
                LineJoin = PenLineJoin.Round,
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            dc.DrawGeometry(null, linePen, BuildGeometry(points, baseline, asArea: false));
        }

        var markerPen = new Pen(brush, 2);
        foreach (var point in points)
            dc.DrawEllipse(PointFillBrush, markerPen, point, 3.5, 3.5);
    }

    private void DrawHover(DrawingContext dc, Rect plot, IReadOnlyList<string> labels,
        IReadOnlyList<double> income, IReadOnlyList<double> expense, Point[] incomePoints, Point[] expensePoints)
    {
        int i = _hoverIndex;
        double x = incomePoints[i].X;

        dc.DrawLine(new Pen(GridBrush, 1.25), new Point(x, plot.Top), new Point(x, plot.Bottom));

        dc.DrawEllipse(IncomeBrush, new Pen(PointFillBrush, 2), incomePoints[i], 5.5, 5.5);
        dc.DrawEllipse(ExpenseBrush, new Pen(PointFillBrush, 2), expensePoints[i], 5.5, 5.5);

        double incomeValue = i < income.Count ? income[i] : 0;
        double expenseValue = i < expense.Count ? expense[i] : 0;

        var title = CreateText(labels[i], 12.5, TooltipForeground, FontWeights.SemiBold);
        var incomeText = CreateText($"Income   {Formatters.Rupiah((long)incomeValue)}", 12, TooltipForeground);
        var expenseText = CreateText($"Expense   {Formatters.Rupiah((long)expenseValue)}", 12, TooltipForeground);

        const double padding = 14;
        const double dotOffset = 16;
        const double lineGap = 6;

        double width = Math.Max(title.Width, Math.Max(incomeText.Width, expenseText.Width) + dotOffset) + padding * 2;
        double height = padding * 2 + title.Height + lineGap * 2 + incomeText.Height + expenseText.Height;

        double left = x + 16;
        if (left + width > ActualWidth - 4) left = x - 16 - width;
        left = Math.Max(4, left);

        double top = plot.Top + 6;
        var box = new Rect(left, top, width, height);

        dc.DrawRoundedRectangle(TooltipBackground, null, box, 10, 10);

        double cursorY = box.Top + padding;
        dc.DrawText(title, new Point(box.Left + padding, cursorY));

        cursorY += title.Height + lineGap;
        dc.DrawEllipse(IncomeBrush, null, new Point(box.Left + padding + 4, cursorY + incomeText.Height / 2), 4, 4);
        dc.DrawText(incomeText, new Point(box.Left + padding + dotOffset, cursorY));

        cursorY += incomeText.Height + lineGap;
        dc.DrawEllipse(ExpenseBrush, null, new Point(box.Left + padding + 4, cursorY + expenseText.Height / 2), 4, 4);
        dc.DrawText(expenseText, new Point(box.Left + padding + dotOffset, cursorY));
    }

    private static Point[] BuildPoints(IReadOnlyList<double> data, int count, Func<int, double> x, Func<double, double> y)
    {
        var points = new Point[count];
        for (int i = 0; i < count; i++)
            points[i] = new Point(x(i), y(i < data.Count ? data[i] : 0));

        return points;
    }

    private static StreamGeometry BuildGeometry(Point[] points, double baseline, bool asArea)
    {
        var geometry = new StreamGeometry();

        using (var context = geometry.Open())
        {
            if (asArea)
            {
                context.BeginFigure(new Point(points[0].X, baseline), true, true);
                context.LineTo(points[0], false, false);
            }
            else
            {
                context.BeginFigure(points[0], false, false);
            }

            for (int i = 0; i < points.Length - 1; i++)
            {
                var p0 = points[Math.Max(i - 1, 0)];
                var p1 = points[i];
                var p2 = points[i + 1];
                var p3 = points[Math.Min(i + 2, points.Length - 1)];

                double minY = Math.Min(p1.Y, p2.Y);
                double maxY = Math.Max(p1.Y, p2.Y);

                var c1 = new Point(p1.X + (p2.X - p0.X) / 6, Math.Clamp(p1.Y + (p2.Y - p0.Y) / 6, minY, maxY));
                var c2 = new Point(p2.X - (p3.X - p1.X) / 6, Math.Clamp(p2.Y - (p3.Y - p1.Y) / 6, minY, maxY));

                context.BezierTo(c1, c2, p2, true, true);
            }

            if (asArea)
                context.LineTo(new Point(points[^1].X, baseline), false, false);
        }

        geometry.Freeze();
        return geometry;
    }

    private static double MaxOf(IReadOnlyList<double> values)
    {
        double max = 0;
        for (int i = 0; i < values.Count; i++)
            if (values[i] > max) max = values[i];

        return max;
    }

    private static double NiceStep(double dataMax)
    {
        if (dataMax <= 0) return 250_000;

        double rough = dataMax / GridIntervals;
        double magnitude = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        double normalized = rough / magnitude;

        double nice = normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 2.5 ? 2.5 : normalized <= 5 ? 5 : 10;
        return nice * magnitude;
    }

    private FormattedText CreateText(string text, double size, Brush brush, FontWeight? weight = null) =>
        new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,
            new Typeface(TextElement.GetFontFamily(this), FontStyles.Normal, weight ?? FontWeights.Normal, FontStretches.Normal),
            size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);

    private void DrawCenteredText(DrawingContext dc, string text, Point center, double size, Brush brush)
    {
        var formatted = CreateText(text, size, brush);
        dc.DrawText(formatted, new Point(center.X - formatted.Width / 2, center.Y - formatted.Height / 2));
    }
}
