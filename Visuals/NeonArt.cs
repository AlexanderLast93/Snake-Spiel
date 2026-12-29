using System.Windows;
using System.Windows.Media;
using Snake_Spiel.Game;

namespace Snake_Spiel;

/// <summary>Kleine, wiederverwendbare Vektorzeichnungen. Koordinaten der Sprites liegen
/// zwischen 0 und 100. Einmal eingefroren werden sie auch für Vorschau und Spiegelbild benutzt.</summary>
internal static partial class NeonArt
{
    internal static Color Ink(string value) => (Color)ColorConverter.ConvertFromString("#" + value)!;
    internal static SolidColorBrush Paint(string hex) => new(Ink(hex));
    private static Point P(double x, double y) => new(x, y);
    private static Pen Line(string color, double width) =>
        new(Paint(color), width) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

    private static LinearGradientBrush Fade(params string[] colors)
    {
        var b = new LinearGradientBrush { StartPoint = P(0, 0), EndPoint = P(0, 1) };
        for (int i = 0; i < colors.Length; i++)
            b.GradientStops.Add(new GradientStop(Ink(colors[i]), i / (double)(colors.Length - 1)));
        return b;
    }

    private static RadialGradientBrush Light(params string[] colors)
    {
        var b = new RadialGradientBrush();
        for (int i = 0; i < colors.Length; i++)
            b.GradientStops.Add(new GradientStop(Ink(colors[i]), i / (double)(colors.Length - 1)));
        return b;
    }

