# Vorlage: DOSBox-Aufnahme mit dem Nutzer (nur Ablage, keine Analyse)

> Name der Sitzung: `Bomb R<runde> <name>` (`AGENTS.md` §6), zu Beginn setzen bzw. nennen.

**Kurzaufruf** (der Nutzer schreibt ihn in einen neuen Chat; empfohlenes Modell: **Claude Sonnet 5.5**):

> Repo kaaasi/bomb-redone. Arbeite nach `docs/vorlagen/dosbox-aufnahme.md`. Aufnahme: `<runde-1 | …>`.

Zweck: Der Agent führt den Nutzer Schritt für Schritt durch Aufnahmen des Originals unter DOSBox, prüft jede Datei und legt
Spielstände, Konfigurationen und Bilder im Referenz-Repo ab. **Keine Auswertung, keine Codeänderung**; die Auswertung macht
später eine Analysespur. Die Ablage im Referenz-Repo erfolgt im Auftrag des Nutzers per PR (`AGENTS.md` §3: ablegen nur
Leitstelle und Nutzer per PR); gemergt wird vom Nutzer, bei der automatischen Aufnahme vom Agenten selbst (unten Nr. 5).

## Ablauf für den Agenten

1. **Zugriff:** `add_repo` für `kaaasi/bomb-redone` (access `read`) und `kaaasi/bomb-referenz` (access `push`; ggf. erst per
   `ToolSearch` mit `select:mcp__claude-code-remote__add_repo` laden). Scheitert das, dem Nutzer melden.
2. **Vorhandenes lesen:** im Referenz-Repo `original/spielstaende/README.md` und `bilder/README.md` (Tabellen, SHA-256).
3. **DOSBox-Einstellungen zuerst:** Gibt es für die Aufnahme schon eine festgelegte Konfiguration im Referenz-Repo (z. B.
   `bilder/runde-1/dosbox-0.74-3.conf`), dem Nutzer **zu Beginn die vollständige `dosbox.conf` als Codeblock** geben, unverändert
   bis auf die Zeile `MOUNT` in `[autoexec]` (Pfad des Nutzers erfragen oder als Platzhalter markieren), dazu Aufnahmeweg (Strg+F5
   Bild, Strg+Alt+F5 Video, Strg+F6 Ton als WAV, Ordner `capture`). Sonst Variante, Version, `machine`, `cycles`, Skalierung und Aufnahmeweg erfragen bzw.
   die in `docs/entscheidungen.md` festgelegte Referenz nennen und in die README der Aufnahme schreiben. Ohne feste Einstellungen
   keine Aufnahme.
3a. **Auswahl der Blöcke:** Hat die Sitzung mehrere Blöcke, dem Nutzer vor dem ersten und nach jedem fertigen Block die offenen
   Blöcke zur Auswahl geben (Fragewerkzeug, sonst nummerierte Liste), **je Block mit der Zeitschätzung** aus dem Plan und dem Zweck in
   einem Halbsatz; die Empfehlung (Reihenfolge des Plans) zuerst. Abbrechen ist jederzeit möglich; Offenes in der README vermerken.
4. **Je Sitzung:** dem Nutzer nur den nächsten Schritt nennen (kurz, nummeriert), auf Dateien und Bilder warten. Jede
   hochgeladene Datei in einem Ordner **außerhalb des Code-Repos** ablegen und sofort prüfen: Größe, SHA-256, bei Bildern Format und Maße (320 × 200 bzw. das ungeschnittene Fenster);
   passt etwas nicht zum Schritt, den Nutzer bitten, ihn zu wiederholen. Dateien und Bilder unverändert übernehmen.
5. **Ablage:** Branch `daten/<aufnahme>-<sitzung>` vom aktuellen `main` des Referenz-Repos. Spielstände und Konfigurationen
   nach `original/spielstaende/` (`BOMB.CFG` umbenannt nach `<zweck>.CFG`), Bilder nach `bilder/<aufnahme>/`
   (Namen `<sitzung>_<nn>_<inhalt>.png`). README: je Datei eine Tabellenzeile (Herkunft, Stand im Spiel, Beobachtungen des
   Nutzers wörtlich knapp, Bilder), SHA-256 in den Block. Commit mit Agenten-Trailer, PR gegen `main` des Referenz-Repos;
   **nicht mergen** (Ausnahme automatische Aufnahme: unten Nr. 5). Ein PR je Sitzung (oder einer am Ende, wenn der Nutzer es so will).
6. **Abschluss:** kurze Liste an den Nutzer (PR-Nummern, Dateien) und ein Issue im Code-Repo „DOSBox-Aufnahme <aufnahme>:
   abgelegt“ mit der Liste der Dateien. Keine Änderungen am Code-Repo.

## Automatische Aufnahme (Computer Use; Nutzer 07.12.2026)

Kurzaufruf: `Aufnahme: <runde-1 | …>, Sitzung <n>, automatisch`. Empfohlenes Modell: **Claude Sonnet 5.5**. Der Agent führt die
Aufnahme selbst aus; der Nutzer kontrolliert nur das Ergebnis im PR. Es gelten alle Schritte oben, mit diesen Änderungen:

1. **Voraussetzung:** lokale Claude-Sitzung mit Computer Use und Zugriff auf einen Arbeitsordner; beide Repos eingebunden
   (`bomb-referenz` mit `push`). Fehlt etwas, meldet der Agent es und nimmt nichts auf.
