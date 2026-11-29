# Review PR #198 – Plan Runde 3: Folgespuren gemergt, Spur `p3-runde-3b`

Geprüft: Base `b4218fde1b15775591f420ac5eddca84b4b54da7`, Head `efbd179e7e5bb1f3bca75fbb1474d4b5dac9faf1`
(`git rev-parse HEAD` = Head, `git status --porcelain` leer). Reviewer: Claude Sonnet 5.5, frische Sitzung ohne Beteiligung am PR.
Nur Doku (`docs/arbeitspakete.md`, `docs/vorlagen/dosbox-aufnahme.md`); kein `dotnet`/`tools/pruefen.sh` (nichts zu bauen, CI entfällt).
Gegenbeispiele erneut ausgeführt: – (keine genannt). Erwartet offen: – (keine genannt).

## 1. Merge-Empfehlung

**Nein** für Head `efbd179`, **nur Codelesen** (Doku-Prüfung gegen Issues, Merge-Kommentare und `feld.md`/`zug.md`; Testnachweis nach
`zusammenarbeit.md` §6 Nr. 4 entfällt bei reiner Doku). Grund: P2-1 – die Berichtigung der Fundstelle der Rotation führt selbst
eine falsche Fundstelle ein (`0C79:0428` als „Einbau“). Der Fix ist eine Zeile; danach kann der Plan ohne weitere Prüfung der
übrigen Punkte gemergt werden (Nachprüfung nur Delta). Alles andere stimmt (siehe 3).

## 2. Befunde

**P2-1 – „Einbau `0C79:0428`“ ist falsch; `0428` ist die Umkehr, der Einbau ist `0C79:0244`.**
[`docs/arbeitspakete.md` Z. 189](https://github.com/kaaasi/bomb-redone/blob/efbd179e7e5bb1f3bca75fbb1474d4b5dac9faf1/docs/arbeitspakete.md#L189)
(Spur `bilder-s4-feld`, Inhalt): „Handler `0C79:00E3`, Einbau `0C79:0428`“. Beleg: [`feld.md` §10](https://github.com/kaaasi/bomb-redone/blob/efbd179e7e5bb1f3bca75fbb1474d4b5dac9faf1/docs/analyse/feld.md#L562)
(Einheit-Tabelle und Aufzählung): „**Einbau** `0244(PV)` (`0000:0440`) … Handler **`00E3`**“; „**`0428`** kehrt `E8EC` um …
Aufgerufen nur von `O8:08F9`“; Variablentabelle `E8EC`: „`04B9`, `0428`“ (Start vorwärts bzw. Umkehr). Dasselbe sagt die
PR-Beschreibung von #190 („Einbau `0244` … Umkehr `0428`, Handler `00E3`/`0195`“) und der Plan selbst weiter unten
([Z. 221](https://github.com/kaaasi/bomb-redone/blob/efbd179e7e5bb1f3bca75fbb1474d4b5dac9faf1/docs/arbeitspakete.md#L221): §3.3 „`0C79:0428` statt `[APPROX]`“ meint die Umkehr).
Nachprüfbar: `grep -n "0244\|0428" docs/arbeitspakete.md` → nur Z. 189 und 221, `0244` kommt gar nicht vor; die PR-Beschreibung
nennt die Änderung ausdrücklich „Fundstelle der Rotation … berichtigt“, `AGENTS.md` §2 Nr. 7 verlangt Fundstellen, die stimmen.
Vorschlag: „Handler `0C79:00E3`/`0195`, Einbau `0C79:0244`, Umkehr `0C79:0428`; Schritt und Richtung `[ORIGINAL]`, Takt `[APPROX]`
nach R3-D4“. Alter Wortlaut („Takt, Schritt, Richtung `0C79:0428`“) war ebenfalls ungenau; die Berichtigung soll nicht bei einer
Hälfte bleiben.

Keine weiteren Befunde.

## 3. Ausgeführte Prüfungen (gegen die Prüfpunkte)

**a) Spur deckt #194–#197 und den Hinweis aus #190 ab – ja.**
Issues gelesen: #194 (S4F-P3-1 `PaletteRotation.Remove`, Review `bilder-s4-feld`), #195 (S4F-P3-2 None/DAC 30..59), #196 (S4Z-P3-1
Flugvergleich), #197 (S4Z-P3-2 Faltung über 90°); alle `befund`+`P3`, offen, ohne Verweis auf einen PR. Die Spur nennt sie in der
Reihenfolge #194, #195, #196, #197 mit dem Inhalt der Reviews (`docs/reviews/2026-11-29-bilder-s4-feld.md` P3-1/P3-2,
`…-bilder-s4-zug.md` P3-1/P3-2; dort stimmen mit „Abstand der beiden Schritte begrenzen“ und „`180 − Winkel`
durch einen Test festlegen“). Hinweis #190 (PR-Beschreibung „Gemeinsame Dateien“, Übergabe „Offen“): `runde.md` §3.2 nennt die
Richtung des `Move` verkehrt, §3.3 `0428` noch `[APPROX]`. Beides in `runde.md` vorhanden:
`grep -n "A0DE\|0428" docs/analyse/runde.md` → Z. 70 („`Move` 16 Byte `DS:A0DE` → `DS:3706`“, §3.2) und Z. 96 („`0C79:0428` …
`[APPROX]` Laufrichtung“, §3.3, vor `### 3.4` Z. 99); [`feld.md` §10](https://github.com/kaaasi/bomb-redone/blob/efbd179e7e5bb1f3bca75fbb1474d4b5dac9faf1/docs/analyse/feld.md#L562)
belegt die richtige Richtung (Quelle `DS:3706`, Ziel `DS:A0DE`). Die Spur schreibt „`DS:3706` → `DS:A0DE`“ – richtig herum.
„Teile“ (Tests / Code, Kommentar, Doku) passen zur Aufteilung der Issues (#195 ist der einzige mit Code/Kommentar).

**b) Dateigrenzen passen zu den Issues – ja.**
#194 → `src/BombRedone.Core/Graphics/PaletteRotation.cs` (Z. 112 im Review) = `Core/Graphics/*` ✓. #195 → Rundenbeginn/DAC aus
`MenuGraphics.DefaultColors` (`PlayfieldScreen.cs` Z. 75, `grep -rn DefaultColors src`) = `UI/Screens/Playfield*` ✓. #196 →
`tests/BombRedone.UI.Tests/Screens/PlayfieldShotWallSessionTests.cs` = „zugehörige Tests“ ✓. #197 →
`src/BombRedone.Core/Turn/TurnSession.cs` Z. 142 = `Core/Turn/*` ✓ (+ Test). Werkzeuge `tools/reverse-engineering/{feld_rotation,feld_schuss,zug}*`
und `docs/analyse/{feld,zug}.md` existieren (`ls`). `runde.md` „nur §3.2, §3.3“ deckt sich mit dem Hinweis; die Spur `bilder-s4-feld`
hatte `runde.md` §2, §7 Nr. 1–3 (Z. 197), `bilder-s4-zug` §7 Nr. 4–5 – keine Überschneidung, beide Spuren sind gemergt. Der Satz
„nur soweit ein Issue es verlangt; Probe-Hashes und Sollwerte bleiben (nur Ergänzungen)“ schützt `analyse/feld/rotation/hashes.tsv`.
`docs/arbeitspakete.md` Z. 150 („danach `p3-runde-3b`, dann Gesamtreview und Rundenende“) und der Schlusspunkt der Spur („Danach:
Gesamtreview … `anhang.md` C“) sind gleich gefasst.

**c) Statuszeilen #190/#191 stimmen mit den Merge-Kommentaren – ja.**
Merge-Prüfung #190 (Kommentar vom 29.11., 16:51): „Review-Freigabe; nur P3 → #194, #195“; `docs/reviews/2026-11-29-bilder-s4-feld.md`
ist `#192: ja` – die Statuszeile „Review #192 ja, gemergt (#190); P3 #194, #195“ stimmt. #191: „Review #193 ja“, „Integrationstest lokal
auf `main` `4735bbb` + PR … 2352/0/0“, „nur P3 → #196, #197“ – Statuszeile „Review #193 ja, gemergt (#191, Integrationstest auf
`main` + PR); P3 #196, #197“ stimmt. Beide PRs sind `merged` (`mcp__github__pull_request_read get`), `git log origin/main` zeigt #191
und #193 als letzte Merges; Abschnittsüberschrift „… Folgespuren gemergt 29.11.2026“ passt. Die Zeile „Nach Sitzung 4“ (Z. 254:
„Palettenrotation, `PV`/#39 erledigt (`bilder-s4-feld`, #190); offen für Sitzung 5 …“) deckt sich mit den Befunden der Übergaben.

