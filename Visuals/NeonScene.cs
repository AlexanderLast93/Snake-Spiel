using System.Windows;
using System.Windows.Media;

namespace Snake_Spiel;

internal static partial class NeonArt
{
    // Das Motiv wird einmal aufgebaut. Der Horizont liegt oberhalb der Bedienfläche.
    internal static DrawingBrush MenuScene() => Picture(800, 640, d =>
    {
        var random = new Random(818);
        d.DrawRectangle(Fade("080D29","241750","59206F","E84F91","FF997F"),null,new Rect(0,0,800,195));
        d.DrawEllipse(Light("FFF7B0","DAFF886C","55FF2390","00FE3B72"),null,P(400,136),315,230);
        for (int i = 0; i < 145; ++i)
        {
            double x = random.NextDouble()*800;
            double y = random.NextDouble()*142;
            if (i%13 == 0) Glint(d,x,y,random.Next(2,6),Paint("C6FFFFFF"));
            else d.DrawEllipse(Paint(i%3==0?"CEFFBAF0":"94ABF8FF"),null,P(x,y),.8,.8);
        }
        // Sonnenstreifen
        d.PushClip(new EllipseGeometry(P(400,126),106,106));
        var sun = Fade("FFFEA1","FFB459","FF476C","FF1E92");
        d.PushClip(Geometry.Parse("M290,10 H510 V64 H290Z M290,66 H510 V78 H290Z M290,81 H510 V92 H290Z M290,96 H510 V106 H290Z M290,111 H510 V121 H290Z M290,127 H510 V136 H290Z M290,143 H510 V151 H290Z M290,159 H510 V166 H290Z M290,175 H510 V181 H290Z"));
        d.DrawRectangle(sun,null,new Rect(289,18,222,170));
        d.Pop();
        d.Pop();

        for (int side = 0; side < 2; side++)
        {
            d.PushTransform(new ScaleTransform(side==0 ? 1 : -1,1,400,0));
            Shape(d,"M0,150 L96,88 144,123 197,96 258,149 295,131 395,186 H0Z",Fade("653578","CA398C","74316D"));
            Shape(d,"M0,150 L91,100 144,127 201,108 112,154 264,147 355,185 H0Z",Fade("47276B","311B5A"));
            Shape(d,"M0,140 L62,117 135,158 191,126 234,163 259,158 327,186 H0Z",Fade("30165D","1C1A3F"));
            Shape(d,"M0,141 L62,118 88,137 135,159 191,127 171,149 193,148 222,173 261,160 316,184 H0Z",Paint("191436"));
            Shape(d,"M88,136 135,159 191,126 234,163 M259,158 319,184",null,Line("D250AB",1.3));
            // Ferne Stadt
            for (int i = 0; i < 27; i++)
            {
                double x = 130+i*8;
                double height = random.Next(3,25) * (1-(x-170)/280);
                d.DrawRectangle(Paint("241A42"),null,new Rect(x,186-height,7,height));
                if (i%3 != 0) d.DrawRectangle(Paint("FFA3AE"),null,new Rect(x+3,188-height,1.3,1.4));
            }
            d.Pop();
        }
        d.DrawRectangle(Fade("77276B","2F215D","101930","091326","080F20"),null,new Rect(0,185,800,118));
        d.DrawLine(Line("FF95AD",1.5),P(0,185),P(800,185));
        for (int i=0; i<114; i++)
        {
            double x=400+random.Next(-204,204)*random.NextDouble();
            double y=random.Next(186,239);
            d.DrawLine(Line(i%2==0?"66FFA079":"65FF509E", random.NextDouble()*1.7+.3),P(x,y),P(x+random.Next(5,60),y));
        }
        Palm(d,-6,248,1.03,false);
        Palm(d,68,238,.64,false);
        Palm(d,810,252,.99,true);
        Palm(d,746,222,.53,true);
        Shape(d,"M0,189 Q104,201 181,242 Q273,282 408,251 Q631,248 800,191 L800,306 0,306Z",Paint("CC0A1125"));
        d.DrawRectangle(Fade("00081022","F0081022","080F20"),null,new Rect(0,197,800,97));
        d.DrawRectangle(Fade("080F20","0C162A","090F1F"),null,new Rect(0,292,800,348));
        // Perspektivisches Raster am unteren Rand
        var grid=Line("244A71AE",1);
        for (int i=-11;i<=11;i++)
            d.DrawLine(grid,P(400+20*i,386),P(400+90*i,640));
        for (double y=420; y<640; y+=(y-380)*.31)
            d.DrawLine(grid,P(0,y),P(800,y));
        d.DrawRectangle(Fade("0A1428","EB0A1428","000A1428"),null,new Rect(0,363,800,275));
        d.DrawEllipse(Light("3302EACA","0004DFA8"),null,P(400,535),265,125);
        Wordmark(d);
    });

