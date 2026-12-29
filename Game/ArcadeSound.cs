namespace Snake_Spiel.Game;

/// <summary>Originaler 16-Takt-Loop und kurze Ereignisse als Mono-PCM. Die Tonhöhen
/// beziehen sich auf MIDI, der Takt ist in 16 leicht geswingte Schritte geteilt.</summary>

public static class ArcadeSound
{
    const int Rate = Synth.SampleRate, Rest = -99;
    const float Tau = MathF.PI * 2f;

    // Em7, A9, Cmaj7, D6, Am7, Bm7, B7
    static readonly int[] Roots = { 40, 33, 36, 38, 33, 35, 35 };
    static readonly int[][] Chords =
    {
        new[] { 55, 59, 62, 64 }, new[] { 55, 59, 61, 64 }, new[] { 55, 59, 60, 64 },
        new[] { 54, 57, 59, 62 }, new[] { 55, 57, 60, 64 }, new[] { 54, 57, 59, 62 },
        new[] { 54, 57, 59, 63 }
    };
    static readonly int[] Harmony = { 0, 1, 2, 3, 0, 1, 2, 6, 4, 5, 2, 6, 2, 3, 0, 6 };
    static readonly int[] Tune = { 0, 1, 2, 3, 0, 1, 2, 7, 4, 5, 6, 7, 8, 9, 0, 7 };

    // Triples: sixteenth step, length, MIDI note
    static readonly int[][] Phrases =
    {
        new[] { 0,3,71, 3,3,74, 6,2,76, 10,2,74, 12,3,71 },
        new[] { 2,2,73, 4,4,76, 10,2,79, 12,4,76 },
        new[] { 0,3,79, 3,3,76, 6,4,71, 12,2,72, 14,2,76 },
        new[] { 0,6,74, 8,2,69, 10,2,71, 12,4,66 },
        new[] { 0,6,76, 6,2,72, 8,6,81, 14,2,79 },
        new[] { 0,6,78, 6,2,74, 8,7,71 },
        new[] { 0,4,72, 4,4,76, 8,4,79, 12,4,83 },
        new[] { 0,6,81, 6,2,78, 8,3,75, 12,3,71 },
        new[] { 0,7,76, 8,7,83 },
        new[] { 0,7,81, 8,4,78, 12,3,74 }
    };
    static readonly int[][] Bass =
    {
        new[] { 0,Rest,Rest,12,Rest,0,Rest,10,Rest,Rest,0,Rest,7,Rest,10,12 },
        new[] { 0,Rest,12,Rest,Rest,0,7,Rest,0,Rest,Rest,10,Rest,12,Rest,7 }
    };

    public static float[] Arcade()
    {
        var mix = new float[Rate * 32];
        var lead = new float[mix.Length];
        for (int bar = 0; bar < 16; bar++)
        {
            int chord = Harmony[bar];
            bool breakdown = bar == 12 || bar == 13;
            AddBass(mix, bar, chord, breakdown);
            AddChords(mix, bar, chord, breakdown);
            AddMelody(lead, bar, breakdown);
            AddDrums(mix, bar, breakdown);
            if ((bar >= 4 && bar < 8) || breakdown || bar == 14) AddSparkles(mix, bar, chord);
        }
        // Circular dotted-eighth echo keeps the loop boundary continuous.
        int delay = At(3, false);
        for (int i = 0; i < mix.Length; i++)
            mix[i] += lead[i] + .24f * lead[(i - delay + mix.Length) % mix.Length]
                              + .09f * lead[(i - delay * 2 + mix.Length) % mix.Length];
        return Finish(mix, .72f, false);
    }

    static int At(int step, bool swing = true) => step * Rate / 8 + (swing && step % 2 == 1 ? 350 : 0);

    static void AddBass(float[] b, int bar, int chord, bool breakdown)
    {
        int root = Roots[chord];
        if (breakdown)
        {
            Voice(b, At(bar * 16), 1.7f, root, .18f, .5f, .2f, 500);
            return;
        }
        for (int step = 0; step < 16; step++)
        {
            int offset = Bass[bar % 4 == 3 || (bar >= 8 && bar < 12) ? 1 : 0][step];
            if (offset == Rest) continue;
            Voice(b, At(bar * 16 + step), .105f, root + offset, .29f, .35f, .035f, 900);
            Voice(b, At(bar * 16 + step), .105f, root + offset, .13f, 0, .035f, 1800);
        }
    }

