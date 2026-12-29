# Snake · Roadmap

## Bestandsaufnahme vom 28. Dezember 2026

Ausgangspunkt ist der lokale Stand 1.8.0 mit neun bereits geänderten Dateien. Der erste Release-Build hatte keine Warnungen und keine Fehler. Alle 294 vorhandenen Prüfungen waren grün. Die Tests deckten die Spiellogik, das Timing, die gespeicherten Einstellungen und die Audioerzeugung gut ab. Sie erreichten die Zustandswechsel im WPF-Fenster bisher kaum.

* **Erhalten** · Die drei aufeinander aufbauenden Kampagnen, die Krone, der Endlos-Schalter, die alten Rekordschlüssel, das AL-Logo und die Musik aus dem Synthesizer bleiben Teil des Spiels.
* **Spielregeln** · Beim Vorspulen wurde nur der Rekord gesperrt. Die Schlusslogik konnte dennoch die nächste Stufe und die Krone freigeben. Ein vollständig gefülltes Brett landete in der roten Game-Over-Tafel. Ein weiterer Schritt nach einem Sieg meldete eine Niederlage.
* **Bedienung** · Alt-Tab ließ die Schlange weiterlaufen. Gehaltene Tasten konnten eine Pause direkt wieder aufheben. Das Einstellungsfenster konnte sich mit der verzögerten Ergebnistafel überschneiden.
* **Lesbarkeit** · Das Futter war meist ein einziger pulsierender Punkt. Beim Fressen lagen Effekt und interpolierter Kopf zeitlich auseinander. Lange Anzeigen und die große rechte Seitenleiste kosteten auf kleinen Bildschirmen Spielfläche.
* **Auslieferung** · Das Visual-Studio-Profil zielte auf einen veralteten Versionsordner. Die Projektbeschreibung erwähnte noch einen Sprecher.

## 2.0 · Umgesetzt und am 29. Dezember 2026 lokal geprüft

Die Ergebnisse stehen im [Prüfbericht](PRUEFBERICHT.md). Die [Spielanleitung](README.md) beschreibt die Bedienung und die Regeln.

| Rang | Ziel | Ergebnis |
| --- | --- | --- |
| P0 | Verlässliche Runden | Echte Siege, Testläufe, volle Bretter, Pause und Neustart sind eindeutig getrennt. Bestehende Spielstände bleiben lesbar. Die Pause greift auch beim Fensterwechsel. |
| P1 | Eine Schlange mit Charakter | Kopf, Augen, Schuppen und Schwanz bleiben an Kurven und Rändern lesbar. Ein Biss zieht die Frucht zum Maul und schickt eine Farbwelle durch den Körper. |
| P1 | Drei zusätzliche Spielarten | Zeitjagd, Arena und Tageslauf sind sofort verfügbar, erklären ihre Regeln im Menü und führen eigene Rekorde. Die Kampagne vergibt weiter zehn Punkte pro Frucht. |
| P1 | Klang und Rhythmus | Frucht, Stern und Serie sind hörbar unterscheidbar. Ein eigener Arcade-Loop läuft ohne harte Schnittkante. Musik und Effekte bleiben separat regelbar. |
| P2 | Einstieg und Komfort | Das Menü zeigt Ziele, Rekorde und Optionen vor dem Start. Die Optionen sind mit der Tastatur erreichbar. Farbe, reduzierte Bewegung und Intro-Wahl überstehen einen Neustart. |
| P2 | Auslieferung | Logiktests, gerenderte Fensterprüfung und ein Start der lokalen Windows-Fassung sind protokolliert. |

## Nächste Schritte ab 2.1

| Etappe | Nutzerwert | Nächster prüfbarer Schritt |
| --- | --- | --- |
| 2.1 · Training | Schwierige Wendungen ohne Druck üben | Drei kurze Aufgaben mit festen Startpositionen, Rückspulen und gesperrter Rekordwertung. |
| 2.2 · Eigene Arenen | Kurse bauen und lokal austauschen | Editor mit Startkorridor, Erreichbarkeitsprüfung und Versionsnummer im Level-Format. |
| 2.3 · Geist und Wiederholung | Die eigene Bestzeit auf derselben Strecke jagen | Startwert, Regelversion und Richtungswechsel je Tick speichern. Testläufe müssen im Replay denselben Endstand ergeben. |
| 2.4 · Couch-Modus | Zu zweit am selben Rechner spielen | Gleichzeitige Kollisionen und geteilte Eingaben zuerst in der Engine testen. Danach Controllerbelegung und lokales Duell. |

### Balance vor dem nächsten Ausbau

Je fünf kurze Spieltests pro Modus mit unterschiedlichen Personen. Drei Beobachtungen entscheiden, welche Anpassung zuerst kommt.

1. **Stern** · Wissen die Spieler nach dem ersten Stern, wie sie den nächsten auslösen und was er bringt? Bei Unklarheit zuerst die Anzeige verbessern.
2. **Arena** · Wie viele erste Versuche enden, weil die Spieler am Rand einen Durchgang erwarten? Bei häufigen Verwechslungen die Wand vor dem Start deutlicher markieren.
3. **Kleine Fenster** · Sind Kopf, nächste Frucht und Restzeitring bei 960 × 600 auch im Turbo lesbar? Im Zweifel den Leuchteffekt verkleinern und das Ziel stärker abheben.

Training hat Vorrang, weil es diese drei Fragen mit kurzen, wiederholbaren Aufgaben direkt aufgreift. Für Geist und Wiederholung muss später der Spielfeldaufbau einschließlich Regelversion speicherbar sein. Dafür lässt sich das Dateiformat der eigenen Arenen mitnutzen.
