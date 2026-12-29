using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Snake_Spiel.Game;

namespace Snake_Spiel.Tests;

// WPF läuft auf einem STA-Thread. Kein angezeigtes Fenster, keine Eingabe an den
// Windows-Desktop. Gezielt gesetztes Futter macht die Testsequenzen reproduzierbar.
internal static class DesktopChecks
{
    private static MainWindow window = null!;
    private static int passed;
    private static string? shots;
    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
    private static T Field<T>(string name) => (T)typeof(MainWindow).GetField(name, Flags)!.GetValue(window)!;
    private static object? Call(string name, params object?[] args) =>
        typeof(MainWindow).GetMethod(name, Flags)!.Invoke(window,args);
    private static GameEngine Engine => Field<GameEngine>("_engine");
    private static string State => Field<object>("_state").ToString()!;
    private static void Click(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    private static void Target(GridPoint p) => typeof(GameEngine).GetProperty("Food")!.SetValue(Engine, p);
    private static void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException(message);
        Console.WriteLine("OK  " + message);
        passed++;
    }

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length == 1) shots = Directory.CreateDirectory(args[0]).FullName;
        var app = new App();
        app.InitializeComponent();
        string dir = Directory.CreateTempSubdirectory("SnakeTest-").FullName;
        var s = new GameSettings(Path.Combine(dir,"settings.json"));
        var scores = new HighScoreService(Path.Combine(dir,"highscores.json"));
        s.SetMuted(true);
        s.SetFullscreen(false);
        s.SetSkipIntro(true);
        try
        {
            window = new MainWindow(s, scores);
            Shot("menu");
            Call("StartIntro");
            Call("BeginIntro", true);
            Shot("introStart");
            Call("UpdateIntro", 1000.0);
            Shot("introSnake");
            Call("UpdateIntro", 3000.0);
            Shot("introTitle");
            Call("UpdateIntro", 2200.0);
            Check(State=="Menu" && window.IntroLayer.Visibility==Visibility.Collapsed, "Intro übergibt an Menü");
            Check(State=="Menu" && window.StartButton.IsEnabled && !window.ModeClassicButton.IsEnabled, "Kampagne und Sperren");
            Shot("small",960,600);
            Shot("laptop",1280,720);
            Shot("wide",1920,1080);
            Click(window.Tab3);
            Shot("daily");
            Click(window.StartButton);
            var first = Engine.Food;
            Check(State=="Running" && Engine.Obstacles.Count > 0 && !Engine.SolidWalls, "Tageslauf startet");
            Call("StartGame");
            Check(first == Engine.Food, "Neustart erzeugt den gleichen Tageslauf");
            Call("Window_Deactivated",window,EventArgs.Empty);
            Check(State=="Paused", "Fokusverlust pausiert");
            Call("OpenSettings");
            Shot("options");
            Check(new Control[] {window.MusicVolumeSlider, window.EffectVolumeSlider, window.FullscreenButton,
                    window.MotionButton, window.IntroButton, window.TrackButton, window.SkinSettingsButton, window.MuteButton}
                .All(control => control.Focusable && control.IsTabStop), "Einstellungen sind per Tastatur erreichbar");
            Click(window.TrackButton);
            Check(s.Soundtrack=="arcade" && Field<SoundEngine>("_sounds").CurrentMusic=="arcade",
                "Musikwahl wirkt auch vor Abschluss der Audioerzeugung");
            Click(window.MotionButton);
            Click(window.SkinSettingsButton);
            Call("CloseSettings");
            Check(State=="Paused" && s.ReducedMotion && s.Skin==1, "Optionen in Pause");
            Call("TogglePause");
            Check(State=="Running", "Pause beendet");
            s.SetReducedMotion(false);
            Call("ShowMenu",false);
            Click(window.Tab2);
            Click(window.StartButton);
            Check(window.ReadySign.Visibility==Visibility.Visible, "Faire Startfrist vor dem Arenarand");
            Call("TrySteer", Direction.Right);
            Check(window.ReadySign.Visibility==Visibility.Collapsed, "Richtung überspringt Startfrist");
            for (int n=0; n<4; n++) Eat(Direction.Right);
            Call("UpdateBites",900.0);
            Call("UpdateEffects",900.0);
            Target(new GridPoint(17,10));
            Call("Render",.85);
            Shot("arena");
            Check(Field<ArcadeRun>("_run").StarLeftMs>0, "Fünfte Frucht ist ein Stern");
            Eat(Direction.Right);
            Check(Field<ArcadeRun>("_run").Stars==1 && Field<ArcadeRun>("_run").Bonus==150, "Stern mit fünffacher Serie");
            for (int i=0; i<10; i++) if (!(bool)Call("RunStep")!) break;
            Check(Engine.Ending==EndCause.Wall && scores.GetHighScore("arena")>=200, "Wand und eigener Rekord");
            Call("OpenSettings");
            Check(State=="GameOver", "Keine konkurrierende Tafel im Todeseffekt");
            Call("UpdateEffects", 800.0);
            Shot("end");
            Call("ShowMenu",false);
            Click(window.Tab1);
            Click(window.SkinButton);
            Click(window.SkinButton);
            Click(window.SkinButton);
            Click(window.StartButton);
            Call("TrySteer", Direction.Right);
            typeof(MainWindow).GetField("_turboHeld", Flags)!.SetValue(window, true);
            for(int i=0;i<5;i++) Eat(Direction.Right);
            for(int i=0;i<4;i++) Eat(Direction.Up);
            for(int i=0;i<6;i++) Eat(Direction.Left);
            for(int i=0;i<3;i++) Eat(Direction.Down);
            Call("UpdateBites",910.0);
            Call("UpdateEffects",910.0);
            Check(Field<ArcadeRun>("_run").Boosting, "Turbo aktiv");
            Target(new GridPoint(6,10));
            Call("Render",.74);
            Shot("sprint");
            Eat(Direction.Left);
            Check(State=="Running" && Engine.FoodEaten==19 && window.ScoreText.Text=="1090",
                "Biss nach der Kurve zählt im Turbo und hält die Runde am Leben");
            Shot("bite");
            Call("TogglePause");
            int remaining = Field<ArcadeRun>("_run").TimeLeftMs;
            Call("OnFrame", window, EventArgs.Empty);
            Check(Field<ArcadeRun>("_run").TimeLeftMs == remaining && !(bool)Call("RunStep")!, "Pause sperrt auch Nachzügler");
            Call("TogglePause");
            Field<ArcadeRun>("_run").Advance(120000);
            Call("RunStep");
            Check(State=="GameOver" && window.GameOverTitle.Text=="ZEIT UM" && scores.GetHighScore("sprint")>0,
                "Zeitende und Rekord");
            Call("ShowMenu",false);
            Click(window.Tab0);
            Shot("campaign");
            Click(window.StartButton);
            // Ein fester Startwert hält den Weg vor dem Kopf beim Vorspulen frei.
            typeof(MainWindow).GetField("_engine",Flags)!.SetValue(window,new GameEngine(25,20,seed:17));
            Call("FastForwardLevels",2);
            Engine.WinFoodCount = Engine.FoodEaten + 1;
            Eat(Direction.Right);
            Check(s.Progress==ProgressStage.Tutorial && scores.GetHighScore("easy")==0,
                "Testlauf schaltet weder Rekorde noch Stufen frei");
            Call("StartGame");
            FinishStage(50);
            Check(s.Progress==ProgressStage.Classic && scores.GetHighScore("easy")==500 && State=="Unlocked",
                "Tutorial schaltet Klassisch nach 50 Früchten frei");
            Call("UpdateEffects", 1000.0);
            Call("OnFrame",window,EventArgs.Empty);
            Check(!Field<bool>("_loopRunning"), "Freischaltung beendet die Bildschleife nach den letzten Funken");
            Call("ContinueAfterGoal", Key.Enter);
            Check(State=="Menu" && s.Selected==ProgressStage.Classic, "Weiter führt zur freigeschalteten Stufe");
            Call("StartGame");
            FinishStage(60);
            Check(s.Progress==ProgressStage.Advanced && scores.GetHighScore("normal")==600 && State=="Unlocked",
                "Klassisch schaltet Erweitert nach 60 Früchten frei");
            Call("ShowMenu",false);
            Call("StartGame");
            Call("FastForwardLevels",20);
            Check(Engine.FoodLifetimeTicks>0 && window.ModeText.Text=="VERFLUCHT", "Eskalation und Timer");
            Call("Render",1.0);
            Check(window.RightPanel.IsAncestorOf(window.HardcoreBanner) && window.LifetimePanel.Visibility==Visibility.Visible,
                "Der Stufenhinweis verdeckt das Feld nicht und der Countdown ist sichtbar");
            window.HardcoreBanner.BeginAnimation(UIElement.OpacityProperty, null);
            window.HardcoreBanner.Opacity=1;
            Shot("cursed");
            Shot("cursedSmall",960,600);
            Call("ShowMenu",false);
            Check(Engine.FoodLifetimeTicks==0 && window.LifetimePanel.Visibility==Visibility.Collapsed && !Engine.SolidWalls && Engine.Obstacles.Count==0,
                "Menü löscht Sonderregeln");
            Check(new GameSettings(s.FilePath).Progress==ProgressStage.Advanced &&
                new HighScoreService(scores.FilePath).GetHighScore("easy")==500,"Separater Testspielstand lesbar");
            s.SetReducedMotion(true);
            Call("StartGame");
            FinishStage(75);
            Check(s.Completed && State == "Unlocked" && window.VictoryPanel.Visibility == Visibility.Visible &&
                scores.GetHighScore("hard")==750, "Erweitert vergibt die Krone nach 75 Früchten");
            Shot("victory");
            Check(!window.VictoryThanksScale.HasAnimatedProperties && !window.SnakeLogoScale.HasAnimatedProperties &&
                window.SnakeLogo.Source.ToString()!.Contains("snake-logo-krone"), "Krone ohne Bewegung sofort sichtbar");
            s.SetReducedMotion(false);
            Call("ContinueAfterGoal", Key.Enter);
            Check(State=="Running" && Engine.FoodEaten==0 && Engine.WinFoodCount==75,
                "Nochmal startet nach der Krone wieder Erweitert");
            Call("ShowMenu",false);
            Call("ToggleEndless");
            Call("StartGame");
            Check(Engine.WinFoodCount == 0 && s.Endless, "Endlos nach dem Sieg");
            for (int i=0; i<12; i++)
            {
                Target(new GridPoint(2,2));
                Call("RunStep");
            }
            Call("RunStep");
            Call("Render",.5);
            Check(Engine.Head == new GridPoint(0,10) && State=="Running", "Wanddurchgang bleibt offen");
            Call("ShowMenu",false);
            Click(window.Tab2);
            Click(window.StartButton);
            var rocks = from y in Enumerable.Range(0,20) from x in Enumerable.Range(0,25)
                        where y!=10 || x<9 || x>13 select new GridPoint(x,y);
            typeof(MainWindow).GetField("_engine",Flags)!.SetValue(window,new GameEngine(25,20,seed:1,obstacles:rocks));
            Eat(Direction.Right);
            Check(Engine.Ending==EndCause.BoardFull && window.GameOverTitle.Text=="FELD GEFÜLLT",
                "Volles Brett ist ein Sieg");
            Console.WriteLine($"{passed} WPF-Prüfungen grün.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 1;
        }
        finally
        {
            if (window != null)
            {
                Call("StopLoop");
                Field<SoundEngine>("_sounds").Dispose();
            }
            File.Delete(s.FilePath);
            File.Delete(scores.FilePath);
            Directory.Delete(dir);
        }
    }

    // Festgelegte Bahn mit Futter auf dem nächsten Feld. Kein Vorspulen und keine
    // verkürzten Ziele, damit alle Levelwechsel und Freischaltungen durchlaufen werden.
    private static void FinishStage(int count)
    {
        if (Engine.WinFoodCount != count || Engine.FoodEaten != 0) throw new InvalidOperationException("Falsches Kampagnenziel");
        Direction heading = Direction.Right;
        for (int i=0; i<count; i++)
        {
            bool edge = Engine.Head.X == (heading == Direction.Right ? Engine.Columns-1 : 0);
            Eat(edge ? Direction.Down : heading);
            if (edge) heading = GameEngine.Opposite(heading);
            if (i+1<count && State!="Running") throw new InvalidOperationException($"Zu frühes Ende bei {i+1}");
        }
        Check(Engine.Ending==EndCause.Goal && Engine.Snake.Count==count+4, $"Ziel bei {count} Früchten, Länge {count+4}");
    }

    private static void Eat(Direction direction)
    {
        Engine.EnqueueDirection(direction);
        var target = Engine.NextHead(Engine.Head,direction);
        if (Engine.Snake.Contains(target) || Engine.Obstacles.Contains(target))
            throw new InvalidOperationException($"Belegtes Testziel {target}");
        Target(target);
        Call("RunStep");
        Call("UpdateBites",110.0);
        Call("UpdateEffects",110.0);
        Call("Render",.85);
    }

    private static void Shot(string name,int width=1440,int height=900)
    {
        var root=(FrameworkElement)window.Content;
        for(int i=0; i<3; i++)
        {
            root.Measure(new Size(width,height));
            root.Arrange(new Rect(0,0,width,height));
            root.UpdateLayout();
        }
        Check(window.BoardShakeHost.ActualWidth <= width - 2*window.RightPanel.ActualWidth &&
            window.BoardShakeHost.ActualHeight <= window.Stage.ActualHeight &&
            window.BoardShakeHost.ActualWidth >= 500, $"Layout {name} {width}×{height}");
        if (shots == null) return;
        var image=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        image.Render(root);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using var output=File.Create(Path.Combine(shots, name+".png"));
        encoder.Save(output);
    }
}
