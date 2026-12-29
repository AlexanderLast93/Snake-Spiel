using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Snake_Spiel.Game;

namespace Snake_Spiel
{
    /// <summary>
    /// Fenster, Darstellung und Steuerung. Die Spielregeln stecken vollständig
    /// in <see cref="GameEngine"/> - hier wird nur gezeichnet und getastet.
    /// Die Logik läuft mit fester Schrittlänge (<see cref="StepClock"/>), gezeichnet
    /// wird mit der Bildrate des Fensters (<see cref="CompositionTarget.Rendering"/>);
    /// dazwischen gleitet die Schlange von Feld zu Feld, statt zu springen.
    /// Das Spiel läuft randlos im Vollbild (F11 wechselt ins Fenster); die Zellgröße
    /// richtet sich nach dem Bildschirm, siehe <see cref="FitBoard"/>.
    /// </summary>
    public partial class MainWindow : Window
    {
        private const int Columns = 25;
        private const int Rows = 20;

        /// <summary>
        /// Zellgröße, für die alle Pixelmaße im Code gedacht sind (Funken, Radien, Beben).
        /// Die tatsächliche Zellgröße richtet sich nach dem Bildschirm; <see cref="Scale"/>
        /// ist das Verhältnis der beiden.
        /// </summary>
        private const double ReferenceCellSize = 32.0;

        private const int MinCellSize = 16;
        private const int MaxCellSize = 96;

        // Schein von Schlange, Futter und Feld - Maße für 32-Pixel-Zellen. Kein Shader-
        // Effekt im Bildpfad: Auf einem 4K-Monitor kostete der DropShadowEffect über die
        // ganze Canvas zwei Drittel der Bildrate (24 bis 35 statt 60 FPS). Der Schein wird
        // stattdessen einmal in ein Bitmap gerechnet und als Bild hinter das Objekt gelegt.
        private const double SnakeGlowRadius = 18.0;
        private const double SnakeGlowOpacity = 0.48;
        private const double BoardGlowRadius = 34.0;
        private const double BoardGlowOpacity = 0.32;

        /// <summary>
        /// Dauer der Überblendung beim Musikwechsel zwischen Menü und Spiel. Der Vorspann
        /// blendet in 0,30 s ins Menü; hier ist es etwas länger, weil dort beide Seiten im
        /// selben Akkord stehen und hier nicht - eine zu kurze Blende klingt wieder nach
        /// Schnitt, eine zu lange nach zwei Stücken übereinander.
        /// </summary>
        private const double MusicFadeSeconds = 0.45;

        /// <summary>Wie lange das Futter in den Eskalationsstufen liegen bleibt.</summary>
        private const double HardcoreFoodSeconds = 3.0;

        private const double ImpossibleFoodSeconds = 2.0;

        // Verflucht. Der Weg hierher in Kurzform: erst tödliche Wände und 1,25 s (ein
        // perfekter Bot gewann damit 68 % der Läufe, ein Mensch null), dann Grabsteine
        // als Hindernis und ein Verhungern-Zähler, schließlich beides wieder raus -
        // die Gräber standen ausgerechnet dort, wo man hinwollte. Was bleibt: offene
        // Wände, großzügige Zeit, und die Schwierigkeit kommt allein daraus, dass man
        // die schwarze Schlange auf dem dunklen Feld kaum sieht. Die Reihenfolge der
        // Stufen stimmt trotzdem: 3,0 - 2,0 - 1,75.
        private const double CursedFoodSeconds = 1.75;

        // Juice - alles in Pixeln bzw. Millisekunden. Klein beim Fressen, damit es
        // bei 24 Zügen pro Sekunde nicht nervt; kräftig beim Tod, weil der es verdient.
        private const double EatShakePixels = 1.65;
        private const double EatShakeMs = 120.0;
        private const double DeathShakePixels = 11.0;
        private const double DeathShakeMs = 420.0;
        private const double DeathOverlayDelayMs = 720.0;
        private const int DeathParticleCount = 44;
        private const int EatParticleCount = 10;
        private const int MaxParticles = 96;
        private const double ParticleGravity = 820.0;

        // Jeder Schwierigkeitsgrad hat seine eigene Farbe. Der Tod ist grau, damit er
        // sich von allen Spielfarben abhebt - besonders von Orange im Hardcore-Zustand.

        // Die Zunge: alle zwei bis vier Sekunden, zufällig, einmal kurz rein und raus.
        // Selten genug, dass sie ab Level 10 nicht nervt. Rot statt Magenta, damit sie
        // nicht wie ein Futterkrümel aufblitzt - sie ragt aufs dunkle Feld, nicht auf
        // den Kopf, also passt Rot in jeder Stufe.
        private const double TongueFlickMs = 200.0;
        private const double TongueMinWaitMs = 2000.0;
        private const double TongueMaxWaitMs = 4000.0;
        private const double TongueReach = 0.40;
        private static readonly Color TongueColor = Color.FromRgb(0xE0, 0x24, 0x3F);

        // Der Schwanz läuft spitz aus: drei Segmente werden schmaler, das letzte ist die
        // Spitze. Nur quer zur Laufrichtung - der Abstand zwischen den Blöcken bleibt,
        // das Raster bleibt sichtbar.
        private static readonly double[] TaperWidths = { 0.90, 0.75, 0.60 };
        private const double TipWidth = 0.56;

        private static readonly SnakePalette PaletteHardcore = new(
            Color.FromRgb(0xFF, 0xC4, 0x7A), Color.FromRgb(0xB0, 0x3A, 0x02), Color.FromRgb(0xFB, 0x8A, 0x2E));

        private static readonly SnakePalette PaletteImpossible = new(
            Color.FromRgb(0xFF, 0x9A, 0x8F), Color.FromRgb(0x7E, 0x07, 0x07), Color.FromRgb(0xFF, 0x3B, 0x2F));

        // Verflucht: schwarz mit einem roten Hauch. Der Kopf ist nicht reines Schwarz,
        // sonst verschwindet die Schlange auf dem dunklen Feld und man sieht nur noch
        // zwei Augen schweben. Das Rot kommt aus dem Schein, nicht aus dem Körper -
        // deshalb "leuchtet leicht rot" statt "ist rot".
        private static readonly SnakePalette PaletteCursed = new(
            Color.FromRgb(0x2A, 0x0C, 0x10), Color.FromRgb(0x07, 0x02, 0x03), Color.FromRgb(0xD1, 0x16, 0x22));

        private static readonly SnakePalette PaletteDead = new(
            Color.FromRgb(0xB4, 0xBE, 0xC8), Color.FromRgb(0x33, 0x3B, 0x45), Color.FromRgb(0x6B, 0x7A, 0x8A));

        // Menü deckt fast alles ab, Pause und Spielende lassen das Feld durchscheinen.
        private static readonly Brush OverlayStrong = CreateOverlayBrush(0xEE);
        private static readonly Brush OverlayEnd = CreateOverlayBrush(0xC4);
        private static readonly Brush OverlaySoft = CreateOverlayBrush(0x99);

        private GameEngine _engine = new(Columns, Rows);
        private readonly HighScoreService _highScores;
        private readonly GameSettings _settings;
        private ArcadeRun _run = new(RunKind.Campaign, DateOnly.FromDateTime(DateTime.Today));
        private string ScoreKey => _run.ScoreKey(_difficulty);
        private int Points => _engine.Score + _run.Bonus;
        private int Interval => _run.Arcade ? _run.Interval(_engine.FoodEaten) : _difficulty.IntervalFor(_engine.FoodEaten);
        private Fruit CurrentFruit => _run.Food(_engine.FoodEaten, CursedStage);
        private readonly SoundEngine _sounds;
        private readonly StepClock _clock = new(Difficulty.Normal.StartIntervalMs);
        private readonly Stopwatch _frameWatch = new();
        private readonly Random _fx = new();
        private readonly List<Path> _segments = new();
        private readonly List<TranslateTransform> _segmentOffsets = new();
        private readonly List<RotateTransform> _segmentTurns = new();
        private readonly List<Path> _ghosts = new();
        private readonly List<TranslateTransform> _ghostOffsets = new();
        private readonly List<RotateTransform> _ghostTurns = new();
        private readonly List<Image> _segmentGlows = new();
        private readonly List<TranslateTransform> _segmentGlowOffsets = new();
        private readonly List<RotateTransform> _segmentGlowTurns = new();
        private readonly List<Image> _ghostGlows = new();
        private readonly List<TranslateTransform> _ghostGlowOffsets = new();
        private readonly List<RotateTransform> _ghostGlowTurns = new();
        private readonly Dictionary<(Color Color, Piece Piece), BitmapSource> _segmentSpriteCache = new();
        private readonly Geometry[] _pieceShapes = new Geometry[PieceCount];
        private readonly BitmapSource?[] _pieceGlows = new BitmapSource?[PieceCount];
        private HeadVisual _head = null!;
        private HeadVisual _headGhost = null!;
        private readonly FrameStats _frameStats = new();
        private readonly List<Particle> _particles = new();

        private readonly TranslateTransform _boardShake = new();
        private readonly ScaleTransform _foodPop = new(1.0, 1.0);
        private readonly ScaleTransform _headBump = new(1.0, 1.0);

        private Path _food = null!;
        private Ellipse _foodGlow = null!;
        private double _segmentSpritePad;
        private double _tongueWaitMs = TongueMinWaitMs;
        private double _tongueFlickMs = -1.0;
        private double _spriteDeviceScale = 1.0;
        private Color _glowColor;
        private Color _boardGlowColor;   // im Konstruktor aus AccentColor gesetzt
        private Color _boardFill = Color.FromRgb(0x06, 0x0B, 0x13);
        private TimeSpan _lastRenderingTime = TimeSpan.MinValue;
        private bool _loopRunning;
        private bool _diagnosticsVisible;
        private bool _effectsEnabled = true;
        private double _diagnosticsDueMs;
        private double _shakeAmplitude;
        private double _shakeRemainingMs;
        private double _shakeTotalMs;
        private double _overlayDueMs = -1.0;
        private bool _deathIsRecord;
        private bool _fastForwarded;
        private Brush[] _bodyBrushes = Array.Empty<Brush>();
        private SnakePalette _brushPalette;
        // Was gerade läuft - oder im Menü angewählt ist. Kommt aus settings.json, beim
        // ersten Mal also Tutorial ohne Endlos.
        private Difficulty _difficulty = Difficulty.Easy;
        private ProgressStage _mode = ProgressStage.Tutorial;
        private bool _endless;

        private ViewState _state = ViewState.Menu;
        private ViewState _stateBeforeSettings = ViewState.Menu;
        private int _lastLevel = 1;
        private int _recordAtStart;
        private bool _recordAnnounced;
        private EscalationStage _stage = EscalationStage.Normal;
        private bool _suppressSliderEvents;
        private DateTime _lastEffectPreview = DateTime.MinValue;
        private double _cellSize = ReferenceCellSize;
        private bool _fullscreen;
        private bool _applyingWindowMode;
        private bool _windowedPlaced;

        public MainWindow() : this(new GameSettings(), new HighScoreService()) { }

        internal MainWindow(GameSettings settings, HighScoreService highScores)
        {
            _settings = settings;
            _highScores = highScores;
            InitializeComponent();
            MenuPanel.Background = NeonArt.MenuScene();
            BonusStar.Fill = NeonArt.FruitBrushes[(int)Fruit.Star];
            BonusFruit.Fill = NeonArt.FruitBrushes[(int)Fruit.Apple];

            _sounds = new SoundEngine(_settings);

            // Die Grundstimmung des Felds kommt aus dem Farbschema; die Stufe Verflucht
            // überschreibt sie später (ApplyBoardMood).
            _boardGlowColor = (Color)FindResource("AccentColor");

            BoardShakeHost.RenderTransform = _boardShake;

            // Fenstermodus vor dem ersten Anzeigen setzen - so erscheint das Fenster
            // gleich richtig, statt erst klein aufzugehen und dann zu springen.
            ClampWindowToWorkArea();
            ApplyWindowMode(_settings.Fullscreen);

            BuildGrid();
            BuildFood();
            BuildHead();
            RebuildGlowSprites();

            // Wer schon einmal durchgespielt hat, sieht die Krone von Anfang an.
            if (_settings.Completed && CrownedLogo != null)
            {
                SnakeLogo.Source = CrownedLogo;
            }

            ShowVersion();

            _sounds.StatusChanged += (_, _) => UpdateSoundStatus();
            LoadSettingsIntoControls();
            UpdateSoundStatus();

            // Das Menü steht fertig hinter dem Intro - nur seine Musik wartet.
            ShowMenu(withMusic: _settings.SkipIntro);
            if (!_settings.SkipIntro) StartIntro();
            else IntroLayer.Visibility = Visibility.Collapsed;
        }

        /// <summary>
        /// Das Logo mit Krone. Wird erst geladen, wenn es gebraucht wird - die meisten
        /// Spieler bekommen es nie zu sehen, und ein Viertelmegabyte Bild kostet auch
        /// Startzeit. Schlägt das Laden fehl, bleibt es bei null und das alte Logo
        /// stehen: Ein fehlendes Bild darf nicht ausgerechnet den Siegesmoment
        /// mit einer Ausnahme zerlegen.
        /// </summary>
        private static BitmapImage? CrownedLogo
        {
            get
            {
                if (_crownedLogo == null && !_crownedLogoFailed)
                {
                    try
                    {
                        var image = new BitmapImage(
                            new Uri("pack://application:,,,/Snake;component/Assets/snake-logo-krone.png", UriKind.Absolute));
                        image.Freeze();
                        _crownedLogo = image;
                    }
                    catch (Exception)
                    {
                        _crownedLogoFailed = true;
                    }
                }

                return _crownedLogo;
            }
        }

        private static BitmapImage? _crownedLogo;
        private static bool _crownedLogoFailed;

        /// <summary>
        /// Die Krone aufsetzen. Beim ersten Sieg mit Auftritt: Das Logo zieht sich kurz
        /// zusammen, wechselt und schlägt dann über seine Größe hinaus - genau in dem
        /// Moment, in dem die DANKE-Tafel schon steht. Danach liegt sie einfach dort,
        /// bei jedem Start, für immer.
        /// </summary>
        private void PutOnCrown()
        {
            if (CrownedLogo == null)
            {
                return;
            }

            if (_settings.ReducedMotion)
            {
                SnakeLogo.Source = CrownedLogo;
                return;
            }

            var shrink = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(260))
            {
                BeginTime = TimeSpan.FromMilliseconds(950),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
            };

            shrink.Completed += (_, _) =>
            {
                SnakeLogo.Source = CrownedLogo ?? SnakeLogo.Source;

                var grow = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(620))
                {
                    EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.8 }
                };

