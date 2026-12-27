# Erstreview Spur keine-waffe (PR #481)

- **PR:** #481 · **Base:** `25fd0f56bd1d8b7b79989d2b1e01ead82eab8eeb` · **Head:** `9e5142013ec50af67254944c488f015aeacbd975`
- **Reviewer:** Claude Code (Opus 5.6), eigene Sitzung ohne Umsetzungskontext · Bomb R9 keine-waffe – Erstreview · 27.12.2026
- **Checkout:** `git rev-parse HEAD` = Head, `git status --porcelain` leer; SDK 10.0.402; Proben und Mutationen in getrennten Klonen

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. Alle Hänger aus #472 sind behoben. Die Baby Missile kommt nur, wenn keine Waffe brauchbar ist, und immer
genau einmal. In allen anderen geprüften Fällen läuft der Head bitgleich zur Base. Der einzige Befund ist P3 und betrifft nur Tests.

## 2. Befunde

### P3-1: Kein Test deckt negativen Bestand ab

[`TurnSession.cs`, Zeilen 102–106](https://github.com/kaaasi/bomb-redone/blob/9e5142013ec50af67254944c488f015aeacbd975/src/BombRedone.Core/Turn/TurnSession.cs#L102-L106) und
[Zeilen 133–142](https://github.com/kaaasi/bomb-redone/blob/9e5142013ec50af67254944c488f015aeacbd975/src/BombRedone.Core/Turn/TurnSession.cs#L133-L142):
Der Code ist richtig. Zwei Mutationen lassen aber alle 2195 Core-Tests mit Originaldaten grün und bringen den Hänger zurück:

| Mutation | Core-Tests | Probe: nur Waffe 1 mit −5 bzw. alle Waffen mit −3, `Begin(1)` und `Play(1, Keyboard)` |
|---|---|---|
| `Stock[BabyMissile] += 1` statt `= 1` | 2195 grün | beide hängen (Abbruch nach 3 s); Head: Bestand 1, Schuss |
| Bestand ungleich 0 statt über 0 gilt als brauchbar | 2195 grün | beide hängen; Head: Bestand 1, Schuss |

Negativer Bestand ist selten, aber nach dem Code möglich: `PlayerAccount.AddStock` rechnet wie das Original mit 16 Bit, über 32767 kippt
der Bestand ins Negative (Laser: 1000 je Bündel). Vorschlag: diese zwei Bestände in `TurnWithoutWeaponTests` aufnehmen.

### Erwartet offen, bestätigt

Beide Randfälle treten auf Base und Head gleich auf, sind also Vorbestand. Entschieden sind sie inzwischen mit R9-D7 = A (#484).
Probe: 200 Startwerte je Zeile, zwei Computer derselben Art, alle Wandarten. Ab seinem dritten Zug bekommt Panzer 1 zu Beginn jedes Zugs den
genannten Bestand; Energie 100 und Schild halten beide am Leben. Die Quoten hängen von diesem Aufbau ab und weichen daher von der Übergabe ab.

| Art, Bestand | Ergebnis auf dem Head |
|---|---|
| Rifleman, 5 × Waffe 2 und Laser 50 | 200 × Zug ohne Ende (Abbruch nach 5000 Abfragen) |
| Twanger, 5 × Waffe 2 und Laser 50 | 191 × Zug ohne Ende |
| Rifleman, nur 5 × Waffe 2 | 0 |
| Lobber, 1 × Waffe 4 / 2 × Waffe 3 / 5 × Waffe 2 | 31 / 73 / 61 × Ausnahme A089 |
| Lob & Shoot, 1 × Waffe 4 | 16 × Ausnahme A089 |
| Mr. Stupid, Windless Wit, Wind Master, 5 × Waffe 2 und Laser 50 | 0 |

Auf der Base sind die Zahlen für 5 × Waffe 2 und 2 × Waffe 3 gleich. Mit 1 × Waffe 4 hängt sie dort schon vorher in `Begin` (#472), weil der
Bestand nach dem Schuss leer ist. Nur Rifleman und Twanger können Entscheidung 3 (Laser kaufen) bekommen: `Intelligence.DecisionsOf`.

## 3. Ausgeführte Prüfungen

`tools/pruefen.sh` (alle drei Läufe, `bilder` und `ton` geladen, Commit `9e5142013ec50af67254944c488f015aeacbd975`): **bestanden**. CI auf dem Head: Build grün.

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 4002 | 0 | 1 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 3384 | 0 | 299 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3384 | 618 | 1 |

Der eine Übersprungene ist laut PR der Test in `UserDataTests`, der einen Benutzer ohne Administratorrechte braucht (auch hier lief alles als root).

**Gegenbeispiele #472** (`Begin(1)`, dann `Play(1, …)` mit gehaltener Feuertaste; Tastatur und Maus gleich)

| Bestand | Base | Head |
|---|---|---|
| leer | hängt | 1 × Waffe 1, Schuss |
| nur Laser 50 oder 99 | hängt | 1 × Waffe 1, Schuss, Laserrest bleibt |
| nur Laser 100 | Zug endet nie (2500 × `NextWeapon` in 5000 Abfragen) | 1 × Waffe 1, Schuss, Laserrest bleibt |
| nur Laser 101 oder 150; nur 3 × Waffe 17 | Schuss, nichts vergeben | gleich |

**Partie 2884:** Der Bericht vom 24.12. nennt weder Startwertformel noch alle Optionen, die Partie selbst ist also nicht nachstellbar. Ersatz mit
derselben Besetzung (3 × Lob & Shoot, Windless Wit, ohne Wand, Windstufe 4, ohne Einkauf, je 60 Spiele): 20 Partien laufen auf dem Head durch. In
19 davon beginnen Züge mit einer Baby Missile als einziger brauchbarer Waffe. Auf der Base nachgeprüft: Die Partien 0, 10 und 16 enden nicht
(Abbruch nach 45 s; auf dem Head brauchen vier solche Partien zusammen 12 s), Partie 17 ohne solche Züge ist bitgleich.

**(1) Nur wenn nötig, genau eine, sonst bitgleich**

- 20 000 zufällige Bestände (auch negativ, Laser gehäuft um 100, Bestände bis 32767), jede gewählte Waffe, dazu bis zu fünf zufällige Waffenwechsel:
  In den 12 871 Fällen mit brauchbarer Waffe sind Bestand, Waffe, Kraft, Winkel, Befehle und `RandSeed` auf Base und Head gleich (eine Prüfsumme).
  In den 7129 übrigen setzt der Head genau Waffe 1 auf 1 und wählt sie; alle anderen Bestände bleiben. Kein Zug hängt.
- 4000 Zufallspartien nur mit Computern (2 bis 10 Spieler, 2 bis 4 Spiele, zufällige Wand und Wind, die Hälfte mit Einkauf): alle 4000
  Prüfsummen über Winkel, Kraft, Richtung, Waffe, Bestand, Energie und `RandSeed` je Zug gleich.
  Eine Vergabe kam darin nicht vor; die langen Partien oben decken sie ab.

**(2) Bestand kleiner 0, `ReturnStock`, Spielstand**

- Negative Bestände: nur Waffe 1 mit −5, alle mit −3, Laser mit −300 hängen auf der Base und laufen auf dem Head. Waffe 1 wird auf 1 gesetzt, die übrigen
  negativen Werte bleiben. Waffe 1 mit −5 neben 2 × Waffe 3 bleibt unverändert, der Zug wechselt wie auf der Base zu Waffe 3.
- Spielstand mitten im Zug (`Finish`, `TakeRound`, `ToBytes`, wie bei der Boss-Taste), danach laden und nächste Runde: Speichern nach dem Laden ergibt
  dieselben Bytes. Nach dem Schuss ist der Bestand wieder 0, der Laserrest und negative Werte kommen unverändert im Konto an.
- Wer in diesem Augenblick speichert, behält die vergebene Baby Missile im Spielstand. Sie häuft sich nicht an, weil `Begin` erst bei leerem Bestand
  wieder eine vergibt. Kein Befund.

**(3) Mensch und Computer:** Tastatur und Maus siehe oben. Alle sieben Computerarten mit leerem Bestand, Laser 100 und negativem Bestand, je 60 Startwerte
(2 bis 4 Panzer, alle Wandarten, je bis zu 5 Züge): Jeder Zug endet mit Waffe 1, danach ist ihr Bestand 0.

**Mutationen:** 12 in `Begin` und `HasUsableWeapon`, davon 10 rot (Lasergrenze 99 und 101, zwei Stück, Waffe nicht gewählt, Laserrest gelöscht, Suche ohne
Waffe 0 oder 17, Waffe 0 statt 1, Vergabe bei leerer Waffe 1, ohne Fix). Grün blieben nur die zwei aus P3-1.

**Fundstellen** (selbst disassembliert): Z1 `BOMB.OVR 0x154D9` prüft den Bestand auf 0 und sucht ab `0x154E0` weiter; `O7:0EF7` verlangt bei
`0x1B8B2` mehr als 0 und bei `0x1B8DB` mehr als 100 (0x64). Das passt zu `zug.md` §10 und zur Grenze 101.

**Doku:** Waffe 1 heißt im Original „Incinerator“; „Baby Missile“ ist der im Projekt übliche Name dafür (R2-D8). R8-D3 und R9-D1 sind richtig umgesetzt. A169
kollidiert derzeit nicht mit `paket/einstellungen` (dort A174 bis A177). Die Zählung in `restliste-v1.md` (148) liegt unter der wirklichen (153);
schon auf der Base fehlen fünf Marker, das nennt der PR selbst. Zusammenführen mit `main` (`b3336fe`) ohne Konflikt (`git merge-tree`).

**Akzeptierte `[APPROX]`:** A169, vom Nutzer entschieden (R8-D3 = C, R9-D1 = A).

**Annahmen:** Dass das Original in diesen Fällen hängt, folgt aus dem Code und ist nicht in DOSBox nachgestellt. Nur unter Linux geprüft.
