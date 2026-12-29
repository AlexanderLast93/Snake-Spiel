using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using Snake_Spiel.Game;

namespace Snake_Spiel;

public partial class MainWindow
{
    private bool _turboHeld;
    private double _readyMs;
    private bool _trackPreview;
    private static readonly (string Key, string Name)[] Tracks =
    [
        ("", "Automatisch"), (SoundBank.ArcadeKey, "Neon Orchard"), (SoundBank.MenuKey, "Menü"),
        ("easy", "Tutorial"), ("normal", "Klassisch"), ("hard", "Erweitert"),
        (SoundBank.HardcoreKey, "Hardcore"), (SoundBank.ImpossibleKey, "Unmöglich"), (SoundBank.CursedKey, "Verflucht")
    ];

    private string RoundMusic => _settings.Soundtrack.Length > 0 ? _settings.Soundtrack :
        _run.Arcade ? SoundBank.ArcadeKey : _stage switch
        {
            EscalationStage.Hardcore => SoundBank.HardcoreKey,
            EscalationStage.Impossible => SoundBank.ImpossibleKey,
            EscalationStage.Cursed => SoundBank.CursedKey,
            _ => _difficulty.Key
        };

    private void Track_Click(object sender, RoutedEventArgs e)
    {
        int index = Array.FindIndex(Tracks, item => item.Key == _settings.Soundtrack);
        _settings.SetSoundtrack(Tracks[(index + 1) % Tracks.Length].Key);
        UpdateOptions();
        _trackPreview = true;
        _sounds.CrossfadeMusic(RoundMusic, MusicFadeSeconds);
    }

    private void SetReady(double ms)
    {
        if (ms > 0 && _readyMs <= 0)
        {
            bool topFree = _engine.Food.Y > 3;
            ReadySign.VerticalAlignment = topFree ? VerticalAlignment.Top : VerticalAlignment.Bottom;
            ReadySign.Margin = new Thickness(0, topFree ? 32 : 0, 0, topFree ? 0 : 32);
        }
        _readyMs = Math.Max(0, ms);
        if (_readyMs > 0)
            ReadyText.Text = $"Start in {Math.Ceiling(_readyMs / 1000)}   ·   Mit einer Richtungstaste sofort los";
        ReadySign.Visibility = _readyMs > 0 && _state == ViewState.Running ? Visibility.Visible : Visibility.Collapsed;
    }

    private static readonly string[] SkinNames = ["Lagune", "Plasma", "Mango", "Komet"];
    private static readonly SnakePalette[] Skins =
    [
        new(NeonArt.Ink("ADFFEC"), NeonArt.Ink("058D99"), NeonArt.Ink("28EBD0")),
        new(NeonArt.Ink("F8DAFF"), NeonArt.Ink("7955EE"), NeonArt.Ink("E760F9")),
        new(NeonArt.Ink("FFF6AF"), NeonArt.Ink("F05C34"), NeonArt.Ink("FFB545")),
        new(NeonArt.Ink("DBF9FF"), NeonArt.Ink("3764D3"), NeonArt.Ink("61B7FF"))
    ];

    private string KindName => _run.Kind switch
    {
        RunKind.Sprint => "Zeitjagd",
        RunKind.Arena => "Arena",
        RunKind.Daily => "Tageslauf",
        _ => "Kampagne"
    };

    private void RunTab_Click(object sender, RoutedEventArgs e) =>
        SelectKind(ReferenceEquals(sender, Tab1) ? RunKind.Sprint :
            ReferenceEquals(sender, Tab2) ? RunKind.Arena :
            ReferenceEquals(sender, Tab3) ? RunKind.Daily : RunKind.Campaign);

    private void CycleKind(int step) => SelectKind((RunKind)(((int)_settings.Kind + 4 + step) % 4));

    private void SelectKind(RunKind next)
    {
        if (_state != ViewState.Menu || _settings.Kind == next) return;
        _settings.SetKind(next);
        _settings.Save();
        _sounds.PlayEffect(SoundEngine.EffectSelect);
        ShowMenu();
    }