    internal static Brush Halo(Color c)
    {
        var brush = new RadialGradientBrush();
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(188, c.R, c.G, c.B), 0));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(60, c.R, c.G, c.B), .43));
        brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, c.R, c.G, c.B), 1));
        brush.Freeze();
        return brush;
    }

    private static DrawingBrush Picture(double width, double height, Action<DrawingContext> draw)
    {
        var artwork = new DrawingGroup();
        using (var d = artwork.Open())
        {
            d.PushClip(new RectangleGeometry(new Rect(0, 0, width, height)));
            d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, width, height));
            draw(d);
            d.Pop();
        }
        var brush = new DrawingBrush(artwork) { Stretch = Stretch.Fill };
        brush.Freeze();
        return brush;
    }

    private static void Shape(DrawingContext d, string outline, Brush? fill, Pen? pen = null) =>
        d.DrawGeometry(fill, pen, Geometry.Parse(outline));

    private static void Glint(DrawingContext d, double x, double y, double r, Brush color)
    {
        d.PushTransform(new TranslateTransform(x, y));
        d.PushTransform(new ScaleTransform(r / 10, r / 10));
        Shape(d, "M0,-10 Q1,-1 8,0 Q1,1 0,10 Q-1,1 -8,0 Q-1,-1 0,-10Z", color);
        d.Pop();
        d.Pop();
    }

    internal static readonly Color[] FruitColors = { Ink("FF4769"), Ink("FF728D"), Ink("BE7BFF"),
        Ink("FF9F2D"), Ink("FFD446"), Ink("EF3C55") };
    internal static readonly DrawingBrush[] FruitBrushes =
        Enum.GetValues<Fruit>().Select(f => Picture(100, 100, d => DrawFood(d, f))).ToArray();

    private static void DrawFood(DrawingContext d, Fruit fruit)
    {
        var white = Paint("FFFBE6");
        var leaf = Fade("CBFF75", "00C780", "007762");
        if (fruit == Fruit.Apple || fruit == Fruit.Orange)
        {
            Shape(d, "M50,34 Q52,18 42,11", null, Line("48223E", 9));
            Shape(d, "M50,34 Q52,18 42,11", null, Line("FFCD77", 4));
            Shape(d, "M51,26 Q51,5 82,6 Q75,29 51,26Z", leaf, Line("ACFF8A", 2));
            if (fruit == Fruit.Apple)
            {
                Shape(d, "M50,31 C5,7 -1,60 26,87 Q35,96 49,89 Q65,96 76,84 C99,52 90,11 50,31Z",
                    Fade("FF9BA0", "FF334E", "DF0B45", "770E54"), Line("FFADC2", 3));
                Shape(d, "M20,60 C38,87 76,74 85,43 Q81,84 57,84 Q47,80 40,85 Q25,82 20,60Z", Paint("89FF2951"));
                Shape(d, "M20,52 Q22,34 34,35 Q40,36 36,40 Q28,43 26,52Z", white);
                d.DrawEllipse(white, null, P(27,59), 2.4, 3.3);
            }
            else
            {
                d.DrawEllipse(Fade("FFF27C", "FFA326", "EC5417", "AB2944"), Line("FFF598", 3), P(50,58), 38,35);
                Shape(d, "M21,52 Q26,35 40,34", null, Line("FFFFCE", 6));
                for (int i = 0; i < 6; i++)
                    d.DrawEllipse(Paint("FFCE4F"), null, P(49 + (i % 3)*9, 64 + (i/3)*8 - i%3*3), 1.8, 2.2);
            }
        }
        if (fruit == Fruit.Melon)
        {
            d.PushTransform(new RotateTransform(-18,50,53));
            Shape(d,"M4,36 L96,36 C95,104 5,104 4,36Z",Fade("7AF651","049E69"),Line("AEFF92",3));
            Shape(d,"M9,36 H91 C91,91 10,91 9,36Z",Paint("FFFEBB"));
            Shape(d,"M13,36 H87 C86,82 14,82 13,36Z",Fade("FF9E98","FF2856","D72551"));
            Shape(d,"M5,36 L48,14 L95,36Z",Fade("FF516D","FFB8A0"),Line("FFE2C2",2));
            foreach (var p in new[] { P(28,45),P(42,56),P(54,44),P(66,53),P(76,43) })
                d.DrawEllipse(Paint("491637"),null,p,2.4,4);
            d.DrawLine(Line("FFF5DD",3),P(17,36),P(60,36));
            d.Pop();
        }
        if (fruit == Fruit.Grapes)
        {
            Shape(d,"M48,33 Q60,16 74,10",null,Line("CEFF91",5));
            Shape(d,"M53,28 Q45,4 17,10 Q27,37 53,28Z",leaf,Line("83FFAB",2));
            foreach (var p in new[] { P(48,80),P(32,61),P(65,61),P(21,40),P(77,38),P(49,54),P(49,31) })
            {
                d.DrawEllipse(Fade("F3BFFF","A14CF6","512CAB"), Line("E2B1FF",2.4),p,15,15);
                d.DrawEllipse(white,null,P(p.X-5,p.Y-6),3.7,3.2);
            }
        }
        if (fruit == Fruit.Star)
        {
            Shape(d,"M50,3 64,31 96,37 73,59 78,92 50,76 21,92 27,59 4,37 36,31Z",
                Fade("FFFDE1","FFE665","FFAA00","F5691B"), Line("FFF7C6",4));
            Shape(d,"M50,5 50,50 36,31Z M7,38 50,50 26,59Z M22,90 50,50 50,75Z M50,50 73,59 77,90Z M50,50 64,31 94,38Z",
                Paint("A6FFFDC6"));
            Glint(d,50,47,19,Brushes.White);
        }
        if (fruit == Fruit.Grave)
        {
            Shape(d,"M17,86 V41 C17,-3 83,-3 83,41 V86Z", Fade("A19AAA","565069","292230"), Line("FF5363",3));
            d.DrawRoundedRectangle(Paint("59384D"),Line("FF6678",2),new Rect(11,82,78,11),3,3);
            Shape(d,"M50,28 V67 M36,42 H64",null,Line("3A0E2E",11));
            Shape(d,"M50,28 V67 M36,42 H64",null,Line("FF5A6F",5));
        }
    }

    internal static DrawingBrush ScaleBrush(Color shell, Color glow, bool head, bool alternate, bool dark)
    {
        var c = shell.ToString().Substring(3);
        var g = glow.ToString().Substring(3);
        var line = dark ? "85320A1A" : "7A042332";
        return Picture(100, 100, d =>
        {
            d.DrawRectangle(new SolidColorBrush(shell), null, new Rect(0,0,100,100));
            d.DrawRectangle(Fade("82021427","0D082034","0001202E","30041B38","A1021024"),null,new Rect(0,0,100,100));
            if (head)
            {
                Shape(d,"M4,0 H100 V38 Q70,32 47,23 Q21,10 4,32Z M4,100 H100 V62 Q70,68 47,77 Q21,90 4,68Z",Paint("94"+g));
                Shape(d,"M6,50 Q18,33 38,50 Q19,67 6,50Z",Paint(dark?"BFEC2C4E":"88FFFFFF"));
                Shape(d,"M9,24 Q17,6 49,9 M9,76 Q17,94 49,91",null,Line(dark?"96EA3148":"99FFFFFF",3));
                foreach (double y in new[] { 25.0,75.0 })
                {
                    d.DrawEllipse(Paint("FF061B30"),Line(dark?"FF5B41":"F8FFFF",2.5),P(58,y),18.6,15.2);
                    d.DrawEllipse(dark?Paint("FF253E"):Fade("FFFACC","FFE15A","FFA630"),null,P(61,y),11.5,12.2);
                    d.DrawEllipse(Paint("061221"),null,P(64,y),4.8,11);
                    d.DrawEllipse(Brushes.White,null,P(65,y-5),3.7,3.8);
                    d.DrawEllipse(Brushes.White,null,P(55,y+5),1.6,1.6);
                }
                d.DrawEllipse(Paint("B2041025"),null,P(86,43),3.2,2);
                d.DrawEllipse(Paint("B2041025"),null,P(86,57),3.2,2);
                Shape(d,"M91,32 Q104,50 91,68",null,Line("A1"+g,3));
            }
            else
            {
                // Schuppen an den Flanken und ein rautenförmiger Rückenfleck.
                Shape(d,"M-5,23 Q40,45 101,12 L103,0 H-6Z M-5,77 Q40,55 101,88 L103,101 H-6Z",Paint("A0"+g));
                Shape(d,"M-5,16 Q47,31 106,7 M-5,85 Q47,69 106,92",null,Line(line,4));
                Shape(d,"M7,50 C22,39 35,21 53,24 Q73,28 94,50 Q73,72 53,76 C35,79 22,61 7,50Z",
                    Paint(alternate?"7D002039":"42002039"));
                Shape(d,"M24,50 Q43,37 52,34 L79,50 52,66 Q43,63 24,50Z",
                    Paint((alternate?"CC":"A0")+g));
                Shape(d,"M40,50 52,41 63,50 52,59Z",Paint(dark?"A1FF8A65":alternate?"CBFFFFFF":"7AFFFFFF"));
                Shape(d,"M7,22 Q29,-2 86,16",null,Line(dark?"7FA62D39":"9CFFFFFF",5));
                Shape(d,"M10,77 Q48,99 90,78",null,Line("54"+g,4));
                foreach (double y in new[] { 32.0,68.0 })
                    d.DrawEllipse(Paint(dark?"9AF43A45":"99ECFFFF"),null,P(16,y),3.5,3.2);
            }
        });
    }

    internal static DrawingBrush Preview(Color head, Color glow, Color tail) =>
        Picture(320,100,d=>
        {
            d.DrawEllipse(Halo(glow),null,P(142,50),134,52);
            d.DrawLine(new Pen(new SolidColorBrush(tail),22),P(43,50),P(192,50));
            var body = ScaleBrush(tail,glow,false,true,false);
            Shape(d,"M4,48 Q37,46 65,34 L65,66 Q37,50 4,48Z",body);
            d.DrawRoundedRectangle(body,null,new Rect(60,27,51,46),17,17);
            d.DrawRoundedRectangle(ScaleBrush(glow,glow,false,false,false),null,new Rect(108,20,60,60),20,20);
            Shape(d,"M230,50 H258 L268,44 M258,50 268,56",null,Line("FF466B",4));
            Shape(d,"M160,50 C160,-7 215,1 237,34 Q249,50 237,66 C215,99 160,107 160,50Z",
                ScaleBrush(head,glow,true,false,false),new Pen(new SolidColorBrush(glow),2));
            d.DrawRectangle(FruitBrushes[0],null,new Rect(269,22,51,54));
        });
}
