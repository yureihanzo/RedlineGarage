using Microsoft.Win32;
using RedlineGarage.Core.Models;
using RedlineGarage.Data;
using RedlineGarage.ViewModels;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.IO.Path;

namespace RedlineGarage.Views;

public partial class DiagramView : UserControl, IRefreshable
{
    private readonly DiagramViewModel _vm = new();
    private bool _pinMode;
    private bool _suppressPinEvents;      // guard while redrawing pins in code
    private bool _suppressBikeEvents;    // guard while the view re-points the picker

    // aspect ratio (width / height) of the current background:
    // the photo's PixelWidth/PixelHeight, or 800/600 for the silhouette
    private double _imageAspect = 800.0 / 600.0;

    private const double SilhouetteWidth = 800.0;
    private const double SilhouetteHeight = 600.0;

    public DiagramView()
    {
        InitializeComponent();
        DataContext = _vm;
        // resize-safe: pins recompute their pixel spots from the fresh image rect
        DiagramSurface.SizeChanged += (s, e) => RedrawDiagram();
    }

    public void Refresh()
    {
        _vm.Reload();
        // re-point the combo at the re-picked fresh instance; suppressed so
        // the re-point doesn't re-fire SelectBike (no churn loop)
        _suppressBikeEvents = true;
        BikePicker.SelectedItem = _vm.SelectedBike;
        _suppressBikeEvents = false;
        RedrawDiagram();
    }