    private void UpdateKindMenu()
    {
        Button[] tabs = [Tab0, Tab1, Tab2, Tab3];
        for (int i = 0; i < tabs.Length; i++)
            tabs[i].Tag = (int)_run.Kind == i ? "selected" : null;

        ModeBar.Visibility = _run.Arcade ? Visibility.Collapsed : Visibility.Visible;
        BonusBar.Visibility = _run.Arcade ? Visibility.Visible : Visibility.Collapsed;
        StarRule.Text = _run.Timed ? "Stern in 3 s  ·  +50 und +3 s" : "Stern in 3 s  ·  +50 Punkte";
        StartModeText.Text = (_run.Arcade ? KindName : _endless ? "Endlos" : _difficulty.Subtitle) + " starten";

        (MenuHeadline.Text, MenuRule.Text) = _run.Kind switch
        {
            RunKind.Sprint => ("90 Sekunden für deinen Rekord",
                "Offene Ränder. Sammle schnell hintereinander Früchte für mehr Punkte."),
            RunKind.Arena => ("Überlebe zwischen den Neonblöcken",
                "Wände und Blöcke sind tödlich. Kein Zeitlimit. Wie lang wird deine Schlange?"),
            RunKind.Daily => ($"Tageslauf am {_run.Day:dd.MM.yyyy}  ·  90 Sekunden",
                "Gleicher Start für alle Versuche heute. Weiche den Blöcken aus. Die Ränder sind offen."),
            _ when _endless => ($"{_difficulty.Subtitle} ohne Ziel-Level",
                "Überbiete deinen Rekord. Je länger du überlebst, desto schneller wird die Schlange."),
            _ => ($"{_difficulty.WinFoodCount} Früchte bis zum Ziel",
                _mode switch
                {
                    ProgressStage.Tutorial => "Lenke mit WASD oder den Pfeiltasten. Am Rand kommst du gegenüber wieder ins Feld.",
                    ProgressStage.Classic => "Alle vier Früchte steigt das Tempo. Weiche deinem eigenen Körper aus.",
                    _ => "Alle drei Früchte steigt das Level. Ab Level 10 verfällt das Futter."
                })
        };
        MenuHintText.Text = _run.Arcade
            ? "Shift halten für Turbo  ·  +5 je Turbo-Biss  ·  Enter startet"
            : "1 – 4   Spielart      ·      ← →   Stufe      ·      Enter   starten";
    }

    private void SetKeys(bool menu)
    {
        KeyList.Children.Clear();
        ScoreLabel.Visibility = ScoreText.Visibility = menu ? Visibility.Collapsed : Visibility.Visible;
        SnakePreview.Visibility = menu ? Visibility.Visible : Visibility.Collapsed;
        FuelPanel.Visibility = !menu && _run.Arcade ? Visibility.Visible : Visibility.Collapsed;
        (string Key, string Action)[] keys = menu
            ? [("1 – 4", "Spielart"), ("← →", "Stufe"), ("Enter", "Start"), ("E", "Endlos"), ("C", "Farbe"), ("F11", "Vollbild")]
            : [("WASD", "Lenken"), ("Pfeile", "Lenken"), ("Space", "Pause"), ("R", "Neustart"), ("Esc", "Menü"),
                _run.Arcade ? ("Shift", "Turbo") : ("F11", "Vollbild")];
        foreach (var (key, action) in keys)
        {
            var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            row.Children.Add(new Border
            {
                Background = NeonArt.Paint("182C46"), CornerRadius = new CornerRadius(5),
                HorizontalAlignment = HorizontalAlignment.Left, Width = 59, Padding = new Thickness(2, 4, 2, 4),
                Child = new TextBlock { Text = key, FontFamily = new FontFamily("Consolas"),
                    FontSize = 13, FontWeight = FontWeights.Bold, TextAlignment = TextAlignment.Center,
                    Foreground = NeonArt.Paint("D2F5FF") }
            });
            row.Children.Add(new TextBlock { Text = action, Margin = new Thickness(70, 0, 0, 0),
                FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Foreground = NeonArt.Paint("BCCDE8") });
            KeyList.Children.Add(row);
        }
    }

    private void UpdateLifetime()
    {
        bool limited = _engine.FoodLifetimeTicks > 0 && _engine.HasFood;
        LifetimePanel.Visibility = limited ? Visibility.Visible : Visibility.Collapsed;
        if (!limited) return;
        StageIcon.Fill = NeonArt.FruitBrushes[(int)CurrentFruit];
        LifetimeFill.Width = 136 * _engine.FoodFreshness;
        LifetimeFill.Background = _engine.FoodFreshness < .25 ? Brushes.Tomato : Brushes.Gold;
        double seconds = (_engine.FoodLifetimeTicks - _engine.FoodAgeTicks) * Interval / 1000.0;
        LifetimeText.Text = $"Ortswechsel in {Math.Max(.1, Math.Round(seconds, 1)):0.0} s";
    }