                SnakeLogoScale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
                SnakeLogoScale.BeginAnimation(ScaleTransform.ScaleYProperty, grow.Clone());
            };

            SnakeLogoScale.BeginAnimation(ScaleTransform.ScaleXProperty, shrink);
            SnakeLogoScale.BeginAnimation(ScaleTransform.ScaleYProperty, shrink.Clone());
        }

        /// <summary>Zeigt die Programmversion aus der Projektdatei in Titelzeile und Legende.</summary>
        private void ShowVersion()
        {
            Version? version = Assembly.GetExecutingAssembly().GetName().Version;
            if (version != null)
            {
                string text = $"Alexander Last Edition · v{version.Major}.{version.Minor}.{version.Build}";
                VersionText.Text = text;
                VersionFooterText.Text = text;
            }
        }

        // ------------------------------------------------------------------
        // Fenstermodus: randloses Vollbild oder Fenster
        // ------------------------------------------------------------------

        /// <summary>
        /// Vollbild heißt hier: randloses Fenster, maximiert. Ohne Titelleiste und ohne
        /// dicken Rahmen deckt WPF damit auch die Taskleiste ab; mit ResizeMode
        /// CanResize würde das maximierte Fenster um die unsichtbare Rahmenbreite
        /// über den Bildschirm hinausragen. Die Reihenfolge ist deshalb wichtig:
        /// erst Rahmen und Größenänderung sperren, dann maximieren.
        /// </summary>
        private void ApplyWindowMode(bool fullscreen)
        {
            if (_applyingWindowMode)
            {
                return;
            }

            _applyingWindowMode = true;
            try
            {
                _fullscreen = fullscreen;
                _settings.SetFullscreen(fullscreen);

                if (fullscreen)
                {
                    TitleBar.Visibility = Visibility.Collapsed;
                    WindowFrame.BorderThickness = new Thickness(0);
                    WindowStyle = WindowStyle.None;

                    // CanMinimize statt NoResize: beides ohne dicken Rahmen, aber nur mit
                    // CanMinimize lässt sich das Fenster über die Taskleiste minimieren.
                    ResizeMode = ResizeMode.CanMinimize;

                    if (WindowState == WindowState.Maximized)
                    {
                        // War schon maximiert (z. B. per Win+Pfeil im Fenstermodus):
                        // einmal zurück, damit Windows mit den neuen Stilen neu maximiert.
                        WindowState = WindowState.Normal;
                    }

                    WindowState = WindowState.Maximized;
                }
                else
                {
                    WindowState = WindowState.Normal;
                    WindowStyle = WindowStyle.None;
                    ResizeMode = ResizeMode.CanResize;
                    TitleBar.Visibility = Visibility.Visible;
                    WindowFrame.BorderThickness = new Thickness(1);

                    // Wer im Vollbild gestartet ist, hat nie eine Fensterposition bekommen -
                    // Windows stellt das Fenster dann oben links ab. Beim ersten Wechsel
                    // mittig auf den Arbeitsbereich setzen; danach zählt, wohin es der
                    // Spieler geschoben hat. Vor dem ersten Anzeigen erledigt das CenterScreen.
                    if (IsLoaded && !_windowedPlaced)
                    {
                        Rect area = SystemParameters.WorkArea;
                        Left = area.Left + Math.Max(0.0, (area.Width - Width) / 2.0);
                        Top = area.Top + Math.Max(0.0, (area.Height - Height) / 2.0);
                    }

                    _windowedPlaced = true;
                }

                UpdateFullscreenButton();
            }
            finally
            {
                _applyingWindowMode = false;
            }
        }

        /// <summary>
        /// Die Fenstergröße aus dem XAML (1440 x 900) passt nicht auf jeden Bildschirm.
        /// Vor dem ersten Anzeigen auf den Arbeitsbereich des Hauptmonitors begrenzen.
        /// </summary>
        private void ClampWindowToWorkArea()
        {
            Rect area = SystemParameters.WorkArea;
            if (area.Width <= 0 || area.Height <= 0)
            {
                return;
            }

            Width = Math.Max(MinWidth, Math.Min(Width, area.Width - 40));
            Height = Math.Max(MinHeight, Math.Min(Height, area.Height - 40));
        }

        private void ToggleFullscreen()
        {
            ApplyWindowMode(!_fullscreen);
            _settings.Save();
        }

        private void UpdateFullscreenButton()
        {
            if (FullscreenButton != null)
            {
                FullscreenButton.Content = _fullscreen ? "Vollbild: an (F11)" : "Vollbild: aus (F11)";
            }
        }

        /// <summary>
        /// Windows kann den Zustand auch von sich aus ändern (Win+Pfeil hoch, Doppelklick
        /// auf die Titelleiste anderer Programme, Wiederherstellen aus der Taskleiste).
        /// Maximiert bedeutet für dieses Spiel immer Vollbild - und umgekehrt.
        /// </summary>
        private void Window_StateChanged(object sender, EventArgs e)
        {
            if (_applyingWindowMode || WindowState == WindowState.Minimized)
            {
                return;
            }

            bool maximized = WindowState == WindowState.Maximized;
            if (maximized != _fullscreen)
            {
                ApplyWindowMode(maximized);
                _settings.Save();
            }
        }

        // ------------------------------------------------------------------
        // Spielfeldgröße: ganze Pixel je Zelle, passend zum Platz auf der Bühne
        // ------------------------------------------------------------------

        /// <summary>Aktuelle Zellgröße in Pixeln (geräteunabhängig).</summary>
        private double CellSize => _cellSize;

        /// <summary>Abstand zwischen zwei Segmenten, wächst mit der Zelle mit.</summary>
        private double SegmentGap => _cellSize * (1.9 / ReferenceCellSize);

        /// <summary>Faktor für alle Maße, die für 32-Pixel-Zellen gedacht sind.</summary>
        private double Scale => _cellSize / ReferenceCellSize;

        private void Stage_SizeChanged(object sender, SizeChangedEventArgs e) => FitBoard();

        /// <summary>
        /// Rechnet aus, wie groß eine Zelle sein darf, damit das Feld neben beiden
        /// Seitentafeln in die Bühne passt - in der Höhe wie in der Breite. Bei 16:9
        /// begrenzt die Höhe, bei 16:10 fast die Breite; in beiden Fällen bleibt kein
        /// schwarzer Balken, weil die Seitentafeln den Rest bekommen. Ganze Pixel,
        /// kein Zoom: Rasterlinien, Schrift und Schein bleiben scharf.
        /// </summary>
        private void FitBoard()
        {
            if (Stage.ActualWidth <= 0 || Stage.ActualHeight <= 0 || _food == null)
            {
                return;
            }

            var unlimited = new Size(double.PositiveInfinity, double.PositiveInfinity);
            LeftPanel.Measure(unlimited);
            RightPanel.Measure(unlimited);
            double side = Math.Max(LeftPanel.DesiredSize.Width, RightPanel.DesiredSize.Width);

            // Logos in den oberen Ecken: ein Fünftel der Bühnenhöhe, aber nie mehr als der
            // Platz über den Seitentafeln hergibt (die stehen vertikal mittig) - sonst
            // stoßen sie in einem kleinen Fenster mit HUD oder Legende zusammen.
            double panelHeight = Math.Max(LeftPanel.DesiredSize.Height, RightPanel.DesiredSize.Height);
            double freeAbovePanels = ((Stage.ActualHeight - panelHeight) / 2.0) - SnakeLogo.Margin.Top - 12.0;
            double logoHeight = Math.Clamp(Math.Min(Stage.ActualHeight * 0.18, freeAbovePanels), 0.0, 182.0);
            SnakeLogo.Height = logoHeight;
            AlLogo.Height = logoHeight;

            Thickness margin = BoardShakeHost.Margin;
            const double frame = 2.0; // ein Pixel Rahmen links und rechts bzw. oben und unten
            double availableWidth = Stage.ActualWidth - (2 * side) - margin.Left - margin.Right - frame;
            double availableHeight = Stage.ActualHeight - margin.Top - margin.Bottom - frame;

            int cell = (int)Math.Floor(Math.Min(availableWidth / Columns, availableHeight / Rows));
            cell = Math.Clamp(cell, MinCellSize, MaxCellSize);

            if (cell != (int)_cellSize || Math.Abs(DeviceScale - _spriteDeviceScale) > 1e-6)
            {
                ApplyCellSize(cell);
            }
        }

        /// <summary>Setzt Feld, Raster, Futter, Augen und alle Segmente auf die neue Zellgröße.</summary>
        private void ApplyCellSize(int cell)
        {
            _cellSize = cell;

            double boardWidth = Columns * _cellSize;
            double boardHeight = Rows * _cellSize;

            BoardShakeHost.Width = boardWidth + 2;
            BoardShakeHost.Height = boardHeight + 2;

            foreach (Canvas canvas in new[] { GridCanvas, FoodCanvas, SnakeCanvas, ParticleCanvas })
            {
                canvas.Width = boardWidth;
                canvas.Height = boardHeight;
            }

            BuildGrid();
            ApplyFoodShape(force: true);

            ApplySnakeShapes();

            double segmentSize = CellSize - SegmentGap;
            foreach (Path part in _segments)
            {
                part.Width = segmentSize;
                part.Height = segmentSize;
            }

            foreach (Path ghost in _ghosts)
            {
                ghost.Width = segmentSize;
                ghost.Height = segmentSize;
            }

            RebuildGlowSprites();

            // Menü, Pause, Spielende und Einstellungen wachsen mit
            // dem Feld - über einen LayoutTransform, nicht über einen Viewbox-Zoom: die
            // Schrift wird in der Zielgröße gesetzt und bleibt scharf. Nach oben gedeckelt,
            // damit die Tafeln auf 4K nicht ins Groteske wachsen; nach unten, damit sie in
            // einem kleinen Fenster lesbar bleiben.
            double overlayScale = Math.Min(Scale, 2.5);
            var overlayTransform = new ScaleTransform(overlayScale, overlayScale);
            overlayTransform.Freeze();
            foreach (FrameworkElement panel in new FrameworkElement[]
            {
                PausePanel, GameOverPanel, VictoryPanel, UnlockPanel, SettingsPanel, ReadySign
            })
            {
                panel.LayoutTransform = overlayTransform;
            }
            MenuPanel.LayoutTransform = new ScaleTransform(Scale, Scale);

            Render(_state == ViewState.Running ? _clock.Alpha : 0.0);

            if (_diagnosticsVisible)
            {
                UpdateDiagnosticsText();
            }
        }

        private enum ViewState
        {
            /// <summary>Der Vorspann beim Programmstart - liegt über allem und läuft einmal.</summary>
            Intro,

            Menu,
            Running,
            Paused,
            GameOver,

            /// <summary>
            /// Ein Modus ist zum ersten Mal abgeschlossen und der nächste freigeschaltet.
            /// Eigener Zustand, weil hier jede Taste ins Menü führt und nicht in einen
            /// Neustart: Dort ist der neue Modus schon angewählt.
            /// </summary>
            Unlocked,
            Settings
        }

        /// <summary>Farbsatz der Schlange: heller Kopf, dunkler Schwanz, Schein und Augen.</summary>
        private readonly record struct SnakePalette(Color Head, Color Tail, Color Glow);

        /// <summary>Ein Funke: Form aus dem Pool plus Physik. Wird pro Bild weitergerechnet.</summary>
        private sealed class Particle
        {
            public Ellipse Shape { get; init; } = null!;

            public double X { get; set; }

            public double Y { get; set; }

            public double VelocityX { get; set; }

            public double VelocityY { get; set; }

            public double Size { get; set; }

            public double LifeMs { get; set; }

            public double TotalLifeMs { get; set; }

            public double Gravity { get; set; }

            public bool Alive => LifeMs > 0.0;
        }

        /// <summary>
        /// Bildzeit-Statistik für die Messanzeige (F3). Zwei Uhren nebeneinander: die
        /// Bildschirmuhr von WPF (RenderingTime, so sieht es der Monitor) und die
        /// Stoppuhr im UI-Thread (so spät oder früh war der Handler dran). Klaffen die
        /// beiden auseinander, ruckelt es wegen der Zeitmessung, nicht wegen der Grafik.
        /// </summary>
        private sealed class FrameStats
        {
            private const int Window = 120;

            private readonly double[] _present = new double[Window];
            private readonly double[] _handler = new double[Window];
            private int _cursor;
            private int _count;

            public void Add(double presentMs, double handlerMs)
            {
                _present[_cursor] = presentMs;
                _handler[_cursor] = handlerMs;
                _cursor = (_cursor + 1) % Window;
                if (_count < Window)
                {
                    _count++;
                }
            }

            public string Describe()
            {
                if (_count < 10)
                {
                    return "Messung läuft an …";
                }

                double presentSum = 0.0;
                double presentMax = 0.0;
                double handlerMax = 0.0;
                double handlerMin = double.MaxValue;
                int spikes = 0;

                for (int i = 0; i < _count; i++)
                {
                    double p = _present[i];
                    double h = _handler[i];
                    presentSum += p;
                    presentMax = Math.Max(presentMax, p);
                    handlerMax = Math.Max(handlerMax, h);
                    handlerMin = Math.Min(handlerMin, h);

                    if (p > 25.0)
                    {
                        spikes++;
                    }
                }

                double avg = presentSum / _count;
                double fps = avg > 0.0 ? 1000.0 / avg : 0.0;
                double windowSeconds = presentSum / 1000.0;
                double spikesPerSecond = windowSeconds > 0.0 ? spikes / windowSeconds : 0.0;

                return $"{fps:0} FPS · Bild Ø {avg:0.0} ms, max {presentMax:0.0} ms · Ausreißer >25 ms: {spikesPerSecond:0.0}/s\n"
                     + $"Handler-Abstand {handlerMin:0.0}–{handlerMax:0.0} ms (Stoppuhr, nur zur Diagnose)";
            }
        }

        /// <summary>
        /// Farbsatz zum aktuellen Zustand: alle Modi starten türkis, die Eskalationsstufen
        /// überschreiben das mit Orange, Rot und Schwarz. Der Grad spielt keine Rolle mehr.
        /// </summary>
        private SnakePalette CurrentPalette => _stage switch
        {
            EscalationStage.Hardcore => PaletteHardcore,
            EscalationStage.Impossible => PaletteImpossible,
            EscalationStage.Cursed => PaletteCursed,
            _ => Skins[_settings.Skin]
        };

        /// <summary>Läuft gerade die Stufe Verflucht?</summary>
        private bool CursedStage => _stage == EscalationStage.Cursed;

        /// <summary>Name des Zustands für Anzeige und Spielende.</summary>
        private string CurrentModeName => _stage switch
        {
            EscalationStage.Hardcore => "HARDCORE",
            EscalationStage.Impossible => "UNMÖGLICH",
            EscalationStage.Cursed => "VERFLUCHT",
            _ => _run.Arcade ? KindName.ToUpperInvariant() : _difficulty.DisplayName
        } + (_endless ? " \u221E" : string.Empty);

        // ------------------------------------------------------------------
        // Schein als vorgerechnete Bilder
        // ------------------------------------------------------------------

        /// <summary>Gerätepixel je Einheit (1,0 bei 100 %, 1,5 bei 150 % Skalierung).</summary>
        private double DeviceScale => PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;

        /// <summary>
        /// Rechnet ein abgerundetes Rechteck samt Schein (DropShadowEffect) einmal in ein
        /// Bitmap - in Software, ohne Zeitdruck. Das Bild ist um <paramref name="pad"/>
        /// größer als das Rechteck, damit der Schein Platz hat; wer es einsetzt, schiebt
        /// es um diesen Rand nach links oben. <paramref name="resolution"/> sind
        /// Gerätepixel je Einheit; für einen Weichzeichner reicht ein Viertel davon.
        /// Der Schein entsteht aus der Form, nicht aus der Füllfarbe - <paramref name="fill"/>
        /// ist nur das, was unter dem später darüber gezeichneten Objekt liegt.
        /// </summary>
        private static BitmapSource RenderGlowSprite(
            double width,
            double height,
            double cornerRadius,
            double blurRadius,
            Color fill,
            Color color,
            double opacity,
            double resolution,
            out double pad)
        {
            var geometry = new RectangleGeometry(new Rect(0, 0, width, height), cornerRadius, cornerRadius);
            geometry.Freeze();
            return RenderGlowSprite(geometry, width, height, blurRadius, fill, color, opacity, resolution, out pad);
        }

        /// <summary>
        /// Wie oben, aber für eine beliebige Form - Kopf, Schwanzspitze, schmale Segmente.
        /// Die Form liegt in einem Feld von <paramref name="width"/> mal
        /// <paramref name="height"/>; was etwas darüber hinausragt, fängt der Rand auf.
        /// </summary>
        private static BitmapSource RenderGlowSprite(
            Geometry geometry,
            double width,
            double height,
            double blurRadius,
            Color fill,
            Color color,
            double opacity,
            double resolution,
            out double pad)
        {
            pad = Math.Ceiling(blurRadius) + 2.0;
            double spriteWidth = width + (2 * pad);
            double spriteHeight = height + (2 * pad);

            var shape = new Path
            {
                Data = geometry,
                Fill = new SolidColorBrush(fill),
                Effect = new DropShadowEffect
                {
                    Color = color,
                    BlurRadius = blurRadius,
                    ShadowDepth = 0,
                    Opacity = opacity
                }
            };

            var canvas = new Canvas { Width = spriteWidth, Height = spriteHeight };
            Canvas.SetLeft(shape, pad);
            Canvas.SetTop(shape, pad);
            canvas.Children.Add(shape);
            canvas.Measure(new Size(spriteWidth, spriteHeight));
            canvas.Arrange(new Rect(0, 0, spriteWidth, spriteHeight));

            int pixelWidth = Math.Max(1, (int)Math.Ceiling(spriteWidth * resolution));
            int pixelHeight = Math.Max(1, (int)Math.Ceiling(spriteHeight * resolution));
            var bitmap = new RenderTargetBitmap(pixelWidth, pixelHeight, 96.0 * resolution, 96.0 * resolution, PixelFormats.Pbgra32);
            bitmap.Render(canvas);
            bitmap.Freeze();
            return bitmap;
        }

        /// <summary>
        /// Baut die Sprites für Feld und Futter neu und leert den Vorrat der Segment-
        /// Sprites - nötig beim Start und bei jeder neuen Zellgröße oder Skalierung.
        /// </summary>
        private void RebuildGlowSprites()
        {
            _spriteDeviceScale = DeviceScale;
            _segmentSpriteCache.Clear();

            // Feldschein: groß, aber statisch. In Viertelauflösung gerechnet und beim
            // Anzeigen hochskaliert - bei einem Weichzeichner sieht man das nicht. Das
            // Innere trägt die Rahmenfarbe, sonst schimmerte beim Hochskalieren ein
            // heller Saum unter dem Rahmen hervor.
            RebuildBoardGlow();

            ApplyFoodShape(force: true);
            ApplyGlowColor(_glowColor);
        }

        /// <summary>
        /// Rechnet den Schein um das Spielfeld neu. Eigene Methode, weil die Stufe
        /// Verflucht ihn rot färbt - und das Bild dann einmal neu entstehen muss.
        /// Das Innere trägt die Rahmenfarbe, sonst schimmerte beim Hochskalieren ein
        /// heller Saum unter dem Rahmen hervor.
        /// </summary>
        private void RebuildBoardGlow()
        {
            double boardWidth = (Columns * CellSize) + 2;
            double boardHeight = (Rows * CellSize) + 2;
            BoardGlow.Source = RenderGlowSprite(
                boardWidth, boardHeight, 12.0, BoardGlowRadius * Scale, _boardFill, _boardGlowColor, BoardGlowOpacity,
                _spriteDeviceScale * 0.25, out double boardPad);
            BoardGlow.Margin = new Thickness(-boardPad);
        }

        /// <summary>Roter Rahmen für den Fluch, orange Begrenzung für die geschlossene Arena.</summary>
        private void ApplyBoardMood(EscalationStage stage)
        {
            bool cursed = stage == EscalationStage.Cursed;

            Color glow = cursed ? Color.FromRgb(0xC2, 0x14, 0x1E) : _engine.SolidWalls ? NeonArt.Ink("FF633F") : CurrentPalette.Glow;
            Color fill = cursed ? Color.FromRgb(0x09, 0x03, 0x05) : Color.FromRgb(0x06, 0x0B, 0x13);
            Color border = cursed ? Color.FromRgb(0x9E, 0x18, 0x22) : _engine.SolidWalls ? NeonArt.Ink("FF7042") : Color.FromRgb(0x1B, 0x42, 0x58);
            BuildGrid();

            if (_boardGlowColor == glow && _boardFill == fill)
            {
                return;
            }

            _boardGlowColor = glow;
            _boardFill = fill;

            var fillBrush = new SolidColorBrush(fill);
            fillBrush.Freeze();
            BoardFrame.Background = fillBrush;

            var borderBrush = new SolidColorBrush(border);
            borderBrush.Freeze();
            BoardFrame.BorderBrush = borderBrush;
            BoardFrame.BorderThickness = new Thickness(1.0);

            RebuildBoardGlow();
        }

        /// <summary>
        /// Holt den Schein für eine Form in dieser Farbe aus dem Vorrat oder rechnet ihn.
        /// Jede Form hat ihren eigenen - in der Stufe Verflucht ist der Schein das, was
        /// man von der schwarzen Schlange überhaupt sieht, da muss er die Spitze zeigen.
        /// </summary>
        private BitmapSource GetSegmentSprite(Color color, Piece piece)
        {
            if (!_segmentSpriteCache.TryGetValue((color, piece), out BitmapSource? sprite))
            {
                double size = CellSize - SegmentGap;
                sprite = RenderGlowSprite(
                    _pieceShapes[(int)piece], size, size, SnakeGlowRadius * Scale, color, color, SnakeGlowOpacity,
                    _spriteDeviceScale, out _segmentSpritePad);
                _segmentSpriteCache[(color, piece)] = sprite;
            }

            return sprite;
        }

        /// <summary>Färbt den Schein aller Segmente um - beim Wechsel von Grad, Stufe oder Tod.</summary>
        private void ApplyGlowColor(Color color)
        {
            _glowColor = color;
            for (int i = 0; i < PieceCount; i++)
            {
                _pieceGlows[i] = GetSegmentSprite(color, (Piece)i);
            }

            double glowSize = CellSize - SegmentGap + (2 * _segmentSpritePad);
            foreach (Image glow in _segmentGlows.Concat(_ghostGlows))
            {
                glow.Source = _pieceGlows[(int)(glow.Tag is Piece piece ? piece : Piece.Body)];
                glow.Width = glowSize;
                glow.Height = glowSize;
            }
        }

        /// <summary>Legt ein Schein-Bild für ein Segment oder Spiegelbild an - unter allem anderen.</summary>
        private Image CreateGlowImage(out TranslateTransform offset, out RotateTransform turn)
        {
            offset = new TranslateTransform();
            turn = new RotateTransform();

            var group = new TransformGroup();
            group.Children.Add(turn);
            group.Children.Add(offset);

            double glowSize = CellSize - SegmentGap + (2 * _segmentSpritePad);
            var image = new Image
            {
                Source = _pieceGlows[(int)Piece.Body],
                Stretch = Stretch.Fill,
                Width = glowSize,
                Height = glowSize,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = group
            };

            Canvas.SetZIndex(image, -10);
            SnakeCanvas.Children.Add(image);
            return image;
        }

        // ------------------------------------------------------------------
        // Aufbau der statischen Grafik
        // ------------------------------------------------------------------

        private void BuildHead()
        {
            _head = new HeadVisual(_headBump);
            _headGhost = new HeadVisual(_headBump);

            foreach (HeadVisual head in new[] { _head, _headGhost })
            {
                Canvas.SetZIndex(head.Root, 100);
                SnakeCanvas.Children.Add(head.Root);
            }

            var tongue = new SolidColorBrush(TongueColor);
            tongue.Freeze();
            _head.Tongue.Stroke = tongue;
            _headGhost.Tongue.Stroke = tongue;

            ApplySnakeShapes();
        }

        /// <summary>Rechnet alle Formen der Schlange für die aktuelle Segmentgröße.</summary>
        private void ApplySnakeShapes()
        {
            if (_head == null)
            {
                return;
            }

            double size = CellSize - SegmentGap;
            for (int i = 0; i < PieceCount; i++)
            {
                _pieceShapes[i] = BuildPieceGeometry((Piece)i, size, 13 * Scale);
            }

            Geometry tongue = BuildTongueGeometry(size);
            double tongueWidth = Math.Max(1.5, 0.065 * size);

            foreach (HeadVisual head in new[] { _head, _headGhost })
            {
                head.Root.Width = size;
                head.Root.Height = size;
                head.Shape.Data = _pieceShapes[(int)Piece.Head];
                head.Jaw.Data = Geometry.Parse("M0.81,0.5 Q0.91,0.35 1.04,0.33 Q1.15,0.5 1.04,0.67 Q0.91,0.65 0.81,0.5Z").Clone();
                head.Jaw.Data.Transform = new ScaleTransform(size, size);

                head.Tongue.Data = tongue;
                head.Tongue.StrokeThickness = tongueWidth;
            }
        }

        /// <summary>Welche Form ein Stück der Schlange hat. Alle liegen in einem Quadrat
        /// von Segmentgröße und schauen nach rechts; gedreht wird beim Zeichnen.</summary>
        private enum Piece
        {
            Body,
            Taper90,
            Taper75,
            Taper60,
            Tip,
            Head
        }

        private const int PieceCount = 6;

        /// <summary>Kopf vorn, Spitze hinten, davor drei schmaler werdende Segmente.</summary>
        private static Piece PieceFor(int index, int length)
        {
            if (index == 0)
            {
                return Piece.Head;
            }

            return (length - 1 - index) switch
            {
                0 => Piece.Tip,
                1 => Piece.Taper60,
                2 => Piece.Taper75,
                3 => Piece.Taper90,
                _ => Piece.Body
            };
        }

        private static Geometry BuildPieceGeometry(Piece piece, double size, double cornerRadius)
        {
            Geometry geometry = piece switch
            {
                Piece.Head => BuildHeadGeometry(size),
                Piece.Tip => BuildTipGeometry(size),
                Piece.Taper90 => BuildTaperGeometry(size, TaperWidths[0], cornerRadius),
                Piece.Taper75 => BuildTaperGeometry(size, TaperWidths[1], cornerRadius),
                Piece.Taper60 => BuildTaperGeometry(size, TaperWidths[2], cornerRadius),
                _ => new RectangleGeometry(new Rect(0, 0, size, size), cornerRadius, cornerRadius)
            };

            if (!geometry.IsFrozen)
            {
                geometry.Freeze();
            }

            return geometry;
        }

        /// <summary>Ein Segment, quer zur Laufrichtung auf <paramref name="width"/> verschmälert.</summary>
        private static Geometry BuildTaperGeometry(double size, double width, double cornerRadius)
        {
            double height = size * width;
            double radius = Math.Min(cornerRadius, height / 2.0);
            return new RectangleGeometry(new Rect(0, (size - height) / 2.0, size, height), radius, radius);
        }

        /// <summary>
        /// Die Schwanzspitze: vorn so breit wie das Segment davor sich verjüngt, hinten
        /// ein Punkt. Die Seiten sind leicht nach innen gewölbt - das macht einen Stachel
        /// daraus statt eines Dreiecks.
        /// </summary>
        private static Geometry BuildTipGeometry(double size)
        {
            Point P(double x, double y) => new(x * size, y * size);
            double half = TipWidth / 2.0;
            double upper = 0.5 - half;
            double lower = 0.5 + half;

            var geometry = new StreamGeometry();
            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(P(0.80, upper), isFilled: true, isClosed: true);
                context.BezierTo(P(0.95, upper), P(1.00, upper + 0.05), P(1.00, upper + 0.15), true, true);
                context.LineTo(P(1.00, lower - 0.15), true, true);
                context.BezierTo(P(1.00, lower - 0.05), P(0.95, lower), P(0.80, lower), true, true);
                context.BezierTo(P(0.55, lower), P(0.25, 0.62), P(0.00, 0.50), true, false);
                context.BezierTo(P(0.25, 0.38), P(0.55, upper), P(0.80, upper), true, false);
            }

            return geometry;
        }

        /// <summary>
        /// Die gespaltene Zunge, ausgefahren, mit Blick nach rechts: ein Stiel aus dem
        /// Maul und zwei Spitzen. Eingefahren wird sie nach hinten unter den Kopf geschoben.
        /// </summary>
        private static Geometry BuildTongueGeometry(double size)
        {
            Point P(double x, double y) => new(x * size, y * size);

            var geometry = new StreamGeometry();
            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(P(0.70, 0.50), isFilled: false, isClosed: false);
                context.LineTo(P(1.20, 0.50), true, true);
                context.LineTo(P(1.34, 0.42), true, true);
                context.BeginFigure(P(1.20, 0.50), isFilled: false, isClosed: false);
                context.LineTo(P(1.34, 0.58), true, true);
            }

            geometry.Freeze();
            return geometry;
        }

        /// <summary>
        /// Umriss des Kopfs mit Blick nach rechts, in Anteilen der Segmentgröße. Die
        /// Kiefer stehen ein paar Prozent über das Segment hinaus (bis -0,07 und 1,07),
        /// das bleibt im Spalt zwischen den Zellen. Gedreht wird später als Ganzes.
        /// </summary>
        private static Geometry BuildHeadGeometry(double size)
        {
            Point P(double x, double y) => new(x * size, y * size);

            var geometry = new StreamGeometry();
            using (StreamGeometryContext context = geometry.Open())
            {
                context.BeginFigure(P(0.00, 0.06), isFilled: true, isClosed: true);
                context.BezierTo(P(0.05, -0.02), P(0.16, -0.07), P(0.30, -0.07), true, true); // Hals -> Kiefer
                context.BezierTo(P(0.56, -0.07), P(0.84, 0.10), P(0.95, 0.32), true, true);   // Kiefer -> Schnauze
                context.BezierTo(P(1.05, 0.40), P(1.05, 0.60), P(0.95, 0.68), true, true);    // Schnauzenspitze
                context.BezierTo(P(0.84, 0.90), P(0.56, 1.07), P(0.30, 1.07), true, true);
                context.BezierTo(P(0.16, 1.07), P(0.05, 1.02), P(0.00, 0.94), true, true);
                context.BezierTo(P(-0.02, 0.70), P(-0.02, 0.30), P(0.00, 0.06), true, true);  // Hinterkopf
            }

            geometry.Freeze();
            return geometry;
        }

        /// <summary>Drehwinkel des Kopfs: 0 Grad schaut nach rechts.</summary>
        private static double HeadAngle(Direction direction) => direction switch
        {
            Direction.Down => 90.0,
            Direction.Left => 180.0,
            Direction.Up => -90.0,
            _ => 0.0
        };

        /// <summary>Kopf samt Augen als ein Stück: drehen, beim Zubeißen anschwellen, verschieben.</summary>
        private sealed class HeadVisual
        {
            public HeadVisual(ScaleTransform bump)
            {
                Root = new Canvas
                {
                    IsHitTestVisible = false,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    Visibility = Visibility.Collapsed
                };

                // Die Zunge liegt unter dem Kopf - eingefahren verdeckt er sie ganz.
                Tongue.StrokeStartLineCap = PenLineCap.Round;
                Tongue.StrokeEndLineCap = PenLineCap.Round;
                Tongue.StrokeLineJoin = PenLineJoin.Round;
                Tongue.RenderTransform = TongueSlide;
                Tongue.Visibility = Visibility.Collapsed;
                Root.Children.Add(Tongue);

                Root.Children.Add(Shape);
                Root.Children.Add(Jaw);

                var group = new TransformGroup();
                group.Children.Add(Turn);
                group.Children.Add(new ScaleTransform(1.09, 1.09));
                group.Children.Add(bump);
                group.Children.Add(Offset);
                Root.RenderTransform = group;
            }

            public Canvas Root { get; }

            public Path Shape { get; } = new();

            public Path Jaw { get; } = new() { Fill = NeonArt.Paint("74163F"), Visibility = Visibility.Collapsed };

            public Path Tongue { get; } = new();

            public TranslateTransform TongueSlide { get; } = new();

            public RotateTransform Turn { get; } = new();

            public TranslateTransform Offset { get; } = new();
        }

        // ------------------------------------------------------------------
        // Spielablauf
        // ------------------------------------------------------------------

        // ------------------------------------------------------------------
        // Intro
        // ------------------------------------------------------------------

        /// <summary>Ein Funke des Intros - eigene kleine Physik, unabhängig vom Spielfeld.</summary>
        private sealed class IntroSpark
        {
            public Ellipse Shape { get; init; } = null!;

            public double X { get; set; }

            public double Y { get; set; }

            public double VelocityX { get; set; }

            public double VelocityY { get; set; }

            public double Size { get; set; }

            public double LifeMs { get; set; }

            public double TotalLifeMs { get; set; }
        }

        private const int IntroSegments = 13;

        private readonly List<IntroSpark> _introSparks = new();
        private readonly List<Image> _introBody = new();

        private Image? _introFoodShape;
        private DispatcherTimer? _introFallback;
        private double _introSeconds = -1.0;
        private double _introSegmentSize;
        private double _introSegmentPad;
        private double _introFoodPad;
        private bool _introBuilt;
        private bool _introImpactDone;
        private bool _introFinished;
        private bool _introHandover;

        /// <summary>
        /// Legt das Intro über das Bild und wartet auf seine Tonspur. Die Uhr des Intros
        /// beginnt erst zu laufen, wenn der erste Ton tatsächlich kommt - sonst wandert
        /// das Bild um die Ladezeit der Datei gegen den Ton.
        /// </summary>
        private void StartIntro()
        {
            _state = ViewState.Intro;
            _introFinished = false;
            _introHandover = false;
            _introImpactDone = false;
            _introBuilt = false;
            _introSeconds = -1.0;

            IntroLayer.Opacity = 1.0;
            IntroLayer.Visibility = Visibility.Visible;
            IntroGrid.Opacity = 0.0;
            IntroTitle.Opacity = 0.0;
            IntroSubtitle.Opacity = 0.0;
            IntroFlash.Opacity = 0.0;
            IntroHint.Opacity = 0.0;

            // Kommt der Ton nicht (kein Gerät, Rechnen fehlgeschlagen), läuft das Intro
            // nach drei Sekunden trotzdem los - hängen bleiben darf es nie.
            _introFallback = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.0) };
            _introFallback.Tick += (_, _) =>
            {
                _introFallback?.Stop();
                if (_introSeconds < 0.0 && !_introFinished)
                {
                    BeginIntro(silent: true);
                }
            };
            _introFallback.Start();

            if (_sounds.IsIntroReady)
            {
                BeginIntro(silent: false);
            }
            else
            {
                _sounds.IntroReady += OnIntroReady;
            }
        }

        private void OnIntroReady(object? sender, EventArgs e)
        {
            _sounds.IntroReady -= OnIntroReady;

            if (!_introFinished && _introSeconds < 0.0)
            {
                BeginIntro(silent: false);
            }
        }

        /// <summary>Startet Ton und Animation des Intros.</summary>
        private void BeginIntro(bool silent)
        {
            StartLoop();

            if (silent || !_sounds.PlayIntro(() => _introSeconds = 0.0))
            {
                _introSeconds = 0.0;
            }
        }

        /// <summary>
        /// Baut Titel, Untertitel, Schlange und Futter des Intros - einmal, sobald das
        /// Fenster seine Maße kennt. Schrift und Schein stecken in fertigen Bildern,
        /// damit im laufenden Bild kein Weichzeichner mehr arbeiten muss.
        /// </summary>
        private void EnsureIntroVisuals()
        {
            double width = IntroLayer.ActualWidth;
            double height = IntroLayer.ActualHeight;

            if (_introBuilt || width < 200.0 || height < 200.0)
            {
                return;
            }

            _introBuilt = true;

            double resolution = DeviceScale;
            SnakePalette palette = Skins[_settings.Skin];

            // Titel und Untertitel
            double titleSize = Math.Clamp(height * 0.17, 54.0, 190.0);
            IntroTitle.Source = NeonArt.TitleImage();
            IntroTitle.Width = Math.Min(width * .86, titleSize * 5.2);
            IntroTitle.Stretch = Stretch.Uniform;

            double subtitleSize = Math.Clamp(titleSize * 0.205, 13.0, 42.0);
            IntroSubtitle.Source = RenderTextSprite(
                Spread("ALEXANDER LAST EDITION", " "),
                subtitleSize,
                Color.FromRgb(0x86, 0xC9, 0xC4),
                Color.FromRgb(0x12, 0x7A, 0x76),
                subtitleSize * 0.75,
                resolution);

            // Schlange: ein Bild je Glied, Schein steckt schon darin.
            _introSegmentSize = Math.Clamp(height * 0.042, 16.0, 52.0);
            IntroCanvas.Children.Clear();
            _introBody.Clear();

            _introSegmentPad = _introSegmentSize;
            for (int i = IntroSegments - 1; i >= 0; i--)
            {
                double size = _introSegmentSize;
                var shape = BuildPieceGeometry(PieceFor(i, IntroSegments), size, .38 * size);
                var brush = NeonArt.ScaleBrush(Lerp(palette.Head, palette.Tail, (double)i / IntroSegments),
                    palette.Glow, i == 0, i % 2 == 0, false);
                var image = IntroSprite(size, shape, brush, palette.Glow);
                IntroCanvas.Children.Add(image);
                _introBody.Insert(0, image);
            }

            _introFoodPad = _introSegmentSize;
            _introFoodShape = IntroSprite(_introSegmentSize, new RectangleGeometry(new Rect(0,0,_introSegmentSize,_introSegmentSize)),
                NeonArt.FruitBrushes[0], NeonArt.FruitColors[0]);
            IntroCanvas.Children.Add(_introFoodShape);
        }

        private static Image IntroSprite(double size, Geometry shape, Brush fill, Color light)
        {
            var drawing = new DrawingGroup();
            using (var d = drawing.Open())
            {
                d.DrawEllipse(NeonArt.Halo(light), null, new Point(size/2, size/2), size*1.5, size*1.5);
                d.DrawGeometry(fill, null, shape);
            }
            drawing.Freeze();
            return new Image { Source = new DrawingImage(drawing), Stretch = Stretch.Fill, Width = size*3, Height = size*3,
                RenderTransformOrigin = new Point(.5,.5), RenderTransform = new RotateTransform(), IsHitTestVisible = false };
        }

        /// <summary>
        /// Rechnet das Intro um ein Bild weiter. Alle Zeitpunkte kommen aus
        /// <see cref="SoundBank.IntroTimeline"/> - denselben Zahlen, nach denen die
        /// Tonspur gebaut ist.
        /// </summary>
        private void UpdateIntro(double elapsedMs)
        {
            EnsureIntroVisuals();

            if (_introSeconds < 0.0 || !_introBuilt)
            {
                return;
            }

            _introSeconds += elapsedMs / 1000.0;
            double t = _introSeconds;
            double width = IntroLayer.ActualWidth;
            double height = IntroLayer.ActualHeight;
            double middle = height * 0.5;

            // Raster fährt auf
            double gridIn = Saturate((t - SoundBank.IntroTimeline.GridIn) / 0.85);
            IntroGrid.Opacity = EaseOut(gridIn) * 0.9;
            double gridScale = 1.12 - (0.12 * EaseOut(gridIn));
            IntroGridScale.ScaleX = gridScale;
            IntroGridScale.ScaleY = gridScale;

            // Schlange kriecht auf das Futter zu
            double crawl = Saturate(
                (t - SoundBank.IntroTimeline.Crawl)
                / (SoundBank.IntroTimeline.Impact - SoundBank.IntroTimeline.Crawl));
            double headX = (-0.18 * width) + (0.68 * width * EaseInOut(crawl));
            double afterImpact = Saturate((t - SoundBank.IntroTimeline.Impact) / 0.22);
            double bodyOpacity = 1.0 - afterImpact;

            for (int i = 0; i < _introBody.Count; i++)
            {
                double x = headX - (i * _introSegmentSize * 1.02);
                double y = middle + (Math.Sin(x / width * Math.PI * 5.0) * height * 0.035);

                Image segment = _introBody[i];
                segment.Opacity = bodyOpacity;
                ((RotateTransform)segment.RenderTransform).Angle = 16 * Math.Cos(x / width * Math.PI * 5.0);
                Canvas.SetLeft(segment, x - (_introSegmentSize / 2.0) - _introSegmentPad);
                Canvas.SetTop(segment, y - (_introSegmentSize / 2.0) - _introSegmentPad);
            }

            // Futter pulst, bis es gefressen wird
            if (_introFoodShape != null)
            {
                double foodSize = _introSegmentSize;
                double foodX = width * 0.5;
                double foodY = middle + (Math.Sin(foodX / width * Math.PI * 5.0) * height * 0.035);
                _introFoodShape.Opacity = bodyOpacity;
                Canvas.SetLeft(_introFoodShape, foodX - (foodSize / 2.0) - _introFoodPad);
                Canvas.SetTop(_introFoodShape, foodY - (foodSize / 2.0) - _introFoodPad);
            }

            // Der Augenblick des Einschlags
            if (!_introImpactDone && t >= SoundBank.IntroTimeline.Impact)
            {
                _introImpactDone = true;
                double foodX = width * 0.5;
                double foodY = middle + (Math.Sin(0.5 * Math.PI * 5.0) * height * 0.035);
                if (!_settings.ReducedMotion) SpawnIntroSparks(foodX, foodY, 64, height);
                Shake(DeathShakePixels * 0.8, 320.0);
            }

            IntroFlash.Opacity = _introImpactDone && !_settings.ReducedMotion
                ? Math.Max(0.0, 0.85 - ((t - SoundBank.IntroTimeline.Impact) / 0.34)) * 0.85
                : 0.0;

            // Titel schlägt ein und atmet danach
            double titleIn = Saturate((t - SoundBank.IntroTimeline.Title) / 0.26);
            IntroTitle.Opacity = Saturate(titleIn * 2.2);
            double titleScale = titleIn < 1.0
                ? 2.7 - (1.7 * EaseOutBack(titleIn))
                : 1.0 + (0.012 * Math.Sin((t - SoundBank.IntroTimeline.Title) * 2.6));
            if (_settings.ReducedMotion) titleScale = 1;
            IntroTitleScale.ScaleX = titleScale;
            IntroTitleScale.ScaleY = titleScale;

            // Untertitel wischt von links herein
            if (IntroSubtitle.Source is BitmapSource subtitle)
            {
                double wipe = Saturate((t - SoundBank.IntroTimeline.Subtitle) / 0.38);
                IntroSubtitle.Opacity = Saturate(wipe * 3.0);
                IntroSubtitleClip.Rect = new Rect(0.0, 0.0, subtitle.Width * EaseOut(wipe), subtitle.Height);
                IntroSubtitleShift.X = (1.0 - EaseOut(wipe)) * -28.0;
            }

            IntroHint.Opacity = Saturate((t - 1.6) / 0.8) * 0.75;

            // Abblenden und übergeben. Bild und Ton blenden über dieselbe Strecke:
            // Der Am7-Ausklang des Intros und der Anfang der Menümusik stehen im selben
            // Akkord, deshalb liegen sie hier bewusst übereinander.
            if (t >= SoundBank.IntroTimeline.FadeOut)
            {
                IntroLayer.Opacity = 1.0 - Saturate(
                    (t - SoundBank.IntroTimeline.FadeOut)
                    / (SoundBank.IntroTimeline.End - SoundBank.IntroTimeline.FadeOut));

                if (!_introHandover)
                {
                    _introHandover = true;
                    _sounds.CrossfadeIntroToMusic(
                        SoundBank.MenuKey,
                        SoundBank.IntroTimeline.End - SoundBank.IntroTimeline.FadeOut);
                }
            }

            if (t >= SoundBank.IntroTimeline.End)
            {
                EndIntro();
                return;
            }

            // Das Beben des Spiels mitnehmen
            IntroShift.X = _boardShake.X;
            IntroShift.Y = _boardShake.Y;

            UpdateIntroSparks(elapsedMs);
        }

        /// <summary>Beendet das Intro und übergibt an das Menü samt Menümusik.</summary>
        private void EndIntro()
        {
            if (_introFinished)
            {
                return;
            }

            _introFinished = true;
            _introSeconds = -1.0;

            _sounds.IntroReady -= OnIntroReady;

            // Beim Überspringen ist die Blende noch nicht gelaufen - dann eine kurze
            // hier. Läuft sie schon, verwirft der Aufruf sich selbst. Das Abräumen der
            // Tonspur gehört in beiden Fällen der Blende, nicht dieser Stelle: Ein
            // StopIntro() hier würde sie mitten im Pegel abschneiden.
            _introHandover = true;
            _sounds.CrossfadeIntroToMusic(SoundBank.MenuKey, 0.30);
            _introFallback?.Stop();
            _introFallback = null;

            IntroLayer.Visibility = Visibility.Collapsed;
            IntroLayer.Opacity = 1.0;
            IntroCanvas.Children.Clear();
            _introBody.Clear();
            _introSparks.Clear();
            _introFoodShape = null;

            ShowMenu();
        }

        private void IntroLayer_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_state == ViewState.Intro)
            {
                EndIntro();
                e.Handled = true;
            }
        }

        private void SpawnIntroSparks(double centerX, double centerY, int count, double height)
        {
            Color[] colors =
            {
                (Color)FindResource("AccentColor"),
                NeonArt.FruitColors[0],
                Colors.White
            };

            double scale = height / 900.0;

            for (int i = 0; i < count; i++)
            {
                double angle = _fx.NextDouble() * Math.PI * 2.0;
                double speed = (160.0 + (_fx.NextDouble() * 620.0)) * scale;
                double size = (3.0 + (_fx.NextDouble() * 6.0)) * scale;
                Color color = colors[_fx.Next(colors.Length)];

                var shape = new Ellipse
                {
                    Width = size,
                    Height = size,
                    Fill = new SolidColorBrush(color),
                    IsHitTestVisible = false
                };

                IntroCanvas.Children.Add(shape);
                _introSparks.Add(new IntroSpark
                {
                    Shape = shape,
                    X = centerX,
                    Y = centerY,
                    VelocityX = Math.Cos(angle) * speed,
                    VelocityY = Math.Sin(angle) * speed,
                    Size = size,
                    LifeMs = 700.0 + (_fx.NextDouble() * 500.0),
                    TotalLifeMs = 1200.0
                });
            }
        }

        private void UpdateIntroSparks(double elapsedMs)
        {
            if (_introSparks.Count == 0)
            {
                return;
            }

            double seconds = elapsedMs / 1000.0;

            for (int i = _introSparks.Count - 1; i >= 0; i--)
            {
                IntroSpark spark = _introSparks[i];
                spark.LifeMs -= elapsedMs;

                if (spark.LifeMs <= 0.0)
                {
                    IntroCanvas.Children.Remove(spark.Shape);
                    _introSparks.RemoveAt(i);
                    continue;
                }

                spark.VelocityY += 620.0 * seconds;
                spark.VelocityX *= 0.985;
                spark.X += spark.VelocityX * seconds;
                spark.Y += spark.VelocityY * seconds;

                spark.Shape.Opacity = Saturate(spark.LifeMs / spark.TotalLifeMs);
                Canvas.SetLeft(spark.Shape, spark.X - (spark.Size / 2.0));
                Canvas.SetTop(spark.Shape, spark.Y - (spark.Size / 2.0));
            }
        }

        /// <summary>Schrift samt Schein einmal in ein Bild rechnen - siehe RenderGlowSprite.</summary>
        private static BitmapSource RenderTextSprite(
            string text,
            double fontSize,
            Color fill,
            Color glow,
            double blurRadius,
            double resolution)
        {
            var block = new TextBlock
            {
                Text = text,
                FontFamily = new FontFamily("Segoe UI"),
                FontWeight = FontWeights.Black,
                FontSize = fontSize,
                Foreground = new SolidColorBrush(fill),
                Effect = new DropShadowEffect
                {
                    Color = glow,
                    BlurRadius = blurRadius,
                    ShadowDepth = 0,
                    Opacity = 0.95
                }
            };

            TextOptions.SetTextFormattingMode(block, TextFormattingMode.Ideal);
            block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

            double pad = Math.Ceiling(blurRadius) + 6.0;
            double spriteWidth = block.DesiredSize.Width + (2 * pad);
            double spriteHeight = block.DesiredSize.Height + (2 * pad);

            var canvas = new Canvas { Width = spriteWidth, Height = spriteHeight };
            Canvas.SetLeft(block, pad);
            Canvas.SetTop(block, pad);
            canvas.Children.Add(block);
            canvas.Measure(new Size(spriteWidth, spriteHeight));
            canvas.Arrange(new Rect(0, 0, spriteWidth, spriteHeight));

            var bitmap = new RenderTargetBitmap(
                Math.Max(1, (int)Math.Ceiling(spriteWidth * resolution)),
                Math.Max(1, (int)Math.Ceiling(spriteHeight * resolution)),
                96.0 * resolution,
                96.0 * resolution,
                PixelFormats.Pbgra32);

            bitmap.Render(canvas);
            bitmap.Freeze();
            return bitmap;
        }

        /// <summary>Setzt zwischen jeden Buchstaben ein Leerzeichen - WPF kennt keine Sperrschrift.</summary>
        private static string Spread(string text, string gap) => string.Join(gap, text.ToCharArray());

        private static double Saturate(double value) => Math.Clamp(value, 0.0, 1.0);

        private static double EaseOut(double t) => 1.0 - ((1.0 - t) * (1.0 - t));

        private static double EaseInOut(double t) => t * t * (3.0 - (2.0 * t));

        /// <summary>Schwingt kurz über das Ziel hinaus - das gibt dem Einschlag Wucht.</summary>
        private static double EaseOutBack(double t)
        {
            const double overshoot = 1.9;
            double p = t - 1.0;
            return 1.0 + (((overshoot + 1.0) * p * p * p) + (overshoot * p * p));
        }

        /// <param name="withMusic">
        /// Falsch nur beim Programmstart: Da steht das Menü schon fertig hinter dem Intro,
        /// seine Musik darf aber erst anlaufen, wenn die Blende aus dem Intro sie übernimmt.
        /// </param>
        private void ShowMenu(bool withMusic = true)
        {
            StopLoop();
            CancelDeathSequence();
            _state = ViewState.Menu;
            SetKeys(menu: true);

            // Läuft die Menümusik schon (Rückweg aus den Einstellungen), läuft sie
            // einfach weiter; nach einem Spiel oder beim Start wird sie neu angesetzt.
            if (withMusic)
            {
                // Überblenden statt schneiden. Läuft die Menümusik schon (Rückweg aus den
                // Einstellungen), tut das hier wie EnsureMusic gar nichts.
                _sounds.CrossfadeMusic(SoundBank.MenuKey, MusicFadeSeconds);
            }

            // Muss vor Reset und ResetRules laufen: Erst hier steht fest, welcher Grad
            // gerade dran ist.
            UpdateMenuForProgress();

            ResetRules();
            _clock.Reset();
            _lastLevel = 1;
            _stage = EscalationStage.Normal;
            ApplyPalette();

            Render(0.0);
            UpdateHud();

            Overlay.Background = OverlayStrong;
            ShowOnlyPanel(MenuPanel);

            if (_diagnosticsVisible)
            {
                StartLoop();
            }
        }

        /// <summary>Startet, was im Menü angewählt ist - Modus samt Endlos-Schalter.</summary>
        private void StartGame()
        {
            CancelDeathSequence();

            TakeSelection();
            _state = ViewState.Running;
            SetKeys(menu: false);
            _lastLevel = 1;

            _stage = EscalationStage.Normal;
            ResetRules();
            ApplyPalette();
            HardcoreBanner.Opacity = 0;

            _recordAtStart = _highScores.GetHighScore(ScoreKey);
            _recordAnnounced = false;
            _fastForwarded = false;
            ResetTongue();

            HideOverlay();

            UpdateHud();
            Render(0.0);

            _clock.IntervalMs = Interval;
            _clock.Reset();
            StartLoop();

            _sounds.PlayEffect(SoundEngine.EffectStart);
            _sounds.CrossfadeMusic(RoundMusic, MusicFadeSeconds);
            SetReady(_run.Arcade ? 2000 : 0);
        }

        private void TogglePause()
        {
            if (_state == ViewState.Running)
            {
                StopLoop();
                _sounds.PauseMusic();
                _turboHeld = false;
                _state = ViewState.Paused;
                PauseInfo.Text = $"{CurrentModeName}   ·   {Points} Punkte   ·   Länge {_engine.Snake.Count}";
                Render(_clock.Alpha); // zieht eine gerade ausgefahrene Zunge ein
                Overlay.Background = OverlaySoft;
                ShowOnlyPanel(PausePanel);
            }
            else if (_state == ViewState.Paused)
            {
                _state = ViewState.Running;
                HideOverlay();
                _sounds.ResumeMusic();
                StartLoop();
            }
        }

        /// <summary>Zeigt genau eine Tafel im Overlay und blendet das Overlay ein.</summary>
        private void ShowOnlyPanel(UIElement panel)
        {
            ReadySign.Visibility = Visibility.Collapsed;
            MenuPanel.Visibility = ReferenceEquals(panel, MenuPanel) ? Visibility.Visible : Visibility.Collapsed;
            PausePanel.Visibility = ReferenceEquals(panel, PausePanel) ? Visibility.Visible : Visibility.Collapsed;
            GameOverPanel.Visibility = ReferenceEquals(panel, GameOverPanel) ? Visibility.Visible : Visibility.Collapsed;
            VictoryPanel.Visibility = ReferenceEquals(panel, VictoryPanel) ? Visibility.Visible : Visibility.Collapsed;
            UnlockPanel.Visibility = ReferenceEquals(panel, UnlockPanel) ? Visibility.Visible : Visibility.Collapsed;
            SettingsPanel.Visibility = ReferenceEquals(panel, SettingsPanel) ? Visibility.Visible : Visibility.Collapsed;

            Overlay.Visibility = Visibility.Visible;
        }

        private void HideOverlay()
        {
            SetReady(_readyMs);
            Overlay.Visibility = Visibility.Collapsed;
            MenuPanel.Visibility = Visibility.Collapsed;
            PausePanel.Visibility = Visibility.Collapsed;
            GameOverPanel.Visibility = Visibility.Collapsed;
            VictoryPanel.Visibility = Visibility.Collapsed;
            UnlockPanel.Visibility = Visibility.Collapsed;
            SettingsPanel.Visibility = Visibility.Collapsed;
        }

        private void ResetRules()
        {
            _turboHeld = false;
            SetReady(0);
            _engine = _run.CreateBoard();
            _engine.WinFoodCount = _run.Arcade ? 0 : _difficulty.GoalFoodCount(_endless);
            _fastForwarded = false;
        }

        /// <summary>Färbt Schlange, Schein und Punktestand passend zum Zustand ein.</summary>
        private void ApplyPalette()
        {
            SnakePalette palette = CurrentPalette;
            RefreshBodyBrushes(_engine.Snake.Count, palette);
            ApplyGlowColor(palette.Glow);
            ApplyBoardMood(_stage);
            ApplyFoodShape();

            var accent = new SolidColorBrush(palette.Glow);
            accent.Freeze();
            ScoreText.Foreground = accent;

        }

        /// <summary>
        /// Das Spiel kippt eine Stufe höher: andere Farbe, kürzere Futterzeit,
        /// eigene Musik. Zurück geht es nicht mehr.
        /// </summary>
        private void EnterStage(EscalationStage stage)
        {
            _stage = stage;

            ApplyPalette();
            UpdateFoodLifetime();


            if (stage == EscalationStage.Cursed)
            {
                _sounds.PlayEffect(SoundEngine.EffectCursed);
                _sounds.CrossfadeMusic(RoundMusic, MusicFadeSeconds);

                HardcoreBannerTitle.Text = "VERFLUCHT";
                HardcoreBannerTitle.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x2E, 0x2E));
                HardcoreBannerGlow.Color = Color.FromRgb(0xC2, 0x14, 0x1E);
                HardcoreBannerText.Text =
                    "Finde den Grabstein im Dunkeln.";
            }
            else if (stage == EscalationStage.Impossible)
            {
                _sounds.PlayEffect(SoundEngine.EffectImpossible);
                _sounds.CrossfadeMusic(RoundMusic, MusicFadeSeconds);

                HardcoreBannerTitle.Text = "UNMÖGLICH";
                HardcoreBannerTitle.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x5B, 0x4C));
                HardcoreBannerGlow.Color = Color.FromRgb(0xFF, 0x2A, 0x1C);
                HardcoreBannerText.Text = "Die Frucht wechselt noch schneller den Platz.";
            }
            else
            {
                _sounds.PlayEffect(SoundEngine.EffectHardcore);
                _sounds.CrossfadeMusic(RoundMusic, MusicFadeSeconds);

                HardcoreBannerTitle.Text = "HARDCORE";
                HardcoreBannerTitle.Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0x8A, 0x3D));
                HardcoreBannerGlow.Color = Color.FromRgb(0xFF, 0x6A, 0x1F);
                HardcoreBannerText.Text = "Die Frucht wechselt jetzt ihren Platz.";
            }

            var fade = new DoubleAnimationUsingKeyFrames();
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(220))));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1700))));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(2400))));
            HardcoreBanner.BeginAnimation(OpacityProperty, fade);
            UpdateHud();

            Shake(DeathShakePixels * 0.6, DeathShakeMs * 0.7);
        }

        /// <summary>
        /// Rechnet die gewünschten drei Sekunden in Spielschritte um. Das Tempo ändert
        /// sich mit jedem Level, also muss die Umrechnung mitwandern.
        /// </summary>
        private void UpdateFoodLifetime()
        {
            double seconds = _stage switch
            {
                EscalationStage.Hardcore => HardcoreFoodSeconds,
                EscalationStage.Impossible => ImpossibleFoodSeconds,
                EscalationStage.Cursed => CursedFoodSeconds,
                _ => 0.0
            };

            if (seconds <= 0.0)
            {
                _engine.FoodLifetimeTicks = 0;
                return;
            }

            double intervalMs = _difficulty.IntervalFor(_engine.FoodEaten);
            _engine.FoodLifetimeTicks = Math.Max(4, (int)Math.Round(seconds * 1000.0 / intervalMs));
        }

        // ------------------------------------------------------------------
        // Bildschleife: feste Logikrate, Darstellung pro Bild
        // ------------------------------------------------------------------

        private void StartLoop()
        {
            if (_loopRunning)
            {
                return;
            }

            _loopRunning = true;
            _lastRenderingTime = TimeSpan.MinValue;
            _frameWatch.Restart();
            CompositionTarget.Rendering += OnFrame;
        }

        private void StopLoop()
        {
            if (!_loopRunning)
            {
                return;
            }

            _loopRunning = false;
            CompositionTarget.Rendering -= OnFrame;
        }

        /// <summary>
        /// Wird von WPF einmal pro Bild aufgerufen. Erst holt die Logik ihre fälligen
        /// Schritte nach, dann werden die Effekte weitergerechnet, zum Schluss wird
        /// die Schlange an ihrer Zwischenposition gezeichnet.
        /// </summary>
        private void OnFrame(object? sender, EventArgs e)
        {
            // Die Stoppuhr sagt nur, wann dieser Handler dran war - das schwankt von
            // Bild zu Bild, auch wenn der Monitor stur im Takt bleibt. Für die Bewegung
            // zählt allein die Bildschirmuhr von WPF (RenderingTime): Sie ist an den
            // Takt der Ausgabe gekoppelt. Mit der Stoppuhr gerechnet, springt die
            // Schlange mal 7 und mal 3 Pixel - das ist genau das Mikroruckeln.
            double handlerMs = _frameWatch.Elapsed.TotalMilliseconds;
            _frameWatch.Restart();

            double elapsedMs;
            if (e is RenderingEventArgs rendering)
            {
                TimeSpan now = rendering.RenderingTime;

                // WPF kann das Ereignis innerhalb eines Bildes mehrfach auslösen - dann
                // stimmt die Renderzeit überein, und das zweite Mal ist nichts zu tun.
                if (now == _lastRenderingTime)
                {
                    return;
                }

                elapsedMs = _lastRenderingTime == TimeSpan.MinValue
                    ? 0.0
                    : (now - _lastRenderingTime).TotalMilliseconds;
                _lastRenderingTime = now;
            }
            else
            {
                elapsedMs = handlerMs;
            }

            if (_diagnosticsVisible)
            {
                _frameStats.Add(elapsedMs, handlerMs);
                _diagnosticsDueMs -= elapsedMs;
                if (_diagnosticsDueMs <= 0.0)
                {
                    _diagnosticsDueMs = 500.0;
                    UpdateDiagnosticsText();
                }
            }

            if (_state == ViewState.Running)
            {
                double available = elapsedMs;
                if (_readyMs > 0)
                {
                    available = Math.Max(0, elapsedMs - _readyMs);
                    SetReady(_readyMs - elapsedMs);
                }
                _clock.Accumulate(available);
                while (_clock.TakeStep())
                {
                    if (!RunStep())
                    {
                        break;
                    }
                }
            }

            if (_state is ViewState.Running or ViewState.GameOver or ViewState.Intro or ViewState.Unlocked)
            {
                UpdateEffects(elapsedMs);
                UpdateBites(elapsedMs);
            }

            if (_state == ViewState.Intro)
            {
                UpdateIntro(elapsedMs);
                return;
            }

            if (_state == ViewState.Running)
            {
                UpdateTongue(elapsedMs);
                Render(_clock.Alpha);
            }
            else if (!_diagnosticsVisible && (_state is not (ViewState.GameOver or ViewState.Unlocked) || !EffectsActive))
            {
                // Auf Ergebnistafeln nur die letzten Funken auslaufen lassen. In der Pause
                // bleiben laufende Effekte stehen, auch nach dem Ausschalten der Messanzeige.
                StopLoop();
            }
        }

        /// <summary>Genau ein Logikschritt samt Folgen. False, wenn das Spiel damit endet.</summary>
        private bool RunStep()
        {
            if (_state != ViewState.Running || _engine.IsFinished) return false;
            int interval = (int)_clock.IntervalMs;
            if (!_run.Advance(interval))
            {
                EndGame(won: true);
                return false;
            }

            Fruit eaten = CurrentFruit;
            StepResult result = _engine.Step();
            if (result == StepResult.Died)
            {
                BeginDeath();
                return false;
            }

            if (result is StepResult.Ate or StepResult.Won)
            {
                _run.Eat(_engine.FoodEaten);
                OnAte(eaten, interval, result == StepResult.Won);
            }
            else
            {
                if (_engine.FoodRelocated) PopFood();
                if (_engine.FoodLifetimeTicks > 0) UpdateLifetime();
            }

            if (_run.Arcade)
            {
                _clock.IntervalMs = _run.NextInterval(_engine.FoodEaten, _turboHeld);
                UpdateArcadeHud();
            }
            if (result == StepResult.Won || _run.TimeUp)
            {
                EndGame(won: true);
                return false;
            }

            return true;
        }

        private void OnAte(Fruit eaten, int interval, bool won)
        {
            if (eaten == Fruit.Grave) _sounds.PlayEffect(SoundEngine.EffectCursedEat);
            else if (eaten == Fruit.Star) _sounds.PlayEffect(SoundEngine.EffectStar);
            else if (_run.Chain == 3) _sounds.PlayEffect(SoundEngine.EffectChain);
            else _sounds.PlayBite((int)eaten);

            bool record = !_fastForwarded && !_recordAnnounced && _recordAtStart > 0 && Points > _recordAtStart;
            if (record && !won)
            {
                _recordAnnounced = true;
                _sounds.PlayEffect(CursedStage ? SoundEngine.EffectCursedRecord : SoundEngine.EffectRecord);
            }

            int level = CurrentLevel;
            if (!won && level > _lastLevel)
            {
                _lastLevel = level;
                EscalationStage stage = _difficulty.StageFor(_engine.FoodEaten);
                if (stage > _stage) EnterStage(stage);
                else if (!_run.Arcade && !record)
                    _sounds.PlayEffect(CursedStage ? SoundEngine.EffectCursedLevelUp : SoundEngine.EffectLevelUp);
            }

            _clock.IntervalMs = Interval;
            UpdateFoodLifetime();
            RefreshBodyBrushes(_engine.Snake.Count, CurrentPalette);
            UpdateHud();
            if (!won)
            {
                StartBite(eaten, interval);
                PopFood();
            }
        }

        /// <summary>
        /// Der Tod bekommt seinen Moment: Beben, Funken, ein Aufblitzen der Schlange -
        /// und erst danach die Tafel. Tastendrücke wirken sofort, die Tafel wird
        /// dann einfach nicht mehr gezeigt.
        /// </summary>
        private void BeginDeath()
        {
            _state = ViewState.GameOver;
            _sounds.StopMusic();
            _sounds.PlayEffect(SoundEngine.EffectGameOver);

            // Sofort eintragen - wer während der Funken schon R drückt, darf
            // seinen Rekord nicht verlieren.
            _deathIsRecord = !_fastForwarded && _highScores.TrySubmit(ScoreKey, Points);

            SnakePalette palette = CurrentPalette;
            GridPoint head = _engine.Head;
            double centerX = (head.X * CellSize) + (CellSize / 2.0);
            double centerY = (head.Y * CellSize) + (CellSize / 2.0);

            Shake(DeathShakePixels, DeathShakeMs);
            SpawnParticles(centerX, centerY, DeathParticleCount, 120.0, 460.0, 780.0, 4.0, 9.0,
                new[] { palette.Head, palette.Glow, palette.Tail, Colors.White }, ParticleGravity);

            // Kurzes Aufblitzen, danach wird die Schlange grau.
            var flash = new DoubleAnimationUsingKeyFrames();
            flash.KeyFrames.Add(new DiscreteDoubleKeyFrame(0.15, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            flash.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(70))));
            flash.KeyFrames.Add(new DiscreteDoubleKeyFrame(0.15, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(140))));
            flash.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(210))));
            flash.KeyFrames.Add(new DiscreteDoubleKeyFrame(0.15, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(280))));
            flash.KeyFrames.Add(new DiscreteDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(350))));
            flash.FillBehavior = FillBehavior.Stop;
            if (!_settings.ReducedMotion) SnakeCanvas.BeginAnimation(OpacityProperty, flash);

            _overlayDueMs = _settings.ReducedMotion ? 180 : DeathOverlayDelayMs;
            Render(0.0);
        }

        /// <summary>Bricht den Todesmoment ab, wenn schon neu gestartet oder ins Menü gewechselt wird.</summary>
        private void CancelDeathSequence()
        {
            _overlayDueMs = -1.0;
            _shakeRemainingMs = 0.0;
            _boardShake.X = 0.0;
            _boardShake.Y = 0.0;
            SnakeCanvas.BeginAnimation(OpacityProperty, null);
            SnakeCanvas.Opacity = 1.0;
            ClearParticles();
            ResetBites();
            HardcoreBanner.BeginAnimation(OpacityProperty, null);
            HardcoreBanner.Opacity = 0;

        }

        private void EndGame(bool won)
        {
            _state = ViewState.GameOver;
            ResetBites();
            _overlayDueMs = -1.0;
            _sounds.StopMusic();

            bool isRecord = won
                ? !_fastForwarded && _highScores.TrySubmit(ScoreKey, Points)
                : _deathIsRecord;

            if (_engine.Ending == EndCause.Goal)
            {
                // Beim ersten Mal ist das ein großer Moment: Klassisch bzw. Erweitert
                // ist frei, nach Erweitert kommt der DANKE-Screen mit Krone - und für den
                // geschafften Modus Endlos. Wer einen geschafften Modus noch einmal ohne
                // Endlos spielt, bekommt nur die kurze Ziel-Tafel.
                bool first = !_fastForwarded && _settings.RecordGoal(_mode);
                if (first)
                {
                    _settings.Save();
                }

                if (first && _mode == ProgressStage.Advanced)
                {
                    ShowVictory(isRecord);
                }
                else if (first)
                {
                    ShowUnlocked();
                }
                else
                {
                    ShowGoalReached(isRecord);
                }

                return;
            }

            if (won)
            {
                _sounds.PlayEffect(SoundEngine.EffectVictory);
                SetEndTitle(_engine.Ending == EndCause.BoardFull ? "FELD GEFÜLLT" : "ZEIT UM", NeonArt.Ink("7DFFE3"));
                Render(1.0);
            }
            else
            {
                SetEndTitle("GAME OVER", (Color)FindResource("DangerColor"));
                RefreshBodyBrushes(_engine.Snake.Count, PaletteDead);
                ApplyGlowColor(PaletteDead.Glow);
                Render(0.0);
            }
            UpdateHud();
            GameOverScoreText.Text = $"{Points} Punkte";
            NewRecordText.Visibility = isRecord ? Visibility.Visible : Visibility.Collapsed;

            string reason = _engine.Ending switch
            {
                EndCause.Wall => "Am Rand der Arena gelandet.",
                EndCause.Obstacle => "Mit einem Block kollidiert.",
                EndCause.SelfCollision => "In den eigenen Körper gefahren.",
                EndCause.BoardFull => "Alle freien Felder belegt. Perfekt!",
                _ => "Die Zeit ist abgelaufen."
            };
            string detail = _run.Arcade
                ? $"Früchte  {_engine.FoodEaten}  ·  Längste Serie  {_run.BestChain}  ·  Sterne  {_run.Stars}"
                : $"Länge {_engine.Snake.Count}  ·  Level {CurrentLevel}";
            GameOverDetailText.Text = $"{CurrentModeName}  ·  {reason}\n{detail}\n" +
                (_fastForwarded ? "Testlauf ohne Wertung" : $"Rekord  {_highScores.GetHighScore(ScoreKey)}");

            Overlay.Background = OverlayEnd;
            ShowOnlyPanel(GameOverPanel);
        }

        /// <summary>
        /// Ein schon geschaffter Modus noch einmal bis zum Ziel gespielt, ohne Endlos:
        /// keine große Tafel mehr, nur Punkte, Rekord und weiter. Die Schlange bleibt in
        /// ihren Farben - sie hat nicht verloren.
        /// </summary>
        private void ShowGoalReached(bool isRecord)
        {
            _sounds.PlayEffect(SoundEngine.EffectVictory);

            Render(0.0);
            UpdateHud();

            SetEndTitle("ZIEL ERREICHT", (Color)FindResource("AccentColor"));
            GameOverScoreText.Text = $"{_engine.Score} Punkte";
            NewRecordText.Visibility = isRecord ? Visibility.Visible : Visibility.Collapsed;
            GameOverDetailText.Text =
                $"Level {_difficulty.WinLevel} in {_difficulty.Subtitle} geschafft · Länge {_engine.Snake.Count}"
                + (_fastForwarded ? " · vorgespult, kein Highscore" : string.Empty)
                + $"\nHighscore in diesem Modus: {_highScores.GetHighScore(_difficulty.Key)}"
                + (_fastForwarded ? "\nTestlauf ohne Freischaltung." : "\nIm Menü kannst du jetzt endlos spielen.");

            Overlay.Background = OverlayEnd;
            ShowOnlyPanel(GameOverPanel);
        }

        /// <summary>Überschrift der Endtafel: GAME OVER in Rot oder ZIEL ERREICHT in Türkis.</summary>
        private void SetEndTitle(string text, Color color)
        {
            GameOverTitle.Text = text;
            GameOverTitle.Foreground = new SolidColorBrush(color);
            GameOverTitleGlow.Color = color;
        }

        /// <summary>
        /// Tutorial oder Klassisch zum ersten Mal geschafft: dieselbe Fanfare wie beim
        /// Durchspielen. Der nächste Modus ist frei und schon angewählt, der geschaffte
        /// bleibt spielbar - jetzt auch endlos. Von hier führt jede Taste ins Menü.
        /// </summary>
        private void ShowUnlocked()
        {
            _state = ViewState.Unlocked;
            _sounds.PlayEffect(SoundEngine.EffectVictory);

            Difficulty done = _difficulty;
            Difficulty next = _settings.SelectedDifficulty;
            UnlockHeadline.Text = $"{next.Subtitle} ist freigeschaltet.";
            UnlockDetailText.Text =
                $"{_engine.Score} Punkte · Länge {_engine.Snake.Count} · Level {done.WinLevel} in {done.Subtitle} geschafft.\n"
                + $"Jetzt kannst du {done.Subtitle} auch endlos spielen und deinen Rekord verbessern.";

            Render(0.0);
            UpdateHud();

            Overlay.Background = OverlayStrong;
            ShowOnlyPanel(UnlockPanel);

            AnimateAward(UnlockPanel, UnlockTitleScale);
        }

        /// <summary>
        /// Durchgespielt: die einzige Tafel des Spiels, die man nur einmal zu sehen
        /// bekommt. Die Schlange bleibt in ihren Farben - sie hat nicht verloren.
        /// Nur der letzte Modus der Kette kommt hier an, deshalb fällt hier auch die Krone.
        /// </summary>
        private void ShowVictory(bool isRecord)
        {
            _state = ViewState.Unlocked;
            _sounds.PlayEffect(SoundEngine.EffectVictory);

            // Die einzige Auszeichnung des Spiels: Ab jetzt trägt die Schlange im Logo
            // eine Krone. Hierher kommt nur der erste Sieg, also immer mit Auftritt.
            PutOnCrown();

            Render(0.0);
            UpdateHud();

            VictoryDetailText.Text =
                $"{_engine.Score} Punkte · Länge {_engine.Snake.Count} · {_engine.FoodEaten} Früchte\n"
                + $"Du hast Level {_difficulty.WinLevel} in Erweitert geschafft. Die Krone gehört dir.\n"
                + "In Endlos kannst du jetzt so lange in Verflucht bleiben, wie du durchhältst.";
            VictoryRecordText.Visibility = isRecord ? Visibility.Visible : Visibility.Collapsed;

            Overlay.Background = OverlayStrong;
            ShowOnlyPanel(VictoryPanel);

            AnimateAward(VictoryPanel, VictoryThanksScale);
        }

        private void AnimateAward(UIElement panel, ScaleTransform scale)
        {
            if (_settings.ReducedMotion)
            {
                panel.BeginAnimation(OpacityProperty, null);
                scale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                return;
            }

            // Dieselbe Kurve wie beim Einschlag im Vorspann.
            var pop = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.HoldEnd };
            pop.KeyFrames.Add(new LinearDoubleKeyFrame(0.55, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            pop.KeyFrames.Add(new SplineDoubleKeyFrame(
                1.0,
                KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(620)),
                new KeySpline(0.12, 1.4, 0.30, 1.0)));
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);

            var fade = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.HoldEnd };
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(0.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            fade.KeyFrames.Add(new LinearDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(420))));
            panel.BeginAnimation(OpacityProperty, fade);
        }

        // ------------------------------------------------------------------
        // Juice: Beben, Funken, Ringe, Pops
        // ------------------------------------------------------------------

        private bool EffectsActive => _bites.Count > 0 || _shakeRemainingMs > 0.0 || _overlayDueMs >= 0.0 || _particles.Count > 0;

        private void Shake(double pixels, double durationMs)
        {
            // Die Angaben gelten für 32-Pixel-Zellen; das Beben wächst mit dem Feld.
            if (_settings.ReducedMotion) return;
            pixels *= Scale;

            // Ein stärkeres Beben löst ein schwächeres ab, nie umgekehrt.
            if (_shakeRemainingMs > 0.0 && _shakeAmplitude * (_shakeRemainingMs / _shakeTotalMs) > pixels)
            {
                return;
            }

            _shakeAmplitude = pixels;
            _shakeTotalMs = durationMs;
            _shakeRemainingMs = durationMs;
        }

        /// <summary>Rechnet Beben, Funken und die Wartezeit bis zur Tafel um ein Bild weiter.</summary>
        private void UpdateEffects(double elapsedMs)
        {
            if (_shakeRemainingMs > 0.0)
            {
                _shakeRemainingMs -= elapsedMs;
                if (_shakeRemainingMs <= 0.0)
                {
                    _shakeRemainingMs = 0.0;
                    _boardShake.X = 0.0;
                    _boardShake.Y = 0.0;
                }
                else
                {
                    double strength = _shakeAmplitude * (_shakeRemainingMs / _shakeTotalMs);
                    _boardShake.X = ((_fx.NextDouble() * 2.0) - 1.0) * strength;
                    _boardShake.Y = ((_fx.NextDouble() * 2.0) - 1.0) * strength;
                }
            }

            if (_particles.Count > 0)
            {
                double dt = elapsedMs / 1000.0;
                for (int i = _particles.Count - 1; i >= 0; i--)
                {
                    Particle particle = _particles[i];
                    particle.LifeMs -= elapsedMs;

                    if (!particle.Alive)
                    {
                        particle.Shape.Visibility = Visibility.Collapsed;
                        _particles.RemoveAt(i);
                        continue;
                    }

                    particle.VelocityY += particle.Gravity * dt;
                    particle.X += particle.VelocityX * dt;
                    particle.Y += particle.VelocityY * dt;

                    double life = particle.LifeMs / particle.TotalLifeMs;
                    double size = particle.Size * (0.35 + (0.65 * life));

                    particle.Shape.Width = size;
                    particle.Shape.Height = size;
                    particle.Shape.Opacity = life;
                    Canvas.SetLeft(particle.Shape, particle.X - (size / 2.0));
                    Canvas.SetTop(particle.Shape, particle.Y - (size / 2.0));
                }
            }

            if (_overlayDueMs >= 0.0)
            {
                _overlayDueMs -= elapsedMs;
                if (_overlayDueMs < 0.0)
                {
                    _overlayDueMs = -1.0;
                    EndGame(won: false);
                }
            }
        }

        private void SpawnParticles(
            double centerX,
            double centerY,
            int count,
            double minSpeed,
            double maxSpeed,
            double lifeMs,
            double minSize,
            double maxSize,
            Color[] colors,
            double gravity)
        {
            // Geschwindigkeiten, Größen und Schwerkraft sind für 32-Pixel-Zellen
            // gedacht - auf einem großen Feld fliegen die Funken entsprechend weiter.
            double scale = Scale;
            minSpeed *= scale;
            maxSpeed *= scale;
            minSize *= scale;
            if (_settings.ReducedMotion) return;
            maxSize *= scale;
            gravity *= scale;

            for (int i = 0; i < count; i++)
            {
                if (_particles.Count >= MaxParticles)
                {
                    return;
                }

                Ellipse shape = TakeParticleShape();
                double angle = _fx.NextDouble() * Math.PI * 2.0;
                double speed = minSpeed + (_fx.NextDouble() * (maxSpeed - minSpeed));
                double life = lifeMs * (0.6 + (0.4 * _fx.NextDouble()));

                var brush = new SolidColorBrush(colors[_fx.Next(colors.Length)]);
                brush.Freeze();
                shape.Fill = brush;
                shape.Visibility = Visibility.Visible;

                _particles.Add(new Particle
                {
                    Shape = shape,
                    X = centerX,
                    Y = centerY,
                    VelocityX = Math.Cos(angle) * speed,
                    VelocityY = (Math.Sin(angle) * speed) - (gravity * 0.12),
                    Size = minSize + (_fx.NextDouble() * (maxSize - minSize)),
                    LifeMs = life,
                    TotalLifeMs = life,
                    Gravity = gravity
                });
            }
        }

        /// <summary>Holt eine unbenutzte Form aus dem Canvas oder legt eine neue an.</summary>
        private Ellipse TakeParticleShape()
        {
            foreach (UIElement child in ParticleCanvas.Children)
            {
                if (child is Ellipse candidate && candidate.Visibility == Visibility.Collapsed)
                {
                    return candidate;
                }
            }

            var shape = new Ellipse { Visibility = Visibility.Collapsed, IsHitTestVisible = false };
            ParticleCanvas.Children.Add(shape);
            return shape;
        }

        private void ClearParticles()
        {
            foreach (Particle particle in _particles)
            {
                particle.Shape.Visibility = Visibility.Collapsed;
            }

            _particles.Clear();
        }

        // ------------------------------------------------------------------
        // Messanzeige (F3) und Scheineffekte (F4) - zum Eingrenzen von Rucklern
        // ------------------------------------------------------------------

        private void ToggleDiagnostics()
        {
            _diagnosticsVisible = !_diagnosticsVisible;
            DiagText.Visibility = _diagnosticsVisible ? Visibility.Visible : Visibility.Collapsed;
            _diagnosticsDueMs = 0.0;

            if (_diagnosticsVisible)
            {
                UpdateDiagnosticsText();
                if (!_loopRunning)
                {
                    // Auch im Menü messen können - die Schleife läuft dann nur fürs Zählen.
                    StartLoop();
                }
            }
        }

        private void UpdateDiagnosticsText()
        {
            int tier = RenderCapability.Tier >> 16;
            double dpiScale = PresentationSource.FromVisual(this)?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;

            DiagText.Text =
                _frameStats.Describe() + "\n"
                + $"Render-Tier {tier} (2 = Grafikkarte, 0 = Software) · DPI ×{dpiScale:0.00} · Schritt {_clock.IntervalMs:0} ms"
                + $" · Scheineffekte {(_effectsEnabled ? "an" : "aus")} (F4) · F3 schließt\n"
                + $"L = 5 Level vorspulen (nur Kampagne, ohne Wertung){(_fastForwarded ? " · vorgespult" : string.Empty)}\n"
                + $"Bühne {Stage.ActualWidth:0}×{Stage.ActualHeight:0} · Zelle {_cellSize:0} px · Feld {Columns * _cellSize:0}×{Rows * _cellSize:0}"
                + $" · {(_fullscreen ? "Vollbild" : "Fenster")} (F11)";
        }

        /// <summary>
        /// Blendet alle Schein-Bilder aus (A/B-Vergleich). Seit die Scheine Sprites sind,
        /// dürfte das keinen messbaren Unterschied mehr machen - wenn doch, ist das die
        /// erste Spur.
        /// </summary>
        private void ToggleEffects()
        {
            _effectsEnabled = !_effectsEnabled;
            BoardGlow.Visibility = _effectsEnabled ? Visibility.Visible : Visibility.Collapsed;
            Render(_state == ViewState.Running ? _clock.Alpha : 0.0);

            if (_diagnosticsVisible)
            {
                UpdateDiagnosticsText();
            }
        }

        // ------------------------------------------------------------------
        // Darstellung
        // ------------------------------------------------------------------

        /// <summary>
        /// Zeichnet Schlange und Futter. <paramref name="alpha"/> sagt, wie weit der
        /// laufende Schritt ist: 0 = alle Segmente auf ihrem vorherigen Feld,
        /// 1 = alle auf dem neuen. Ein Segment, das durch die Wand geht, bekommt
        /// ein Spiegelbild auf der Gegenseite, damit es dort schon hereinkommt,
        /// während es hier noch hinausgleitet.
        /// </summary>
        private void Render(double alpha)
        {
            IReadOnlyList<GridPoint> snake = _engine.Snake;
            IReadOnlyList<GridPoint> previous = _engine.PreviousSnake;
            EnsureSegments(snake.Count);

            double boardWidth = Columns * CellSize;
            double boardHeight = Rows * CellSize;
            int ghostsUsed = 0;
            bool headGhostUsed = false;
            double headAngle = HeadAngle(_engine.CurrentDirection);
            if (_state is ViewState.Running or ViewState.Paused && previous.Count > 1)
            {
                var old = GridMotion.Between(previous[1], previous[0], Columns, Rows);
                double start = SegmentAngle(0, old, previous);
                headAngle = TurnTowards(start, headAngle, EaseOut(Saturate(alpha * 1.65)));
            }
            double tongue = _settings.ReducedMotion ? 0 : TongueExtension;

            for (int i = 0; i < snake.Count; i++)
            {
                GridMotion motion = i < previous.Count
                    ? GridMotion.Between(previous[i], snake[i], Columns, Rows)
                    : GridMotion.Stay(snake[i]);

                (double cellX, double cellY) = motion.At(alpha);
                double left = (cellX * CellSize) + (SegmentGap / 2.0);
                double top = (cellY * CellSize) + (SegmentGap / 2.0);

                // Auch die Schuppen folgen der Bewegungsrichtung.
                Piece piece = PieceFor(i, snake.Count);
                double angle = piece == Piece.Head ? headAngle : SegmentAngle(i, motion, snake);
                if (i > 0)
                {
                    var toward = GridMotion.Between(snake[i], snake[i - 1], Columns, Rows);
                    angle = TurnTowards(angle, SegmentAngle(i, toward, snake), EaseInOut(alpha));
                }
                Geometry shape = _pieceShapes[(int)piece];

                Path part = _segments[i];
                part.Visibility = i == 0 ? Visibility.Collapsed : Visibility.Visible;
                part.Data = shape;
                part.Fill = _bodyBrushes[Math.Min(i, _bodyBrushes.Length - 1)];
                _segmentTurns[i].Angle = angle;

                // Verschieben per Transform statt Canvas.Left/Top: kein Layout-Durchlauf
                // pro Bild, keine Rundung auf ganze Pixel - die Bewegung bleibt subpixelgenau.
                TranslateTransform offset = _segmentOffsets[i];
                offset.X = left;
                offset.Y = top;

                // Der Schein hat dieselbe Form und liegt um den Sprite-Rand versetzt darunter.
                Image glow = _segmentGlows[i];
                glow.Visibility = _effectsEnabled ? Visibility.Visible : Visibility.Collapsed;
                glow.Source = _pieceGlows[(int)piece];
                glow.Tag = piece;
                _segmentGlowTurns[i].Angle = angle;
                TranslateTransform glowOffset = _segmentGlowOffsets[i];
                glowOffset.X = left - _segmentSpritePad;
                glowOffset.Y = top - _segmentSpritePad;

                glow.Opacity = _run.Boosting && !_settings.ReducedMotion && i > 0
                    ? .42 + .58 * (.5 + .5 * Math.Cos(_phase * 30 - i * .85)) : 1;
                if (i == 0)
                {
                    PlaceHead(_head, left, top, headAngle, part.Fill, tongue);
                }

                if (motion.CrossesEdge(Columns, Rows))
                {
                    int ghostIndex = ghostsUsed++;
                    Path ghost = EnsureGhost(ghostIndex);
                    ghost.Visibility = i == 0 ? Visibility.Collapsed : Visibility.Visible;
                    ghost.Data = shape;
                    ghost.Fill = part.Fill;
                    _ghostTurns[ghostIndex].Angle = angle;

                    double shiftX = motion.ToX > Columns - 1 ? -boardWidth : motion.ToX < 0 ? boardWidth : 0.0;
                    double shiftY = motion.ToY > Rows - 1 ? -boardHeight : motion.ToY < 0 ? boardHeight : 0.0;
                    TranslateTransform ghostOffset = _ghostOffsets[ghostIndex];
                    ghostOffset.X = left + shiftX;
                    ghostOffset.Y = top + shiftY;

                    // Der Kopf kommt samt Augen auf der Gegenseite herein.
                    if (i == 0)
                    {
                        PlaceHead(_headGhost, left + shiftX, top + shiftY, headAngle, part.Fill, tongue);
                        headGhostUsed = true;
                    }

                    Image ghostGlow = _ghostGlows[ghostIndex];
                    ghostGlow.Visibility = _effectsEnabled ? Visibility.Visible : Visibility.Collapsed;
                    ghostGlow.Source = glow.Source;
                    ghostGlow.Opacity = glow.Opacity;
                    ghostGlow.Tag = piece;
                    _ghostGlowTurns[ghostIndex].Angle = angle;
                    TranslateTransform ghostGlowOffset = _ghostGlowOffsets[ghostIndex];
                    ghostGlowOffset.X = left + shiftX - _segmentSpritePad;
                    ghostGlowOffset.Y = top + shiftY - _segmentSpritePad;
                }
            }

            for (int i = snake.Count; i < _segments.Count; i++)
            {
                _segments[i].Visibility = Visibility.Collapsed;
                _segmentGlows[i].Visibility = Visibility.Collapsed;
            }

            for (int i = ghostsUsed; i < _ghosts.Count; i++)
            {
                _ghosts[i].Visibility = Visibility.Collapsed;
                _ghostGlows[i].Visibility = Visibility.Collapsed;
            }

            if (!headGhostUsed)
            {
                _headGhost.Root.Visibility = Visibility.Collapsed;
            }

            RenderFood();
            DrawSpine(snake.Count);
            DrawBellyWave(snake.Count);
        }

        private static double TurnTowards(double from, double to, double t) =>
            from + Math.IEEERemainder(to - from, 360) * t;

        private void PlaceHead(HeadVisual head, double left, double top, double angle, Brush fill, double tongue)
        {
            head.Shape.Fill = fill;
            head.Turn.Angle = angle;
            head.Offset.X = left;
            head.Offset.Y = top;
            head.Root.Visibility = Visibility.Visible;

            bool snapping = _state == ViewState.Running && !_settings.ReducedMotion &&
                ((_engine.HasFood && _engine.NextHead(_engine.Head, _engine.CurrentDirection) == _engine.Food)
                 || (_bites.Count > 0 && !_bites[^1].Swallowed));
            head.Jaw.Visibility = snapping ? Visibility.Visible : Visibility.Collapsed;
            head.Tongue.Visibility = !snapping && tongue > 0.0 ? Visibility.Visible : Visibility.Collapsed;
            head.TongueSlide.X = -(1.0 - tongue) * TongueReach * (CellSize - SegmentGap);
        }

        /// <summary>
        /// Richtung eines Segments als Drehwinkel: wohin es gerade gleitet. Steht es
        /// (die Schlange wächst gerade), zeigt es zum Segment davor.
        /// </summary>
        private static double SegmentAngle(int index, GridMotion motion, IReadOnlyList<GridPoint> snake)
        {
            double dx = motion.ToX - motion.FromX;
            double dy = motion.ToY - motion.FromY;

            if (dx == 0.0 && dy == 0.0 && index > 0)
            {
                dx = Unwrap(snake[index - 1].X - snake[index].X);
                dy = Unwrap(snake[index - 1].Y - snake[index].Y);
            }

            return dx > 0.0 ? 0.0 : dx < 0.0 ? 180.0 : dy > 0.0 ? 90.0 : dy < 0.0 ? -90.0 : 0.0;

            // Nachbarn über die Wand hinweg liegen rechnerisch ein ganzes Feld weit weg.
            static double Unwrap(int delta) => delta > 1 ? -1.0 : delta < -1 ? 1.0 : delta;
        }

        /// <summary>Wie weit die Zunge gerade draußen ist: 0 = drin, 1 = ganz draußen.</summary>
        private double TongueExtension => _state == ViewState.Running && _tongueFlickMs >= 0.0
            ? Math.Sin(Math.PI * Math.Clamp(_tongueFlickMs / TongueFlickMs, 0.0, 1.0))
            : 0.0;

        /// <summary>Zählt bis zum nächsten Züngeln herunter und spielt es ab.</summary>
        private void UpdateTongue(double elapsedMs)
        {
            if (_tongueFlickMs >= 0.0)
            {
                _tongueFlickMs += elapsedMs;
                if (_tongueFlickMs >= TongueFlickMs)
                {
                    ResetTongue();
                }

                return;
            }

            _tongueWaitMs -= elapsedMs;
            if (_tongueWaitMs <= 0.0)
            {
                _tongueFlickMs = 0.0;
            }
        }

        /// <summary>Zunge rein, nächstes Züngeln in zwei bis vier Sekunden.</summary>
        private void ResetTongue()
        {
            _tongueFlickMs = -1.0;
            _tongueWaitMs = TongueMinWaitMs + (_fx.NextDouble() * (TongueMaxWaitMs - TongueMinWaitMs));
        }

        /// <summary>Legt bei Bedarf neue Segmente an und hält sie danach vor.</summary>
        private void EnsureSegments(int required)
        {
            while (_segments.Count < required)
            {
                Path part = CreatePart(out TranslateTransform offset, out RotateTransform turn);
                _segments.Add(part);
                _segmentOffsets.Add(offset);
                _segmentTurns.Add(turn);
                SnakeCanvas.Children.Insert(0, part);

                _segmentGlows.Add(CreateGlowImage(out TranslateTransform glowOffset, out RotateTransform glowTurn));
                _segmentGlowOffsets.Add(glowOffset);
                _segmentGlowTurns.Add(glowTurn);
            }
        }

        /// <summary>Spiegelbilder für Segmente, die gerade durch eine Wand gehen.</summary>
        private Path EnsureGhost(int index)
        {
            while (_ghosts.Count <= index)
            {
                Path part = CreatePart(out TranslateTransform offset, out RotateTransform turn);
                part.Visibility = Visibility.Collapsed;
                _ghosts.Add(part);
                _ghostOffsets.Add(offset);
                _ghostTurns.Add(turn);
                SnakeCanvas.Children.Insert(0, part);

                _ghostGlows.Add(CreateGlowImage(out TranslateTransform glowOffset, out RotateTransform glowTurn));
                _ghostGlowOffsets.Add(glowOffset);
                _ghostGlowTurns.Add(glowTurn);
            }

            return _ghosts[index];
        }

        /// <summary>Ein Stück der Schlange: erst um die eigene Mitte drehen, dann verschieben.</summary>
        private Path CreatePart(out TranslateTransform offset, out RotateTransform turn)
        {
            offset = new TranslateTransform();
            turn = new RotateTransform();

            var group = new TransformGroup();
            group.Children.Add(turn);
            group.Children.Add(offset);

            return new Path
            {
                Width = CellSize - SegmentGap,
                Height = CellSize - SegmentGap,
                Data = _pieceShapes[(int)Piece.Body],
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = group
            };
        }

        /// <summary>
        /// Farbverlauf vom hellen Kopf zum dunklen Schwanz. Die Pinsel hängen nur an
        /// der Länge, werden also nur beim Wachsen neu gebaut - nicht in jedem Bild.
        /// </summary>
        private void RefreshBodyBrushes(int length, SnakePalette palette)
        {
            if (_bodyBrushes.Length == length && _brushPalette == palette)
            {
                return;
            }

            Color head = palette.Head;
            Color tail = palette.Tail;

            var brushes = new Brush[Math.Max(1, length)];
            for (int i = 0; i < brushes.Length; i++)
            {
                double t = brushes.Length == 1 ? 0.0 : (double)i / (brushes.Length - 1);
                // 16 Abstufungen reichen auch für ein gefülltes Brett.
                int tint = (int)Math.Round(t * 15);
                var key = (palette, tint, i == 0, i % 2 == 0);
                if (!_scaleCache.TryGetValue(key, out Brush? brush))
                {
                    brush = NeonArt.ScaleBrush(Lerp(head, tail, tint / 15.0), palette.Glow,
                        i == 0, i % 2 == 0, palette == PaletteCursed);
                    _scaleCache[key] = brush;
                }
                brushes[i] = brush;
            }

            _bodyBrushes = brushes;
            _brushPalette = palette;
            _spine.Stroke = new SolidColorBrush(Lerp(palette.Tail, palette.Glow, .28));
        }

        private static Brush CreateOverlayBrush(byte alpha)
        {
            var brush = new SolidColorBrush(Color.FromArgb(alpha, 0x05, 0x0A, 0x12));
            brush.Freeze();
            return brush;
        }

        private static Color Lerp(Color from, Color to, double t)
        {
            return Color.FromRgb(
                (byte)(from.R + ((to.R - from.R) * t)),
                (byte)(from.G + ((to.G - from.G) * t)),
                (byte)(from.B + ((to.B - from.B) * t)));
        }

        /// <summary>Das Level für die Anzeige - siehe <see cref="Difficulty.DisplayLevel"/>.</summary>
        private int CurrentLevel => _difficulty.DisplayLevel(_engine.FoodEaten, _endless || _run.Arcade);

        /// <summary>Übernimmt die Auswahl aus dem Menü: Modus und Endlos-Schalter.</summary>
        private void TakeSelection()
        {
            _run = new ArcadeRun(_settings.Kind, DateOnly.FromDateTime(DateTime.Today));
            _mode = _settings.Selected;
            _difficulty = _run.Arcade ? Difficulty.Normal : GameSettings.DifficultyFor(_mode);
            _endless = !_run.Arcade && _settings.Endless;
        }

        /// <summary>
        /// Bringt das Menü auf den Stand von Fortschritt und Auswahl: was hinter START
        /// steht, der große Highscore des angewählten Modus, die Modus-Schaltflächen
        /// und der Endlos-Schalter.
        /// </summary>
        private void UpdateMenuForProgress()
        {
            TakeSelection();
            UpdateMenuRecords();
            UpdateModeBar();
            UpdateKindMenu();
        }

        /// <summary>Die Modi der Reihe nach, mit ihrer Schaltfläche.</summary>
        private (ProgressStage Mode, Button Button)[] ModeButtons => new[]
        {
            (ProgressStage.Tutorial, ModeTutorialButton),
            (ProgressStage.Classic, ModeClassicButton),
            (ProgressStage.Advanced, ModeAdvancedButton)
        };

        /// <summary>
        /// Füllt die Leiste unten im Menü. Jede Schaltfläche zeigt den Namen ihres Modus
        /// und seinen Highscore; ein geschaffter Modus trägt das Endlos-Zeichen, ein
        /// gesperrter ein Schloss. Dazu der Endlos-Schalter und eine Zeile, die sagt,
        /// was er gerade bedeutet - oder was fehlt, damit er geht.
        /// </summary>
        private void UpdateModeBar()
        {
            foreach ((ProgressStage mode, Button button) in ModeButtons)
            {
                bool open = _settings.IsUnlocked(mode);
                button.IsEnabled = open;
                button.Tag = mode == _settings.Selected ? "selected" : null;
                button.Content = BuildModeButtonContent(
                    GameSettings.DifficultyFor(mode), open, _settings.IsCompleted(mode));
            }

            bool available = _settings.EndlessAvailable;
            EndlessSwitch.IsEnabled = available;
            EndlessSwitch.IsChecked = _settings.Endless;

            Difficulty selected = _settings.SelectedDifficulty;
            EndlessHintText.Text = !available
                ? $"Endlos gibt es, sobald du {selected.Subtitle} einmal bis Level {selected.WinLevel} geschafft hast."
                : _settings.Endless
                    ? "Endlos: kein Ziel-Level - es zählt nur dein Highscore."
                    : $"Ohne Endlos endet {selected.Subtitle} mit Level {selected.WinLevel}.";

        }

        private UIElement BuildModeButtonContent(Difficulty difficulty, bool open, bool completed)
        {
            var name = new TextBlock
            {
                Text = difficulty.DisplayName,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            if (completed)
            {
                name.Inlines.Add(new Run("  \u221E") { Foreground = (Brush)FindResource("AccentBrush") });
            }

            var detail = new TextBlock
            {
                FontSize = 12,
                Foreground = (Brush)FindResource("MutedBrush"),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            };

            if (open)
            {
                detail.Text = $"Highscore {_highScores.GetHighScore(difficulty.Key)}";
            }
            else
            {
                detail.Inlines.Add(new Run("\uE72E") { FontFamily = new FontFamily("Segoe MDL2 Assets") });
                detail.Inlines.Add(new Run("  gesperrt"));
            }

            var panel = new StackPanel();
            panel.Children.Add(name);
            panel.Children.Add(detail);
            return panel;
        }

        /// <summary>Wählt einen Modus an - per Klick oder Pfeiltaste. START bleibt START.</summary>
        private void SelectMode(ProgressStage mode)
        {
            if (_state != ViewState.Menu || _run.Arcade || !_settings.Select(mode))
            {
                return;
            }

            _settings.Save();
            _sounds.PlayEffect(SoundEngine.EffectSelect);
            UpdateMenuForProgress();
            UpdateHud();
        }

        /// <summary>Eine Schaltfläche weiter nach links oder rechts, gesperrte zählen nicht.</summary>
        private void MoveSelection(int step)
        {
            if (_run.Arcade)
            {
                CycleKind(step);
                return;
            }
            var next = (ProgressStage)((int)_settings.Selected + step);
            if (_settings.IsUnlocked(next))
            {
                SelectMode(next);
            }
            else CycleKind(step);
        }

        private void ToggleEndless()
        {
            if (_state != ViewState.Menu || _run.Arcade || !_settings.SetEndless(!_settings.Endless))
            {
                return;
            }

            _settings.Save();
            _sounds.PlayEffect(SoundEngine.EffectSelect);
            UpdateMenuForProgress();
            UpdateHud();
        }

        private void ModeButton_Click(object sender, RoutedEventArgs e)
        {
            foreach ((ProgressStage mode, Button button) in ModeButtons)
            {
                if (ReferenceEquals(sender, button))
                {
                    SelectMode(mode);
                    return;
                }
            }
        }

        private void EndlessSwitch_Click(object sender, RoutedEventArgs e)
        {
            // Der Schalter kippt beim Klick von selbst; was gilt, entscheidet die Einstellung.
            if (_settings.SetEndless(EndlessSwitch.IsChecked == true))
            {
                _settings.Save();
            }

            UpdateMenuForProgress();
            UpdateHud();
        }

        /// <summary>Schriftgröße der Punktzahl im Menü.</summary>
        private const double MenuScoreFontSize = 34.0;

        /// <summary>Wie die Punktzahl im Menü aussieht: Füllung, Rand, Schein.</summary>
        private readonly record struct ScoreLook(Color Fill, Color? Stroke, Color Glow, double Blur, double Opacity);

        private static readonly ScoreLook ScoreLookPlain =
            new(Color.FromRgb(0xBC, 0xFF, 0xF7), null, Color.FromRgb(0x2D, 0xE2, 0xD5), 26.0, 0.75);

        private static readonly ScoreLook ScoreLookHardcore =
            new(Color.FromRgb(0xFF, 0xC4, 0x7A), null, Color.FromRgb(0xFB, 0x8A, 0x2E), 28.0, 0.80);

        private static readonly ScoreLook ScoreLookImpossible =
            new(Color.FromRgb(0xFF, 0x9A, 0x8F), null, Color.FromRgb(0xFF, 0x3B, 0x2F), 30.0, 0.85);

        // Verflucht: schwarz wie die Schlange. Gegen den Grund des Menüs steht die Füllung
        // bei 1,04:1 - sie ist also praktisch unsichtbar, und genau das ist der Punkt.
        // Lesbar wird die Zahl allein durch den roten Rand (3,77:1) und den Schein. Reines
        // Schwarz statt des Schlangenkopfs #2A0C10, weil der Rand sich davon stärker
        // abhebt (3,77 gegen 3,32) und der Unterschied zum Grund ohnehin keiner ist.
        private static readonly ScoreLook ScoreLookCursed =
            new(
                Color.FromRgb(0x08, 0x02, 0x04),
                Color.FromRgb(0xD1, 0x16, 0x22),
                Color.FromRgb(0xD1, 0x16, 0x22),
                34.0,
                0.95);

        /// <summary>Der Schein für Durchgespielte - dieselbe Farbe wie die Krone.</summary>
        private static readonly Color ScoreGoldGlow = Color.FromRgb(0xFF, 0xC2, 0x3A);

        /// <summary>
        /// Setzt die Punktzahl im Menü samt Aussehen. Die Zahl steht als Schriftgeometrie
        /// in einem <see cref="Path"/>, nicht in einem TextBlock: Nur so bekommt sie für
        /// die Stufe Verflucht einen Rand.
        /// </summary>
        private void UpdateMenuRecords()
        {
            int score = _highScores.GetHighScore(ScoreKey);
            ScoreLook look = LookForScore(score);

            MenuScoreShape.Data = BuildTextGeometry(
                score.ToString(CultureInfo.InvariantCulture),
                MenuScoreFontSize,
                DeviceScale);

            MenuScoreShape.Fill = new SolidColorBrush(look.Fill);
            MenuScoreShape.Stroke = look.Stroke.HasValue ? new SolidColorBrush(look.Stroke.Value) : null;
            MenuScoreShape.StrokeThickness = look.Stroke.HasValue ? 2.0 : 0.0;
            MenuScoreShape.Effect = new DropShadowEffect
            {
                Color = look.Glow,
                BlurRadius = look.Blur,
                ShadowDepth = 0,
                Opacity = look.Opacity
            };
        }

        /// <summary>
        /// Welches Aussehen zu einem Highscore gehört. Die Stufe wird aus der Punktzahl
        /// zurückgerechnet (zehn Punkte je Happen), sie steht nirgends gespeichert. In
        /// Tutorial und Klassisch gibt es keine Eskalation, dort bleibt es immer beim
        /// Türkis der Schlange.
        /// Durchgespielt färbt beim Highscore von Erweitert nicht die Zahl, sondern nur den
        /// Schein: Wer gewonnen hat, steht ohnehin tief in Verflucht, und dessen schwarze
        /// Zahl mit rotem Rand ist zu schade, um sie zu überschreiben.
        /// </summary>
        private ScoreLook LookForScore(int score)
        {
            ScoreLook look = _difficulty.StageForScore(score) switch
            {
                EscalationStage.Cursed => ScoreLookCursed,
                EscalationStage.Impossible => ScoreLookImpossible,
                EscalationStage.Hardcore => ScoreLookHardcore,
                _ => ScoreLookPlain
            };

            return _settings.Completed && _mode == ProgressStage.Advanced
                ? look with { Glow = ScoreGoldGlow, Blur = 38.0, Opacity = 1.0 }
                : look;
        }

        /// <summary>Text als Geometrie - Grundlage für eine Zahl mit Rand.</summary>
        private static Geometry BuildTextGeometry(string text, double fontSize, double pixelsPerDip)
        {
            var typeface = new Typeface(
                new FontFamily("Segoe UI"),
                FontStyles.Normal,
                FontWeights.Bold,
                FontStretches.Normal);

            var formatted = new FormattedText(
                text,
                CultureInfo.InvariantCulture,
                FlowDirection.LeftToRight,
                typeface,
                fontSize,
                Brushes.White,
                Math.Max(0.1, pixelsPerDip));

            Geometry geometry = formatted.BuildGeometry(new Point(0.0, 0.0));
            geometry.Freeze();
            return geometry;
        }

        private void UpdateSoundStatus()
        {
            SoundStatusText.Text = _sounds.IsReady ? (_sounds.IsMuted ? "Ton aus   ·   M" : "Ton an   ·   M") : _sounds.StatusText;
            SoundButton.ToolTip = _sounds.StatusText;
            UpdateMuteButton();
        }

        private void UpdateMuteButton()
        {
            if (MuteButton != null)
            {
                MuteButton.Content = _sounds.IsMuted ? "Ton einschalten" : "Ton stumm schalten";
            }
        }

        /// <summary>Überträgt die gespeicherten Lautstärken auf die Regler.</summary>
        private void LoadSettingsIntoControls()
        {
            UpdateOptions();
            _suppressSliderEvents = true;
            MusicVolumeSlider.Value = Math.Round(_settings.MusicVolume * 100.0);
            EffectVolumeSlider.Value = Math.Round(_settings.EffectVolume * 100.0);
            _suppressSliderEvents = false;

            MusicVolumeText.Text = $"{(int)Math.Round(_settings.MusicVolume * 100.0)} %";
            EffectVolumeText.Text = $"{(int)Math.Round(_settings.EffectVolume * 100.0)} %";
            UpdateMuteButton();
        }

        private void OpenSettings()
        {
            if (_state is ViewState.Settings or ViewState.Intro or ViewState.Unlocked || _overlayDueMs >= 0) return;

            if (_state == ViewState.Running)
            {
                StopLoop();
                _sounds.PauseMusic();
            }

            _turboHeld = false;
            _stateBeforeSettings = _state;
            _state = ViewState.Settings;

            LoadSettingsIntoControls();
            Overlay.Background = OverlaySoft;
            ShowOnlyPanel(SettingsPanel);
            if (IsActive) MusicVolumeSlider.Focus();
        }

        /// <summary>Schließt die Einstellungen und kehrt dahin zurück, wo man herkam.</summary>
        private void CloseSettings()
        {
            if (_state != ViewState.Settings)
            {
                return;
            }

            _settings.Save();
            if (SettingsPanel.IsKeyboardFocusWithin) Focus();
            _state = _stateBeforeSettings;
            if (_trackPreview)
            {
                if (_state == ViewState.Paused) _sounds.PauseMusic();
                if (_state == ViewState.GameOver) _sounds.StopMusic();
                _trackPreview = false;
            }

            switch (_state)
            {
                case ViewState.Running:
                    HideOverlay();
                    _sounds.ResumeMusic();
                    StartLoop();
                    break;

                case ViewState.Paused:
                    Overlay.Background = OverlaySoft;
                    ShowOnlyPanel(PausePanel);
                    break;

                case ViewState.GameOver:
                    Overlay.Background = OverlayEnd;
                    ShowOnlyPanel(GameOverPanel);
                    break;

                default:
                    ShowMenu();
                    break;
            }
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e) => OpenSettings();

        private void CloseSettingsButton_Click(object sender, RoutedEventArgs e) => CloseSettings();

        private void MuteButton_Click(object sender, RoutedEventArgs e)
        {
            _sounds.SetMuted(!_sounds.IsMuted);
            _settings.Save();
            UpdateMuteButton();
        }

        private void MusicVolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_suppressSliderEvents || MusicVolumeText == null)
            {
                return;
            }

            _sounds.SetMusicVolume(e.NewValue / 100.0);
            MusicVolumeText.Text = $"{(int)Math.Round(e.NewValue)} %";
        }

        private void EffectVolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_suppressSliderEvents || EffectVolumeText == null)
            {
                return;
            }

            _sounds.SetEffectVolume(e.NewValue / 100.0);
            EffectVolumeText.Text = $"{(int)Math.Round(e.NewValue)} %";

            // Kurze Hörprobe, aber nicht bei jedem Pixel Mausbewegung.
            DateTime now = DateTime.UtcNow;
            if (now - _lastEffectPreview > TimeSpan.FromMilliseconds(280))
            {
                _lastEffectPreview = now;
                _sounds.PreviewEffect();
            }
        }

        // ------------------------------------------------------------------
        // Eingaben
        // ------------------------------------------------------------------

        private void ContinueAfterGoal(Key key)
        {
            // Die erste Krone hat einen eigenen „Nochmal“-Knopf. Bei den beiden
            // Freischaltungen führt „Weiter“ zur Auswahl der nächsten Stufe.
            if (VictoryPanel.Visibility == Visibility.Visible && key is Key.Enter or Key.Space or Key.R)
                StartGame();
            else
                ShowMenu();
        }

        private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Im Vorspann bricht jede Taste ab - niemand will den beim zehnten Start noch sehen.
            if (_state == ViewState.Intro)
            {
                EndIntro();
                e.Handled = true;
                return;
            }

            if (e.IsRepeat && (_state != ViewState.Settings || e.Key is Key.F1 or Key.M or Key.F11 or Key.C or Key.Enter or Key.Space))
            {
                e.Handled = true;
                return;
            }
            // Tab und Pfeile den WPF-Steuerelementen überlassen. Die Leertaste
            // betätigt hier die fokussierte Schaltfläche und pausiert kein Spiel.
            if (_state == ViewState.Settings && e.Key is Key.Left or Key.Right or Key.Up or Key.Down
                or Key.Space or Key.Enter or Key.Tab) return;
            if (_state == ViewState.Unlocked && e.Key is not (Key.F11 or Key.M))
            {
                ContinueAfterGoal(e.Key);
                e.Handled = true;
                return;
            }
            if (_state == ViewState.Menu && e.Key is >= Key.D1 and <= Key.D4)
            {
                SelectKind((RunKind)(e.Key - Key.D1));
                e.Handled = true;
                return;
            }
            switch (e.Key)
            {
                case Key.LeftShift:
                case Key.RightShift:
                    _turboHeld = _state == ViewState.Running && _run.Arcade;
                    return;
                case Key.F1:
                    if (_state == ViewState.Settings) CloseSettings();
                    else OpenSettings();
                    e.Handled = true;
                    return;
                case Key.C:
                    ChangeSkin();
                    e.Handled = true;
                    return;
                case Key.Tab:
                    if (_state != ViewState.Menu) return;
                    SelectKind((RunKind)(((int)_settings.Kind + (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? 3 : 1)) % 4));
                    e.Handled = true;
                    return;
                case Key.Left:
                case Key.A:
                    if (_state == ViewState.Menu)
                    {
                        MoveSelection(-1);
                    }
                    else
                    {
                        TrySteer(Direction.Left);
                    }

                    e.Handled = true;
                    return;

                case Key.Right:
                case Key.D:
                    if (_state == ViewState.Menu)
                    {
                        MoveSelection(+1);
                    }
                    else
                    {
                        TrySteer(Direction.Right);
                    }

                    e.Handled = true;
                    return;

                case Key.E:
                    ToggleEndless();
                    e.Handled = true;
                    return;

                case Key.Up:
                case Key.W:
                    if (_state == ViewState.Menu) CycleKind(-1);
                    else TrySteer(Direction.Up);
                    e.Handled = true;
                    return;

                case Key.Down:
                case Key.S:
                    if (_state == ViewState.Menu) CycleKind(1);
                    else TrySteer(Direction.Down);
                    e.Handled = true;
                    return;

                case Key.Space:
                    if (_state is ViewState.Menu or ViewState.GameOver) StartGame();
                    else TogglePause();
                    e.Handled = true;
                    return;

                case Key.Enter:
                    if (_state is ViewState.Menu or ViewState.GameOver) StartGame();
                    e.Handled = true;
                    return;

                case Key.R:
                    if (_state is ViewState.Running or ViewState.Paused or ViewState.GameOver) StartGame();
                    e.Handled = true;
                    return;

                case Key.Escape:
                    if (_state == ViewState.Settings)
                    {
                        CloseSettings();
                    }
                    else if (_state != ViewState.Menu)
                    {
                        ShowMenu();
                    }

                    e.Handled = true;
                    return;

                case Key.M:
                    _sounds.SetMuted(!_sounds.IsMuted);
                    _settings.Save();
                    e.Handled = true;
                    return;

                case Key.F3:
                    ToggleDiagnostics();
                    e.Handled = true;
                    return;

                case Key.L:
                    // Prüfhilfe, absichtlich hinter der Messanzeige versteckt: Ohne F3
                    // passiert hier nichts. Wer die späten Stufen ansehen will, braucht
                    // sonst einen halben Abend - und die Schlusstafel bei Level 25
                    // bekäme man fast nie zu Gesicht.
                    if (_diagnosticsVisible && _state == ViewState.Running && !_run.Arcade)
                    {
                        FastForwardLevels(5);
                    }

                    e.Handled = true;
                    return;

                case Key.F4:
                    ToggleEffects();
                    e.Handled = true;
                    return;

                case Key.F11:
                    ToggleFullscreen();
                    e.Handled = true;
                    return;

            }
        }

        /// <summary>
        /// Springt um so viele Level nach vorn und zieht alles nach, was sonst beim
        /// Fressen nachgezogen wird: Tempo, Stufe, Farben, Futterzeit, Anzeige. Der
        /// Lauf ist danach für die Rekordliste gesperrt.
        /// </summary>
        private void FastForwardLevels(int levels)
        {
            int added = _engine.FastForward(levels * _difficulty.SpeedUpEveryFood);
            if (added <= 0)
            {
                return;
            }

            _fastForwarded = true;
            _lastLevel = _difficulty.LevelFor(_engine.FoodEaten);
            _clock.IntervalMs = _difficulty.IntervalFor(_engine.FoodEaten);

            EscalationStage stage = _difficulty.StageFor(_engine.FoodEaten);
            if (stage > _stage)
            {
                EnterStage(stage);
            }
            else
            {
                ApplyPalette();
                UpdateFoodLifetime();
                UpdateHud();
            }

            Render(0.0);
            UpdateDiagnosticsText();
        }

        private void TrySteer(Direction direction)
        {
            if (_state == ViewState.Settings)
            {
                return;
            }

            if (_state == ViewState.Running)
            {
                SetReady(0);
                _engine.EnqueueDirection(direction);
            }
            else if (_state == ViewState.Paused)
            {
                // Aus der Pause heraus direkt weiterspielen fühlt sich natürlicher an,
                // als erst die Leertaste suchen zu müssen.
                TogglePause();
                SetReady(0);
                _engine.EnqueueDirection(direction);
            }
        }

        private void StartButton_Click(object sender, RoutedEventArgs e) => StartGame();

        private void RestartButton_Click(object sender, RoutedEventArgs e) => StartGame();

        private void MenuButton_Click(object sender, RoutedEventArgs e) => ShowMenu();

        private void FullscreenButton_Click(object sender, RoutedEventArgs e) => ToggleFullscreen();

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState != MouseButtonState.Pressed)
            {
                return;
            }

            if (e.ClickCount == 2)
            {
                ToggleFullscreen();
                e.Handled = true;
                return;
            }

            try
            {
                DragMove();
            }
            catch (InvalidOperationException)
            {
                // Kann auftreten, wenn die Maustaste im selben Moment losgelassen wird.
            }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
            => WindowState = WindowState.Minimized;

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

        private void Window_Closed(object sender, EventArgs e)
        {
            StopLoop();
            _introFallback?.Stop();
            _sounds.IntroReady -= OnIntroReady;
            _settings.Save();
            _sounds.Dispose();
        }
    }
}