    private void BikePicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressBikeEvents) return;
        if (BikePicker.SelectedItem is Motorcycle bike)
        {
            _vm.SelectBike(bike);
            RedrawDiagram();
        }
    }

    // ---- the image rect: THE anchor for all pin math ----

    // The background fills the surface with Stretch.Uniform, so the picture
    // letterboxes inside it. This returns the rectangle the picture actually
    // occupies. Pins are percent-of-THIS-rect, which is why they stick
    // to the bike through any window size.
    private Rect ComputeImageRect()
    {
        double sw = DiagramSurface.ActualWidth;
        double sh = DiagramSurface.ActualHeight;
        if (sw <= 0 || sh <= 0) { sw = 800; sh = 600; }

        double aspect = _imageAspect > 0 ? _imageAspect : 1.0;

        double dw = Math.Min(sw, sh * aspect);     // drawn width
        double dh = dw / aspect;                    // drawn height
        double ox = (sw - dw) / 2.0;                // centered offsets
        double oy = (sh - dh) / 2.0;
        return new Rect(ox, oy, dw, dh);
    }

    // ---- diagram surface: image + pins ----

    private void RedrawDiagram()
    {
        if (_vm.SelectedBike == null) return;

        DiagramSurface.Children.Clear();

        // 1. build the background and learn its aspect ratio FIRST
        FrameworkElement background;
        var path = _vm.SelectedBike.PhotoPath;
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;   // release the file lock
            bmp.UriSource = new Uri(path);
            bmp.EndInit();
            _imageAspect = bmp.PixelWidth / (double)bmp.PixelHeight;

            var img = new Image { Source = bmp, Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
            background = img;
        }
        else
        {
            _imageAspect = SilhouetteWidth / SilhouetteHeight;
            background = DrawSilhouette();
        }

        // 2. NOW the image rect is trustworthy — size + place the background on the Canvas
        Rect r = ComputeImageRect();
        background.Width = r.Width;
        background.Height = r.Height;
        Canvas.SetLeft(background, r.X);
        Canvas.SetTop(background, r.Y);
        Panel.SetZIndex(background, 0);
        DiagramSurface.Children.Add(background);

        // 3. draw each pin — Canvas.SetLeft/Top finally mean something
        _suppressPinEvents = true;
        foreach (var pin in _vm.Pins)
            DrawPin(pin);
        _suppressPinEvents = false;
    }

    // The bundled fallback bike — fixed 800×600 coordinate space inside a
    // Viewbox (Stretch.Uniform), so it sizes exactly like a photo would.
    // Replace with a nicer Path later, or just BROWSE PHOTO past this.
    private FrameworkElement DrawSilhouette()
    {
        var canvas = new Canvas { Width = SilhouetteWidth, Height = SilhouetteHeight };

        // wheels
        canvas.Children.Add(MakeCircle(90, 380, 130, 26));    // rear wheel
        canvas.Children.Add(MakeCircle(560, 380, 100, 26));   // front wheel
        // frame/engine block suggestion
        var body = new Polygon
        {
            Stroke = new SolidColorBrush(Color.FromRgb(0x8A, 0x8A, 0x99)),
            StrokeThickness = 3,
            Points = new PointCollection
            {
                new(120, 370), new(230, 250), new(360, 235),
                new(430, 300), new(520, 320), new(560, 355),
                new(470, 380), new(180, 395)
            }
        };
        canvas.Children.Add(body);
        // seat + tank hint
        var seatPoly = new Polygon
        {
            Stroke = new SolidColorBrush(Color.FromRgb(0x8A, 0x8A, 0x99)),
            StrokeThickness = 3,
            Points = new PointCollection
            {
                new(250, 246), new(240, 218), new(350, 210), new(365, 242)
            }
        };
        canvas.Children.Add(seatPoly);
        // fork hint
        var fork = new Line
        {
            X1 = 470,
            Y1 = 290,
            X2 = 545,
            Y2 = 355,
            Stroke = new SolidColorBrush(Color.FromRgb(0x8A, 0x8A, 0x99)),
            StrokeThickness = 4
        };
        canvas.Children.Add(fork);

        var box = new Viewbox { Stretch = Stretch.Uniform, Child = canvas };
        return box;
    }

    private Ellipse MakeCircle(double cx, double cy, double radius, double strokeThickness)
    {
        var c = new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Stroke = new SolidColorBrush(Color.FromRgb(0x8A, 0x8A, 0x99)),
            StrokeThickness = strokeThickness
        };
        Canvas.SetLeft(c, cx - radius);
        Canvas.SetTop(c, cy - radius);
        return c;
    }

    private void DrawPin(CalloutPin pin)
    {
        Rect r = ComputeImageRect();

        double px = r.X + pin.X / 100.0 * r.Width;
        double py = r.Y + pin.Y / 100.0 * r.Height;

        // the dot — red core, white ring so it pops on any background
        var dot = new Ellipse
        {
            Width = 16,
            Height = 16,
            Fill = TryFindResource("CorseRed") as Brush,
            Stroke = TryFindResource("CheckeredWhite") as Brush,
            StrokeThickness = 2
        };
        Canvas.SetLeft(dot, px - 8);
        Canvas.SetTop(dot, py - 8);
        Panel.SetZIndex(dot, 10);
        dot.Tag = pin;
        dot.MouseLeftButtonDown += PinDot_MouseLeftButtonDown;
        DiagramSurface.Children.Add(dot);

        // the label + leader line, offset per Direction (offsets in pixels of the DRAWN rect,
        // scaled small rects shrink a little — acceptable)
        double lx = px + 16, ly = py - 10;        // Right (default)
        if (pin.Callout.Direction == "Left") { lx = px - 216; }
        if (pin.Callout.Direction == "Top") { lx = px - 100; ly = py - 46; }
        if (pin.Callout.Direction == "Bottom") { lx = px - 100; ly = py + 22; }

        var leader = new Line
        {
            X1 = px,
            Y1 = py,
            X2 = lx + (pin.Callout.Direction == "Left" ? 200 : 0),
            Y2 = ly + 14,
            Stroke = TryFindResource("EdgeLine") as Brush,
            StrokeThickness = 1.5
        };
        Panel.SetZIndex(leader, 9);
        DiagramSurface.Children.Add(leader);

        var labelText = new TextBlock
        {
            Text = pin.Label,
            FontSize = 12,
            FontWeight = FontWeights.Bold,
            Foreground = TryFindResource("CheckeredWhite") as Brush,
            MaxWidth = 188,
            TextWrapping = TextWrapping.Wrap
        };
        var label = new Border
        {
            Child = labelText,
            Background = new SolidColorBrush(Color.FromArgb(0xC8, 0x0B, 0x0B, 0x10)),  // 78% TrackBlack
            BorderBrush = TryFindResource("EdgeLine") as Brush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(6, 2, 6, 2)
        };
        Canvas.SetLeft(label, lx);
        Canvas.SetTop(label, ly);
        Panel.SetZIndex(label, 11);
        labelText.MouseLeftButtonDown += PinDot_MouseLeftButtonDown;
        DiagramSurface.Children.Add(label);

        if (pin.IsSelected)
        {
            var halo = new Ellipse
            {
                Width = 18,
                Height = 18,
                Stroke = TryFindResource("StatusGreen") as Brush,
                StrokeThickness = 2,
                Fill = Brushes.Transparent
            };
            Canvas.SetLeft(halo, px - 9);
            Canvas.SetTop(halo, py - 9);
            Panel.SetZIndex(halo, 8);
            DiagramSurface.Children.Add(halo);
        }
    }

    // ---- pin interaction ----

    // clicking a pin dot/label selects it (and kills PIN MODE so you don't double-drop)
    private void PinDot_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;   // stop the surface handler from also firing (no accidental new pin)
        if (sender is FrameworkElement el && el.Tag is CalloutPin pin)
        {
            _pinMode = false;
            PinModeToggle.Content = "PIN MODE: OFF";
            _vm.SelectedPin = pin;
            SyncListSelection(pin);
            RedrawDiagram();
        }
    }

    private void DiagramSurface_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!_pinMode || _vm.SelectedBike == null) return;

        Rect r = ComputeImageRect();
        var pos = e.GetPosition(DiagramSurface);

        // click position → position inside the image rect, clamped to the image
        double relX = Math.Clamp(pos.X - r.X, 0, r.Width);
        double relY = Math.Clamp(pos.Y - r.Y, 0, r.Height);

        double xPercent = relX / r.Width * 100.0;
        double yPercent = relY / r.Height * 100.0;

        System.Diagnostics.Debug.WriteLine(
            $"PIN CLICK: surface {DiagramSurface.ActualWidth:F0}x{DiagramSurface.ActualHeight:F0} " +
            $"aspect {_imageAspect:F2} imageRect X={r.X:F0} Y={r.Y:F0} W={r.Width:F0} H={r.Height:F0} " +
            $"click ({pos.X:F0},{pos.Y:F0}) -> {xPercent:F1}% / {yPercent:F1}%");

        _vm.AddPin(xPercent, yPercent);

        // one-shot: drop the pin, then PIN MODE switches itself off
        _pinMode = false;
        PinModeToggle.Content = "PIN MODE: OFF";
        RedrawDiagram();
    }

    private void DiagramSurface_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        // right-click near a pin = delete it (reversible: just re-pin)
        Rect r = ComputeImageRect();
        var pos = e.GetPosition(DiagramSurface);
        CalloutPin? closest = null;
        double bestDist = 20.0;   // pixels of tolerance
        foreach (var pin in _vm.Pins)
        {
            double px = r.X + pin.X / 100.0 * r.Width;
            double py = r.Y + pin.Y / 100.0 * r.Height;
            double dx = px - pos.X;
            double dy = py - pos.Y;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist < bestDist) { bestDist = dist; closest = pin; }
        }
        if (closest != null)
        {
            e.Handled = true;
            _vm.SelectedPin = closest;
            _vm.DeletePinCommand.Execute(null);
            RedrawDiagram();
        }
    }

    private void PinModeToggle_Click(object sender, RoutedEventArgs e)
    {
        _pinMode = !_pinMode;
        PinModeToggle.Content = _pinMode ? "PIN MODE: ARMED — click the bike" : "PIN MODE: OFF";
        PinModeToggle.Background = _pinMode
            ? TryFindResource("CorseRed") as Brush
            : TryFindResource("CarbonPanel") as Brush;
        if (_pinMode && _vm.SelectedSpec == null)
            _vm.StatusMessage = "Pick a spec first — a pin needs something to point at.";
    }

    private void DirectionButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Tag is string dir)
            _vm.SetDirection(dir);
        RedrawDiagram();
    }

    private void PinsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressPinEvents) return;
        if (PinsList.SelectedItem is CalloutPin pin)
        {
            foreach (var p in _vm.Pins) p.IsSelected = false;
            pin.IsSelected = true;
            _vm.SelectedPin = pin;
            RedrawDiagram();
        }
    }

    private void SyncListSelection(CalloutPin pin)
    {
        _suppressPinEvents = true;
        PinsList.SelectedItem = pin;
        _suppressPinEvents = false;
    }

    // ---- photo picker ----

    private void BrowsePhoto_Click(object sender, RoutedEventArgs e)
    {
        if (_vm.SelectedBike == null)
        {
            MessageBox.Show("Pick a bike first.", "No bike selected",
                            MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dlg = new OpenFileDialog
        {
            Title = "Choose a photo of the bike",
            Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp"
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            // copy into an app-data folder so the original can move/be deleted safely
            string appDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "RedlineGarage", "Photos");
            Directory.CreateDirectory(appDir);

            string dest = Path.Combine(appDir,
                $"bike{_vm.SelectedBike.Id}{Path.GetExtension(dlg.FileName)}");
            File.Copy(dlg.FileName, dest, true);

            using (var db = new GarageDbContext())
            {
                var bike = db.Motorcycles.Find(_vm.SelectedBike.Id);
                if (bike != null)
                {
                    bike.PhotoPath = dest;
                    db.SaveChanges();
                }
            }

            // refresh the in-memory bike the diagram is using, then redraw
            using (var db = new GarageDbContext())
            {
                var fresh = db.Motorcycles.Find(_vm.SelectedBike.Id);
                if (fresh != null)
                {
                    _vm.SelectedBike = fresh;
                }
            }
            RedrawDiagram();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Couldn't save the photo: {ex.Message}", "Photo error",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}