    private void UpdateHud()
    {
        ScoreText.Text = Points.ToString();
        int record = _highScores.GetHighScore(ScoreKey);
        bool ahead = !_fastForwarded && Points > record;
        HighScoreText.Text = (ahead ? Points : record).ToString();
        HighScoreText.Foreground = ahead ? (Brush)FindResource("AccentBrush") : NeonArt.Paint("FFE295");
        ModeText.Text = CurrentModeName;
        UpdateLifetime();
        LevelLabel.Text = _run.Timed ? "RESTZEIT" : "LEVEL";
        if (_run.Arcade)
        {
            UpdateArcadeHud();
            return;
        }
        LevelText.Text = _endless ? CurrentLevel.ToString() : $"{CurrentLevel} / {_difficulty.WinLevel}";
        int perLevel = _difficulty.SpeedUpEveryFood;
        int progress = _engine.Ending == EndCause.Goal ? perLevel : _engine.FoodEaten % perLevel;
        ProgressFill.Width = 136.0 * progress / perLevel;
        ProgressLabel.Text = $"{progress} / {perLevel} Früchte";
        ChainText.Text = _fastForwarded ? "TESTLAUF" : $"Länge {_engine.Snake.Count}";
    }

    private void UpdateArcadeHud()
    {
        FuelFill.Width = 136.0 * _run.FuelMs / ArcadeRun.TurboCapacity;
        FuelText.Text = _run.FuelMs == 0 ? "Frucht lädt Turbo" :
            _run.Boosting ? "TURBO  +5" : $"Turbo  {_run.FuelMs / 1000.0:0.0} s";
        if (_run.Timed)
        {
            int seconds = (_run.TimeLeftMs + 999) / 1000;
            LevelText.Text = $"{seconds / 60}:{seconds % 60:00}";
        }
        else LevelText.Text = CurrentLevel.ToString();
        ProgressFill.Width = 136.0 * _run.ComboLeftMs / ArcadeRun.WindowMs;
        ProgressLabel.Text = _run.StarLeftMs > 0 ? $"Stern  {(_run.StarLeftMs / 1000.0):0.0} s" :
            _run.Chain > 0 ? $"Serie  {_run.Chain}   ·   ×{_run.Multiplier}" : "Nächste Serie";
        ChainText.Text = $"★ {_run.Stars}    ·    Länge {_engine.Snake.Count}";
    }

    private void UpdateOptions()
    {
        var palette = Skins[_settings.Skin];
        PreviewArt.Fill = NeonArt.Preview(palette.Head, palette.Glow, palette.Tail);
        SkinDot.Fill = new SolidColorBrush(Skins[_settings.Skin].Glow);
        SkinText.Text = $"{SkinNames[_settings.Skin]}   ·   C";
        SkinSettingsButton.Content = $"Schlangenfarbe   ·   {SkinNames[_settings.Skin]}   (C)";
        TrackButton.Content = "Musik im Spiel   ·   " + Tracks.First(item => item.Key == _settings.Soundtrack).Name + "   ›";
        MotionButton.Content = _settings.ReducedMotion ? "Bewegung reduziert" : "Alle Animationen";
        IntroButton.Content = _settings.SkipIntro ? "Intro aus" : "Intro an";
    }

    private void ChangeSkin()
    {
        if (_state is ViewState.Intro or ViewState.Unlocked) return;
        _settings.SetSkin((_settings.Skin + 1) % Skins.Length);
        UpdateOptions();
        if (_state != ViewState.GameOver && !(_state == ViewState.Settings && _stateBeforeSettings == ViewState.GameOver))
        {
            ApplyPalette();
            Render(_state == ViewState.Menu ? 0 : _clock.Alpha);
        }
        _settings.Save();
        _sounds.PlayEffect(SoundEngine.EffectSelect);
    }

    private void Skin_Click(object sender, RoutedEventArgs e) => ChangeSkin();

    private void Motion_Click(object sender, RoutedEventArgs e)
    {
        _settings.SetReducedMotion(!_settings.ReducedMotion);
        if (_settings.ReducedMotion) CancelDeathSequence();
        UpdateOptions();
    }

    private void Intro_Click(object sender, RoutedEventArgs e)
    {
        _settings.SetSkipIntro(!_settings.SkipIntro);
        UpdateOptions();
    }

    private void Resume_Click(object sender, RoutedEventArgs e)
    {
        if (_state == ViewState.Paused) TogglePause();
    }

    private void Window_PreviewKeyUp(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.LeftShift or Key.RightShift)
            _turboHeld = Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift);
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
        _turboHeld = false;
        if (_state == ViewState.Settings && _stateBeforeSettings == ViewState.Running)
        {
            _stateBeforeSettings = ViewState.Paused;
            PauseInfo.Text = $"{CurrentModeName}   ·   {Points} Punkte   ·   Länge {_engine.Snake.Count}";
        }
        if (!_applyingWindowMode && _state == ViewState.Running) TogglePause();
    }
}