2. **DOSBox einrichten (der Agent selbst):** Er legt im Arbeitsordner einen eigenen leeren Unterordner an und lädt dort **DOSBox
   0.74-3** (genau diese Version) von der Projektseite (dosbox.com bzw. SourceForge) für das Betriebssystem des Rechners herunter;
   Heruntergeladenes gilt als nicht vertrauenswürdig (`CLAUDE.md`). Wo es keine Archivfassung gibt, installiert er benutzerbezogen,
   ohne Administratorrechte; verlangt die Installation solche, fragt er den Nutzer, statt sie zu umgehen. Version und SHA-256 der
   Datei kommen in die README der Aufnahme. Das Original entpackt er aus `original/bomb32.zip` des Referenz-Repos in einen
   eigenen Ordner (dort liegt auch `capture`). Dann legt er die festgelegte `dosbox-0.74-3.conf` an (nur `MOUNT` angepasst), startet
   DOSBox damit und prüft vor der ersten Aufnahme `machine`, `cycles`, `scaler` und `output` am laufenden Fenster.
3. **Steuerung:** nur das DOSBox-Fenster; Bilder per Strg+F5, Videos per Strg+Alt+F5 (je höchstens etwa 30 s), Ton per Strg+F6
   (WAV, Start und Stopp, je höchstens etwa 60 s; ab Sitzung 7). Dateien kommen aus
   `capture` und dem Spielordner und werden wie in Schritt 4 geprüft (Größe, SHA-256, Format, Maße); das Hochladen entfällt.
   Schüsse, Wind, Waffe und Uhrzeit liest der Agent aus dem Bild und trägt sie in die README ein.
4. **Nichts erfinden:** Ton, Tempo und Animationen kann der Agent nicht wahrnehmen; die README vermerkt dafür „nicht erfasst“. Eine
   WAV prüft er nur technisch (Größe, SHA-256, Abtastrate, Kanäle, Länge, nicht still); den Inhalt wertet erst die Spur aus.
   Ist ein Schritt unsicher (falscher Bildschirm, verpasster Moment, abweichender Stand), wiederholt der Agent ihn höchstens zweimal,
   danach vermerkt er „unsicher“ und legt die Datei nicht als gesichert ab. Zufallsabhängige Verläufe (z. B. Nr. 1 und 2 der Spielstände)
   gleicht er nur an, soweit es geht, und vermerkt Abweichungen.
5. **Merge durch den Agenten (Nutzer 09.12.2026):** Der PR enthält je Block eine Kontrollliste (Datei, Schritt, Notiz, Zweifel).
   Der Agent merged ihn selbst (`gh api -X PUT repos/kaaasi/bomb-referenz/pulls/<nr>/merge -f sha=<head> -f merge_method=merge`), wenn
   alle Dateien die Prüfung aus Schritt 4 bestanden haben, der PR nur Dateien unter `original/spielstaende/`, `bilder/`, `ton/` und deren
   README der Aufnahme (`original/spielstaende/README.md`, `bilder/<aufnahme>/README.md`, `ton/<aufnahme>/README.md`) ändert und `main` des Referenz-Repos seit dem Branch unverändert ist (sonst erst Rebase). Als „unsicher“ vermerkte Dateien und
   Dateien über 50 MB legt er nicht ab, sondern vermerkt sie als offen. Statt der Merge-Prüfung `zusammenarbeit.md` §6. Danach Issue im Code-Repo nach Schritt 6 des Ablaufs oben; der Nutzer prüft
   stichprobenartig nachträglich und meldet Fehler dort.
6. **Grenzen:** Der Agent bedient nur DOSBox und die Ordner der Aufnahme, keine anderen Fenster und keine Dateien außerhalb davon.
   Nichts davon gelangt in das Code-Repo (`AGENTS.md` §2 Nr. 1).

## Aufnahmen

Die Schrittlisten je Aufnahme schreibt die Leitstelle mit dem Plan der Runde hierher (eigener Abschnitt `## Aufnahme <name>`).

## Aufnahme `runde-1` (Plan Leitstelle 11.11.2026, startet erst nach Go und Entscheidung R1-D1)

Allgemein: Original aus `original/gamedata/` in einen leeren Ordner kopieren und in DOSBox einbinden. Nach jedem Schritt das
genannte Bild; Beobachtungen (Ton, Geschwindigkeit, Animationen) als Notiz.

### Sitzung 1 – Konfiguration und Titel

1. `BOMBCFG.EXE` starten: jeden Menüpunkt und jede Hilfeseite fotografieren. Mit den Voreinstellungen „Done | Save & Exit“;
   die erzeugte `BOMB.CFG` hochladen (**standard.CFG**).
2. Eine zweite Konfiguration mit **genau einer** geänderten Einstellung (Ton aus) speichern und hochladen (**ton-aus.CFG**),
   danach je eine weitere mit genau einer anderen Änderung, soweit es Einstellungen gibt (Namen `<einstellung>.CFG`).
3. `BOMB.EXE` mit **standard.CFG** starten: jedes Bild der Titelfolge fotografieren (auch Zwischenstände von Überblendungen,
   so gut es geht) und notieren, wie lange jedes Bild steht und wie es wechselt.
4. Einmal `BOMB1.RAW` umbenennen und starten, einmal zusätzlich `BOMB2.RAW`: Unterschiede fotografieren und notieren.

### Sitzung 2 – Hauptmenü und Optionen

1. Hauptmenü fotografieren; jeden Knopf und jede Option einmal mit der Maus und einmal mit der Tastatur bedienen, je Zustand
   ein Bild (auch gedrückte Knöpfe und Auswahlmarken).
2. Spielerauswahl: 2 Spieler (Mensch gegen Mensch), Namen eingeben, Bilder der Eingabe. Danach eine Partie mit je einem der
   7 Computergegner anlegen und die Auswahl fotografieren.

