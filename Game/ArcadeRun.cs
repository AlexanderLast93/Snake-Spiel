using System.Globalization;

namespace Snake_Spiel.Game;

// Numerische Werte werden im Spielstand gespeichert.
public enum RunKind { Campaign, Sprint, Arena, Daily }
public enum Fruit { Apple, Melon, Grapes, Orange, Star, Grave }

/// <summary>Eine Runde hat eine feste Tageskennung. Sämtliche Fristen laufen in
/// simulierter Spielzeit. Pause und langsame Renderframes verbrauchen keine Extrazeit.</summary>
public sealed class ArcadeRun(RunKind kind, DateOnly day)
{
    public const int TurboCapacity = 2000;
    public const int TurboRefill = 600;
    public int FuelMs { get; private set; } = TurboCapacity;
    public bool Boosting { get; private set; }

    /// <summary>Tempo immer vor dem nächsten ganzen Schritt festlegen, damit ein
    /// Tastendruck keinen bereits angefangenen Schritt verkürzt oder doppelt wertet.</summary>
    public int NextInterval(int eaten, bool held)
    {
        int normal = Interval(eaten);
        int fast = Math.Max(42, normal * 3 / 5);
        Boosting = Arcade && held && FuelMs >= fast;
        if (held && !Boosting && Arcade) FuelMs = 0;
        return Boosting ? fast : normal;
    }

    public const int LimitMs = 90_000;
    public const int WindowMs = 3_000;
    public const int StarTimeMs = 3_000;
    public const int MaxMultiplier = 5;

    public RunKind Kind { get; } = kind;
    public DateOnly Day { get; } = day;
    public bool Arcade => Kind != RunKind.Campaign;
    public bool Timed => Kind is RunKind.Sprint or RunKind.Daily;
    public int TimeLeftMs { get; private set; } = LimitMs;
    public bool TimeUp => Timed && TimeLeftMs <= 0;
    public int ComboLeftMs { get; private set; }
    public int StarLeftMs { get; private set; }
    public int Chain { get; private set; }
    public int BestChain { get; private set; }
    public int Stars { get; private set; }
    public int Bonus { get; private set; }
    public int LastGain { get; private set; }
    public int Multiplier => Math.Clamp(Chain, 1, MaxMultiplier);
    public string ScoreKey(Difficulty difficulty) => Kind switch
    {
        RunKind.Sprint => "sprint",
        RunKind.Arena => "arena",
        RunKind.Daily => "daily-" + Day.ToString("yyyyMMdd", CultureInfo.InvariantCulture),
        _ => difficulty.Key
    };

    // Erste Frucht rot, danach deutlich unterschiedliche Silhouetten.
    public Fruit Food(int eaten, bool cursed) => cursed ? Fruit.Grave :
        StarLeftMs > 0 ? Fruit.Star : (Fruit)(eaten % 4);

    public int Interval(int eaten) => Kind switch
    {
        RunKind.Arena => Math.Max(68, 115 - 3 * (eaten / 4)),
        _ => Math.Max(66, 104 - 3 * (eaten / 4))
    };

    /// <summary>Am letzten noch spielbaren Tick darf ein Stern die Runde retten.
    /// Ist weniger als ein Schritt übrig, gibt es keine zusätzliche Bewegung.</summary>
    public bool Advance(int elapsedMs)
    {
        if (elapsedMs <= 0 || !Arcade) return true;
        bool canMove = !Timed || TimeLeftMs >= elapsedMs;
        if (Boosting) FuelMs = Math.Max(0, FuelMs - elapsedMs);
        if (Timed) TimeLeftMs = Math.Max(0, TimeLeftMs - elapsedMs);
        ComboLeftMs = Math.Max(0, ComboLeftMs - elapsedMs);
        StarLeftMs = Math.Max(0, StarLeftMs - elapsedMs);
        if (ComboLeftMs == 0) Chain = 0;
        return canMove;
    }

    /// <summary>Nach erfolgreichem Biss aufrufen. Der Basispunktestand der Engine
    /// bleibt unverändert, damit alte Rekorde weiter zu den Kampagnenstufen passen.</summary>
    public void Eat(int eaten)
    {
        const int baseValue = GameEngine.PointsPerFood;
        LastGain = baseValue;
        if (!Arcade) return;

        Chain++;
        BestChain = Math.Max(BestChain, Chain);
        ComboLeftMs = WindowMs;
        LastGain = baseValue * Multiplier + (Boosting ? 5 : 0);
        FuelMs = Math.Min(TurboCapacity, FuelMs + TurboRefill);
        if (StarLeftMs > 0)
        {
            Stars++;
            LastGain += 50;
            if (Timed) TimeLeftMs += StarTimeMs;
        }
        Bonus += LastGain - baseValue;
        StarLeftMs = (eaten + 1) % 5 == 0 ? WindowMs : 0;
    }

    public GameEngine CreateBoard()
    {
        int? seed = Kind == RunKind.Daily ? Day.DayNumber : null;
        return new GameEngine(25, 20, seed, Blocks(), solidWalls: Kind == RunKind.Arena);
    }

    // Die mittleren Reihen bleiben für den Start frei. Vier gespiegelt
    // gesetzte Inseln, jeweils mit mehreren Routen zur nächsten Frucht.
    private IEnumerable<GridPoint> Blocks()
    {
        if (Kind is not (RunKind.Daily or RunKind.Arena)) yield break;
        int pattern = Kind == RunKind.Arena ? 0 : Day.DayNumber % 3;
        (int X, int Y)[] quarter = pattern switch
        {
            1 => [(4, 3), (5, 3), (6, 3), (8, 6), (8, 7), (8, 8)],
            2 => [(3, 6), (4, 6), (5, 6), (6, 6), (9, 3), (9, 4), (9, 5)],
            _ => [(5, 4), (6, 4), (7, 4), (8, 4), (5, 5), (5, 6), (5, 7)]
        };
        foreach ((int x, int y) in quarter)
        {
            yield return new GridPoint(x, y);
            yield return new GridPoint(24 - x, y);
            yield return new GridPoint(x, 19 - y);
            yield return new GridPoint(24 - x, 19 - y);
        }
    }
}
