# Nachprüfung: PR #211 – Plan Runde 4, Welle 1 `computer-grund`

- **PR:** #211 · **Base:** `dfe4803ece5954e2564c8f34713d9a2300298764` · **Head:** `4e52b6600517cb5ce6254a91a57f51e61f12e0ec`
  (zuvor geprüft: `df7d74ac142e67360d23636514daefb71542b280`, Review `2026-11-30-plan-runde-4-welle-1.md`, PR #212)
- **Prüfstand:** Checkout genau auf dem Head (`git rev-parse HEAD` gleich Head-SHA, `git status --porcelain` leer). Nur Doku,
  kein SDK, kein `tools/pruefen.sh`. Reviewer: frische Sitzung (Claude), keine Mitarbeit am PR.

## 1. Merge-Empfehlung: **ja** (für diesen Head)

F1–F5 sind im Delta behoben, kein neuer P0–P2. Wortlaut `AGENTS.md` §2.8 widerspricht `zusammenarbeit.md` §1/§5, `anhang.md` F
und `leitstelle-start.md` Schritt 5/7 nicht mehr. Reiner Doku-PR, kein Testnachweis nötig. Die Freigabe „Nutzer 30.11.2026“ ist im Repo nicht
belegbar (Annahme, siehe 3).

## 2. Befunde

| ID | Alt | Stand am neuen Head |
|---|---|---|
| F1 | P2 | **behoben** |
| F2 | P2 | **behoben** |
| F3 | P2 | **behoben** |
| F4 | P3 | **behoben** |
| F5 | P3 | **behoben** |
| N1 | P3 | neu, Hinweis (Wortlaut) |

Gegenbeispiele erneut ausgeführt (Befehl → Ergebnis):

- **F1:** `grep -n 'ScoreBattleFlow' docs/arbeitspakete.md` → Zeile 87: `UI/Screens/ScoreBattleFlow.cs` (Einkauf der Computer
  ohne `ShopScreen`) und `UI/Screens/ShopScreen.cs` (nur bei Bedarf) in „Dateien“. Cast `(ShopControl)record.Control` weiter in
  `ScoreBattleFlow.cs:105` ohne Computerzweig – die Spur darf ihn jetzt ändern. Offen→erledigt.
- **F2:** `grep -n 'Random(4)' docs/arbeitspakete.md` → Teil 1 nennt „Init `0129:0000` samt `Random(4)`“, Abnahme (3) teilt: `Random(4)`
  im Init gegen die Probe, Kopie der ersten 12h Byte und Rückkopie synthetisch, Kopplung bis Welle 2 `[APPROX]`, „Mr. Stupid ist im
  Original nie Hilfsobjekt“. Deckt sich mit R4-D4 = D (Zeile 61). Erfüllbar und eindeutig.
- **F3:** `git diff df7d74a..4e52b66 -- AGENTS.md docs/vorlagen/leitstelle-start.md` → §2.8 neu: „startet nichts ohne Go; nach dem Go
  legt sie den geplanten Lauf selbst an, ebenso Reviews, Fortsetzungen und Fixläufe (Nutzer 30.11.2026, `anhang.md` F)“;
  Schritt 5: „gestartet wird erst nach dem Go … nach dem Go legt die Leitstelle den geplanten Lauf selbst an“. Mit Schritt 7,
  `anhang.md` F („Spuren nach dem Go des Nutzers“, „Das Go … bleibt unberührt“) und `zusammenarbeit.md` §1 („Spuren (auch geplante
  Läufe) starten erst nach dem ausdrücklichen Go“) und §5 Nr. 8 („nur die Leitstelle“ legt an) widerspruchsfrei.
  `grep -rn 'startet aber nichts\|nichts selbst' AGENTS.md CLAUDE.md docs` (ohne `reviews`/`archiv`) → kein Treffer; kein
  verbliebener alter Wortlaut. `CLAUDE.md` Rolle („Spuren starten erst nach dem Go“) passt.
- **F4:** Abnahme (6) nennt jetzt `RoundSequence`, `BattleRecords`, `BattleSequence` (ohne Autosave, bleibt bis Speichern),
  `PlayfieldRoundScreen`, `PlayfieldTurnScreen`; `NotSupportedException` in `TurnSession` für Mr. Stupid entfernt, Hinweise in `Shop`
  bereinigt. `grep -n 'APPROX' src/BombRedone.Core/Battle/BattleSequence.cs` → Zeile 56 (Autosave, Computer shoppen nicht) –
  Ausnahme sachlich richtig; `TurnSession.cs:539/721` bleiben `NotSupportedException` (übrige Arten) wie in der Zielbeschreibung.
- **F5:** Teil 5 neu: „MIRV-Wahl der Computer ohne Dialog nur mit Beleg aus der Disassembly, sonst `[APPROX]` mit Begründung
  behalten, `AGENTS.md` §2.10“. `PlayfieldTurnScreen.cs:95–96` weiter `[APPROX]`; `grep -n -i mirv docs/analyse/runde.md` → kein
  Computerbezug, Plan verlangt jetzt Beleg oder Blockade. Entspricht §2.10.

**N1 (P3, Hinweis, kein Beleg nötig).** `AGENTS.md` §2.8 „nach dem Go legt sie den geplanten Lauf selbst an, ebenso Reviews,
Fortsetzungen und Fixläufe“: Reviews, Nachprüfungen, Fortsetzungen und Fixläufe brauchen nach `zusammenarbeit.md` §1 Absatz „Go des
Nutzers“ kein neues Go einer freigegebenen Spur; der Satz kann so gelesen werden, als hinge auch das Anlegen von Reviews am Go
(`anhang.md` F: „Reviews, Nachprüfungen, Fortsetzungen, Fixläufe und Spuren nach dem Go“ – dort eindeutig). Nur Lesbarkeit; bei
nächster Prozessänderung „ebenso Reviews, Fortsetzungen und Fixläufe freigegebener Spuren“ erwägen. Kein Merge-Hindernis.

## 3. Ausgeführte Prüfungen und Annahmen

- `git rev-parse HEAD` = `4e52b6600517cb5ce6254a91a57f51e61f12e0ec`, `git status --porcelain` leer.
- `git diff --stat dfe4803..4e52b66`: 5 Dateien, +76/−5 (`AGENTS.md`, `docs/arbeitspakete.md`, `docs/entscheidungen.md`,
  `docs/prozess/anhang.md`, `docs/vorlagen/leitstelle-start.md`). Delta `df7d74a..4e52b66`: `AGENTS.md`, `docs/arbeitspakete.md`,
  `docs/vorlagen/leitstelle-start.md`. Nur `*.md`/`docs/**`, daher CI entfällt (`.github/workflows/build.yml` Zeilen 9 und 12:
  `paths-ignore: ['docs/**', '**/*.md']`, `AGENTS.md` fällt unter `**/*.md`) – **bestätigt**. Kein Originalschutz-Treffer (keine
  Binär-/Bilddateien).
- `tools/pruefen.sh` nicht ausgeführt: kein Code geändert, SDK nicht nötig. Kein Testnachweis nach `zusammenarbeit.md` §6 Nr. 4 – „nur
  Codelesen/Doku“.
- Nicht erneut geprüft (unverändert seit erstem Review): Fundstellen `runde.md` §6.5/§6.6, R4-D4-Konsistenz.
- **Annahme (nicht belegbar):** „Nutzer 30.11.2026“ in `AGENTS.md` §2.8, `anhang.md` F, `leitstelle-start.md` Schritt 7 und die
  Entscheidungen R4-D1…D4 nicht gegen den Chat prüfbar. Der Nutzer sollte die Änderung an `AGENTS.md` §2.8 (Regel „Spuren starten erst
  nach dem Go“) beim Merge ausdrücklich gutheißen, da sie ein Schutzregel-Wortlaut ist.
- **Akzeptierte `[APPROX]`:** keine neuen; die neue Abnahme (3) begründet die Kopplung als `[APPROX]` bis Welle 2.
- Labels: `review-ja` an #211 gesetzt, `review-nein` entfernt (mit Netzzugang).

Modell: Claude Sonnet 5.5 (Doku-Nachprüfung).
