# Snake · Neon Orchard

**Alexander Last Edition, Version 2.0.0** · Windows x64 · C# und WPF auf .NET 10

Starte `release\v2.0.0\Snake.exe` oder öffne die Lösung `Snake Spiel.slnx` in Visual Studio. Für eine erste schnelle Runde wählst du mit **2** die Zeitjagd und drückst **Enter**. Sammle vier Früchte, damit der erste goldene Stern erscheint. Halte **Umschalt** für den Turbo, um ihn rechtzeitig zu erwischen.

[Bestandsaufnahme und Roadmap](ROADMAP.md) · [Prüfprotokoll](PRUEFBERICHT.md)

Zur lokalen Fassung gehört `release\Vorschau\Snake-Neon-Orchard.mp4`. Die 32 Sekunden lange Demo zeigt Menü, Arena und Zeitjagd auf einer festen Route mit Musik und Bissgeräuschen. Zum Spielen genügt die EXE.

## Die vier Spielarten

| Taste | Spielart | Ziel | Ränder |
| --- | --- | --- | --- |
| 1 | Kampagne | Schließe Tutorial, Klassisch und Erweitert ab. Für jede geschaffte Stufe schaltest du Endlos frei. | Offen |
| 2 | Zeitjagd | Sammle in 90 Sekunden möglichst viele Punkte. Sterne verlängern die Runde. | Offen |
| 3 | Arena | Weiche den orangefarbenen Blöcken aus. Überlebe so lange wie möglich. | Geschlossen |
| 4 | Tageslauf | Spiele die 90-Sekunden-Herausforderung mit einem Tagesrekord und Hindernissen. | Offen |

Die drei Arcade-Spielarten stehen von Anfang an zur Verfügung. Beim Start hast du zwei Sekunden zur Orientierung. Eine Richtungstaste lässt dich sofort losfahren. Offene Ränder verbinden gegenüberliegende Seiten. Eine Kollision mit dem eigenen Körper beendet jede Runde. Ein vollständig gefülltes Brett zählt als Sieg.

### Serien, Turbo und Sterne

* Eine Frucht bringt zehn Basispunkte. Erreichst du die nächste Frucht innerhalb von drei Sekunden, steigt der Faktor um eins bis maximal ×5. Danach zählt die Serie weiter.
* Jedes fünfte Ziel ist drei Sekunden lang ein Stern. Er gibt zusätzlich 50 Punkte und in Zeitjagd und Tageslauf drei Sekunden. Verpasst du das Fenster, bleibt eine normale Frucht auf dem Feld.
* Halte **Umschalt**, um schneller zu fahren. Der Vorrat reicht anfangs für zwei Sekunden. Jede Frucht füllt bis zu 0,6 Sekunden nach, jeder Turbo-Biss bringt fünf Extrapunkte. Der fünfte Treffer einer ununterbrochenen Serie kann so 105 Punkte bringen.
* Im Tageslauf bestimmt das lokale Kalenderdatum das Startbrett und die Zufallsfolge. Dich erwarten am selben Tag dieselben Ausgangsbedingungen. Wo die nächste Frucht erscheint, hängt auch von den Feldern ab, die deine Schlange inzwischen belegt.

### Kampagne

| Stufe | Früchte pro Level | Ziel | Nächste Freischaltung |
| --- | ---: | --- | --- |
| Tutorial | 5 | Level 10, 50 Früchte | Klassisch |
| Klassisch | 4 | Level 15, 60 Früchte | Erweitert |
| Erweitert | 3 | Level 25, 75 Früchte | Krone für das Schlangenlogo |

In der Kampagne gibt jede Frucht zehn Punkte. Die alten Rekorde und Freischaltungen bleiben gültig. Endlos teilt sich den Rekord mit seiner jeweiligen Stufe. Das Tempo steigt bis zu einem Minimum von 42 Millisekunden pro Zug. In Erweitert zeigen ein Ring um die Frucht und der Countdown rechts, wie lange sie noch liegen bleibt. Bei Ablauf wechselt sie die Position. Der Hinweis auf eine neue Stufe erscheint neben dem Spielfeld.

