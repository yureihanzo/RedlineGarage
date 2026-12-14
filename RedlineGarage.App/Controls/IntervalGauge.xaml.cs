using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RedlineGarage.Controls;

// The 748-style interval dial. Fraction = 0..1 (used/interval); anything >= 1 is
// into the redline band. Drawn as arcs on a Canvas — green phosphor zone,
// amber sweep from 80%, solid redline band at the end.
public partial class IntervalGauge : UserControl
{
    // ---- dependency properties ----
    public static readonly DependencyProperty FractionProperty =
        DependencyProperty.Register(nameof(Fraction), typeof(double), typeof(IntervalGauge),
            new PropertyMetadata(0.0, OnVisualPropertyChanged));
    public double Fraction
    {
        get => (double)GetValue(FractionProperty);
        set => SetValue(FractionProperty, value);
    }

    public static readonly DependencyProperty IsOverdueProperty =
        DependencyProperty.Register(nameof(IsOverdue), typeof(bool), typeof(IntervalGauge),
            new PropertyMetadata(false, OnVisualPropertyChanged));
    public bool IsOverdue
    {
        get => (bool)GetValue(IsOverdueProperty);
        set => SetValue(IsOverdueProperty, value);
    }

    public static readonly DependencyProperty CaptionProperty =
        DependencyProperty.Register(nameof(Caption), typeof(string), typeof(IntervalGauge),
            new PropertyMetadata("", OnVisualPropertyChanged));
    public string Caption
    {
        get => (string)GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    public static readonly DependencyProperty SubValueProperty =
        DependencyProperty.Register(nameof(SubValue), typeof(string), typeof(IntervalGauge),
            new PropertyMetadata("", OnVisualPropertyChanged));
    public string SubValue
    {
        get => (string)GetValue(SubValueProperty);
        set => SetValue(SubValueProperty, value);
    }

    // palette (matching the house theme values — kept literal so the control
    // is self-contained; the 748's green phosphor sits close to BorgGreen)
    private static readonly Brush ZoneGreen = new SolidColorBrush(Color.FromRgb(0x5C, 0xCC, 0x4E));   // BorgGreen
    private static readonly Brush ZoneAmber = new SolidColorBrush(Color.FromRgb(0xFF, 0xB4, 0x00));
    private static readonly Brush ZoneRed = new SolidColorBrush(Color.FromRgb(0xE1, 0x06, 0x00));     // CorseRed
    private static readonly Brush NeedleOff = new SolidColorBrush(Color.FromRgb(0xED, 0xED, 0xF2)); // CheckeredWhite #EDEDF2
    private static readonly Brush TrackGrey = new SolidColorBrush(Color.FromRgb(0x2A, 0x2A, 0x33));

    // gauge geometry: sweeps from 135° (lower-left) to 405° (lower-right), like a real tach
    private const double StartAngle = 135.0;
    private const double SweepAngle = 270.0;
    private const double AmberStartFraction = 0.80;   // the due-soon threshold, visualized
    private const double RedlineWidthFraction = 0.12; // the solid band at scale-end

    public IntervalGauge()
    {
        InitializeComponent();
        SizeChanged += (s, e) => Redraw();
        Loaded += (s, e) => Redraw();
    }

    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is IntervalGauge g) g.Redraw();
    }

    private void Redraw()
    {
        if (DialCanvas == null) return;
        DialCanvas.Children.Clear();

        double w = 120.0, h = 120.0;
        double cx = w / 2.0, cy = h / 2.0;
        double radius = Math.Min(w, h) / 2.0 - 6;

        double redlineStart = 1.0 - RedlineWidthFraction;

        // full-circle track ring first, muted grey so unused scale reads as "empty"
        DrawArc(DialCanvas, cx, cy, radius, StartAngle, SweepAngle, TrackGrey, 5);

        // green zone: from start up to amber
        DrawArc(DialCanvas, cx, cy, radius, StartAngle, SweepAngle * AmberStartFraction,
            IsOverdue ? TrackGrey : ZoneGreen, 5);
        // amber sweep: 80% to redline
        DrawArc(DialCanvas, cx, cy, radius,
            StartAngle + SweepAngle * AmberStartFraction,
            SweepAngle * (redlineStart - AmberStartFraction),
            ZoneAmber, 5);
        // redline band: last 12%
        DrawArc(DialCanvas, cx, cy, radius,
            StartAngle + SweepAngle * redlineStart,
            SweepAngle * RedlineWidthFraction,
            ZoneRed, 7);

        // needle: fraction clamped 0..1 — past-interval rides inside the redline band.
        // Scale-aware: the dial shrinks to 76px in the fleet rows, so every needle
        // dimension derives from the radius, never from fixed pixels.
        double frac = Math.Clamp(Fraction, 0.0, 1.0);
        double needleAngle = StartAngle + SweepAngle * frac;
        double rad = needleAngle * Math.PI / 180.0;
        double nx = Math.Cos(rad), ny = Math.Sin(rad);
        double len = radius - 8;

        double scale = radius / 54.0;                    // 54 ≈ radius at the native 120px dial
        double stroke = 3.5 * scale;
        double tail = 7 * scale;

        // counterweight: SHORT and thicker than the needle — reads as a weight,
        // never as a second needle
        var counter = new Line
        {
            X1 = cx - tail * nx,
            Y1 = cy - tail * ny,
            X2 = cx,
            Y2 = cy,
            Stroke = IsOverdue ? ZoneRed : NeedleOff,
            StrokeThickness = stroke * 1.3,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };
        Panel.SetZIndex(counter, 5);
        DialCanvas.Children.Add(counter);

        // the needle itself
        var needle = new Line
        {
            X1 = cx,
            Y1 = cy,
            X2 = cx + len * nx,
            Y2 = cy + len * ny,
            Stroke = IsOverdue ? ZoneRed : NeedleOff,
            StrokeThickness = stroke,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };
        Panel.SetZIndex(needle, 5);
        DialCanvas.Children.Add(needle);

        // hub — sized with the dial, covers the pivot joint
        double hubSize = 9 * scale;
        var hub = new Ellipse
        {
            Width = hubSize,
            Height = hubSize,
            Fill = NeedleOff,
            Stroke = new SolidColorBrush(Color.FromRgb(0x0D, 0x0D, 0x14)),
            StrokeThickness = 1
        };
        Canvas.SetLeft(hub, cx - hubSize / 2);
        Canvas.SetTop(hub, cy - hubSize / 2);
        DialCanvas.Children.Add(hub);
    }

    // arc helper: polyline approximation, plenty smooth at this size
    private static void DrawArc(Canvas surface, double cx, double cy, double radius,
        double startDeg, double sweepDeg, Brush brush, double thickness)
    {
        const int steps = 36;
        var pts = new List<Point>();
        for (int i = 0; i <= steps; i++)
        {
            double a = (startDeg + sweepDeg * i / steps) * Math.PI / 180.0;
            pts.Add(new Point(cx + radius * Math.Cos(a), cy + radius * Math.Sin(a)));
        }
        var arc = new Polyline
        {
            Points = new PointCollection(pts),
            Stroke = brush,
            StrokeThickness = thickness,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };
        surface.Children.Add(arc);
    }
}