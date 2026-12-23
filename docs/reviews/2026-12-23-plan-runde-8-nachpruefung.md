# Nachprüfung: Plan Runde 8 (PR #442)

Delta `cf39e70d..0b3b7ead` · reine Doku, nur Codelesen (keine Testläufe laut Auftrag) · 23.12.2026

## 1. Merge-Empfehlung: **ja**

Alle Befunde aus `2026-12-23-plan-runde-8.md` sind im Plantext behoben. Die neuen Aussagen passen zum Code. Zwei P3 kann die Spur
`aufzeichnung` bei der Umsetzung klären.

## 2. Befunde

| Befund | Stand | Nachweis (Head `0b3b7ead`) |
|---|---|---|
| P1-1 Tongerät | behoben | Eingabe 3 (`TurnEnded`); Abnahme mit Werten über 0. Code: `TurnEnded` → `SampleQueue.SoundLeft`, ohne `IPlaybackSoundOutput` 0. |
| P1-2 Spielstände | behoben | Eingabe 4 deckt `Names`, `Exists`, `Read` und Fehler; Wiedergabe mit eigener `ISaveStorage`. `FolderSaveStorage` in den Dateigrenzen. |
| P2-1 Dateigrenzen | behoben | Alle drei Spuren haben „Dateien:“, Reihenfolge nacheinander; keine zwingend nötige Datei fehlt. |
| P2-2 Schriften | behoben | Eingabe 5; Herkunft über `BitmapFontSelection.Origin` und `BossFont.IsReference` ohne weitere Datei lesbar. |
| P2-3 Originalschutz | behoben | `.bombrec` in `.gitignore` und `GUARDED_SUFFIXES`, Selbsttest in den Dateigrenzen. |
| P2-4 Absturz | behoben | „Absturzfest“ und Abnahme „Ausnahme mitten im Lauf“ (siehe P3-1). |
| P3 (sechs Punkte) | behoben | Commit-Kennung und Prüfpunkte, Laufwerk, Parameter statt Taste, Höchstwerte, „bitgleich zur Base“, E15 im Katalog. |

Liste der Eingaben: Uhr, Laufwerk, Zeit, `ScreenInput`, gehaltene Tasten, `TurnEnded`, `ISaveStorage`, `BOMB.CFG`, Schriften und
Originaldateien decken die Parameter von `GameFlow` und die übrigen Dateizugriffe ab. Keine fehlende Eingabe gefunden.

**P3-1 (Verdacht) – „Absturzfest“ nennt nur die Eingabe vor dem Update** (`docs/arbeitspakete.md` Z. 89). Gehaltene Tasten, `TurnEnded`
und Speicherantworten entstehen während des Updates; auch sie müssen vor der Verwendung gesichert sein, sonst erreicht die Wiedergabe
die Ausnahme nicht. „Auf dem Datenträger“ heißt sinnvoll: an das Betriebssystem übergeben (Erzwingen je Update gefährdet 0,5 ms).

**P3-2 – Wiedergabe mit Ausnahme** (Z. 91–92, 115): „auf dem Datenträger ändert sich nichts“ gegen „Bei einem Absturz entsteht eine
Textdatei“ (E15). Die Spur `protokoll` sollte sagen, ob das auch in der Wiedergabe gilt.

## 3. Ausgeführte Prüfungen

- `git diff --stat cf39e70d 0b3b7ead`: 3 Dateien, nur `docs/`; das mitgeführte Erstreview ist gleich dem auf `main`. PR-Head = `0b3b7ead`.
- Codelesen: `GameFlow.cs`, `DesktopGame.cs`, `SpeakerOutput.cs`, `FolderSaveStorage.cs`, `BossFont.cs`, `GameDataCheck.cs`,
  `originalschutz_pruefen.py`, `release_pruefen.py`; Codesuche nach Zeit-, Zufalls- und Umgebungszugriffen. `tools/pruefen.sh`: nicht ausgeführt.
- `[APPROX]`: keine neuen.