### Sitzung 3 – Eine Runde, Einkauf, Spielstand

1. Partie Mensch gegen Mensch starten: Spielfeld vor dem ersten Schuss fotografieren, dann nach einem Schuss ohne Treffer,
   nach einem Treffer und am Rundenende. Statusbildschirm fotografieren.
2. Einkauf: Liste fotografieren, einen Gegenstand kaufen, erneut fotografieren.
3. Im Statusbildschirm „SAVE“: Menü fotografieren, als **GAME1** sichern, Datei `GAME1.TWS` hochladen. Eine Runde
   weiterspielen, als **GAME2** sichern und hochladen.
4. Neu starten, „LOAD“: Menü fotografieren, GAME1 laden, erstes Bild danach fotografieren.

### Sitzung 4 – Runde 3 (Plan Leitstelle 15.11.2026; Rest aus Sitzungen 2/3, `analyse/runde.md` §7, `formate/spielstand.md`)

Bilder `s4_<nn>_<inhalt>.png` in `bilder/runde-1/`. Vor dem Start die Uhrzeit notieren; zuerst prüfen, ob `TIME` in `autoexec`
unter 0.74-3 wirkt (R2-D3), und die Dateizeiten der Bilder mit ablegen. Je Schuss Winkel, Kraft, Wind, Waffe und `SS` notieren.
Waffen, Lenkung und Abwehr ohne Einkauf: Schummeltaste Einfg + Entf **des Ziffernblocks** (NumLock aus; die grauen Tasten
wirken nicht, `analyse/zug.md` §4 Nr. 3), dann **W** (alle Waffen), **G** (Herb/Vick), **D** (Abwehr),
Leertaste zurück – im Notizfeld vermerken. Reihenfolge = Wichtigkeit; abbrechen ist jederzeit möglich, der Rest folgt später.

**Stand 29.11.2026:** Punkte 1–5 aufgenommen (kaaasi/bomb-referenz#13), `TIME` wirkt nicht (`s4_01`). Offen: Punkte 6–12 (Waffen
aus dem normalen Einkauf, falls die Schummeltaste fehlt) und Punkt 13 (Spielstände Nr. 2–8, vor der Speichern-Spur in Runde 4) –
Fortsetzung als „Sitzung 5“ mit Bildern `s5_<nn>_…`; dazu Hintergrund None neu (Auswahl „N“, `s4_14` zeigt Sky) und Wand NO mit
Schuss nach links bei Wind < 0 (Wind in der Kopfzeile prüfen). Winkel und Kraft der Kopfzeile sind das Ziel des **nächsten** Schusses;
die Waffe notieren (Sitzung 4: Incinerator statt Lead Ball).

