# Review: Spur `tws-abgleich` (#264) – Erstreview

**Reviewer:** Claude Code (Opus 5.5, geplanter Lauf, frische Sitzung ohne Implementierungskontext) · **Datum:** 10.12.2026
**Base:** `ae789a9aaba48ccdc8b6f6bb4cbd0a48be42f85e` · **Head:** `4ad58b31e2877a46b5d3705ef4d80b9a858864c8` (Checkout verifiziert:
`git rev-parse HEAD` = Head, `git status --porcelain` leer)

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Alle zehn Stände der Sitzungen 5/6 werden gelesen und bytegleich geschrieben; die README-Werte
(Spielerzahl, Namen, Geld, Siege, Wind, Teams) sind je Stand gegen den Leser getestet; jede neu typisierte Größe hat `[ORIGINAL]`
mit Fundstelle, und die Fundstellen stimmen mit dem Maschinencode überein (Stichproben unten). Alias statt Umbenennung
(`GuidanceTarget`/`OtherPlayer`, `LastImpactSize`/`Unknown47D8`) eingehalten; Dateigrenzen eingehalten; keine Originaldaten im
Repo. Abnahme der Spur und P3 #263 (Nr. 8 nur zugeordnet, `BOSS.TWS` nur in Teil 3) erfüllt. Zwei P3 zur Doku, kein Blocker.

## 2. Befunde

**P0/P1/P2:** keine.