**d) Nachträge Sitzung 5 in `dosbox-aufnahme.md` – stimmen.**
- „Hintergrund None neu (Auswahl „N“, `s4_14` zeigt Sky)“: `feld.md` §11 „Befund None (N, `s4_14`): … zeigt Sky … Ursache offen“;
  Übergabe #190 „Offen: Bild „N“ (`s4_14`) zeigt Sky statt None“; Leitstellen-Kommentar „Befund None geht in die Aufnahmeliste
  Sitzung 5“ ✓.
- „Wand NO mit Schuss nach links bei Wind < 0 (Wind in der Kopfzeile prüfen)“: `zug.md` Z. 196–199 („links greift sie bei Wind 26 > 0
  nicht … Die linke Regel bei Wind < 0 zeigt Sitzung 4 nicht (Wind 26)“); Übergabe #191 „Offen: Linke Randregel NO bei Wind < 0“;
  Wind mit Vorzeichen aus dem Pfeil der Kopfzeile (`zug.md` Z. 161) ✓.
- „Winkel und Kraft der Kopfzeile sind das Ziel des nächsten Schusses“: `zug.md` Z. 180 („mit dem Ziel des nächsten Schusses“) und
  PR-Text #191 („Hinweis Leitstelle … Werte der Kopfzeile (Ziel des nächsten Schusses)“) ✓.
- „Waffe notieren (Sitzung 4: Incinerator statt Lead Ball)“: `zug.md` Z. 173 („Incinerator … nicht Lead Ball“), Z. 211 (Panzerinfo
  `s4_51`) ✓.
Der Stand „Punkte 1–5 aufgenommen (kaaasi/bomb-referenz#13), `TIME` wirkt nicht (`s4_01`)“ blieb unverändert; Punkte 6–12 und 13
(Spielstände) sind weiter offen.

**Akzeptierte `[APPROX]`:** keine neuen. Die Änderung am Taktvermerk („Takt `[APPROX]` nach R3-D4“) deckt sich mit `feld.md` §10
(„`[APPROX]` Frequenz“, 18,2 Hz / ≈ 70 Hz) und #189. **Annahmen (ungeprüft):** Inhalt der Review-PRs #192/#193 selbst (nur über Dateien
und Kommentare belegt); `bilder/`-Dateien im Referenz-Repo (kein Zugriff nötig).

**Nachprüfung:** nur Delta am Head – `docs/arbeitspakete.md` Z. 189 (P2-1); danach reicht „Ja“ ohne neuen Lauf.