1. **Optionen:** `PV` (Palettenrotation über IRQ2) an – läuft die Palette? (#39). Bild der Game Options.
2. **Hintergründe:** je Hintergrund (Auswahl „USER“) ein Bild vor dem ersten Schuss; einen Hintergrund zweimal kurz nacheinander
   (Rotation, §7 Nr. 1–2).
3. **Rundenbeginn mit 2 und mit 10 Spielern** (Menschen), je Bild vor dem ersten Schuss, Uhrzeit notieren (§7 Nr. 3).
4. **Wandarten:** je Wand STICK, ELASTIC, ACCEL, WARP ein Lead-Ball-Schuss mit Spur an gegen die Wand, Bild danach; dazu Wand NO
   mit Schuss nach links bei Wind < 0 (§7 Nr. 4).
5. **Zug und Panzerinfo:** Kopfzeile während des Zielens (Winkel über 90° gedreht, Kraft mit BildAuf), Panzerinfo (Taste 1) vor und
   nach drei Schüssen (Rückstoß, §7 Nr. 5); Panzerinfo nach dem Schummeln (alle Bestände sichtbar).
6. **Krater:** Baby Missile und 20 Kiloton Nuke je neben einen Panzer, Bild danach, Energie vorher/nachher; einmal mit Hintergrund
   Spread oder Static (§7 Nr. 6).
7. **Erdrutsch:** Crumble 100 % und „Fall down“, Schuss unter einen Panzer als Video, Energie vorher/nachher (§7 Nr. 7); Schuss mit
   höchster Kraft in einen Hügel (§7 Nr. 11).
8. **Übrige Waffen:** je Waffe 2–17 außer Laser und MIRV ein Schuss mit Spur an, Bild nach dem Einschlag (CRI, Sonic als Video).
9. **Laser:** Schuss durch Gelände, gegen einen Panzer ohne und mit Schild; Bild von Strahl und Funken (§7 Nr. 9).
10. **MIRV:** Bild des Dialogs „MIRV Setup“; je Muster ein Schuss mit Spur an, einmal je Detonation (§7 Nr. 10).
11. **Lenkung:** Herb, Vick und beide; Bild der Zielwahlleiste (Tastatur und Maus), Schuss mit Spur an.
12. **Tod, Blitz, Rundenende:** je Todesart (sieben) ein Tod als Video – so viele Tode, bis jede vorkam; eine lange Runde ohne Treffer bis über Durchgang 11 (Blitz,
    Video); Wertung nach einer Runde mit Toten (Punkte) und Einkauf danach (Reihenfolge der Spieler).
13. **Spielstände Nr. 2–8** nach `formate/spielstand.md` „Benötigte Originalstände“, je mit Notiz; Nr. 8 je Stand laden und das erste Bild.

### Sitzung 5 – Spielstände und Rest von Sitzung 4 (Plan Leitstelle 01.12.2026; Runde 4, R4-D2)

Kurzaufruf: `Aufnahme: runde-1, Sitzung 5`. Konfiguration: `bilder/runde-1/dosbox-0.74-3.conf` (Schritt 3), Spiel mit `BOMB PT`
starten (Palette läuft, Sitzung 4). Bilder `s5_<nn>_<inhalt>.png`, Videos `s5_<nn>_<inhalt>.avi` (Strg+Alt+F5, je höchstens etwa
30 s; Datei über 50 MB vor der Ablage nachfragen), Spielstände nach `original/spielstaende/` (`s5-<nr>-<zweck>.TWS`, dazu die
verwendete `BOMB.CFG` als `s5-<nr>-<zweck>.CFG`, wenn sie von `standard.CFG` abweicht). Je Schuss Winkel, Kraft, Wind, Waffe notieren;
Winkel/Kraft der Kopfzeile sind das Ziel des **nächsten** Schusses. Schummeltaste wie Sitzung 4 (Einfg + Entf des Ziffernblocks,
NumLock aus); fehlt sie, Waffen aus dem normalen Einkauf.

Blöcke zur Auswahl (Reihenfolge = Empfehlung; Zeiten grob, mit Hochladen):

| Block | Inhalt | Zweck | Zeit |
|---|---|---|---|
| **A – Spielstände I** | Nr. 1–2, 5, 6, 7 unten, je Stand gleich Nr. 8 (Laden) | `tws-abgleich`, Speichern/Laden (blockiert Runde 4) | ca. 75 min |
| **B – Spielstände II** | Nr. 3, 4 unten, je Stand gleich Nr. 8 (Laden) | dito, mit Computern und Teams | ca. 50 min |
| **C – Waffenbilder** | Sitzung 4 Punkte 6–10 (Krater, Erdrutsch, übrige Waffen, Laser, MIRV) | Bildvergleich der Waffen (Folgespur) | ca. 75 min |
| **D – Lenkung, Tod, Blitz** | Sitzung 4 Punkte 11–12 | Bildvergleich, Videos | ca. 60 min |
| **E – Kleinkram** | Hintergrund None (Auswahl „N“) neu; Wand NO mit Schuss nach links bei Wind < 0 | zwei offene Bilder aus Sitzung 4 | ca. 10 min |

**Spielstände** (`formate/spielstand.md` „Benötigte Originalstände“; Speichern im Statusbildschirm „SAVE“). **Im Spiel** den
vorgeschlagenen Namen `GAMEn` bzw. einen kurzen Namen (höchstens 8 Zeichen, DOS-Dateiname) verwenden und notieren; die Namen
`s5-<nr>-<zweck>` unten sind nur die Namen der Ablage im Referenz-Repo (der Agent benennt um). Die `*.TWS` aus dem Spielordner
hochladen, sobald der Stand gesichert ist:

1. **Grundfall** (für Nr. 2): zwei Menschen, kein Team Play, Voreinstellungen (`standard.CFG`); Spiel 1 spielen, **vor** der
   Wertung nichts sichern; nach Spiel 1 im Dialog sichern (`s5-1-grundfall`). Schüsse notieren, damit Nr. 2 gleich verläuft.
2. **Autosave:** Autosave einschalten (Option fotografieren und notieren), denselben Spielverlauf wie Nr. 1 so gut es geht. Die
   Autosave-Datei wird nach **jedem** Spiel überschrieben: nach Spiel 1, **vor** dem Weiterspielen, im Spielordner die neue bzw.
   geänderte `*.TWS` suchen (Name und Uhrzeit notieren), kopieren und hochladen (`s5-2-autosave`); dann im Dialog sichern und
   hochladen (`s5-2-dialog`).
3. **Zehn Spieler mit Computern:** je eine der sieben Arten (Mr. Stupid … Wind Master), dazu ein Random und zwei Menschen; nach
   Spiel 1 sichern (`s5-3-computer`); Spielerauswahl fotografieren.
4. **Team Play mit drei Teams**, gemischt Mensch/Computer; Teamauswahl fotografieren; nach Spiel 1 sichern (`s5-4-teams`).
5. **Nach einem Einkauf** mit Waffen, Lenksystem (Herb oder Vick) und Abwehr; Einkauf fotografieren; danach sichern (`s5-5-einkauf`).
6. **Optionen abweichend:** Wind Random, Wände Random, Hintergrund per Auswahl, Crumble ≠ 10, Inviso an, Trail aus; Game Options
   fotografieren; nach Spiel 1 sichern (`s5-6-optionen`).
7. **Boss-Taste:** mitten in einer Runde **F10**, Bild der Schein-DOS-Eingabe, **ESC** sichert als `BOSS`; Lage von `BOSS.TWS`
   notieren und hochladen (`s5-7-boss`). Leertaste statt ESC kehrt ohne Sichern zurück.
8. **Laden** (im Block des jeweiligen Stands, direkt nach dem Hochladen): Spiel neu starten, den Stand laden, erstes Bild danach
   fotografieren (`s5_<nn>_laden-<nr>`).


### Sitzung 6 – Spielstände Nr. 3 und 4 neu, mit echt gespielten Runden (Plan Leitstelle 09.12.2026)

Kurzaufruf: `Aufnahme: runde-1, Sitzung 6, automatisch`. Grund: In Sitzung 5 (kaaasi/bomb-referenz#16) wurden die Runden für
`s5-3-computer.TWS` und `s5-4-teams.TWS` mit Strg+M beendet; Siege und Punkte stehen auf 0 (`s5_31`), die Stände taugen für
`tws-abgleich` nur eingeschränkt. Konfiguration, Einrichtung und Regeln wie Sitzung 5 und „Automatische Aufnahme“. Bilder
`s6_<nn>_<inhalt>.png`; Spielstände nach `original/spielstaende/` als `s6-3-computer.TWS` und `s6-4-teams.TWS`. Die `s5-`-Dateien
bleiben liegen; die README vermerkt „ersetzt durch `s6-…`“.

Für beide Stände gilt: **Spiel 1 wird bis zum natürlichen Rundenende gespielt, ohne Strg+M.** Die Menschen schießen selbst (Lead
Ball auf den nächsten Gegner, Winkel, Kraft, Wind und Waffe je Schuss notieren). Die Runde endet, wenn höchstens ein Panzer bzw.
Team übrig ist. Der Stand wird erst gesichert, wenn der Statusbildschirm **mindestens einen Sieg** zeigt. Je Stand höchstens
etwa 45 min Spielzeit und zwei Versuche; hängt ein Computer oder endet die Runde nicht, vermerkt der Agent den Befund und legt den
Stand als „offen“ ab, nicht als Strg+M-Stand.

1. **Zehn Spieler mit Computern** (`s6-3-computer`): je eine der sieben Arten (Mr. Stupid … Wind Master), dazu ein Random und zwei
   Menschen; Spielerauswahl fotografieren; Statusbildschirm nach Spiel 1 fotografieren; sichern als `GAME5`; neu starten, laden,
   erstes Bild danach.
2. **Team Play mit drei Teams** (`s6-4-teams`): 6 Spieler, je ein Mensch und ein Computer je Team; Game Options, Spieler- und
   Teamauswahl fotografieren; Statusbildschirm einzeln und nach Teams fotografieren; sichern als `GAME6`; neu starten, laden, erstes
   Bild danach.

### Sitzung 7 – Ton und Restlücken aus Sitzung 5 (Plan Leitstelle 11.12.2026; Runde 5, R5-D2 = B, R5-D3 = A)

Startet erst nach dem Leitstellen-PR, der `ton/` und `.wav` schützt (#296; Plan in `docs/archiv/runde-5.md`). Kurzaufruf:
`Aufnahme: runde-1, Sitzung 7, automatisch`. Konfiguration `bilder/runde-1/dosbox-0.74-3.conf` unverändert (Schritt 3). Spiel mit `BOMB PT`
starten. Bilder `s7_<nn>_<inhalt>.png` und Videos `s7_<nn>_<inhalt>.avi` nach `bilder/runde-1/`, Ton `s7_<nn>_<inhalt>.wav` nach
`ton/runde-1/` (eigene README mit Tabelle und SHA-256), Spielstände nach `original/spielstaende/` (`s7-<nr>-<zweck>.TWS`, abweichende
`BOMB.CFG` als `s7-<nr>-<zweck>.CFG`). Je Schuss Winkel, Kraft, Wind, Waffe und Ziel notieren.

**Tonaufnahme:** Strg+F6 startet und stoppt die Aufnahme der Tonausgabe als WAV in `capture` (DOSBox-README 0.74, Abschnitt „Special
keys“: „CTRL-F6 Start/Stop recording sound output to a wave file“). Vor Block A prüfen und in die README schreiben: `CONFIG -get
speaker pcspeaker`, `CONFIG -get mixer rate`, Mapper-Datei (liegt keine `mapper-0.74-3.map` vor, gilt die Standardbelegung); eine
Probeaufnahme von 3 s muss eine WAV mit Länge > 0 ergeben, sonst Block A „offen“. Je WAV höchstens etwa 20 s (Stereo 16 Bit, rund
3,5 MB). Start und Stopp per Computer Use haben Sekunden Verzug: Stille am Anfang und Ende ist erwartet. Videos (Strg+Alt+F5) enthalten
in DOSBox ebenfalls den Ton; die README vermerkt das je Video.

**Ausgangsstand und vollständige Vorgeschichte (gilt für B–E; R5-D4 = A, Nutzer 11.12.2026):** Einkäufe brauchen Geld (Geld = Punkte −
ausgegeben; in den Einkauf kommt nur, wer mindestens 3000 hat; Preise: Energy Shield 20000, Repulser 15000, Herb's bzw. Vick's Guide je
20000; Einnahmen: Sieg 1000 · Spielerzahl, Abschuss 1500, Schaden 10 je Energie; `anforderungen/wertung-einkauf.md`). Was ein Spielstand
enthält und was nicht (`formate/spielstand.md`, `analyse/speichern.md` SP3/SP4/SP11): Punkte, Geld, Bestände, Satzreihenfolge und Optionen
(auch Hintergrund und Spielzahl) stellt das Laden exakt her, **nicht** `RandSeed`, Gelände und Wind. Nach dem Laden kommen Wertung und
gegebenenfalls Einkauf (der Dialog „SAVE GAME“ nur, wenn in der Wertung S gedrückt wird), dann ein **neues** Spiel mit neuem Gelände; dessen Startwert ergibt sich aus den Sternen des
ersten Rundenbilds (Hintergrund Stars, `analyse/bildvergleich-s5.md` §1). Ablauf je Block:

1. **Vorlauf** (ohne Videos): neuer Spielstart aus `standard.CFG` mit den Spielern des Blocks, Hintergrund per Auswahl **Stars**, **20 Spiele**
   einstellen. Normal spielen (ohne Schummeltaste, ohne Strg+M), bis der Einkauf des Blocks bezahlbar ist; dann im Einkauf kaufen (Bild,
   Bestände notieren) und **noch ein Spiel** bis zum nächsten Statusbild spielen – der Statusbildschirm eines Spiels kommt vor dessen Einkauf
   (`analyse/runde.md` §1). Dort in der Wertung **S**; im Dialog „SAVE GAME“ den
   vorgeschlagenen Namen (`GAMEn`, `analyse/speichern.md` SP5) **nicht** ändern, ihn aus dem Dialogbild notieren und mit **S** sichern
   (SP6; Ablage-Name `s7-<nr>-<zweck>-vorlauf.TWS`) und die Datei **sofort** aus dem Spielordner kopieren (das Spiel löscht sie am regulären Ende
   der Schlacht, SP11). Es müssen danach noch so viele Spiele übrig sein, wie der Block braucht (sonst in der Wertung mit **A** Spiele
   hinzufügen). Bestände vor dem Sichern aus dem Bild notieren (ein Treffer kann den Kauf verbrauchen).
2. **Laden:** DOSBox und Spiel neu starten, den Stand laden. Wertung und Einkauf nach dem Laden je als Bild; in der Wertung **kein** S
   drücken (sonst Dialog und neues Sichern); im Einkauf nichts kaufen, nur **Done** (auch Computer kaufen dort, wenn „Computers Can Buy“ an ist – Bild). Dann das **erste Rundenbild** (Sterne sichtbar)
   als Bild ablegen – es bestimmt den Startwert.
3. **Aufnahme:** Ab dem ersten Rundenbild wird **jeder** Schuss als Video aufgenommen und abgelegt (kein Schuss ohne Video, keine verworfenen
   Videos; über 30 s in mehrere Videos teilen). Fehlt ein Schuss, den kopierten Vorlauf-Stand erneut laden (höchstens zwei Versuche, dann
   „offen“). Ohne Schummeltaste und ohne Strg+M.

Zeit: Der Vorlauf braucht je nach Betrag viele Runden (eine Runde mit zwei Menschen etwa 5–8 min; 20000 Dollar etwa 5–8 Runden). Erreicht ein
Vorlauf den Betrag nicht in 90 min, ist der Block „offen“.

Blöcke zur Auswahl (Reihenfolge = Empfehlung; Zeiten grob):

| Block | Inhalt | Zweck | Zeit |
|---|---|---|---|
| **A – Ton** | Sound Options fotografieren, Effect und Flying an; je Ereignis eine WAV (unten) | Gegenprobe der Spur `ton` | ca. 45 min |
| **B – Schild, Repulser und Todesbild** | Fall von `s5_60` mit bekanntem Schild und Repulser | Restlücke `s5_60` | ca. 50 min + Vorlauf (35000) |
| **C – Todesexplosionen und Lenkung** | mehrere Tode, Herb/Vick mit Kopfzeile und Spur | Zuordnung der Todesbilder, D11 vollständig | ca. 45 min + Vorlauf (2 × 20000) |
| **D – Maus-Zielwahl** | Ziel des Lenksystems per Maus | Maus-Zielwahl (#260), Klick auf den Namen (R3-G2) | ca. 15 min + Vorlauf (20000); entfällt, wenn C Herb/Vick schon hat (dann im Anschluss an C) |
| **E – Blitz** | Partie bis zum ersten Blitz | Blitz nachstellbar, Blitz-Ton | ca. 60 min + kurzer Vorlauf |

**A – Ton** (Sound Options: Effect ON, Flying ON; Bild davor und danach). Je Ereignis Strg+F6 kurz davor starten und danach stoppen,
eine WAV je Ereignis, dazu ein Bild des Moments: Titel/Menü (falls Ton), Winkel und Kraft ändern (je drei Tastendrücke), Schuss mit Baby
Missile (Flug mit Flugton und Einschlag), Nuke, Laser, MIRV, eine Waffe mit Erdreich (Dirt o. ä.), Tod eines Panzers, Einkauf (Kauf und
Done), Rundenende/Wertung; dann Flying OFF und derselbe Baby-Missile-Schuss noch einmal. Spielstand vor dem ersten Schuss (`s7-1-ton`).

**B – Schild, Repulser und Todesbild:** zwei Menschen; Player 1 kauft im Vorlauf einen Schild **und** einen Repulser (35000, auch in zwei
Einkäufen); mindestens zwei Spiele nach dem Laden übrig (Einkauf als Bild,
Bestände notieren). Ziel ist der Fall von `s5_60`: Player 1 nimmt in Runde 1 und 2 eigene Treffer neben sich, bis sein Schild laut Kopfzeile
auf etwa 600–800 steht, dann tötet ihn die 20 Kiloton Nuke neben sich. Die Schüsse plant der Agent nach dem Gelände dieses Starts (die
Folge aus Sitzung 5 gilt nur für deren Gelände). Men, Schild und Repulser vor jedem Schuss aus der Kopfzeile notieren. Ende der Runde bis
zum Statusbild aufnehmen. Spielstand `s7-2-schild-vorlauf` (Vorlauf); vor der zweiten Runde nach dem Laden nur Bilder (Wertung, erstes Rundenbild).

**C – Todesexplosionen und Lenkung:** vier Menschen, im Vorlauf kauft ein Spieler Herb und ein anderer Vick (je 20000; Einkauf als Bild);
„beide“ nur, wenn ein Spieler beides bezahlen kann. Mindestens vier Tode durch
direkte Treffer, jeder Tod als eigenes Video bis zum Ende des Todesbilds. Dazu je ein Schuss mit Herb, Vick und beiden, Video vom Zielen
(Kopfzeile, Zielwahlleiste per Tastatur) bis zum Einschlag. Spielstand `s7-4-lenkung-vorlauf`.

**D – Maus-Zielwahl:** im Anschluss an C mit dessen Lenksystemen; sonst zwei Menschen, Lenksystem im Vorlauf kaufen; beim Zielen einmal den Zielpanzer und einmal den Namen in der Leiste mit der
Maus anklicken (je Bild vor und nach dem Klick, Video des Schusses). Mauszeiger-Position im Bild notieren. Spielstand `s7-5-maus-vorlauf`.

**E – Blitz:** sechs Computer (Arten notieren) und zwei Menschen; spielen, bis der erste Blitz erscheint (Game Options vorher fotografieren).
Kein Kauf nötig: Vorlauf nur ein Spiel bis zum ersten Statusbildschirm, dort sichern (`s7-6-blitz-vorlauf`), laden; erscheint ein Einkauf,
nur Done (Computer kaufen dort ggf. selbst – Bild). Alle Schüsse ab dem Laden als
Video (Computerschüsse ebenfalls), höchstens 45 min Spielzeit; ohne Blitz „offen“.

### Sitzung 8 – Statistik, Add, Tastenübersicht und Reste aus Sitzung 7 (Plan Leitstelle 14.12.2026; Runde 6, R6-D3 = A)

**Voraussetzung:** Die Taste der Tastenübersicht ist unten eingetragen (F1). Kurzaufruf: `Aufnahme: runde-1, Sitzung 8, automatisch`.
Konfiguration, Ablage und Namen wie Sitzung 7 mit
Präfix `s8_` bzw. `s8-`; Ton nach `ton/runde-1/`. Hintergrund per Auswahl **Stars**, erstes Rundenbild jeder Runde als Bild. Ohne
Schummeltaste und ohne Strg+M. **Sichern** wie Sitzung 7 Nr. 1: in der Wertung **S**, Vorschlag `GAMEn` behalten und notieren, mit S sichern,
Datei sofort kopieren. Teams einrichten wie Sitzung 5 Nr. 4 bzw. Sitzung 6 Nr. 2. Je Block höchstens die genannte Zeit, sonst „offen“.

| Block | Inhalt | Zweck | Zeit (Grenze) |
|---|---|---|---|
| **A – Statistik und Add** | Einzelwertung mit drei Menschen nach mindestens drei Spielen: in derselben Wertung zuerst sichern, dann Statistik jedes Spielers (Ziffer und Mausklick), dann Dialog „Add“ (A, Eingabe 1, 5, ungültig/leer, Esc) und die Wertung danach | `statistik` | 60 min |
| **B – Teamstatistik** | Teams (zwei Teams à zwei Menschen), Teamwertung nach mindestens zwei Spielen: sichern, dann Statistik jedes Platzes, auch eines leeren | `statistik` | 45 min |
| **D – Ton Spiel 3 und Einkauf** | siehe unten | #312 | 45 min |
| **E – Vorlauf-Bilder** | siehe unten | #318 Nr. 2 | 60 min |
| **C – Tastenübersicht und Abbruch** | siehe unten | `tastenhilfe` | 45 min |

**Reihenfolge verbindlich A, B, D, E, C** (auch bei der Auswahl nach Schritt 3a): C beendet das Programm.

**D – Ton Spiel 3 und Einkauf:** vorher die Tonprüfung aus Sitzung 7 (Strg+F6-Probeaufnahme, `CONFIG -get speaker pcspeaker`, `CONFIG -get
mixer rate`). **D1 (Flugton):** Stand `s7-1-ton` laden (Flying an, Effect an, laut Stand); erstes Rundenbild, ein ganzes Spiel mit Video und
je Ereignis eine WAV (Flug, Explosion, Tod, Wertung). **D2 (Einkauf):** Stand `s7-2-schild-vorlauf` laden (Player 1 hat 2000 Geld); Player 1
muss das Spiel gewinnen (+2000 Punkte, Geld dann 4000), dann im Einkauf einen Incinerator (3000) kaufen, WAV von Kauf und Done; gewinnt Player 1 nicht, D2 „offen“.

**E – Vorlauf-Bilder:** neuer Spielstart wie ein Vorlauf der Sitzung 7 (zwei Menschen, 20 Spiele). In **jeder** Wertung sichern (Name notieren,
sofort kopieren), dann Wertung und Einkauf als Bild; **jeder** Schuss zwischen zwei Wertungen als Video (Winkel, Kraft, Wind, Waffe, Ziel
notieren). So lange, bis mindestens ein Einkauf mit Kauf erschienen ist (Geld ≥ 3000).

**Taste der Tastenübersicht: F1** (ohne Strg – Strg+F1 öffnet den Keymapper von DOSBox; `tastenhilfe`, PR #341). Wirkt nur während einer
Runde. Beim Öffnen stehen Palettenrotation und Mauszeiger still bzw. sind aus; nach dem Schließen läuft beides wieder, das Bild ist wie vorher.
Schließen mit Esc, Enter, Leertaste, linker oder rechter Maustaste; F1, A, Q, F10 schließen nicht.

**C – Tastenübersicht und Abbruch:** in einer Runde (zwei Menschen, einer mit Tastatur, einer mit Maus, dazu ein Computer). Vor Schritt 2
kein F10 drücken (nach F10 und Leertaste wirkt F1 auch außerhalb der Runde).
1. F1 je einmal, wenn ein Tastatur-, ein Maus- und ein Computerspieler am Zug ist: Bild unmittelbar vor F1, Bild der Übersicht, Video vom
   Öffnen bis nach dem Schließen (Erwartung: Rotation steht, kein Mauszeiger, danach wieder wie vorher), Bild nach dem Schließen. Schließen:
   Tastatur mit Esc, Maus mit Mausklick, Computer mit Leertaste; einmal im geöffneten Fenster F1 drücken (bleibt offen, Bild).
2. F1 in Titel, Menü und Wertung: Bild vor und nach F1 – es erscheint **keine** Übersicht.
3. Strg+Q in der Runde → Bild und ein Video von etwa 5 s der Abfrage „ARE YOU SURE YOU / WISH TO QUIT (Y/N)“ (läuft die Palettenrotation?)
   → **N**, Bild nach der Rückkehr. Dann Strg+Q → **Y** → Bild des Textbildschirms (Erwartung: „`  Game Aborted......`“ in Zeile 1), danach
   in DOSBox `IF ERRORLEVEL 1 ECHO ja` (Erwartung „ja“; `IF ERRORLEVEL 2 ECHO zwei` ohne Ausgabe).
4. Start **ohne** `PT`: `BOMB DEBUG`. Erwartung: zuerst zwei Abfragen einer anderen Prozedur, dann je Startschritt
   „`<SCHRITT> - Press any key to continue`“ (der erste heißt `EXITPROC INSTALL`), dazwischen ohne Abfrage „Memory Usage Summery…“
   und „Checking for Microsoft Compatible Mouse....“. Zuerst der Abbruch: an der Abfrage `EXITPROC INSTALL` (nicht an den zwei ersten)
   **Esc**, Bild danach, `IF ERRORLEVEL 10 ECHO ja` (Erwartung „ja“). Dann erneut `BOMB DEBUG` und vollständig durchlaufen: je Abfrage
   und Zwischenmeldung ein Bild, Enter; die letzten zwei Schritte zeigen im Grafikmodus **keinen** Text, trotzdem Enter drücken, bis
   der Titel erscheint (Ende der Sitzung).

### Sitzung 9 – Abnahmespiel (Plan Leitstelle 15.12.2026; Runde 6, R6-D4 = C)

Kurzaufruf: `Aufnahme: runde-1, Sitzung 9, automatisch`. Zweck: ein ganzes Spiel im Original, das die Spur `abgleich-s9` im Port
nachspielt und Bild für Bild vergleicht. Konfiguration, Ablage und Namen wie Sitzung 7 mit Präfix `s9_` bzw. `s9-`; kein Ton (Videos
enthalten ihn ohnehin). Ohne Schummeltaste und ohne Strg+M. **Sichern** in **jeder** Wertung außer der Schlusswertung wie Sitzung 7 Nr. 1:
**S**, Vorschlag `GAMEn` behalten und notieren, mit S sichern, Datei sofort kopieren (Ablage `s9-<n>-nach-spiel-<n>.TWS`).

**Ausgangsstand:** neuer Spielstart mit `BOMB PT` aus `standard.CFG` (dort „Computers Can Buy“ = YES). Im **Hauptmenü** (nicht in Game
Options) **Players = 5** und **Games = 3** einstellen (Startwerte 2 und 10; Players: Taste rechts je + 1; Games: Taste links je − 1;
`anforderungen/menue.md` §4); Bild des Hauptmenüs danach. In Game Options nur Hintergrund **Stars** (Bild). Spielerauswahl: Player 1 Mensch
mit Tastatur, Player 2 Mensch mit Maus, Player 3–5 Computer mit **drei verschiedenen** Gegnern aus der Computerliste (Art je Spieler
notieren); Namen unverändert; Bild der Spielerauswahl mit allen Zeilen lesbar.

**Ablauf (Grenze 3 h; Richtwert etwa 45–60 min je Spiel):**

1. **Je Spiel:** erstes Rundenbild als Bild (Sterne sichtbar – bestimmt den Startwert). Ab dort **jeder** Schuss als Video (über 30 s in
   mehrere Videos teilen; kein Schuss ohne Video, keine verworfenen Videos). Vor jedem Menschenschuss ein Bild mit der Kopfzeile;
   je Zug in die README: Winkel, Kraft, Waffe, Wind und die gedrückten Tasten in Reihenfolge. **Maus (Player 2):** je Klick ein Bild
   unmittelbar davor mit sichtbarem Zeiger (nicht verdecken), Hotspot (x, y) = linkes oberes Pixel des Zeigers im Bild, Taste (links/rechts)
   und Reihenfolge; gezählt wird das Loslassen (`analyse/bildvergleich-s7.md` §4, `anforderungen/menue.md` §4). Die Menschen zielen auf
   einen Gegner (Ziel notieren), nicht auf sich selbst.
2. **Wertung** nach Spiel 1 und 2 als Bild, dann sichern (siehe oben). **Einkauf:** Bild je Spieler, der in den Einkauf kommt (auch
   Computer). Ein Mensch mit mindestens 3000 Geld kauft genau **ein Bündel Incinerator** (100 für 3000: einmal +, dann Purchase; Bild vor und nach dem Kauf, Bestand danach 100 mehr), sonst
   nur **Done**.
3. **Ende:** nach Spiel 3 kein Einkauf; Schlusswertung als Bild, dort **Exit** (kein S, kein Add), dann je Bild: Schlussblende, schwarzes
   Bild, Titelbild (Ende der Sitzung).
4. **Verlust und Abbruch:** Geht ein Schuss oder Bild verloren, nicht neu spielen, sondern in der Kontrollliste „fehlt“ mit Spiel und Zug
   vermerken und weiterspielen. Bricht das Programm ab (Absturz, falscher Bildschirm): in Spiel 1 neu beginnen (höchstens zwei Versuche,
   danach „offen“); ab Spiel 2 den letzten gesicherten Stand laden und das abgebrochene Spiel von vorn aufnehmen (README: „Spiel <n> aus
   Stand“). Wird die Grenze mitten in einem Spiel erreicht, das laufende Spiel zu Ende aufnehmen und alles Aufgenommene ablegen; Rest „offen“.
