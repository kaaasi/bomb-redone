# Erstreview `ablage-spielordner` (R8-D4)

- **PR:** [#474](https://github.com/kaaasi/bomb-redone/pull/474) · **Base:** `1119566d7b7f679253726629803401a91b38b7d4` ·
  **Head:** `0f7a1cac0df2b1aef1a0daee972f0a2e2edce06d` (`git rev-parse HEAD` gleich, `git status --porcelain` leer)
- **Reviewer:** Claude Code (Opus 5.6), eigene Sitzung ohne Implementierungskontext, 25.12.2026

## 1. Merge-Empfehlung

**Ja** für genau diesen Head. R8-D4 ist samt den Festlegungen der Leitstelle umgesetzt: `window.json`, `.bombrec` und `report-….txt`
liegen nur in `userdata` neben dem Programm, ohne Ausweichen und ohne Übernahme alter Dateien. Alle Gegenbeispiele sind mit dem
veröffentlichten Einzeldatei-Programm unter Linux bestanden. Offen sind nur zwei P3.

**Grenze:** Unter Windows ist nichts gelaufen, auch nicht unter Wine (Abschnitt 3). Die im PR genannte Probe durch den Nutzer bleibt
nötig (Ort von `userdata`, Meldungsfenster, Start unter `C:\Program Files`).

## 2. Befunde

**P0, P1, P2:** keine.

**P3-1: Kein Test für den Ordner von Aufzeichnung und Fenstereinstellungen im Programm.**
[`DesktopGame.cs`](https://github.com/kaaasi/bomb-redone/blob/0f7a1cac0df2b1aef1a0daee972f0a2e2edce06d/src/BombRedone.Desktop/DesktopGame.cs#L90-L94)
übergibt `UserData.Folder` an zwei Stellen. Zwei Mutationen bleiben unbemerkt: `RecordingFolder = Path.GetTempPath()` und
`new WindowMemory(Path.GetTempPath(), …)`. Nach beiden meldet
`dotnet test tests/BombRedone.Desktop.Tests -c Release --filter "FullyQualifiedName~UserData|FullyQualifiedName~ErrorReport|FullyQualifiedName~WindowSettings"`
150 bestanden, 0 fehlgeschlagen. Nur der Weg des Fehlerprotokolls ist mit dem echten Programm abgesichert. Der Code ist richtig
(Proben in Abschnitt 3). Die Lücke ist von derselben Art wie P3-2 in #466 und passt dorthin.

**P3-2: `docs/archiv/runde-8.md` widerspricht sich.** Der Absatz „**Offen:** Probe unter Windows durch den Nutzer …“ blieb stehen;
der ergänzte Satz direkt darunter sagt, der Nutzer habe diese Probe am 25.12.2026 bestanden. Beleg:
`grep -n "Probe unter Windows" docs/archiv/runde-8.md` nennt beide (Zeilen 15 und 17). „Offen“ streichen oder auf den neuen Ablageort beschränken.

**Erwartet offen, bestätigt:** #466 (P3) und #472 (R8-D3 = C, Umsetzung in Runde 9) sind offen und von diesem PR nicht berührt.

## 3. Ausgeführte Prüfungen

### `tools/pruefen.sh` (alle drei Läufe, SDK 10.0.402, `bilder` und `ton` geladen)

| Lauf | bestanden | fehlgeschlagen | übersprungen |
|---|---:|---:|---:|
| Mit Originaldaten (`BOMB_REQUIRE_GAMEDATA=1`) | 3894 | 0 | 1 |
| Ohne Originaldaten (`BOMB_SKIP_GAMEDATA=1`) | 3276 | 0 | 299 |
| Pflichtlauf ohne Daten (scheitert wie gewollt) | 3276 | 618 | 1 |

- Übersprungen als root: `In_a_protected_folder_the_run_goes_on_without_the_files`. Als Benutzer ohne root-Rechte ausgeführt
  (`setpriv`, `--filter FullyQualifiedName~UserData`): 3 von 3 bestanden, keiner übersprungen.
- `tools/originalschutz-selbsttest.sh`: bestanden. CI auf dem Head: grün.

### Proben mit dem veröffentlichten Programm

`dotnet publish` für `linux-x64` als Einzeldatei mit `IncludeNativeLibrariesForSelfExtract`, vom Laufzeitsystem abhängig
(`SelfContained=false`; die Eigenschaften standen nur in der Projektdatei einer temporären Kopie). Start als Benutzer `janprobe` unter
Xvfb aus einem anderen Arbeitsordner, Spielordner `…/Users/Jürgen Müller/Meine Spiele äöü`, Fenster mit `WM_DELETE_WINDOW` geschlossen.

| Ablauf | Ergebnis |
|---|---|
| Start mit `--report`, Beenden | Rückgabe 0; alle drei Dateien in `userdata` neben der Programmdatei. Im Entpackordner nur `libSDL2`, `libopenal`; Arbeitsordner, `~/.local`, `~/.config` leer |
| `strace` desselben Ablaufs | Das Spiel legt nur in `userdata` Dateien an und löscht nur dort (sonst nur Mesa-Cache und .NET-Diagnose); kein Zugriff auf `~/.local/share` |
| Absturz (`SDL_VIDEODRIVER=nosuch`) | Rückgabe 134; Protokoll am neuen Ort, Meldung nennt `userdata/report-….txt` und „neben BombRedone.exe“; Suche nach Benutzer-, Rechner- und Ordnernamen im Protokoll: 0 Treffer |
| Spielordner ohne Schreibrecht: normal, `--report`, Absturz | Rückgabe 0, 0, 134; Ordner danach gleich (Prüfsummen); Meldung „Kein Fehlerprotokoll: Es konnte nicht im Ordner userdata neben BombRedone.exe gespeichert werden.“, ohne Weg |
| `userdata` ist eine Datei bzw. nur lesbar | Spiel läuft, Rückgabe 0, nichts geändert, dieselbe Meldung |
| `--replay userdata/…` aus dem Spielordner | Rückgabe 0, Ordner danach gleich (Prüfsummen); mit `--report` kommt genau ein Protokoll dazu |
| Zwei Programme zugleich, je 12 alte Dateien und 4 fremde | Beide Rückgabe 0, eigene Namen (`…_2` beim Protokoll), danach 10 je Art; `notiz.txt`, `report-mein.txt`, `2026-01-01_000000 gut.bombrec`, `report-….txt.bak` unberührt |

### Besonders zu prüfen

1. **Codesuche** (`LocalApplicationData`, `LOCALAPPDATA`, `ApplicationData`, `GetFolderPath`, `SpecialFolder`, `XDG_`, `GetTempPath` in
   `src`, `tools`, `.github`): kein Zugriff auf den alten Ort. Übrig ist zweimal `UserProfile`: Suche der Referenzschrift und Name
   zum Bereinigen des Protokolls.
2. **Ordner der EXE:** für die Einzeldatei unter Linux belegt (Tabelle). Das Release selbst ist keine Einzeldatei: `release.yml`
   veröffentlicht einen Ordner mit `BombRedone.exe`.
3. **Protokoll und Meldung:** Zusätzliche Probe von `PrivateText` mit sieben Wegen (Laufwerk, Netzwerk, Umlaute, Leerzeichen, Apostroph,
   Klammern, `&`) in vier deutschen und englischen Fehlertexten, ohne bekannte Namen: kein Ordnername bleibt stehen.
4. **Aufräumen, Wiedergabe, zwei Programme:** Tabelle; `NumberedFiles.cs` ist unverändert.
5. **Originalschutz:** `userdata/` ist in jeder Tiefe gesperrt, `src/BombRedone.Desktop/UserData.cs` nicht. `release_pruefen.py` lehnt
   auch `x/UserData/report.txt` ab. Der Release-Probelauf prüfte 208 Dateien ohne Treffer (Protokoll des Laufs 51779774520).
6. **Spielablauf:** `Core`, `UI`, `Audio` und `Formats` haben in Base und Head denselben Git-Baum. In `Desktop` ändern sich nur Ordner
   und Meldungstexte, kein Takt, kein Zufall, keine Eingabe.
7. **Doku:** `docs/spielen.md` nennt `%LOCALAPPDATA%` nur noch als alten Ort, die Angaben stimmen mit den Proben überein. R8-D4 gibt den
   Wortlaut des Nutzers und die Festlegungen richtig wieder, R8-D3 = C mit Umsetzung in Runde 9 ebenso.

### Mutationen (temporäre Kopie)

| Mutation | Ergebnis |
|---|---|
| `UserData.Folder` aus dem Arbeitsordner | rot (2) |
| `UserData.Folder` aus `LocalApplicationData` | rot (3) |
| `ReportFiles.Shown` liefert den ganzen Weg | rot (2) |
| Fehlertext beim Speichern unbereinigt | rot (2) |
| `WindowMemory.Save` legt den Ordner nicht an | rot (34) |
| `.gitignore` ohne `userdata/` | Selbsttest rot (3) |
| `release_pruefen.py` ohne Prüfung auf `userdata` | Selbsttest rot (2) |
| `DesktopGame`: anderer Ordner für Aufzeichnung bzw. Fenster | **grün** (P3-1) |

### Nicht geprüft

- **Windows:** `dotnet publish -r win-x64` scheitert mit `NU1101` (`Microsoft.NETCore.App.Runtime.win-x64` fehlt im Offline-Spiegel). Wine
  ist nicht installiert; der Versuch, eine Quelle dafür zu finden, wurde von der Freigabeprüfung der Sitzung abgelehnt und nicht umgangen.
- Das ZIP des Release-Probelaufs wurde nicht selbst geöffnet, nur das Protokoll des Laufs gelesen.

**Akzeptierte `[APPROX]`:** keine neuen. **Annahme:** `AppContext.BaseDirectory` ist unter Windows wie unter Linux der Ordner der
Programmdatei; `gamedata` wird dort schon auf demselben Weg gefunden.
