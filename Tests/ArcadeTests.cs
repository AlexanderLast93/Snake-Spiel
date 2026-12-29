using Snake_Spiel.Game;

namespace Snake_Spiel.Tests;

internal static partial class Program
{
    private static void ArcadeTests()
    {
        Section("2.0 – Brett, Spielzeit und Wertung");
        DateOnly day = new(2026, 12, 28);
        ArcadeRun daily = new(RunKind.Daily, day);
        var otherDay = new ArcadeRun(RunKind.Daily, day.AddDays(1));
        var sprint = new ArcadeRun(RunKind.Sprint, day);
        var arena = new ArcadeRun(RunKind.Arena, day);
        var campaign = new ArcadeRun(RunKind.Campaign, day);
        Check("Vier unabhängige Rekorde und Datumswechsel",
            new[] { daily, otherDay, sprint, arena, campaign }
                .Select(r => r.ScoreKey(Difficulty.Easy)).Distinct().Count() == 5 &&
            campaign.ScoreKey(Difficulty.Hard) == "hard" && daily.ScoreKey(Difficulty.Easy) == "daily-20261228");

        var a = daily.CreateBoard();
        var b = daily.CreateBoard();
        a.FoodLifetimeTicks = b.FoodLifetimeTicks = 1;
        bool repeat = true;
        for (int i = 0; i < 500 && !a.IsFinished; i++)
            repeat &= a.Food == b.Food && !a.Obstacles.Contains(a.Food) && a.Step() == b.Step();
        Check("Tageslauf ist reproduzierbar, keine Frucht in einem Block", repeat && a.Obstacles.SetEquals(b.Obstacles));
        Check("Tageswechsel ändert das Muster", !a.Obstacles.SetEquals(otherDay.CreateBoard().Obstacles));
        Check("Alle Inselmuster bleiben durchgängig",
            Enumerable.Range(0, 3).Select(i => new ArcadeRun(RunKind.Daily, day.AddDays(i)).CreateBoard())
                .Append(arena.CreateBoard()).All(Reachable));

        var wall = new GameEngine(8, 8, 4, solidWalls: true);
        for (int i = 0; i < 4; i++) wall.Step();
        Check("Geschlossener Rand stoppt vor dem Wrap", wall.Ending == EndCause.Wall && wall.Head.X == 7);
        var blocked = new GameEngine(8, 8, 2, [new GridPoint(5, 4)]);
        Check("Block beendet die Runde ohne Wachstum", blocked.Step() == StepResult.Died &&
            blocked.Ending == EndCause.Obstacle && blocked.Snake.Count == 4 && blocked.Score == 0);
        var rocks = from y in Enumerable.Range(0, 8) from x in Enumerable.Range(0, 8)
                    where y != 4 || x < 1 || x > 5 select new GridPoint(x, y);
        var full = new GameEngine(8, 8, 1, rocks);
        Check("Voll belegte Arena gewinnt zweimal konsistent", full.Step() == StepResult.Won &&
            full.Step() == StepResult.Won && full.Ending == EndCause.BoardFull && !full.HasFood &&
            full.Score == 10 && full.Snake.SequenceEqual(full.PreviousSnake));
        Check("Ungültige Eingabe verworfen", !new GameEngine(8, 8).EnqueueDirection((Direction)77));

        for (int i = 1; i <= 4; ++i)
        {
            sprint.Advance(1000);
            sprint.Eat(i);
            campaign.Eat(i);
        }
        Check("Kampagne bleibt bei zehn Punkten", campaign.Bonus == 0 && campaign.LastGain == 10 &&
            campaign.Food(4, false) == Fruit.Apple && campaign.Food(4, true) == Fruit.Grave);
        Check("Vierter Biss legt den Stern aus", sprint.Food(4, false) == Fruit.Star &&
            sprint.StarLeftMs == 3000 && sprint.Bonus == 60);
        sprint.Advance(2900);
        sprint.Eat(5);
        Check("Stern zählt +50 und +3 s zusätzlich zu ×5", sprint.Stars == 1 && sprint.Bonus == 150 &&
            sprint.LastGain == 100 && sprint.TimeLeftMs == 86100);
        sprint.Eat(6);
        Check("Serie zählt weiter, Faktor endet bei fünf", sprint.BestChain == 6 && sprint.LastGain == 50);
        sprint.Advance(3000);
        sprint.Eat(7);
        Check("Nach drei Sekunden beginnt die Serie neu", sprint.Chain == 1 && sprint.LastGain == 10);
        sprint.Eat(8);
        sprint.Eat(9);
        sprint.Advance(3000);
        Check("Verfallener Stern wird reguläre Frucht", sprint.Food(9, false) == Fruit.Melon && sprint.Stars == 1);
        Check("Keine Bewegung nach dem Zeitlimit", !sprint.Advance(90000) && sprint.TimeUp && sprint.TimeLeftMs == 0);
        Check("Arena bleibt zeitlich offen", arena.Advance(1_000_000) && !arena.TimeUp && arena.CreateBoard().SolidWalls);
        daily.Advance(89900);
        daily.Eat(4);
        Check("Letzter vollständiger Tick ist spielbar", daily.Advance(100));
        daily.Eat(5);
        Check("Stern auf der Ziellinie rettet die Runde", daily.TimeLeftMs == 3000 && !daily.TimeUp);
        Check("Tempo in langen Läufen begrenzt", daily.Interval(499) == 66 && arena.Interval(499) == 68);

        var turbo = new ArcadeRun(RunKind.Sprint, day);
        int fast = turbo.NextInterval(0,true);
        Check("Turbo erhöht das Tempo ab dem nächsten Schritt", turbo.Boosting && fast is >= 42 and < 104);
        turbo.Advance(fast);
        Check("Turbo zieht nur Spielzeit ab", turbo.FuelMs == 2000-fast && turbo.TimeLeftMs == 90000-fast);
        turbo.Eat(1);
        Check("Boost-Biss gibt fünf Punkte und lädt auf", turbo.LastGain == 15 && turbo.FuelMs == 2000);
        for(int i=0; i<50; i++) turbo.Advance(turbo.NextInterval(1,true));
        Check("Leerer Turbo wird normal schnell", !turbo.Boosting && turbo.FuelMs == 0);
        turbo.Eat(2);
        Check("Ein Biss lädt 600 ms, Loslassen spart sie", turbo.FuelMs == 600 &&
            turbo.NextInterval(2,false) == 104 && !turbo.Boosting);
        var clock = new StepClock(100);
        clock.Accumulate(195);
        bool frame = clock.TakeStep();
        clock.IntervalMs = 45;
        Check("Tempowechsel mitten im Frame", frame && clock.TakeStep() && clock.TakeStep() && !clock.TakeStep());
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            File.WriteAllText(path, """{"progress":1,"selected":0,"endless":true,"skin":99,"kind":99}""");
            var s = new GameSettings(path);
            Check("Alte Freischaltung bleibt bei unzulässigen neuen Optionen erhalten",
                s.Endless && s.Progress == ProgressStage.Classic && s.Kind == RunKind.Campaign && s.Skin == 0);
            Check("Ungültige Kampagnenstufe gesperrt", !s.Select((ProgressStage)(-1)));
            s.SetKind(RunKind.Daily);
            s.SetSkin(3);
            s.SetSoundtrack("unbekannt");
            Check("Unbekannte Titel fallen auf Automatik zurück", s.Soundtrack=="");
            s.SetSoundtrack("arcade");
            s.SetReducedMotion(true);
            s.SetSkipIntro(true);
            s.Save();
            s.Save();
            s = new GameSettings(path);
            Check("Anzeige, Auswahl und Kampagne überstehen Neustart", s.Kind == RunKind.Daily &&
                s.Skin == 3 && s.Soundtrack=="arcade" && s.ReducedMotion && s.SkipIntro && s.Endless && s.Progress == ProgressStage.Classic);
        }
        finally { File.Delete(path); }

