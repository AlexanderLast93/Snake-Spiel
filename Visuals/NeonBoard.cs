using System.Windows;
using System.Windows.Media;
using Snake_Spiel.Game;

namespace Snake_Spiel;

internal static partial class NeonArt
{
    internal static DrawingBrush Board(GameEngine board, bool cursed) =>
        Picture(board.Columns * 32, board.Rows * 32, d =>
    {
        const double w = 800, h = 640;
        d.DrawRectangle(cursed ? Fade("1C0715","0D050B","1E0710") : Fade("0E1E36","091629","0D142A"),null,new Rect(0,0,w,h));
        if (!cursed)
        {
            d.DrawEllipse(Light("3012BEC4","000FAECC"),null,P(30,0),540,410);
            d.DrawEllipse(Light("28B249E4","009132CE"),null,P(753,614),560,410);
            d.DrawEllipse(Light("1B883EFF","007E3AFF"),null,P(750,0),370,390);
            // Ferne Bergsilhouetten am unteren Spielfeldrand.
            Shape(d,"M0,610 L68,560 93,584 122,565 209,622 243,611 317,635 410,602 452,625 558,567 607,593 641,571 696,600 742,550 800,575 V640 H0Z",
                Fade("223CE8FF","01259ACC"));
            Shape(d,"M0,601 50,595 105,615 171,582 202,606 310,640 535,631 618,609 682,622 725,581 800,606 V640 H0Z",Paint("4F090E28"));
        }
        var specks = new Random(92);
        for (int i=0; i<270; i++)
        {
            double x=specks.NextDouble()*w, y=specks.NextDouble()*h;
            d.DrawEllipse(Paint(i%3==0?"4396A8EB":"2C6EDADA"),null,P(x,y),.6,.6);
        }
        var pen = Line(cursed?"37AE3342":"42467596",.72);
        for(int x=32;x<w;x+=32) d.DrawLine(pen,P(x,0),P(x,h));
        for(int y=32;y<h;y+=32) d.DrawLine(pen,P(0,y),P(w,y));
        var marker = Line(cursed?"97652A41":"8C5782A6",.95);
        for(int x=160;x<w;x+=160)
        for(int y=160;y<h;y+=160)
        {
            d.DrawLine(marker,P(x-3,y),P(x+3,y));
            d.DrawLine(marker,P(x,y-3),P(x,y+3));
        }
        if (board.SolidWalls)
        {
            d.DrawRectangle(null,Line("FFFF7443",5),new Rect(0,0,w,h));
            for(int i=0; i<800; i+=32)
            {
                d.DrawLine(Line("FFE9AE",2),P(i+4,1),P(i+12,1));
                d.DrawLine(Line("FFE9AE",2),P(i+4,h-1),P(i+12,h-1));
                if(i<h)
                {
                    d.DrawLine(Line("FFE9AE",2),P(1,i+4),P(1,i+12));
                    d.DrawLine(Line("FFE9AE",2),P(w-1,i+4),P(w-1,i+12));
                }
            }
        }
        foreach (var block in board.Obstacles)
        {
            d.PushTransform(new TranslateTransform(block.X*32,block.Y*32));
            d.DrawRoundedRectangle(Fade("88444E","471F3B"),Line("FF8566",1.5),new Rect(1,1,30,30),5,5);
            d.DrawRoundedRectangle(Fade("311E37","562639"),Line("D75547",1),new Rect(4,4,24,24),3,3);
            Shape(d,"M8,18 18,8 H23 L8,23Z M14,24 24,14 24,19 19,24Z",Paint("FF8652"));
            d.Pop();
        }
    });
}