    static void AddChords(float[] b, int bar, int chord, bool breakdown)
    {
        foreach (int note in Chords[chord])
        {
            if (breakdown) Voice(b, At(bar * 16), 1.65f, note, .045f, .25f, .3f, 1400, .002f);
            else
                for (int step = 2; step < 16; step += 4)
                    Voice(b, At(bar * 16 + step), bar >= 8 && step == 14 ? .2f : .085f,
                          note, .052f, .25f, .07f, 2600);
        }
    }

    static void AddMelody(float[] b, int bar, bool breakdown)
    {
        int[] p = Phrases[Tune[bar]];
        for (int i = 0; i < p.Length; i += 3)
        {
            float duration = p[i + 1] * .125f - .025f;
            Voice(b, At(bar * 16 + p[i]), duration, p[i + 2], breakdown ? .11f : .15f,
                  bar >= 8 ? .5f : .25f, .075f, 4200, p[i + 1] > 3 ? .005f : 0);
            if (bar >= 4 && bar < 8 && p[i + 1] <= 2)
                Voice(b, At(bar * 16 + p[i] + 1), .06f, p[i + 2] + 12, .035f, .125f, .04f, 5000);
        }
    }

    static void AddSparkles(float[] b, int bar, int chord)
    {
        for (int step = 1; step < 16; step += 2)
            Voice(b, At(bar * 16 + step), .06f, Chords[chord][(step / 2 + bar) % 4] + 12,
                  .035f, .125f, .06f, 3500);
    }

    static void AddDrums(float[] b, int bar, bool breakdown)
    {
        for (int step = 0; step < 16; step++)
        {
            int at = At(bar * 16 + step);
            bool kick = step == 0 || step == 8 || step == 6 || (bar % 2 == 1 && step == 11);
            if (!breakdown && kick) Kick(b, at, step == 6 || step == 11 ? .32f : .55f);
            if (!breakdown && (step == 4 || step == 12)) Snare(b, at, .3f, at);
            if (breakdown && step == 12) Snare(b, at, .11f, at);
            if (step % 2 == 0 || (!breakdown && bar % 4 == 2 && step == 15))
                Hat(b, at, step % 4 == 2 ? .14f : .08f, step == 14 && bar % 2 == 1 ? 22 : 90, at);
            if ((bar == 7 || bar == 11) && (step == 14 || step == 15)) Snare(b, at, .15f, at);
            if ((bar == 13 && step >= 12) || (bar == 15 && step >= 9 && step != 12))
                Snare(b, at, .05f + step * .009f, at);
        }
    }

