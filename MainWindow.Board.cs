using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Snake_Spiel.Game;

namespace Snake_Spiel;

public partial class MainWindow
{
    private readonly Dictionary<(SnakePalette, int, bool, bool), Brush> _scaleCache = new();
    private readonly Path _spine = new() { StrokeLineJoin = PenLineJoin.Round, StrokeStartLineCap = PenLineCap.Round,
        StrokeEndLineCap = PenLineCap.Round, IsHitTestVisible = false };
    private readonly Path _fruitTimer = new() { StrokeStartLineCap = PenLineCap.Round,
        StrokeEndLineCap = PenLineCap.Round, Stroke = Brushes.Gold };
    private readonly Path _sparkle = new() { Fill = Brushes.Ivory, Stretch = Stretch.Fill,
        Data = Geometry.Parse("M0,6 Q6,6 6,0 Q6,6 12,6 Q6,6 6,12 Q6,6 0,6Z") };
    private readonly ScaleTransform _pulse = new();
    private Fruit? _drawnFruit;
    private double _phase;
    private double _foodAgeMs = 300;
    private void PopFood() => _foodAgeMs = 0;
    private int _timerArc = -1;
    private readonly List<Bite> _bites = new();

    private void BuildGrid() => GridCanvas.Background = NeonArt.Board(_engine, CursedStage);

    private void BuildFood()
    {
        Canvas.SetZIndex(_spine, -1);
        SnakeCanvas.Children.Add(_spine);

        var transforms = new TransformGroup();
        transforms.Children.Add(_pulse);
        transforms.Children.Add(_foodPop);
        _food = new Path { RenderTransform = transforms, RenderTransformOrigin = new Point(.5,.5) };
        _foodGlow = new Ellipse { RenderTransform = transforms, RenderTransformOrigin = new Point(.5,.5) };
        FoodCanvas.Children.Add(_foodGlow);
        FoodCanvas.Children.Add(_food);
        FoodCanvas.Children.Add(_sparkle);
        FoodCanvas.Children.Add(_fruitTimer);
        ApplyFoodShape(true);
    }

    private void ApplyFoodShape(bool force = false)
    {
        Fruit fruit = CurrentFruit;
        if (!force && _drawnFruit == fruit) return;
        _drawnFruit = fruit;
        _food.Data = new RectangleGeometry(new Rect(0,0,CellSize,CellSize));
        _food.Fill = NeonArt.FruitBrushes[(int)fruit];
        _foodGlow.Height = _foodGlow.Width = CellSize * 2.85;
        _foodGlow.Fill = NeonArt.Halo(NeonArt.FruitColors[(int)fruit]);
        _sparkle.Width = CellSize * .28;
        _sparkle.Height = CellSize * .36;
        _timerArc = -1;
    }