<details>
<summary>Die späten Stufen in Erweitert</summary>

Ab Level 10 wechselt die Schlange in **Hardcore** zu Orange. Die Frucht bleibt etwa drei Sekunden. Ab Level 15 leuchtet sie in **Unmöglich** rot und du hast zwei Sekunden. Ab Level 20 wird das Feld in **Verflucht** dunkel. Ein Grabstein mit rotem Rand ersetzt die Frucht für rund 1,75 Sekunden. Die Wände bleiben offen.

Mit der automatischen Musikwahl wechseln die Stücke an diesen Übergängen. In Verflucht übernehmen tiefe Flächen, Glocken und eine Spieldose. Auch Fressen, Levelaufstieg und Highscore haben dort eigene Klänge. Endlos bleibt nach Level 25 in dieser Stufe.

</details>

## Bedienung

| Taste | Funktion |
| --- | --- |
| 1 bis 4, Tab, ↑ und ↓ | Spielart im Menü wählen. Shift + Tab wechselt zurück. |
| ← und → oder A und D | Freigeschaltete Kampagnenstufe wechseln. Am Ende der Auswahl geht es zur nächsten Spielart. |
| Pfeile oder WASD | Lenken, aus der Pause direkt weiterfahren |
| Enter oder Leertaste | Im Menü starten, nach dem Ende erneut spielen |
| Leertaste | Pausieren und weiterfahren. Ein Wechsel zu einem anderen Fenster pausiert automatisch. |
| R | Lauf neu starten |
| Esc | Einstellungen schließen oder ins Menü zurückkehren |
| E | Endlos für eine abgeschlossene Kampagnenstufe umschalten |
| Umschalt halten | Turbo in den drei Arcade-Spielarten |
| C | Farbe wechseln. Lagune, Plasma, Mango und Komet sind direkt verfügbar. Die späten Kampagnenstufen haben eigene Signalfarben. |
| F1 | Einstellungen aufrufen oder schließen |
| M | Ton stumm schalten oder wieder einschalten |
| F11 | Zwischen Vollbild und Fenster wechseln |
| F3 und F4 | Messwerte einblenden und Leuchteffekte umschalten |
| L | Bei aktiver Messanzeige in der Kampagne fünf Level vorspulen. Der Testlauf vergibt weder Rekorde noch Freischaltungen. |

Im Einstellungsfenster springst du mit **Tab** oder **Umschalt + Tab** zwischen den Optionen. Die Pfeiltasten ändern die Lautstärke, **Enter** oder die **Leertaste** betätigen die markierte Schaltfläche. **Esc** schließt das Fenster.

Der Vorspann lässt sich mit einer Taste oder einem Klick überspringen. In den Einstellungen kannst du ihn für spätere Starts abschalten, Bewegungen reduzieren, beide Lautstärken getrennt regeln und die Spielmusik durchschalten. **Automatisch** folgt der jeweiligen Stufe. **Neon Orchard** spielt die neue Arcade-Musik auch in der Kampagne.

## Spielstände

Das Spiel speichert Einstellungen und Freischaltungen unter `%APPDATA%\SnakeSpiel\settings.json` und die Rekorde unter `%APPDATA%\SnakeSpiel\highscores.json`. Es schreibt eine neue Datei zunächst neben den alten Stand und ersetzt ihn nach erfolgreichem Schreiben. Die Schlüssel `easy`, `normal` und `hard` bleiben erhalten. Arcade verwendet `sprint`, `arena` und pro Tag `daily-JJJJMMTT`.

Mit `Snake.exe --portable` liegt ein **getrennter Spielstand** im Ordner `Spielstand` direkt neben der EXE. Dafür braucht das Spiel dort Schreibrechte. Das eignet sich auch für Testrunden. Die Musik wird beim Start erzeugt und für die Wiedergabe in `%TEMP%\SnakeSpiel\audio` zwischengespeichert.

## Entwickeln und prüfen

Du brauchst das .NET-10-SDK mit Windows-Desktop-Unterstützung oder Visual Studio 2026 mit der Arbeitslast .NET-Desktopentwicklung. Öffne `Snake Spiel.slnx` und wähle bei Bedarf **Snake Spiel** als Startprojekt.

