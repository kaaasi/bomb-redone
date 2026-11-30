# Review: PR #211 – Plan Runde 4, Welle 1 `computer-grund`

- **PR:** #211 · **Base:** `dfe4803ece5954e2564c8f34713d9a2300298764` (= `origin/main`) · **Head:** `df7d74ac142e67360d23636514daefb71542b280`
- **Prüfstand:** Checkout genau auf dem Head (`git rev-parse HEAD` gleich Head-SHA, `git status --porcelain` leer). Nur Doku, kein
  `tools/pruefen.sh`, kein SDK. Reviewer: frische Sitzung (Claude), keine Mitarbeit am PR.

## 1. Merge-Empfehlung: **nein** (für diesen Head)

Der Plan ist im Kern übernahmefähig und die Fundstellen in `runde.md` stimmen, aber drei P2 sind offen (`zusammenarbeit.md` §6
Nr. 5: offene P2 vorher beheben). Alle drei sind Textkorrekturen der Leitstelle; danach Delta-Prüfung nach §5 Punkt 4 genügt
(nur P2/P3, keine Nachprüfung).

## 2. Befunde

| ID | Prio | Befund |
|---|---|---|
| F1 | P2 | Dateigrenze fehlt: `UI/Screens/ScoreBattleFlow.cs` (und ggf. `ShopScreen.cs`) |
| F2 | P2 | Abnahme (3) verlangt Probe-Vergleich der Hilfsobjekt-Mechanik, Teil 1 und R4-D4 sehen nur Synthetik vor |
| F3 | P2 | Freigabe in `anhang.md` F und `leitstelle-start.md` Schritt 5/7 widerspricht `AGENTS.md` §2.8 wörtlich |
| F4 | P3 | Abnahme (6) nennt `Shop` und `TurnSession` als `[APPROX]`-Stellen, lässt `BattleSequence` aus |
| F5 | P3 | MIRV-Wahl der Computer (`[APPROX]` in `PlayfieldTurnScreen`) hat in `runde.md` §6.5 keinen Beleg |