    static void Voice(float[] b, int at, float hold, float midi, float amp, float duty,
                      float release, float cutoff, float vibrato = 0, float glide = 0)
    {
        int count = (int)((hold + release) * Rate);
        float frequency = 440 * MathF.Pow(2, (midi - 69) / 12);
        float alpha = 1 - MathF.Exp(-Tau * cutoff / Rate), phase = 0, low = 0;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            float f = frequency;
            if (vibrato != 0) f *= 1 + vibrato * MathF.Sin(Tau * 5.5f * t);
            if (glide != 0) f *= MathF.Pow(2, glide * Math.Min(1, t / hold) / 12);
            float step = f / Rate;
            phase = (phase + step) % 1;
            float wave;
            if (duty <= 0) wave = MathF.Sin(Tau * phase);
            else
                wave = (phase < duty ? 1 : -1) - (2 * duty - 1)
                     + Blep(phase, step) - Blep((phase - duty + 1) % 1, step);
            low += alpha * (wave - low);
            float env = Math.Min(1, t / .005f) * (1 - .3f * Math.Min(1, t / hold));
            if (t > hold)
            {
                float tail = Math.Max(0, 1 - (t - hold) / release);
                env *= tail * tail;
            }
            b[(at + i) % b.Length] += low * env * amp;
        }
    }

    static float Blep(float p, float d)
    {
        if (p < d) { p /= d; return p + p - p * p - 1; }
        if (p > 1 - d) { p = (p - 1) / d; return p * p + p + p + 1; }
        return 0;
    }

    static float Edge(int i, int count) => Math.Min(1, Math.Min(i / 80f, (count - 1 - i) / 300f));

    static void Kick(float[] b, int at, float amp)
    {
        int count = Rate / 4;
        float phase = 0;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate;
            phase += Tau * (47 + 105 * MathF.Exp(-32 * t)) / Rate;
            b[(at + i) % b.Length] += MathF.Sin(phase) * MathF.Exp(-14 * t) * Edge(i, count) * amp;
        }
    }

    static void Snare(float[] b, int at, float amp, int seed)
    {
        var random = new Random(seed);
        int count = Rate / 5;
        float low = 0, floor = 0;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)Rate, noise = random.NextSingle() * 2 - 1;
            low += .55f * (noise - low);
            floor += .08f * (noise - floor);
            float body = MathF.Sin(Tau * 185 * t) * MathF.Exp(-30 * t);
            float value = (low - floor) * MathF.Exp(-22 * t) + body * .55f;
            b[(at + i) % b.Length] += value * Edge(i, count) * amp;
        }
    }

    static void Hat(float[] b, int at, float amp, float decay, int seed)
    {
        var random = new Random(seed + 17);
        int count = decay < 40 ? Rate / 6 : Rate / 18;
        float previous = 0, smooth = 0;
        for (int i = 0; i < count; i++)
        {
            float noise = random.NextSingle() * 2 - 1;
            smooth += .65f * ((noise - previous) * .7f - smooth);
            previous = noise;
            b[(at + i) % b.Length] += smooth * MathF.Exp(-decay * i / Rate) * Edge(i, count) * amp;
        }
    }

    public static float[] Bite(int variant)
    {
        int v = (variant % 4 + 4) % 4;
        float pitch = new[] { 330f, 392f, 294f, 440f }[v];
        var b = new float[Rate * (22 + v) / 100];
        var random = new Random(731 + v);
        float noise = 0, low = 0;
        for (int i = 0; i < Rate / 12; i++)
        {
            if (i % (5 + v * 2) == 0) noise = random.NextSingle() * 2 - 1;
            low += .45f * (noise - low);
            float t = i / (float)Rate;
            float grain = .25f + .75f * MathF.Pow(MathF.Sin(MathF.PI * t * (55 + v * 9)), 2);
            b[i] = low * grain * MathF.Exp(-32 * t) * Edge(i, Rate / 12) * .65f;
        }
        for (int bubble = 0; bubble < 3; bubble++)
        {
            int start = Rate * (15 + bubble * (48 + v * 3)) / 1000, count = Rate * 65 / 1000;
            float phase = 0;
            for (int i = 0; i < count; i++)
            {
                float x = i / (float)count;
                float glide = v == 2 ? 2.2f - 1.1f * x : 1 + 1.25f * x * x;
                phase += Tau * pitch * (1 + bubble * .28f) * glide / Rate;
                float env = MathF.Sin(MathF.PI * x) * (1 - x);
                b[start + i] += (MathF.Sin(phase) + .2f * MathF.Sin(phase * 2)) * env * .7f;
            }
        }
        return Finish(b, .68f, true);
    }

    public static float[] Gem()
    {
        var b = new float[Rate];
        int[] notes = { 76, 83, 88, 90, 95 };
        for (int i = 0; i < notes.Length; i++)
        {
            Voice(b, i * Rate * 7 / 100, .13f, notes[i], .28f, 0, .4f, 9000, .004f);
            Voice(b, i * Rate * 7 / 100 + 900, .06f, notes[i] + 12, .07f, .25f, .2f, 7000);
        }
        return Finish(b, .82f, true);
    }

    public static float[] Chain()
    {
        var b = new float[Rate / 2];
        int[] notes = { 64, 71, 74, 78, 83 };
        for (int i = 0; i < notes.Length; i++)
            Voice(b, i * Rate / 20, .065f, notes[i], .25f, .25f, .11f, 5500, 0, .35f);
        Voice(b, Rate / 5, .12f, 88, .18f, 0, .1f, 8000);
        return Finish(b, .71f, true);
    }

    public static float[] Select()
    {
        var b = new float[Rate * 6 / 100];
        Voice(b, 0, .025f, 81, .4f, 0, .03f, 6000, 0, 3);
        return Finish(b, .38f, true);
    }

    static float[] Finish(float[] b, float peak, bool fadeEdges)
    {
        double mean = 0;
        foreach (float x in b) mean += x;
        mean /= b.Length;
        float max = 0;
        for (int i = 0; i < b.Length; i++)
        {
            b[i] -= (float)mean;
            if (fadeEdges) b[i] *= Edge(i, b.Length);
            max = Math.Max(max, Math.Abs(b[i]));
        }
        if (max > 0)
            for (int i = 0; i < b.Length; i++) b[i] *= peak / max;
        return b;
    }
}