```powershell
dotnet build "Snake Spiel.slnx" -c Release
dotnet run -c Release --project Tests
dotnet run -c Release --project Tests/Desktop
dotnet publish "Snake Spiel.csproj" -c Release -p:PublishProfile=Windows-EigenstaendigeEXE
```

Der letzte Befehl erzeugt eine einzelne EXE mit eingebauter .NET-Laufzeit. Die Windows-Fassung ist lokal gebaut und unsigniert. Das Profil und die Skripte lesen die Version aus `Snake Spiel.csproj`.

| Datei oder Ordner | Aufgabe |
| --- | --- |
| `Game/GameEngine.cs`, `Game/Difficulty.cs` | Raster, Bewegung, Eingabepuffer, Kollisionen, belegte Felder, Futter und Kampagne |
| `Game/ArcadeRun.cs` | Tageswert, Hindernisformen, Spielzeit, Tempo, Serie, Sterne und Turbo |
| `Game/StepClock.cs`, `Game/GridMotion.cs` | Logikschritte und flüssige Interpolation durch die Feldränder |
| `Game/GameSettings.cs`, `Game/HighScoreService.cs`, `Game/PlayerFiles.cs` | Freischaltungen, Einstellungen, Rekorde und Dateizugriff |
| `Game/Synth.cs`, `Game/SoundBank.cs`, `Game/ArcadeSound.cs` | Synthesizer, acht Musikschleifen, Intro und Effekte |
| `Game/SoundEngine.cs`, `Game/WaveOutMusic.cs` | Wiedergabe, Schleifen und Überblendungen |
| `MainWindow.xaml(.cs)`, `App.xaml` | Fenster, Zustandswechsel, Eingaben, Bildschirmaufteilung und Stile |
| `MainWindow.Modes.cs`, `MainWindow.Board.cs` | Auswahl und Anzeigen, Schlange, Futter, Restzeitring und Bissanimation |
| `Visuals/`, `Assets/` | Vektorgrafiken für Titel, Landschaft, Schuppen und Früchte sowie die bestehenden Logos |
| `Tests/`, `Tests/Desktop/` | Logik und Audio ohne WPF sowie separate WPF-Prüfungen mit temporärem Profil |
| `spielen.cmd` | Bauen und starten. Laufende Spiele bleiben offen. |
| `pruefen.cmd` | Bauen und beide Testprogramme ausführen. Protokoll in `Claude outputs\pruefung.log` |
| `veroeffentlichen.cmd` | Lokale EXE in `release\v2.0.0\` erzeugen |
| `version-freigeben.cmd` | Änderungen committen, taggen, zu GitHub hochladen und die EXE bauen |

Für reproduzierbare Fensterbilder kannst du hinter dem Befehl für `Tests/Desktop` den Parameter `-- "C:\Temp\Snake-Bilder"` ergänzen. Der Teststand misst Layout und Zustandsübergänge in einem eigenen WPF-Fenster und schreibt die Bilder dort als PNG.

## Musik und Darstellung

Der Vorspann verbindet Raster, Anflug, Biss, Titel und Untertitel über denselben Zeitplan wie seine Musik. Vom Einschlag bis zum Untertitel liegen vier Schläge. Das Ende geht über einen Am7-Akkord in die Menümusik über. Die Arcade-Schleife läuft mit 120 BPM über 16 Takte. Das Echo greift über die Schleifengrenze hinweg.

Die Spiellogik läuft schrittweise. Die Darstellung interpoliert zwischen den Schritten, dreht die Schuppen in Kurven und spiegelt Segmente an offenen Rändern. Ein Biss löst eine farbige Welle vom Kopf bis zur Schwanzspitze aus. Das Spiel behält häufig verwendete Grafikpinsel und Leuchtbilder für weitere Bilder im Speicher.

## Repository und Lizenz

[Snake-Spiel auf GitHub](https://github.com/AlexanderLast93/Snake-Spiel) · [Bisherige Releases](../../releases/latest)

Copyright (c) 2026 Alexander Last.
