# Erstreview Fixlauf teiler-null (PR #470)

- **PR:** #470 · **Base:** `03f3d750df8810e7b10920456a4a91de1d55fc1d` · **Head:** `d420375dda00887c383c4fdb407de07f15298d5e`
- **Reviewer:** Claude Code (Opus 5.6), eigene Sitzung ohne Umsetzungskontext · 24./25.12.2026
- **Checkout:** `git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402; Proben und Mutationen in getrennten Arbeitskopien

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Kein Teiler in `Core/Computer` kann noch 0 werden, und ohne Ersatzfall plant der Head bitgleich zur Base.
Die Folgewerte im Ersatzfall sind beherrscht. Beide Befunde sind P3 und betreffen nur Tests. Außerhalb des PR gibt es einen weiteren Hänger, der auf der Base genauso auftritt (siehe unten).

## 2. Befunde

### P3-1: Kein Test verlangt, dass die Kraftgrenze nur im Ersatzfall gilt

[`WindlessWit.cs`, Zeile 77](https://github.com/kaaasi/bomb-redone/blob/d420375dda00887c383c4fdb407de07f15298d5e/src/BombRedone.Core/Computer/WindlessWit.cs#L77): Mit der Mutation `PlanPower = Math.Min(power, short.MaxValue);` (Grenze immer) bleiben alle
2087 Core-Tests mit Originaldaten grün, auch die 23500 Planungen der Prüfsumme. Die Mutation ändert aber das Verhalten des Originals: In meinen 1 Mio. Planungen weichen 9 ab, zum Beispiel:

```
Windless Wit, Energie 19, Ziel (-181, -151), Winkel 40 (Nenner klein, aber nicht 0; die Kraft passt nicht in 16 Bit)
Base und Head: Winkel 40, Kraft 0      Mutation: nächster Versuch, Winkel 70, Kraft 190
```

Der Code des Heads ist richtig. Vorschlag: diesen Fall als Test aufnehmen.

### P3-2: Die 40 Zufallspartien erkennen den behobenen Fehler nicht

[`ComputerRandomBattlesTests.cs`, Zeile 23](https://github.com/kaaasi/bomb-redone/blob/d420375dda00887c383c4fdb407de07f15298d5e/tests/BombRedone.Core.Tests/Computer/ComputerRandomBattlesTests.cs#L23): Der Test bleibt grün, wenn `Divisor.NonZero` den Teiler unverändert zurückgibt.
Die PR-Beschreibung sagt das offen; `ZeroDivisorTests` fängt die Mutation. Vorschlag: Partien aufnehmen, die auf der Base abbrechen. Es sind 166, 580, 1666, 2434, 2714, 3661, 4024, 4197 und 4947 (`Play(0..4999)` auf der Base).

### Außerhalb des PR (Base und Head gleich, kein Befund zu #470)

**Das Spiel hängt, wenn ein Panzer am Zugbeginn keine Waffe mehr hat.** [`TurnSession.Begin`, Zeile 108](https://github.com/kaaasi/bomb-redone/blob/d420375dda00887c383c4fdb407de07f15298d5e/src/BombRedone.Core/Turn/TurnSession.cs#L108) sucht dann endlos nach einer Waffe mit Bestand.
Aufgetreten in Partie 2884 meiner Zufallspartien: 4 Computer (3 × Lob & Shoot, Windless Wit), ohne Wand, Windstufe 4, nach 674 Zügen über mehrere Spiele. Ein Zähler in den Schleifen zeigt den Aufrufstapel `RoundPlay.PlayLoop` → `TurnSession.Begin`; ohne ihn
lief die Partie auf Base und Head über 100 s ohne Ende. In 8000 Partien kam es einmal vor. Ob das Original hier ebenso hängt, habe ich nicht geprüft. Die Leitstelle sollte dafür ein Issue anlegen und das Verhalten dem Nutzer vorlegen, ähnlich wie bei #467.

### Erwartet offen, bestätigt

#466 (P3) ist offen und vom PR nicht berührt. Die Probe unter Windows durch den Nutzer steht aus.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, `bilder` und `ton` geladen, Commit `d420375dda00887c383c4fdb407de07f15298d5e`): **bestanden**. CI auf dem Head: Build grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3892 | 0 | 0 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 3274 | 0 | 298 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3274 | 618 | 0 |

**Gegenbeispiele**

- **Winkel 0 und Y = 0, X = 0 bei `Y / X`:** Die Fälle in `ZeroDivisorTests` sind auf dem Head grün. Ohne den Ersatz (Mutation) enden sie mit Fehler 200.
- **Zufallspartien aus `2026-12-24-p3-runde-8.md`:** Der Bericht nennt keinen Startwert, die Partie selbst ist also nicht nachstellbar. Ersatz: Ein Viertel meiner Partien nutzt nur die Computerarten 4 und 5 der Liste.
- **Angabe des PR** (9 von 5000 Partien brechen auf der Base ab): mit `Play(0..4999)` bestätigt.

**(1) Alle Divisionen in `Core/Computer`**, auch über `TanDegrees`, `ArcTan` und die Helfer von Lob & Shoot und Twanger: Die Tabelle in `computer.md` §9.10 ist vollständig. Dazu gerechnet:

| Art | Bereich | Ergebnis |
|---|---|---|
| Windless Wit | alle Ziele bis ±319 × ±199, alle 90 Winkel | Nenner 0 in 1389 Fällen, X = 0 in 140 847, beides in 353; kein Fehler |
| Wind Master | Wind −2500 bis 2500, alle 180 Winkel, je 10 Ziele | Absicherung des Originals fängt jeden Teiler 0, auch `Sqrt(t²) · Cos`; kein Fehler |
| Twanger | Zähler 0 bis 700, Abstand 0 bis 320 | Cos(t) nie 0, Sin/Cos nur bei Steigung 0; kein Fehler |

**(2) Bitgleich zur Base:** 1 Mio. zufällige Planungen aller Arten, ein Drittel mit dicht stehenden Panzern. Verglichen wurden Befehl, Kraft, Winkel, Richtung, Waffe, Ziel, `RandSeed`, Zeichenaufrufe und Sichtlinien.

| | Anzahl |
|---|---:|
| Base ohne Fehler, Head bitgleich | 925 193 |
| Base ohne Fehler, Head anders | 0 |
| Base Fehler 200 bei Windless Wit / Twanger, Head plant | 72 404 / 2403 |
| Fehler auf dem Head | 0 |

**(3) Folgewerte im Ersatzfall**

- Die größte Kraft vor der Begrenzung ist 109 955, weit unter 2³¹. Fehler 205 und 207 treten im ganzen Bereich nicht auf.
- Auf 16 Bit gekürzt wäre die Kraft in 384 der 1389 Fälle negativ und in 10 scheinbar passend (höchstens 1000). Die Begrenzung auf 32767 verhindert beides.
- Nach allen 74 807 Ersatzfällen liegt die Kraft zwischen 0 und 10 · Energie. Der 41. Versuch endet wie beschrieben; `Execute` ist unverändert.

**(4) Eigene Zufallspartien:** 8000 Partien (2 bis 10 Computer, alle Arten, 2 bis 4 Spiele, Teams, jede Wand, jeder Wind, Crumble und Fall down zufällig, mit und ohne Einkauf), auf dem Head 601 392 Züge.
Verglichen wurden je Zug Ort, Winkel, Kraft, Richtung, Waffe, Energie, Punkte und `RandSeed`.

| | Base | Head |
|---|---:|---:|
| Laufzeitfehler 200 (alle Windless Wit) | 44 | 0 |
| Partien ohne Fehler auf der Base, Head bitgleich | – | 7956 von 7956 |

Eine der 7956 (Partie 2884) bricht meine Probe auf beiden Ständen vor dem Hänger oben ab.

**(5) Doku:** `docs/entscheidungen.md` gibt R8-D2 wörtlich wie in #467 wieder. `[APPROX]` steht mit Verweis auf R8-D2 in `Divisor`, an der Kraftgrenze und in Twanger.

**Fundstellen in `BOMB.EXE`** (disassembliert): `0129:1996` und `0129:1A3C` teilen bei Windless Wit ohne Absicherung, `0129:2370` bei Twanger ebenso; `0129:2052` begrenzt bei Wind Master auf 32767.

**Mutationen:** 10 in `Divisor`, `WindlessWit` und `Twanger`, davon 9 rot. Grün blieb nur die aus P3-1.

**Akzeptierte `[APPROX]`:** Ersatzwert 0,001 nur bei genau 0 (R8-D2). Die Kraftgrenze 32767 im Ersatzfall geht über den Wortlaut der Entscheidung hinaus, folgt aber dem Wind Master und ist in §9.10 begründet.

**Annahmen:** Nur unter Linux geprüft.
