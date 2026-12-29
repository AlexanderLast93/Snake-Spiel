using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Snake_Spiel.Game
{
    /// <summary>
    /// Die drei Modi in ihrer Reihenfolge. Wer neu anfängt, hat nur das Tutorial; wer
    /// einen Modus bis zu seinem Ziel-Level schafft, schaltet den nächsten frei und für
    /// den geschafften den Endlos-Betrieb. Geschaffte Modi bleiben spielbar. Die
    /// Reihenfolge trägt Bedeutung: <see cref="GameSettings.Progress"/> ist der höchste
    /// freigeschaltete, alles darunter ist geschafft.
    /// </summary>
    public enum ProgressStage
    {
        /// <summary>Bis Level 10. Der Anfang für jeden.</summary>
        Tutorial,

        /// <summary>Bis Level 15.</summary>
        Classic,

        /// <summary>Mit allen Eskalationsstufen, bis Level 25. Danach kommt der DANKE-Screen.</summary>
        Advanced
    }

    /// <summary>
    /// Dauerhafte Einstellungen des Spielers - Lautstärken, Fenstermodus, Fortschritt,
    /// die Auswahl im Menü und die eine Auszeichnung, die das Spiel kennt.
    /// Liegt als JSON neben den Rekorden unter %AppData%\SnakeSpiel.
    /// Fehler beim Lesen oder Schreiben dürfen das Spiel nicht stören:
    /// im Zweifel gelten die Standardwerte.
    /// </summary>
    public sealed class GameSettings
    {
        private readonly string _filePath;

        public GameSettings()
            : this(PlayerFiles.Location("settings.json"))
        {
        }

        public GameSettings(string filePath)
        {
            _filePath = filePath;
            Load();
        }

        /// <summary>Lautstärke der Hintergrundmusik, 0 bis 1.</summary>
        public double MusicVolume { get; private set; } = 0.45;

        /// <summary>Lautstärke der Klangeffekte, 0 bis 1.</summary>
        public double EffectVolume { get; private set; } = 0.90;

        /// <summary>Schaltet alles stumm, ohne die eingestellten Lautstärken zu verlieren.</summary>
        public bool Muted { get; private set; }

        /// <summary>Randloses Vollbild (Standard) oder normales Fenster. F11 schaltet um.</summary>
        public bool Fullscreen { get; private set; } = true;

        /// <summary>
        /// Wurde das Spiel schon einmal durchgespielt (Level 25 auf SCHNELL)? Dann trägt
        /// die Schlange im Logo oben links für immer eine Krone. Einmal gesetzt, wird es
        /// nie wieder zurückgenommen - es ist eine Auszeichnung, kein Zustand.
        /// </summary>
        public bool Completed { get; private set; }

        /// <summary>
        /// Der höchste freigeschaltete Modus. Alles darunter ist geschafft. Fehlt das Feld
        /// in der Datei (alles vor 1.7.0), fängt der Spieler beim Tutorial an. Die Bedeutung
        /// ist seit 1.8.0 dieselbe wie in 1.7.0 - alte Dateien gelten unverändert weiter.
        /// </summary>
        public ProgressStage Progress { get; private set; } = ProgressStage.Tutorial;

        /// <summary>Der im Menü angewählte Modus - den startet START.</summary>
        public ProgressStage Selected { get; private set; } = ProgressStage.Tutorial;

        /// <summary>
        /// Steht der Endlos-Schalter an? Gilt nur für einen geschafften Modus; für alle
        /// anderen ist er aus und lässt sich nicht einschalten.
        /// </summary>
        public bool Endless { get; private set; }

        public RunKind Kind { get; private set; }
        public int Skin { get; private set; }
        public string Soundtrack { get; private set; } = "";

        public void SetSoundtrack(string key) => Soundtrack = key is "menu" or "arcade" or "easy" or "normal"
            or "hard" or "hardcore" or "impossible" or "cursed" ? key : "";
        public bool ReducedMotion { get; private set; }
        public bool SkipIntro { get; private set; }

        public void SetKind(RunKind kind) => Kind = Enum.IsDefined(kind) ? kind : RunKind.Campaign;
        public void SetSkin(int index) => Skin = index is >= 0 and < 4 ? index : 0;
        public void SetReducedMotion(bool value) => ReducedMotion = value;
        public void SetSkipIntro(bool value) => SkipIntro = value;

        /// <summary>Der Grad, der zum angewählten Modus gehört.</summary>
        public Difficulty SelectedDifficulty => DifficultyFor(Selected);

        /// <summary>Lässt sich dieser Modus anwählen?</summary>
        public bool IsUnlocked(ProgressStage mode) => Enum.IsDefined(mode) && mode <= Progress;

        /// <summary>
        /// Wurde dieser Modus schon einmal bis zum Ziel gespielt? Dann gibt es für ihn den
        /// Endlos-Betrieb. Erweitert gilt mit der Krone als geschafft.
        /// </summary>
        public bool IsCompleted(ProgressStage mode)
            => Enum.IsDefined(mode) && (mode < Progress || (mode == ProgressStage.Advanced && Completed));

        /// <summary>Lässt sich für den angewählten Modus Endlos einschalten?</summary>
        public bool EndlessAvailable => IsCompleted(Selected);

        /// <summary>Welcher Grad zu einer Stufe gehört.</summary>
        public static Difficulty DifficultyFor(ProgressStage stage) => stage switch
        {
            ProgressStage.Classic => Difficulty.Normal,
            ProgressStage.Advanced => Difficulty.Hard,
            _ => Difficulty.Easy
        };

        public string? LastError { get; private set; }

        public string FilePath => _filePath;

        public void SetMusicVolume(double value) => MusicVolume = Clamp(value);

        public void SetEffectVolume(double value) => EffectVolume = Clamp(value);

        public void SetMuted(bool muted) => Muted = muted;

        public void SetFullscreen(bool fullscreen) => Fullscreen = fullscreen;

        /// <summary>
        /// Wählt einen Modus im Menü an. Ein gesperrter wird ignoriert. Hat der neue
        /// Modus noch kein Endlos, geht der Schalter aus.
        /// </summary>
        /// <returns>true, wenn sich die Auswahl geändert hat.</returns>
        public bool Select(ProgressStage mode)
        {
            if (!IsUnlocked(mode) || mode == Selected)
            {
                return false;
            }

            Selected = mode;
            if (!EndlessAvailable)
            {
                Endless = false;
            }

            return true;
        }

        /// <summary>Schaltet Endlos für den angewählten Modus - nur, wenn er geschafft ist.</summary>
        /// <returns>true, wenn sich der Schalter bewegt hat.</returns>
        public bool SetEndless(bool on)
        {
            bool value = on && EndlessAvailable;
            if (value == Endless)
            {
                return false;
            }

            Endless = value;
            return true;
        }

        /// <summary>
        /// Trägt ein, dass ein Modus bis zum Ziel gespielt wurde. Beim ersten Mal schaltet
        /// das den nächsten Modus frei (und wählt ihn gleich an) - oder bei Erweitert die
        /// Krone. Jedes weitere Mal ändert es nichts.
        /// </summary>
        /// <returns>true, wenn es das erste Mal war.</returns>
        public bool RecordGoal(ProgressStage mode)
        {
            if (IsCompleted(mode) || !IsUnlocked(mode))
            {
                return false;
            }

            if (mode == ProgressStage.Advanced)
            {
                Completed = true;
            }
            else
            {
                Progress = mode + 1;
                Selected = Progress;
                Endless = false;
            }

            return true;
        }

        private static double Clamp(double value)
        {
            if (double.IsNaN(value))
            {
                return 0.0;
            }

            return Math.Clamp(value, 0.0, 1.0);
        }

        private void Load()
        {
            try
            {
                if (!File.Exists(_filePath))
                {
                    return;
                }

                string json = File.ReadAllText(_filePath);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return;
                }

                StoredSettings? loaded = JsonSerializer.Deserialize<StoredSettings>(json);
                if (loaded == null)
                {
                    return;
                }

                MusicVolume = Clamp(loaded.MusicVolume);
                EffectVolume = Clamp(loaded.EffectVolume);
                Muted = loaded.Muted;
                Fullscreen = loaded.Fullscreen;
                Completed = loaded.Completed;
                Progress = Enum.IsDefined(typeof(ProgressStage), loaded.Progress)
                    ? (ProgressStage)loaded.Progress
                    : ProgressStage.Tutorial;

                // Ohne gespeicherte Auswahl (Dateien vor 1.8.0) steht der neueste Modus
                // vorn - dort war der Spieler zuletzt. Eine Auswahl jenseits des
                // Fortschritts kann es nicht geben, also gilt dann ebenfalls der neueste.
                Selected = loaded.Selected is int selected
                    && Enum.IsDefined(typeof(ProgressStage), selected)
                    && (ProgressStage)selected <= Progress
                        ? (ProgressStage)selected
                        : Progress;
                Endless = loaded.Endless && EndlessAvailable;
                SetKind(loaded.Kind);
                SetSkin(loaded.Skin);
                SetSoundtrack(loaded.Soundtrack);
                ReducedMotion = loaded.ReducedMotion;
                SkipIntro = loaded.SkipIntro;
            }
            catch (Exception ex)
            {
                // Kaputte Datei: lieber mit Standardwerten weiterspielen.
                LastError = ex.Message;
            }
        }

        public void Save()
        {
            try
            {
                var stored = new StoredSettings
                {
                    MusicVolume = MusicVolume,
                    EffectVolume = EffectVolume,
                    Muted = Muted,
                    Fullscreen = Fullscreen,
                    Completed = Completed,
                    Progress = (int)Progress,
                    Selected = (int)Selected,
                    Endless = Endless,
                    Kind = Kind,
                    Skin = Skin,
                    Soundtrack = Soundtrack,
                    ReducedMotion = ReducedMotion,
                    SkipIntro = SkipIntro
                };

                PlayerFiles.Write(
                    _filePath,
                    JsonSerializer.Serialize(stored, new JsonSerializerOptions { WriteIndented = true }));

                LastError = null;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }
        }

        /// <summary>Genau das, was in der Datei steht.</summary>
        private sealed class StoredSettings
        {
            [JsonPropertyName("musicVolume")]
            public double MusicVolume { get; set; } = 0.45;

            [JsonPropertyName("effectVolume")]
            public double EffectVolume { get; set; } = 0.90;

            [JsonPropertyName("muted")]
            public bool Muted { get; set; }

            // Fehlt in Dateien aus 1.3.0 und älter: dann gilt Vollbild.
            [JsonPropertyName("fullscreen")]
            public bool Fullscreen { get; set; } = true;

            // Fehlt in Dateien vor 1.6.0: dann hat noch niemand gewonnen.
            [JsonPropertyName("completed")]
            public bool Completed { get; set; }

            // Fehlt in Dateien vor 1.7.0: dann fängt der Spieler beim Tutorial an.
            [JsonPropertyName("progress")]
            public int Progress { get; set; }

            // Fehlen in Dateien vor 1.8.0: dann ist der neueste Modus angewählt, Endlos aus.
            [JsonPropertyName("selected")]
            public int? Selected { get; set; }

            [JsonPropertyName("endless")]
            public bool Endless { get; set; }

            [JsonPropertyName("kind")]
            public RunKind Kind { get; set; }

            [JsonPropertyName("soundtrack")]
            public string Soundtrack { get; set; } = "";

            [JsonPropertyName("skin")]
            public int Skin { get; set; }

            [JsonPropertyName("reducedMotion")]
            public bool ReducedMotion { get; set; }

            [JsonPropertyName("skipIntro")]
            public bool SkipIntro { get; set; }
        }
    }
}
