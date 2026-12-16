# Analysen

Reverse Engineering von `BOMB.EXE`/`BOMB.OVR` ab Runde 1 (Spur `re-grundlagen`). Hier stehen eigene Beschreibungen mit
Dateioffsets. Ob und wo Disassembly-Listings abgelegt werden, entscheidet der Nutzer (R1-D2 in `docs/arbeitspakete.md`); bis
dahin kommen keine Listings und keine Auszüge aus den Originaldateien in dieses Repository.

- [statistik.md](statistik.md) – Statistik eines Spielers und eines Teams, Dialog „# TO ADD:“ der Wertung, `Str(Real:w:d)`;
  Probe `tools/reverse-engineering/statistik.py` (Spur `statistik`, Runde 6).
- [tastenhilfe.md](tastenhilfe.md) – Tastenübersicht „Control List“ (F1, nur in der Runde), Jederzeit-Haken, Abfrage Beenden mit
  „Game Aborted......“ und Startabfrage `DEBUG`, Probe `tools/reverse-engineering/tastenhilfe.py` (Spur `tastenhilfe`, Runde 6).
- [ton.md](ton.md) – Tonfolgen: alle 108 Aufrufe von `Crt.Sound` mit Bedingung (Effect, Flying) und Ereignis, Probe
  `tools/reverse-engineering/ton.py` (Spur `ton`, Runde 5); Gegenprobe mit den Aufnahmen der Sitzung 7 (§10, Spur `abgleich-s7`).
- [bildvergleich-s7.md](bildvergleich-s7.md) – Bild- und Videovergleich der Sitzung 7, Blöcke B–E, aus den geladenen Spielständen
  (Spur `abgleich-s7`, Runde 5); Restlücken #318.
- [bildvergleich-s8.md](bildvergleich-s8.md) – Bild-, Video- und Tonvergleich der Sitzung 8 (Statistik, Add, Teams, Ton D1/D2,
  Vorlauf, Tastenübersicht, Strg+Q; vier Befunde im Code behoben, einer in der Doku) und Game Options/Spielerauswahl der Sitzung 7 (#318 Nr. 2)
- [bildvergleich-s9.md](bildvergleich-s9.md) – Abnahmespiel der Sitzung 9 (drei Spiele mit Computern, Maus und Tastatur) im Remake
  nachgespielt und Bild für Bild verglichen; Befund Programmende nach der Schlusswertung behoben (Spur `abgleich-s9`, Runde 6)
- [bildvergleich-s10.md](bildvergleich-s10.md) – Jederzeit-Tasten (Strg+P, Strg+R, F3/F4, Strg+S mit Tonspur) und Programmende
  der Sitzung 10 nachgespielt und verglichen, ohne Abweichung; kein Titelbild am Ende (Spur `abgleich-s10`, Runde 6)
- [abdeckung-grafik/](abdeckung-grafik/README.md) – Abdeckungsüberblick `BOMB.EXE`/`BOMB.OVR` (belegt, angenähert, offen) und
  [restliste-v1.md](restliste-v1.md) mit allen `[APPROX]`-Markern (Spur `abdeckung`, Runde 5).