    private static void Palm(DrawingContext d, double x, double y, double scale, bool mirror)
    {
        d.PushTransform(new TranslateTransform(x,y));
        d.PushTransform(new ScaleTransform(mirror?-scale:scale,scale));
        Brush silhouette = Paint("090F25");
        Shape(d,"M-15,0 Q64,-103 87,-173 Q74,-98 12,0Z",silhouette);
        d.PushTransform(new TranslateTransform(85,-170));
        // Jede Wedelhälfte ist in schmale Blattspitzen geteilt.
        foreach (var (angle, length) in new (double,double)[] {
            (-36,1.04),(-5,1.17),(26,.93),(57,.74),(88,.77),(124,.94),(167,1.05),(203,.86),(233,.69),(277,.55) })
        {
            d.PushTransform(new RotateTransform(angle));
            d.PushTransform(new ScaleTransform(length,length));
            Shape(d,"M-5,0 C24,-29 76,-19 107,21 Q84,5 71,6 L62,-2 66,7 55,3 45,-7 49,3 34,2 24,-6 26,3 11,0Z",silhouette);
            d.Pop();
            d.Pop();
        }
        d.Pop();
        d.Pop();
        d.Pop();
    }

    internal static DrawingImage TitleImage()
    {
        var brush = Picture(500,110,d =>
        {
            d.PushTransform(new TranslateTransform(-151,-61));
            Wordmark(d);
            d.Pop();
        });
        var result = new DrawingImage(new GeometryDrawing(brush,null,new RectangleGeometry(new Rect(0,0,500,110))));
        result.Freeze();
        return result;
    }

    private static void Wordmark(DrawingContext d)
    {
        // Eigener Schnitt mit schrägen Ecken, tiefer Schattenkante und Chromlicht.
        Geometry letters = Geometry.Parse(
            "F0 M14,0 H83 L78,16 H23 V26 H68 L82,40 V62 L69,76 H0 L5,59 H59 V49 H14 L0,36 V14 Z " +
            "M92,76 V0 H114 L149,42 V0 H171 V76 H149 L114,35 V76 Z " +
            "M179,76 L210,0 H240 L271,76 H246 L241,62 H208 L203,76 Z M215,45 H235 L225,18 Z " +
            "M280,76 V0 H303 V28 H315 L335,0 H362 L333,37 L362,76 H333 L314,47 H303 V76 Z " +
            "M370,76 V0 H450 L445,17 H393 V29 H438 L433,46 H393 V59 H450 L445,76 Z");
        d.PushTransform(new TranslateTransform(185,75));
        d.PushTransform(new SkewTransform(-11,0));
        d.DrawGeometry(null,Line("36FF65C5",21),letters);
        for (int i=9; i>=0; i--)
        {
            d.PushTransform(new TranslateTransform(.38*i,i));
            d.DrawGeometry(Paint("0B1028"),Line(i==9?"FF56B1":"10132F",8),letters);
            d.Pop();
        }
        var chrome = new LinearGradientBrush { StartPoint = P(0,0), EndPoint = P(0,1) };
        foreach (var (color, stop) in new (string,double)[] { ("FFFFFF",0),("91FFFF",.44),("49E8DE",.48),("00A3BB",.495),("31E1C0",.78),("D5FFF4",1) })
            chrome.GradientStops.Add(new GradientStop(Ink(color),stop));
        d.DrawGeometry(chrome,Line("DDFFFF",1.6),letters);
        Glint(d,22,0,11,Brushes.White);
        Glint(d,352,3,7,Brushes.White);
        Glint(d,267,71,9,Brushes.White);
        d.Pop();
        d.Pop();
    }
}