    private void RenderFood()
    {
        FoodCanvas.Visibility = _engine.HasFood ? Visibility.Visible : Visibility.Hidden;
        if (!_engine.HasFood) return;
        ApplyFoodShape();
        bool animate = !_settings.ReducedMotion;
        double x = (_engine.Food.X + .5) * CellSize, y = (_engine.Food.Y + .5) * CellSize;
        _foodPop.ScaleX = _foodPop.ScaleY = animate ? .52 + .48 * EaseOutBack(Saturate(_foodAgeMs / 235)) : 1;
        _pulse.ScaleX = _pulse.ScaleY = animate ? 1 + .055 * Math.Cos(_phase * 5) : 1;
        Canvas.SetLeft(_food,x - CellSize / 2);
        Canvas.SetTop(_food,y - CellSize / 2);
        Canvas.SetLeft(_foodGlow,x - _foodGlow.Width / 2);
        Canvas.SetTop(_foodGlow,y - _foodGlow.Height / 2);
        _foodGlow.Visibility = _effectsEnabled ? Visibility.Visible : Visibility.Collapsed;
        _sparkle.Opacity = animate && _effectsEnabled ? .55 + .45 * Math.Cos(_phase * 6) : 0;
        Canvas.SetLeft(_sparkle, x + CellSize * (.26 + .1 * Math.Sin(_phase * 3)));
        Canvas.SetTop(_sparkle, y - CellSize * (.42 + .12 * Math.Cos(_phase * 3)));

        double remaining = _run.StarLeftMs > 0 ? (double)_run.StarLeftMs / ArcadeRun.WindowMs
            : _engine.FoodLifetimeTicks > 0 ? _engine.FoodFreshness : 0;
        _fruitTimer.Visibility = remaining > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (remaining <= 0) return;
        Canvas.SetLeft(_fruitTimer,x);
        Canvas.SetTop(_fruitTimer,y);
        int arc = (int)Math.Ceiling(remaining * 64);
        if (_timerArc == arc) return;
        _timerArc = arc;
        double radius = CellSize * .58;
        double radians = Math.Min(.999, arc / 64.0) * Math.Tau;
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(new Point(0,-radius), false, false);
            ctx.ArcTo(new Point(Math.Sin(radians)*radius,-Math.Cos(radians)*radius),
                new Size(radius,radius),0,radians>Math.PI,SweepDirection.Clockwise,true,true);
        }
        geometry.Freeze();
        _fruitTimer.Data = geometry;
        _fruitTimer.Stroke = remaining < .25 ? Brushes.Tomato : Brushes.Gold;
        _fruitTimer.StrokeThickness = Math.Max(1.5, 1.65 * Scale);
    }

    // Ein schmaler Rücken verbindet die Schuppen, auch wenn sie in einer Kurve
    // diagonal zueinander stehen. Ein Randwechsel darf keine Linie quer durchs Feld ziehen.
    private void DrawSpine(int count)
    {
        double size = CellSize - SegmentGap;
        _spine.StrokeThickness = size * .58;
        var line = new StreamGeometry();
        using (var ctx = line.Open())
        {
            Point prev = default;
            for (int i = 0; i < count; i++)
            {
                var off = _segmentOffsets[i];
                var p = new Point(off.X + size / 2, off.Y + size / 2);
                if (i == 0) ctx.BeginFigure(p,false,false);
                else
                {
                    var shift = new Vector(
                        Math.Abs(prev.X-p.X)>2*CellSize ? Math.Sign(prev.X-p.X)*CellSize*Columns : 0,
                        Math.Abs(prev.Y-p.Y)>2*CellSize ? Math.Sign(prev.Y-p.Y)*CellSize*Rows : 0);
                    Point end = i == count-1 ? prev + .6*(p+shift-prev) : p+shift;
                    ctx.LineTo(end,true,true);
                    if (shift.LengthSquared > 0)
                    {
                        ctx.BeginFigure(prev-shift,false,false);
                        ctx.LineTo(end-shift,true,true);
                    }
                }
                prev = p;
            }
        }
        line.Freeze();
        _spine.Data = line;
    }

    private sealed class Bite(Fruit fruit, GridPoint cell, double delay, TextBlock label)
    {
        internal readonly Fruit Fruit = fruit;
        internal readonly GridPoint Cell = cell;
        internal readonly double Delay = delay;
        internal readonly TextBlock Label = label;
        internal readonly Rectangle Morsel = new() { Fill = NeonArt.FruitBrushes[(int)fruit] };
        internal readonly Ellipse Wave = new() { Fill = NeonArt.Halo(NeonArt.FruitColors[(int)fruit]) };
        internal readonly Ellipse Ring = new() { Stroke = new SolidColorBrush(NeonArt.FruitColors[(int)fruit]) };
        internal readonly Path Swirl = new()
        {
            Data = Geometry.Parse("M0,45 Q2,11 43,0 Q13,17 0,45Z M55,0 Q92,2 100,43 Q87,14 55,0Z " +
                "M100,55 Q94,92 57,100 Q87,82 100,55Z M45,100 Q6,96 0,57 Q18,89 45,100Z"),
            Fill = new SolidColorBrush(Lerp(NeonArt.FruitColors[(int)fruit], Colors.White, .42)),
            Stretch = Stretch.Fill, RenderTransformOrigin = new Point(.5,.5), RenderTransform = new RotateTransform()
        };
        internal readonly Ellipse Core = new() { Fill = new SolidColorBrush(NeonArt.FruitColors[(int)fruit]), Stroke = Brushes.Ivory };
        internal double Age;
        internal bool Swallowed;
    }

    private void StartBite(Fruit fruit, int interval)
    {
        if (_settings.ReducedMotion) return;
        string extra = fruit == Fruit.Star && _run.Timed ? "   +3 s" :
            _run.Chain >= 2 ? $"   ×{_run.Multiplier}" : "";
        var label = new TextBlock
        {
            Text = $"+{_run.LastGain}{extra}", FontFamily = new FontFamily("Segoe UI"),
            FontWeight = FontWeights.Bold, Foreground = fruit == Fruit.Star ? Brushes.Gold : Brushes.Azure,
            Visibility = Visibility.Collapsed
        };
        // Nah aufeinander folgende Treffer dürfen das Ziel nicht mit Zahlen verdecken.
        foreach (var active in _bites)
        {
            int dx = Math.Abs(active.Cell.X - _engine.Head.X);
            int dy = Math.Abs(active.Cell.Y - _engine.Head.Y);
            if (dx <= 3 && dy <= 3) active.Label.Opacity = 0;
        }
        var bite = new Bite(fruit, _engine.Head, interval * .72, label);
        _bites.Add(bite);
        ParticleCanvas.Children.Add(bite.Morsel);
        ParticleCanvas.Children.Add(bite.Ring);
        ParticleCanvas.Children.Add(bite.Swirl);
        ParticleCanvas.Children.Add(bite.Wave);
        ParticleCanvas.Children.Add(bite.Core);
        ParticleCanvas.Children.Add(bite.Label);
    }

    private static void Place(FrameworkElement element, double x, double y, double size)
    {
        element.Width = element.Height = size;
        Canvas.SetLeft(element, x - size / 2);
        Canvas.SetTop(element, y - size / 2);
    }

    private void UpdateBites(double ms)
    {
        _phase += ms / 1000;
        _foodAgeMs += ms;
        double bump = 0;
        for (int i = _bites.Count-1; i >= 0; i--)
        {
            var b = _bites[i];
            b.Age += ms;
            double x = (b.Cell.X + .5) * CellSize;
            double y = (b.Cell.Y + .5) * CellSize;
            double t = b.Age / b.Delay;
            double orbit = Saturate(b.Age / (b.Delay + 225));
            if (orbit < 1)
            {
                ((RotateTransform)b.Swirl.RenderTransform).Angle = orbit * 156;
                b.Swirl.Opacity = Math.Sin(orbit * Math.PI);
                Place(b.Swirl, x, y, (1.84 - orbit * 1.48) * CellSize);
            }
            else b.Swirl.Visibility = Visibility.Collapsed;

            if (t < 1)
            {
                Place(b.Morsel, x, y - .12 * CellSize * Math.Sin(Math.PI*t), CellSize * (1 - .94*t*t));
                continue;
            }

            if (!b.Swallowed)
            {
                b.Swallowed = true;
                b.Morsel.Visibility = Visibility.Collapsed;
                b.Label.Visibility = Visibility.Visible;
                Color color = NeonArt.FruitColors[(int)b.Fruit];
                bool star = b.Fruit == Fruit.Star;
                Shake(star ? 3 : EatShakePixels, EatShakeMs);
                SpawnParticles(x,y,star ? 22 : EatParticleCount,65,star ? 275 : 170,405,1.8,4.7,
                    [color, Lerp(color, Colors.White, .38), Colors.LemonChiffon, color], ParticleGravity * .27);
            }

            double after = b.Age - b.Delay;
            bump = Math.Max(bump, Math.Pow(1 - Saturate(after / 170), 2));
            double expansion = EaseOut(Saturate(after / 335));
            b.Ring.StrokeThickness = Math.Max(.5, (.081 - .06 * expansion) * CellSize);
            b.Ring.Opacity = .9 * (1 - expansion);
            Place(b.Ring, x, y, (.65 + (b.Fruit == Fruit.Star ? 2.0 : 1.35) * expansion) * CellSize);
            double rise = Saturate(after / 730);
            b.Label.FontSize = Math.Max(12, 16 * Scale);
            b.Label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double width = b.Label.DesiredSize.Width;
            if (b.Label.Opacity > 0) b.Label.Opacity = 1 - rise * rise;
            Canvas.SetLeft(b.Label, Math.Clamp(x - width / 2, 4, Columns * CellSize - width - 4));
            Canvas.SetTop(b.Label, y + CellSize * (b.Cell.Y < 3 ? 1 : -1) * (.8 + EaseOut(rise) * 1.23) - b.Label.DesiredSize.Height / 2);
            if (rise >= 1 && (b.Age - b.Delay) >= 930) RemoveBite(i);
        }
        _headBump.ScaleX = 1 + .13 * bump;
        _headBump.ScaleY = 1 + .17 * bump;
    }

    private void DrawBellyWave(int count)
    {
        foreach (var b in _bites)
        {
            double progress = Saturate((b.Age - b.Delay) / Math.Min(880.0, count * 68.0));
            if (!b.Swallowed || progress >= 1 || _state != ViewState.Running)
            {
                b.Wave.Opacity = b.Core.Opacity = 0;
                continue;
            }
            double distance = progress * (count - 1);
            int i = Math.Min(count - 2, (int)distance);
            var from = _segmentOffsets[i];
            var to = _segmentOffsets[i + 1];
            double c = (CellSize - SegmentGap) / 2;
            double x = Interpolate(from.X+c, to.X+c, distance-i, CellSize*Columns);
            double y = Interpolate(from.Y+c, to.Y+c, distance-i, CellSize*Rows);
            b.Wave.Opacity = _effectsEnabled ? .78 * (1 - progress * progress) : 0;
            b.Core.Opacity = 1 - progress * progress;
            Place(b.Wave, x, y, 2.0 * CellSize);
            Place(b.Core, x, y, CellSize * (.44 - .22 * progress));
        }

        static double Interpolate(double a, double b, double t, double span) =>
            (a + Math.IEEERemainder(b - a, span) * t + span) % span;
    }

    private void RemoveBite(int i)
    {
        var b = _bites[i];
        ParticleCanvas.Children.Remove(b.Morsel);
        ParticleCanvas.Children.Remove(b.Ring);
        ParticleCanvas.Children.Remove(b.Swirl);
        ParticleCanvas.Children.Remove(b.Wave);
        ParticleCanvas.Children.Remove(b.Core);
        ParticleCanvas.Children.Remove(b.Label);
        _bites.RemoveAt(i);
    }

    private void ResetBites()
    {
        while (_bites.Count > 0) RemoveBite(_bites.Count - 1);
        _headBump.ScaleX = _headBump.ScaleY = 1;
        _foodAgeMs = 300;
    }
}
