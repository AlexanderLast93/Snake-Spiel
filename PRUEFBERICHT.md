# Prüfbericht für Snake · Neon Orchard 2.0.0

Am 28. und 29. Dezember 2026 unter Windows x64 mit .NET 10 geprüft. Die lokale Fassung ist eine einzelne, unsignierte Windows-EXE mit eingebauter Laufzeit. Der [Entwicklungsplan](ROADMAP.md) enthält die Bestandsaufnahme und die nächsten Ausbaustufen.

## Ergebnisse

| Prüfung | Ergebnis |
| --- | --- |
| Ausgangsstand 1.8.0 | Release-Build fehlerfrei, 294 bestehende Prüfungen bestanden. |
| Lösung 2.0.0 | Release-Build aller drei Projekte mit 0 Fehlern und 0 Warnungen. |
| `pruefen.cmd` | Debug-Build erfolgreich, 326 Prüfungen für Logik, Daten und Audio sowie 54 WPF-Prüfungen bestanden. Alle drei Rückgabewerte sind 0. |
| Spielfeld | Bei gleichem Tageswert und gleichen Zügen reproduzierbare Folge. Sämtliche freien Zellen der drei Tagesmuster und der Arena sind vom Start aus erreichbar. |
| Darstellung | WPF-Layout in 960 × 600, 1280 × 720, 1440 × 900 und 1920 × 1080 überprüft. Zusätzlich gerenderte Bilder für die Sichtkontrolle. |
| Paket | `release\v2.0.0\Snake.exe` mit dem Visual-Studio-Profil gebaut. Eine Kopie mit identischer Prüfsumme wurde separat mit `--portable` gestartet. |

Für den Gegencheck wurden die 44 Projektdateien in ein leeres Verzeichnis kopiert. Alle drei Projekte ließen sich ohne vorhandene Ausgabeordner oder Visual-Studio-Zwischendateien bauen. Auch aus dieser Kopie bestanden alle 380 Prüfungen.

## Spielregeln im WPF-Fenster

Die Prüfung führt die Schlange Reihe für Reihe durch die Kampagne. Dafür liegt vor jedem Schritt gezielt eine Frucht auf dem nächsten Feld. Die regulären Ziele und das Wachstum bleiben aktiv. Der folgende Ablauf prüft die Übergänge und die gespeicherten Ergebnisse. Er sagt nichts über die Schwierigkeit für menschliche Spieler aus.

| Stufe | Früchte | Punkte | Länge | Ergebnis |
| --- | ---: | ---: | ---: | --- |
| Tutorial | 50 | 500 | 54 | Klassisch freigeschaltet und ausgewählt |
| Klassisch | 60 | 600 | 64 | Erweitert freigeschaltet und ausgewählt |
| Erweitert | 75 | 750 | 79 | Krone, Siegtafel, Neustart und Endlos geprüft |

Weitere Fälle laufen mit eigenen Testaufbauten.

* **Wertung** · Ein vorgespulter Durchgang mit verkürztem Restziel vergibt weder Freischaltung noch Rekord. Das letzte freie Feld eines eigens verkleinerten Spielbereichs ergibt einen Sieg. Der letzte mögliche Stern kann eine Zeitrunde verlängern.
* **Tempo** · Nach dem Richtungswechsel im Turbo stimmen Biss und Punktestand. Während der Pause bleibt die Zeit stehen. Ein verspäteter Schritt ändert den Spielstand nicht. Eine Wandkollision und das Zeitende weisen die jeweiligen Rekorde aus.
* **Zustände** · Der Fokuswechsel pausiert den Lauf. Die Einstellungen überdecken keine anstehende Endtafel. Die letzten Funken laufen nach einer Freischaltung aus und die Bildschleife endet. Beim Wechsel ins Menü verschwinden Hindernisse und Zeitregeln der vorherigen Runde. Die Hinweise der späten Kampagnenstufen erscheinen neben dem Spielfeld. Der Countdown bleibt auch bei 960 × 600 sichtbar.
* **Kompatibilität** · Testdateien mit alten Rekordschlüsseln, Freischaltungen, fehlenden Optionen und ungültigen Werten werden geladen. Die Tests schreiben in eigene Verzeichnisse.

## Bedienung am Windows-Desktop

Die eigenständige Fassung lief mit einem separaten, stummgeschalteten Profil. Geprüft wurden Intro, Moduswechsel, Zeitjagd, Lenken, Pause, Einstellungen, Farb- und Musikwahl, Fenster und Vollbild sowie die Ergebnistafel nach einer Wandkollision in der Arena. Beim Neustart waren die eingestellte Farbe Plasma und die Musikwahl Neon Orchard wieder vorhanden. Die Messanzeige zeigte in einer Stichprobe bei 125 % Skalierung rund 60 Bilder pro Sekunde.

Im Einstellungsfenster ließ sich die Musiklautstärke mit der linken Pfeiltaste von 45 auf 40 Prozent ändern. Tab und Umschalt + Tab wechselten den Fokus in beide Richtungen. Enter aktivierte die reduzierte Bewegung, die Leertaste schaltete den Vorspann ab. Mit Esc, 4 und Enter startete der Tageslauf mit den gewählten Optionen. Ein weiterer Start der geprüften EXE übernahm diese Auswahl und die gespeicherten Werte. Nach einem erneuten Besuch der Einstellungen blieb die Spielfläche frei vom zuvor sichtbaren Musikhinweis.

Ein Tageslauf ohne Richtungswechsel lief auf der freien Startreihe von 1:30 bis 0:00. Die Anzeige wechselte zu „Zeit um“. Enter startete denselben Tageslauf wieder bei 1:30.

## Musik und Vorschau

Die selbst erzeugte Arcade-Schleife dauert 32 Sekunden. Bei 44,1 kHz lagen der Effektivwert bei 0,144 und der Spitzenwert bei 0,72. Die Differenz zwischen letztem und erstem Sample betrug 0,0032. Die sieben neuen Effekte unterscheiden sich und klingen auf null aus. Eine separate Mischung aus Musik und Effekten wurde angehört. Die Tonausgabe des laufenden Spiels über die Lautsprecher blieb beim Fenstertest stumm.

Die lokale Datei `release\Vorschau\Snake-Neon-Orchard.mp4` zeigt eine gekennzeichnete Demo mit festgelegten Zügen und Früchten. Bild und Ton wurden separat aus Spielgrafik und Synthesizer erzeugt. Die Prüfung per Decoder ergab 960 Bilder in 1280 × 720 bei 30 Bildern pro Sekunde mit H.264-Video und AAC-Stereoton bei 44,1 kHz. Die Demo hat keinen Einfluss auf Rekorde.

## Wiederholen

`pruefen.cmd` erzeugt das Protokoll `Claude outputs\pruefung.log`. Mit `dotnet run -c Release --project Tests/Desktop -- "C:\Temp\Snake-Bilder"` lassen sich die Fensterbilder erzeugen. Das [Handbuch](README.md) beschreibt den Einzeldatei-Build.

Die SHA-256-Prüfsumme der geprüften EXE lautet `EA66E50DC0D4982DD8AEB23C95F541228163731DD6457DD9F60349E9E5B5D065`. Ein neuer lokaler Build kann eine andere Prüfsumme haben.
