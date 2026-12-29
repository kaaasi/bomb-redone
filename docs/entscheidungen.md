# Grundsatzentscheidungen

Entscheidungen des Nutzers, je mit Datum. Vorlage durch die Leitstelle nach `AGENTS.md` §2.9 (Problem, 3–5 Optionen mit Vor-
und Nachteilen, Empfehlung); hier steht nur das Ergebnis mit der gewählten Option. Änderungen nur per PR mit neuem Datum.

## Runde 0 (11.11.2026)

| Nr. | Frage | Entscheidung |
|---|---|---|
| E1 | Zielplattform, Grafikbibliothek | **A:** MonoGame DesktopGL (Windows, Linux, macOS). |
| E2 | Welcher Grafikmodus gilt als Original? | **D:** höchster Modus zuerst, Puffer modusneutral (Breite, Höhe, Palette als Parameter). **Befund aus den Originaldateien:** Release 3.2 kennt nur 320 × 200 mit 256 Farben (VGA/MCGA, `BOMB.TXT` „REQUIREMENTS“) – das ist der Maßstab; weitere Modi gibt es im Original nicht. |
| E3 | Maßstab der Originaltreue | **B als Pflicht:** statische Bildschirme pixelgenau, Regeln und Formeln aus der Disassembly belegt. **A als Ziel je Baustein:** bitgleich (gleicher Zufallsgenerator, gleiche Arithmetik), wo belegbar. Markierung `[ORIGINAL]`/`[APPROX]`. |
| E4 | Zeitverhalten | **A:** eine feste DOSBox-Einstellung ist die Referenz für Aufnahmen und Takt. Den Wert schlägt die Leitstelle in Runde 1 nach der Analyse vor (Entscheidung R1-D1). |
| E5 | Audio | **C:** Runde 1 stumm, Projekt `Audio` nur als Gerüst; danach eigene Synthese aus belegten Tonfolgen. Keine Originalaufnahmen im Code-Repo. |
| E6 | Darstellung im Fenster | **B:** ganzzahlige Skalierung, dazu optional die 4:3-Korrektur (320 × 200 hat nichtquadratische Pixel). |
| E7 | Sichtbarkeit von `bomb-redone` | ~~**B:** privat~~ – **geändert 16.12.2026 (Nutzer, Abschlussprüfung C5, #374): öffentlich.** Originale bleiben ausschließlich im privaten `bomb-referenz` (`AGENTS.md` §2.1, CI-Originalschutz). Hinweise zu GitHub Free in `docs/prozess/anhang.md` B gelten nur noch, soweit sie private Repos betreffen. |

## Runde 1 (Vorbereitung)

| Nr. | Frage | Entscheidung |
|---|---|---|
| R1-D2 | Ablage von Disassembly-Listings | **B** (11.11.2026): annotierte Listings im privaten Referenz-Repo (`analyse/`), im Code-Repo nur eigene Beschreibungen mit Offsets. Ablage durch Leitstelle oder Nutzer per PR. |
| – | Frühe Bildvorlage | Vorschlag des Nutzers (11.11.2026): zwei Gameplay-Videos zuerst statt der DOSBox-Aufnahme. Übernommen mit Grenze: Videobilder belegen Abläufe und Aufbau, keine Pixelgenauigkeit (E3); was nur aus Videos stammt, bleibt `[APPROX]`, bis ein DOSBox-Bild es belegt. |
| R1-D3 | Ziel für `BOMB.CFG` und `*.TWS` (`*.TWS`: siehe GR1-1) | **A** (11.11.2026): in Runde 1 nur lesen. Schreiben und Rundreise sind späteres Ziel. |
| – | Maßgebliche Fassung | **Release 3.2** bleibt die Vorlage (Nutzer 11.11.2026). |
| R1-D1 | DOSBox-Referenz (Zyklen) | **A** (11.11.2026): `cycles=3000`. Beleg aus `re-grundlagen` (`docs/analyse/re-grundlagen.md`): die Delay-Kalibrierung sättigt bei etwa 3.580 Befehlen/ms; 3000 liegt darunter. Annahme 1 Zyklus je Befehl bleibt `[APPROX]`. Fassung: **DOSBox 0.74-3** (Nutzer 11.11.2026, Option A der Vorlage, jetzt in `docs/archiv/runde-1.md`). |
| R1-D5 | Voreinstellungen Crumble/Walls (`BOMBCFG.EXE` 75 / None gegen `BOMB.DOC` 50 % / Random) | **C** (11.11.2026): Werte aus `BOMBCFG.EXE` übernehmen (tatsächliches Verhalten), Abweichung von der Anleitung in `docs/formate/konfiguration.md` dokumentiert. |
| R1-D6 | Ordner für exportierte Bilder (Issue #25) | **A** (11.11.2026): `export/` gehört zu den Schutzordnern (`AGENTS.md` §2.1, `.gitignore`). |
| R1-schrift-1 | Quelle der 8 × 8-Standardschrift (DefaultFont; Glyphen aus dem ROM, nicht in den Originaldateien) | **D** (11.11.2026): VGA-Schrift von DOSBox 0.74-3 (GPL) als Datei im Referenz-Repo für Abgleich und Tests (pixelgleich zur Referenz R1-D1); eine gemeinfreie 8 × 8-Schrift mit geprüfter Herkunft als eingebauter Ersatz, wenn die Referenzdatei fehlt. Umsetzung: Spur `menue`. |
| GR1-1 | Lesen von `*.TWS` (R1-D3 = A, im Gesamtreview Runde 1 als fehlend gemeldet, #78) | **C** (11.11.2026): in Runde 1 nur die Formatbeschreibung aus der Disassembly (Speichern `O3:46DE`, Laden `O3:4D97`; Analyse und Doku, kein Code); der Leser folgt in Runde 2 nach der DOSBox-Aufnahme mit Beispielständen. R1-D3 gilt für `BOMB.CFG` unverändert. |
| R1-D4 | Ablageweg der Listings | **A** (11.11.2026): Die Spur `re-grundlagen` öffnet selbst einen PR im Referenz-Repo (nur `analyse/`), merged nicht. Ausnahme von „Spuren lesen nur“, auf diese Spur beschränkt. |


## Runde 2 (12.11.2026)

| Nr. | Frage | Entscheidung |
|---|---|---|
| R2-D1 | Umfang der Runde | **A:** Spielfeld (Aufbau, Hintergründe, Gelände, Panzer, Kopfzeile, Waffenleiste) und Schuss der Standardwaffe mit Wind, Wänden, Krater, Erdrutsch; noch keine Zugfolge. Spielbare Runde und Waffen in Runde 3. |
| R2-D2 | Zahlentyp der Physik | **A:** eigener Typ `Real48`, bitgenau nach der TP-6-Laufzeit (Spur `real48`). |
| R2-D3 | Startwert des Zufalls für den Abgleich mit DOSBox | **C mit A:** Uhrzeit vor dem Start fest setzen (falls DOSBox 0.74-3 das erlaubt), Startwert aus dem Bild zurückrechnen; Rückfall **D** (Lage, Form, Statistik, `[APPROX]`). |
| R2-D4 | Satzreihenfolge nach der Wertung (#71) | **A:** in `re-runde` beschreiben, Umsetzung mit der Spielfolge in Runde 3. |
| R2-D5 | Listings der Spur `re-runde` | **A:** wie R1-D4 – die Spur öffnet selbst einen PR im Referenz-Repo (`daten/listings-re-runde`, nur `analyse/`), merged nicht. |
| R2-D6 | Zeitpunkt des Lesers `*.TWS` (#78) | **B:** Stufe 2a, Voraussetzung: Spielstände aus DOSBox-Sitzung 3 im Referenz-Repo gemergt. |
| R2-D7 | Abnahme von `gelaende` und `schuss`, solange Sitzung 3 fehlt | **A** (13.11.2026): sofort starten; Probe führt die Originalroutinen im 8086-Emulator aus (Grafikaufrufe abgefangen), Vergleich von Pixeln und `RandSeed`; Bildvergleich mit Sitzung 3 als letzter Teil; präzisiert im Zuschnitt `gelaende` (Graph und Treiber mit emuliert). Gelingt die Probe für einen Baustein nicht, bleibt der Teil blockiert (`AGENTS.md` §2.10). |
| R2-D8 | Krater in `schuss` (Lead Ball hat keinen) | **A** (13.11.2026): Lead Ball wie geplant, dazu Explosion, Krater und Flächenschaden (`runde.md` §5.6) für Baby Missile (Waffe 1, Radius 10), wählbar ohne Einkauf; übrige Sprengwaffen in Runde 3. |
| R2-D9 | `gelaende` ohne Bildvergleich mergen | **A** (13.11.2026): Erstreview der Teile 1–4, Merge; Bildvergleich mit Sitzung 3 als Folge-PR (sinngemäß auch für `schuss`). |
| R2-D10 | Weiter mit den vorhandenen Aufnahmen (Sitzungen 2, 3) | **A** (15.11.2026): `tws-leser` mit den vier Ständen, Bildvergleich `gelaende`/`schuss` als Folgespuren gegen `s3_02`–`s3_07`; Fehlendes (Hintergründe, Wandarten, Baby Missile, Crumble, Stände Nr. 2–8, `TIME`, `PV`) in Sitzung 4 (Runde 3). |

## Runde 3 (15.11.2026)

| Nr. | Frage | Entscheidung |
|---|---|---|
| R3-D1 | Umfang der Runde | **A:** Partie Mensch gegen Mensch vom Titel bis zum Endergebnis: Zug mit Tastatur und Maus, alle Waffen samt Laser, MIRV, Lenkung und Abwehr, Tod, Blitz, Rundenende, Spielfolge mit Wertung, Einkauf und #71. Computer, Speichern und Laden in Runde 4. |
| R3-D2 | Abnahme, solange DOSBox-Sitzung 4 fehlt | **A:** Spuren nach Go sofort, Abnahme bitgleich gegen die Probe (8086-Emulator mit Graph und Treiber); Bildvergleich und Abgleich der Stände Nr. 2–8 als Folgespuren nach Sitzung 4. |
| R3-D3 | Zuschnitt der Folgespuren aus Sitzung 4, Punkte 1–5 (29.11.2026) | **B:** zwei parallele Spuren `bilder-s4-feld` (Palette, Rotation, Hintergründe, Rundenbeginn; #39) und `bilder-s4-zug` (Wände, Kopfzeile, Panzerinfo) mit getrennten Dateien. Punkte 6–12 und Stände Nr. 2–8 nach Runde 4 (Stände vor der Speichern-Spur). |
| R3-D4 | Palettenrotation mit Einstellung `PV` (29.11.2026) | **A:** Remake rotiert bei `PV` und `PT`; Handler, Schritt und Richtung aus der Disassembly (`[ORIGINAL]`), Frequenz bei `PT` 18,2 Hz (INT 1Ch), bei `PV` Rücklauffrequenz der Hardware `[APPROX]`; `PV` ohne Bildbeleg, da die Palette laut Beobachtung des Nutzers unter DOSBox 0.74-3 mit `PV` stillsteht (IRQ2 beim Retrace offenbar nicht ausgelöst). |

## Runde 4 (30.11.2026)

| Nr. | Frage | Entscheidung |
|---|---|---|
| R4-D1 | Umfang der Runde | **A:** Computer (alle Arten) sowie Speichern und Laden; Ton in Runde 5. |
| R4-D2 | Reihenfolge, solange DOSBox-Sitzung 5 fehlt | **A:** Welle 1 Computer sofort nach Go (Abnahme bitgleich gegen die Probe); `tws-abgleich`, dann Speichern/Laden nach Ablage der Sitzung 5; Bildvergleich der Sitzung-4-Punkte 6–12 als Folgespur. |
| R4-D3 | Zuschnitt der Computer | **A:** zuerst Spur `computer-grund` (Gemeinsames, Einkauf, eine Art), danach zwei parallele Spuren für die übrigen Arten. |
| R4-D4 | Art in `computer-grund` (30.11.2026) | **D:** Mr. Stupid, dazu die Hilfsobjekt-Mechanik (Init mit `Random(4)`, 12h Byte kopieren) synthetisch mit Mr. Stupid als Hilfsobjekt. |
| R4-D5 | Einkauf der Computer bei viel Geld (30.11.2026) | **C:** Wirkt „+“ nicht mehr (9 Bündel), drückt der Computer Done und kauft das Gewählte; `[APPROX]`, im Original hängt der Einkauf (`docs/analyse/computer.md` §7). |
| R4-D6 | Zuschnitt der übrigen sechs Computerarten (30.11.2026) | **A:** `computer-wurf` (Lobber, Windless Wit, Twanger) und `computer-sicht` (Rifleman, Wind Master, zuletzt Lob & Shoot nach Merge von `computer-wurf`). |
| R4-D7 | Twanger/Wind Master in `runde.md` vertauscht (30.11.2026) | **A:** Tausch der Spuren – Wind Master (`0129:1B60`, Wurfgleichung mit Wind) zu `computer-wurf`, Twanger (`0129:2200`, Sichtlinien, Hilfsobjekt Rifleman) zu `computer-sicht` (`computer.md` §9.4/§10.5). |
| R5-D1 | Umfang der Runde 5 (11.12.2026) | **A:** Ton und Restlücken (`s5_60`, Maus-Zielwahl, Todesexplosionen, Blitz), danach Gesamtabschluss der originalgetreuen Fassung. |
| R5-D2 | Beleg für den Ton (11.12.2026) | **B:** Probe bitgleich (Folge aus Frequenz und Dauer je Ereignis), Klang im Desktop als Rechteckwelle (`[APPROX]`), dazu Gegenprobe gegen eine Tonaufnahme aus DOSBox (Sitzung 7). |
| R5-D3 | Restlücken (11.12.2026) | **A:** DOSBox-Sitzung 7 (automatisch) mit bekanntem Ausgangsstand und vollständig aufgenommener Vorgeschichte, danach eine Spur für den Bildvergleich. |
| R5-D4 | Geld für die Blöcke B–E der Sitzung 7 (11.12.2026) | **A:** Ausgangsstand per Spielstand: Vorlauf bis zum nötigen Geld, Einkauf, sichern, laden. Laden stellt Punkte, Geld, Bestände und Optionen her, **nicht** `RandSeed`, Gelände und Wind (`formate/spielstand.md`, `analyse/speichern.md` SP3/SP4); der Startwert der ersten Runde nach dem Laden folgt aus den Sternen (Hintergrund Stars). Ohne Schummeltaste. |
| R6-D1 | Umfang der Runde 6 (14.12.2026) | **A:** Statistik Spieler/Team mit Dialog „Add“, Tastenübersicht und die Meldungen beim Programmende/Abbruch nachbauen, danach Abschlussprüfung der originalgetreuen Fassung. |
| R6-D2 | Plattformfunktionen in der Abdeckungskarte (14.12.2026) | **B:** grau mit Beleg je Funktion (Disassembly-Nachweis, Liste `GREY`), wie Borland/Crt. |
| R6-D3 | Reste aus Sitzung 7 (14.12.2026) | **A:** kurze DOSBox-Sitzung 8 (automatisch) mit den Bildern für R6-D1 und den Resten #312/#318 Nr. 2, danach Abgleich. |
| R6-B1 | Startabfrage mit Parameter `DEBUG` (14.12.2026, `tastenhilfe`) | **C:** nicht nachbauen; in der Abdeckung grau mit Beleg „nur mit `DEBUG`, Entwicklerfunktion“ (`marker-abschluss`). |
| R6-D4 | Form der Abschlussprüfung (15.12.2026) | **C:** DOSBox-Sitzung 9 als Abnahmespiel (ein ganzes Spiel im Original, Bildvergleich in Spur `abgleich-s9`), danach – bei Abdeckung ohne ungeplantes Rot – Gesamtreview (ChatGPT) und unabhängiges Claude-Review parallel, gemeinsamer Fixlauf, Nachprüfung. |
| R6-D5 | Feldabweichung Block E der Sitzung 7 (#318 Nr. 1, 15.12.2026) | **A:** eigener Lauf `feld-s7e`. **Hinfällig (15.12.2026):** #318 Nr. 1 war schon durch #321 (13.12.2026) erledigt – die Abweichung kam von einer falschen Waffenannahme (Lead Ball statt Incinerator), kein Befund gegen Core; die Vorlage der Leitstelle beruhte auf dem überholten Issue-Text. `feld-s7e` entfällt (PR #363 geschlossen). |
| R6-D6 | Befehlszeilenparameter des Originals (`NEW`, `SKIP`, `PT`/`PV`, CFG-Schalter, `SHOWMEM` u. a.; Abschlussprüfung Claude P2-1, 16.12.2026) | **C:** nicht nachbauen; in der Abdeckung grau mit Beleg „Befehlszeile, bewusst nicht übernommen (R6-D6)“ (Abdeckungsprobe der Leitstelle). |
| R7-D1 | Ausrichtung Runde 7 (16.12.2026) | **C:** Veröffentlichung der originalgetreuen Fassung als **v0.9** (Testversion; v1.0 erst nach dem Test des Nutzers; Spur, Opus) und parallel Katalog der Erweiterungen zur Priorisierung (Leitstelle). |
| R7-D2 | Lizenz des Codes (16.12.2026) | **C (zunächst):** keine Lizenz, alle Rechte vorbehalten; spätere Änderung vorbehalten. |
| R7-D3 | Originaldateien für Spieler (16.12.2026) | **A:** Spieler beschafft sie selbst; das Remake prüft beim Start die Prüfsummen und erklärt, was fehlt. Keine Originale im Release. |
| R7-D4 | Plattformen der Veröffentlichung (16.12.2026) | **C:** nur Windows (win-x64). |
| R7-D5 | Umfang der Startprüfung (16.12.2026) | **C:** nur die vier gelesenen Dateien (`BOMB.EXE`, `BOMB.OVR`, `BOMB1.RAW`, `BOMB2.RAW`) gegen SHA-256 des Release 3.2; übrige Paketdateien nicht geprüft. |
| R7-D6 | Priorisierung der Erweiterungen (16.12.2026, `erweiterungen/katalog.md`) | **D:** erst nach dem Test von v0.9 durch den Nutzer entscheiden. |
| R7-D7 | Lizenzhinweise vor dem Release (OpenAL Soft LGPL-2.0+, MS-PL nur verlinkt; 16.12.2026) | **C:** v0.9 nicht öffentlich veröffentlichen; Test über das Artefakt des Probe-Laufs. Vor jeder öffentlichen Veröffentlichung Lizenzhinweise vervollständigen. |
| R7-D8 | Merge von #424 trotz offenem Befund (22.12.2026) | **A (Nutzer 22.12.2026):** #424 trotz des offenen Vorbestands-Befunds #426 gemergt, #426 direkt danach behoben, Sitzung 15 erst nach diesem Fix. |
| R7-D9 | Erdrutsch, Erdkugeln und Pause im Todesbild 1 (#428) | **A (Nutzer 22.12.2026):** Erdrutsch, Erdkugeln und die leere Pause im Todesbild 1 als Bewegung nachbilden (#428). |
| R7-D10 | CRI-Sirene (#418) | **A (Nutzer 23.12.2026):** CRI-Sirene im Original aufnehmen (Sitzung 16), danach nachbauen (#418). |
| R7-D11 | Reihenfolge der Erweiterungen (`erweiterungen/katalog.md`) | **A (Nutzer 23.12.2026):** Runde 8 beginnt mit den kleinen Helfern E1 (Fenster und Vollbild), E12 (Aufzeichnung und Wiedergabe) und E15 (Fehlerprotokoll); danach Bedienung (E3, E4), dann eine große Erweiterung nach Wahl des Nutzers. |
| R7-D12 | Zieltempo (#444) | **C (Nutzer 23.12.2026):** Zieltempo erst unter Windows messen (Sitzung 17). |
| R7-D13 | Zieltempo nach der Messung (#444) | **B (Nutzer 23.12.2026):** Zieltempo mit und ohne Ton ans Original angleichen (#444). |
| R7-D14 | Hörprobe der CRI-Sirene (#418) | **Nutzer 24.12.2026:** Die Hörprobe entfällt, an der Sirene wird nicht weiter gearbeitet, weil sie sehr kurz ist. Der nach den Aufnahmen gebaute Ton bleibt unverändert im Spiel. Der übrige Test von v0.9 ist bestanden. |
| R8-D1 | Wann die Aufzeichnung (E12) läuft | **A (Nutzer 23.12.2026):** immer; nur die letzten 10 Programmläufe bleiben erhalten. Ausnahme von „Erweiterungen sind standardmäßig aus“, weil die Aufzeichnung am Spiel nichts ändert und nur lokal liegt. |
| R8-D2 | Windless Wit teilt beim Planen durch 0: Laufzeitfehler 200, das Spiel endet (#467; im Original ebenso, `analyse/computer.md` §9.3) | Optionen: A so lassen; B Versuch verwerfen; C Meldung und Hauptmenü; D erst in DOSBox prüfen. **Eigene Vorgabe (Nutzer 24.12.2026):** „Im code so umsetzen, dass nicht durch 0 geteilt werden kann, sondern die 0 in dem Fall durch einen sehr kleinen Wert wie 0,001 ersetzt wird.“ Gilt für alle Computerarten, `[APPROX]` (`Computer/Divisor.cs`, `analyse/computer.md` §9.10). |
| R8-D3 | Panzer ohne Waffe am Zugbeginn: `TurnSession.Begin` sucht endlos, das Spiel hängt (#472) | **C (Nutzer 25.12.2026):** Er bekommt eine Baby Missile (`[APPROX]`). Verworfen: A so lassen; B Zug aussetzen; D erst in DOSBox nachstellen. Umsetzung in Runde 9. |
| R8-D4 | Ablageort von `window.json`, Aufzeichnungen (`.bombrec`) und Fehlerprotokollen (`report-….txt`) | **Eigene Vorgabe (Nutzer 25.12.2026):** „Ich möchte die Daten jedoch nicht in %LOCALAPPDATA% abgelegt haben, sondern in einem Unterordner im Spielordner.“ Festlegung der Leitstelle: Ordner `userdata` neben `BombRedone.exe`, entsteht beim ersten Schreiben; kein Ausweichen nach `%LOCALAPPDATA%` und keine Übernahme von dort; ist der Spielordner nicht beschreibbar, läuft das Spiel ohne diese Dateien weiter. Spielstände (`.TWS`) bleiben in `gamedata`. |
| R9-D1 | Panzer am Zugbeginn nur noch mit Laserrest bis 100: Hänger bzw. Zug ohne Ende (#472) | **A (Nutzer 27.12.2026):** auch dann eine Baby Missile, der Laserrest bleibt (`[APPROX]`). Verworfen: B Laserrest abfeuern; C so lassen; D erst in DOSBox nachstellen. |
| R9-D2 | Zugang zu den Einstellungen (E3) | **B (Nutzer 27.12.2026):** Eintrag im Hauptmenü. Bewusste Änderung eines Originalbilds; während einer Partie nicht erreichbar. Verworfen: A Fenster mit F9; C nur Datei; D Fenster vor dem Start. |
| R9-D3 | Inhalt der Einstellungen | **B (Nutzer 27.12.2026):** Lautstärke, Tasten, Vollbild, 4:3 und der Schalter „Spieloptionen merken“ (anfangs aus). `BOMB.CFG` bleibt unverändert. Verworfen: A ohne Spieloptionen; C alle Werte der `BOMB.CFG`; D `BOMB.CFG` schreiben. |
| R9-D4 | Belegung der Tasten im Zug | **B (Nutzer 27.12.2026):** Die neue Taste ersetzt die Originaltaste. Zurücksetzen ist vorhanden. **Ergänzung (Nutzer 27.12.2026):** Die Tastenübersicht (F1) zeigt geänderte Tasten und die Belegung des Gamepads so, wie sie gelten. Verworfen: A zusätzliche Taste; C feste Sätze; D keine Belegung. |
| R9-D5 | Für wen das Gamepad gilt (E4) | **C (Nutzer 27.12.2026):** neue Steuerart „Gamepad“. Bekannte Folge: Spielstände mit Gamepad-Spieler passen nicht zum Original. Festlegung der Leitstelle: „GAMEPAD“ erscheint in der Spielerauswahl nur, wenn das Gamepad eingeschaltet ist; ohne angeschlossenes Gamepad steuert die Tastatur den Spieler. Verworfen: A wie zweite Tastatur; B feste Zuordnung je Gerät. |
| R9-D6 | Umfang und Voreinstellung des Gamepads | **B, C und D (Nutzer 27.12.2026):** Zug und Menüs, anfangs **aus**; Belegung frei wählbar; Namen mit dem Gamepad eingeben. Verworfen: A anfangs an. |
| R9-D7 | Computer findet keine brauchbare Waffe: Zug ohne Ende (Rifleman, Twanger mit Laserrest) bzw. Abbruch (Lobber, Lob & Shoot), jeweils nur mit Waffen 2 bis 4 (#484) | **A (Nutzer 27.12.2026):** Der Computer nimmt eine brauchbare Waffe, die er noch hat (`[APPROX]`). Verworfen: B Baby Missile wie bei #472; C so lassen. Umsetzung in `p3-runde-9`. |
| R9-D8 | Taste G in der Spielerauswahl bei eingeschaltetem Gamepad (#489) | **B (Nutzer 28.12.2026):** G startet wie im Original immer das Spiel; „GAMEPAD“ wählt man per Mausklick oder mit LB/RB. Verworfen: A G wählt „GAMEPAD“; C eine andere Taste dafür. |
| R9-D9 | Panzerdaten (Ziffern im Zug) mit dem Gamepad (#489) | **A (Nutzer 28.12.2026):** gibt es nicht, alle 14 Knöpfe sind belegt. Verworfen: B auf einen Stick-Klick legen; C statt der Lenkung V auf B. |
| R9-D10 | Kurze Tastendrücke überlappen sich während einer Verzögerung im Zug: Der erste zählt doppelt, der zweite geht verloren (#493) | **A (Nutzer 28.12.2026):** beheben, jeder Druck zählt genau einmal. Verworfen: B als bekannte Abweichung zu A167 vermerken; C kurze Drücke wie im Original übersehen (nähme #444 und #453 teilweise zurück). |
| R9-D11 | Mit gewählter MIRV während eines Wartens mehrmals gefeuert: Die übrigen Drücke bestätigen den MIRV-Dialog, ohne dass der Spieler wählt (#496) | **A (Nutzer 28.12.2026):** Beim Öffnen des Dialogs verfallen noch offene Drücke. Der Schuss zählt, Muster und Zündung wählt der Spieler selbst. Verworfen: B so lassen; C Feuern während des Wartens gar nicht zählen. |
| R9-D12 | Vollbild schaltet die Bildschirmauflösung um; Bild nach einem Start im Vollbild abgeschnitten (#500) | **A (Nutzer 29.12.2026):** Das Vollbild ist ein randloses Fenster in der Auflösung des Desktops, die Bildschirmauflösung wird nie umgeschaltet. Verworfen: B Umschalten behalten, nur den Fehler beheben; C beides wählbar. |
| R9-D13 | Mit eingeschalteter Lenkung während der Verzögerung nach dem Schuss noch einmal gefeuert: Der Druck bestätigt die Zielwahl, ohne dass der Spieler wählt (#498) | **A (Nutzer 29.12.2026):** Auch vor der Zielwahl verfallen Drücke, die vor dem Öffnen kamen, wie beim MIRV-Dialog (R9-D11 = A). Der Schuss zählt, das Ziel wählt der Spieler selbst, Drücke nach dem Öffnen zählen normal. Verworfen: B so lassen; C beide Dialoge nehmen kurz nach dem Öffnen keine Eingaben an. |
| P-0912 | Merge der automatischen DOSBox-Aufnahme (09.12.2026) | Der Aufnahme-Agent merged seinen Daten-PR im Referenz-Repo selbst, ohne unabhängiges Review, unter den Bedingungen in `vorlagen/dosbox-aufnahme.md` „Automatische Aufnahme“ Nr. 5 (statt der Merge-Prüfung `zusammenarbeit.md` §6); Ausnahme zu `AGENTS.md` §2 Nr. 4 und §6. |
| R4-B1 | Boss-Taste F10 im Desktop (11.12.2026, Spur `speichern`) | **A:** F10 = Boss-Bildschirm wie im Original; die 4:3-Umschaltung liegt auf F12 (`analyse/speichern.md` „Offene Entscheidungen“). |
| R4-B2 | Schrift des Boss-Bildschirms (11.12.2026) | **A:** 8×16-Schrift `int10_font_16` aus DOSBox 0.74-3 im Referenz-Repo (`schriften/dosbox-0.74-3-vga-8x16.bin`, kaaasi/bomb-referenz#19), Boss pixelgleich zu `s5_13`. |
| R4-B3 | Kopfzeilenpixel `s5_80` (11.12.2026, Spur `bilder-s5`) | **B:** Die Kopfzeile wird in den Bildschirmpuffer des Core gezeichnet; Schreibzugriffe außerhalb des Felds (MIRV-Kreuz `O4:2D0D–2E3A`) wirken wie im Original auf den gemeinsamen Bildschirmspeicher. Gewählt, weil im Aufbau näher am Original als A (Meldung einzelner Zugriffe) und C (`[APPROX]`); `analyse/bildvergleich-s5.md` §5. |
| R4-B4 | Lesefehler beim Laden eines Spielstands (11.12.2026, #278) | **B mit Meldung:** Kann eine `*.TWS` nicht gelesen werden (Lesefehler, zu kurz), erscheint dieselbe Meldung wie beim falschen Dateikopf, „Save File is not valid!“ auf der Konsole; anders als dort endet das Programm nicht, sondern es geht zurück ins Hauptmenü. Das Original meldet nichts und läuft weiter (Probe SP15, `vanish`); daher `[APPROX]` (`SaveReadException`). |

Arbeitsweise (Nutzer 11.11.2026): `main` nur über Branch und PR; Deutsch in Doku und Commits, Quelltext und Kommentare englisch;
knappe Antworten; je Aufgabe ein Claude-Modell; ChatGPT nur für Reviews; Spuren erst nach Go; Entscheidungen gesammelt.

Mehrere Wege der Umsetzung (Nutzer 12.11.2026): zuerst der möglichst originalgetreue; lässt sich das nicht entscheiden, fragt
die Leitstelle den Nutzer (`AGENTS.md` §2.10).