        Section("Arcade-Audio");
        var fx = Enumerable.Range(0, 4).Select(ArcadeSound.Bite)
            .Append(ArcadeSound.Chain()).Append(ArcadeSound.Gem()).Append(ArcadeSound.Select()).ToList();
        Check("Sieben verschiedene, klickfrei ausklingende Effekte", fx.All(x =>
            x[0] == 0 && x[^1] == 0 && x.All(float.IsFinite) && x.Max(Math.Abs) is > .3f and < .84f &&
            fx.Count(y => y.AsSpan().SequenceEqual(x)) == 1));
        float[] song = ArcadeSound.Arcade();
        double rms = BufferRms(song, 0, 32);
        double seam = Math.Abs(song[^1] - song[0]);
        Check($"Arcade-Loop 32 s, RMS {rms:F3}, Peak {song.Max(Math.Abs):F2}", song.Length == 44100 * 32 &&
            song.All(float.IsFinite) && song.Max(Math.Abs) is > .70f and < .74f && rms is > .04 and < .35);
        Check($"Saubere Loopgrenze (Sprung {seam:F4})", seam < .05 &&
            BufferRms(song, 31.9, 32) > .005 && BufferRms(song, 0, .1) > .005);
    }

    private static bool Reachable(GameEngine board)
    {
        HashSet<GridPoint> seen = [board.Head];
        Queue<GridPoint> queue = new();
        queue.Enqueue(board.Head);
        while (queue.TryDequeue(out GridPoint p))
        {
            foreach (Direction d in Enum.GetValues<Direction>())
            {
                var next = board.NextHead(p, d);
                if (board.SolidWalls && Math.Abs(p.X - next.X) + Math.Abs(p.Y - next.Y) > 1) continue;
                if (!board.Obstacles.Contains(next) && seen.Add(next)) queue.Enqueue(next);
            }
        }
        return seen.Count == board.Columns * board.Rows - board.Obstacles.Count;
    }
}