**F1 (P2).** „Einkauf der Computer“ liegt in `Core/Battle`/`Core/Economy` (erlaubt), aber der Ablauf läuft über die UI:
[`ScoreBattleFlow.cs` Zeile 103–105](https://github.com/kaaasi/bomb-redone/blob/df7d74ac142e67360d23636514daefb71542b280/src/BombRedone.UI/Screens/ScoreBattleFlow.cs#L103-L105)
erzeugt je `BattleStepKind.Shop` einen `ShopScreen` mit `(ShopControl)record.Control`. `ShopControl` kennt nur Tastatur (1) und Maus (2)
(`src/BombRedone.UI/Screens/ShopScreen.cs:8–14`), `PlayerControl.Computer` ist 3. Sobald `BattleRecords.ShopVisits`
(Zeile 136, heute `record.Control != PlayerControl.Computer`) Computer einschließt, landet ein Computer in diesem Cast.
Die Spur muss `ScoreBattleFlow.cs` ändern, die „Dateien“-Liste (`UI/Screens/Playfield*`, `PlayerSelect*`) deckt sie nicht ab →
Verstoß gegen `AGENTS.md` §2.5 oder blockierte Spur. Beleg: `grep -n 'ShopControl\|Computer' src/BombRedone.UI/Screens/ScoreBattleFlow.cs`
→ Cast Zeile 105, kein Computerzweig; `grep -n 'ScoreBattleFlow' docs/arbeitspakete.md` → kein Treffer, auch nicht in Welle 1.
Fix: `UI/Screens/ScoreBattleFlow.cs` (und `ShopScreen.cs` nur bei Bedarf) in „Dateien“ aufnehmen.

**F2 (P2).** `docs/arbeitspakete.md` (Abnahme (3)): „Hilfsobjekt-Mechanik: verbrauchtes `Random(4)` und Rückkopie gegen die Probe“.
Teil 1 (Probe `computer.py`) nennt aber nur „Init, `01D0`, Mr. Stupid, Einkauf der Computer, Zufall zwischen Runden“, und R4-D4 = D
sagt als Nachteil ausdrücklich „Mechanik ohne echte Hilfsart nur synthetisch geprüft“. Mr. Stupid ist im Original nie
Hilfsobjekt (`runde.md` §6.5 C6: nur Rifleman/Lobber), eine Probe kann also nur Init-Zufall und Kopierlänge prüfen, nicht
die Kopplung. Die Abnahme ist so nicht eindeutig erfüllbar. Fix: Abnahme (3) teilen – „`Random(4)` im Init gegen die Probe;
Kopie der ersten 12h Byte und Rückkopie synthetisch, `[APPROX]`-Kennzeichnung der Kopplung bis Welle 2“ – und Teil 1 um den
Init-Aufruf erweitern.

**F3 (P2).** `AGENTS.md` §2.8: „Die Leitstelle legt Plan und Startaufrufe vor, startet aber nichts selbst.“ Neu in `anhang.md` F
(Zeilen 82–84): Die Leitstelle legt „… Spuren nach dem Go des Nutzers“ selbst an; „Das Go … (`AGENTS.md` §2.8) bleibt unberührt“.
`leitstelle-start.md` Schritt 5 (unverändert) sagt weiter „Startaufrufe nur als Kurzaufruf … gestartet wird erst nach dem Go“,
Schritt 7 neu „legt die Leitstelle selbst an“. Das Go bleibt zwar erhalten, aber das Anlegen des geplanten Laufs *ist* das
Starten; der Wortlaut von §2.8 und Schritt 5 passt nicht mehr, und `CLAUDE.md` nennt `AGENTS.md` als Vorrang. Fix: §2.8 und Schritt 5
anpassen („startet nichts ohne Go; nach dem Go legt sie den geplanten Lauf an“) in demselben Prozess-PR. Beleg:
`git diff dfe4803..df7d74a -- AGENTS.md docs/vorlagen/leitstelle-start.md` → `AGENTS.md` nicht berührt, Schritt 5 unverändert. Die
Freigabe selbst („Nutzer 30.11.2026“) ist im Repo nicht belegbar (Annahme, siehe 3).

**F4 (P3).** Abnahme (6) zählt `Shop` und `TurnSession` als `[APPROX]`-Stellen. `grep -n 'APPROX' src/BombRedone.Core/Turn/TurnSession.cs`
trifft nur Zeilen 577, 657, 733 (Nicht-Computer); die Computerstellen sind `NotSupportedException` (Zeilen 539, 721). In
`Shop.cs` stehen nur Hinweise „not part of this class“ (Zeilen 23, 82–83) ohne Tag. Es fehlt `Core/Battle/BattleSequence.cs`
Zeile 56–58: „`[APPROX]` … computer players never shop (round 4)“. Fix: Liste auf
`RoundSequence`, `BattleRecords`, `BattleSequence`, `PlayfieldRoundScreen`, `PlayfieldTurnScreen` plus „`NotSupportedException` in `TurnSession` entfernt,
Hinweise in `Shop` bereinigt“; den `[APPROX]`-Teil von `BattleSequence` (Autosave) dabei ausdrücklich ausnehmen (bleibt bis Speichern).

**F5 (P3, Verdacht ohne Beleg).** `PlayfieldTurnScreen.cs:95–96`: „`[APPROX]` Computer players fire at once without the dialog … use the
defaults of `WeaponShot`“. Das Plan-Ziel „`[APPROX]` entfernen“ braucht einen Beleg, welche MIRV-Form Computer wählen. `runde.md` §6.5/§6.6
enthält dazu nichts (`grep -n -i 'mirv' docs/analyse/runde.md` → nur §5.11, kein Computerbezug). Nach `AGENTS.md` §2.10 den Teil
blockiert lassen bzw. `[APPROX]` mit Begründung behalten – Abnahme (6) sieht das („aufgelöst oder begründet“) schon vor; nur
im Teil 5 benennen.

## 3. Ausgeführte Prüfungen und Annahmen

- `git diff --stat dfe4803..df7d74a`: 4 Dateien, +68/−3 (`docs/arbeitspakete.md`, `docs/entscheidungen.md`, `docs/prozess/anhang.md`,
  `docs/vorlagen/leitstelle-start.md`). Nur `docs/**`, daher CI nach `build.yml` (`paths-ignore`) entfällt – **bestätigt**.
  `tools/pruefen.sh` nicht ausgeführt (nicht nötig, kein Code). Kein Originalschutz-Treffer (keine Binär-/Bilddateien).
- **Übernahmefähigkeit nach `zusammenarbeit.md` §2:** Ziel ✔, Teile 1–5 ✔ (geordnet, Fortsetzung höchstens 3), Branch
  `paket/computer-grund` und Base `dfe4803…` ✔ (Base = aktueller `origin/main`), Dateigrenzen ✔ bis auf F1, Abnahme ✔ bis auf F2/F4,
  Modell Opus 5.5 ✔ (Disassembly/Spielkern, nach „Modellwahl“), Stand „geplant, nicht gestartet“ ✔. Befundnummern entfallen (kein Fix).
  Testanforderung Originaldaten: Abnahme (7) „Tests ohne Originaldaten synthetisch“ ✔; dass die Probe `BOMB.EXE`/`BOMB.OVR` braucht, ergibt
  sich aus dem Muster `zug.py`/`tod.py` (vorhanden unter `tools/reverse-engineering/`), steht aber nicht ausdrücklich da (Hinweis).
- **Fundstellen gegen `runde.md` §6.5/§6.6:** Init `0129:0000` (C1) mit +02h…+0Eh, `0129:01D0` (C2, Schritte 100/10/1, Kraft ≤ 10 · Energie),
  `0129:018D`/`01A6`, Mr. Stupid (C3), Hilfsobjekt-Mechanik (C6: `Random(4)`, 12h Byte), `DS:4A80` (§5.9, §6.5) stimmen; §6.6 nennt den Einkauf
  der Computer ausdrücklich als offen. `ShotLog` (`Core/Round/RoundTypes.cs:58–70`) ist vorhanden und in „Dateien“ (`Core/Round/*`).
- **Code gegen Plan:** `[APPROX]` zu Computern vorhanden in `RoundSequence.cs:21`, `BattleRecords.cs:127`, `PlayfieldRoundScreen.cs:18`,
  `PlayfieldTurnScreen.cs:95`, `BattleSequence.cs:56` (F4); `TurnSession.cs:538/721` `NotSupportedException` wie im Plan beschrieben;
  `PlayfieldTurnDriver.cs:42/49` (Computer feuert sofort, durch `Playfield*` abgedeckt).
- **R4-D4 = D** in `entscheidungen.md` Zeile 65 und `arbeitspakete.md` (Tabelle, Statuszeile, Überschrift „R4-D1 bis R4-D4“) deckungsgleich ✔.
  Option D der Tabelle entspricht dem Eintrag wörtlich ✔; F2 betrifft nur die Abnahme.
- **Freigabe geplanter Aufgaben:** `anhang.md` F stimmt mit `zusammenarbeit.md` §5 Punkt 8 („nur die Leitstelle“) und `leitstelle-start.md`
  Schritt 7 überein; Widerspruch nur zu §2.8/Schritt 5 (F3).
- **Annahme (nicht belegbar):** Aussagen „Nutzer 30.11.2026“ (R4-D1…D4, Go für `computer-grund`, Freigabe `anhang.md` F) sind im Repo
  nicht gegen den Chat prüfbar; ich habe sie nicht verifiziert.
- **Akzeptierte `[APPROX]`:** keine neuen. Bestehende `[APPROX]` zu Computern (siehe oben) sind im Plan zur Auflösung bzw. Begründung vorgesehen.
- Labels: `review-nein` gesetzt (mit Netzzugang).

Modell: Claude Sonnet 5.5 (Doku-Review).