**TA-1 (P3): Satz +24h ist ein Word, nicht Byte.**
[`SavedGamePlayer.cs` Z. 130](https://github.com/kaaasi/bomb-redone/blob/4ad58b31e2877a46b5d3705ef4d80b9a858864c8/src/BombRedone.Formats/SavedGamePlayer.cs#L130),
[`spielstand.md` Z. 125](https://github.com/kaaasi/bomb-redone/blob/4ad58b31e2877a46b5d3705ef4d80b9a858864c8/docs/formate/spielstand.md#L125).
Die Satztabelle nennt „Breite ist die des Zugriffs“; die belegende Stelle `O2:0216` schreibt aber ein Word, der Zugbeginn zählt
als Word hoch. Beleg:
`tws.py --gamedata gamedata satz` → `24h   byte/word   42` (keine eigene Zeile 25h); `ndisasm` von `BOMB.OVR 0x7FE` (O2:0216) →
`O2:02AB mov word [es:di+0x24],0x1`; O4 (Basis `BOMB.OVR 0x10D05`) → `O4:47E3 inc word [di+0x4052]`,
`O4:47EF cmp word [di+0x4052],byte +0x11`, `O4:4800 mov [di+0x4052],ax` (Satzbasis `DS:402E`, +24h = `4052`). Lesend als Byte nur
im Schussprotokoll (`O4:4973`/`4993`/`49B3`). Wirkung heute keine (Werte 0..17, +25h stets 0), aber Typangabe „Byte“ widerspricht
dem Code. Fix: `short` (oder Byte mit Vermerk „Word, oberes Byte 0“) und Tabelle „Word“.

**TA-2 (P3): `DS:47D8` nach CRI-Einschlag ist 0, nicht die Zweigzahl.**
[`SavedGameGlobals.cs` Z. 27–36](https://github.com/kaaasi/bomb-redone/blob/4ad58b31e2877a46b5d3705ef4d80b9a858864c8/src/BombRedone.Formats/SavedGameGlobals.cs#L27-L36),
[`spielstand.md` Z. 49](https://github.com/kaaasi/bomb-redone/blob/4ad58b31e2877a46b5d3705ef4d80b9a858864c8/docs/formate/spielstand.md#L49).
Doku sagt, ein Stand halte „Zweige der CRI“ (4, 8, 20). Die CRI-Schleife setzt den Wert am Ende auf 0. Beleg:
`tws.py ... xref 47D8` listet neben `O6:0953–0994` auch `O6:0E35 mov [0x47d8],ax`; `ndisasm` ab `BOMB.OVR 0x18F2C+0xDF0` →
`O6:0E2A mov ax,[bp-0x6]; cmp ax,[0x47d8]; jnz 0E38; xor ax,ax; mov [0x47d8],ax; cmp word [0x47d8],0; jz → Ende` (alle Zweige
erloschen → 0, Schleife endet). Ein Stand nach einem CRI-Geländetreffer hält also 0. Name `LastImpactSize` bleibt vertretbar; Doku um „nach CRI im Gelände 0“ ergänzen, Wertliste von `Unknown47D8`
(„2, 4, 10, 15, 30, 60“) ebenso (8, 20, 0 fehlen).

**Erwartet offen – bestätigt:** README der Aufnahmen im Referenz-Repo weicht an drei Stellen von den Bildern ab (vergrößerte
Ausschnitte geprüft): `s5_16` Mr. Stupid **1500** (README 1900), `s6_05` „Player 2“ **2280** (README 2200), `s6_17` Lobber
**0** Siege, 3000 (README „Lobber Wins 1“). Der Leser folgt den Bildern; korrekt.

## 3. Ausgeführte Prüfungen

Umgebung: `tools/claude/fetch-reference.sh` (+ `bilder`), `setup-workspace.sh`, SDK `10.0.402`; Stände `s5-*`, `s6-*` aus
`~/referenz/original/spielstaende/`, Bilder `s5_*`, `s6_*` aus `~/referenz/bilder/runde-1/`.

`tools/pruefen.sh` (alle drei Läufe, Head `4ad58b3`, Ergebnis: bestanden):

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 2780 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 2497 | 0 | 108 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 2497 | 283 | 0 |

CI auf dem Head: `build` success.

**Mutationen** (je eine, `dotnet test tests/BombRedone.Formats.Tests --filter FullyQualifiedName~SavedGame`, mit Daten; alle rot):

| Mutation | rot |
|---|---:|
| `TankX` +0Fh → +0Dh | 2 |
| `Energy` +21h → +1Fh | 2 |
| `Kills` +6Eh → +6Ch | 1 (nur synthetisch; in `s5-1` sind +6Ch und +6Eh gleich) |
| `Turns` +70h → +5Eh | 2 |
| `LastImpactSize` Offset 0 → 4 | 11 |

**Fundstellen gegen Maschinencode** (`ndisasm` an den genannten `BOMB.OVR`-Offsets; Overlay-Basen O2 `0x5E8`, O4 `0x10D05`,
O6 `0x18F2C`, O10 `0x1F123` dekodieren an den genannten Stellen passend; O8 `0984` nicht disassembliert):
`O4:47AA inc word [di+0x408c]` (+5Eh), `O4:47B6 inc word [di+0x409e]` (+70h); `O4:4CEF/4D02` +6Eh (`409c`); `O4:4E90–4EDE`
Energie gegen 100, +68h (`4096`); `O4:4732–4766` +72h (`40a0`, `inc`); `O10:017A mov [es:di+0x21],ax`; +6Ch `inc` bei `O4:133F`
(ballistisch) und `O4:3DEA` (Laser); `O4:4A3D mul word [es:di+0x5e]` (Schussprotokoll); `O6:01AD–01E6` Radien 10/15/30/60/2,
`O6:0FE7–100E` 10/15/30/60, `O6:0953–0994` 4/4/8/8/20/20. Lobber setzt +5Eh zurück: `U129:0970 mov word [di+0x408c],0x1`
(`BOMB.EXE 0x2930+0x970`). Self+0Eh → Einkauf: `analyse/computer.md` §7 (`O3:0F4F` über `0129:018D`). `tws.py satz`: Zugriffsbreiten
0Fh, 11h, 1Bh, 21h, 5Eh, 68h–72h = word, 26h byte/word (als Word typisiert, passt).

**Weiteres:** Dateien nur `SavedGame*.cs` (Formats, Tests), `spielstand.md`, eigener Statusabschnitt in `arbeitspakete.md`
(`git diff --stat ae789a9..4ad58b3`); `SavedGameOriginalTests.PathOf` nur `private` → `internal`. Neue Tests nur mit
`[GameDataFact]`/`[GameDataTheory]` und `PathOf`. `python3 -I .github/scripts/originalschutz_pruefen.py` → „Keine Originaldateien
eingecheckt.“; einzige neue Datei `SavedGameSessionTests.cs`. Bilder `s5_16`, `s6_05`, `s6_17` vergrößert gegen die Tabellen in
`spielstand.md` geprüft.

**Akzeptierte `[APPROX]`:** keine neuen. **Annahmen (nicht geprüft):** Pixelmessung Panzerlage `s5_01` (292, 112) nicht
nachgemessen; Beobachtung Energie-Rücksetzung zwischen Autosave und Dialog ohne Codebeleg (im PR als Beobachtung markiert).
