#!/usr/bin/env bash
# Self-test of the protection of original material: ignore rules and the check of tracked files.
# Works on a temporary repository with synthetic files only; needs git and python3, no original data.
set -uo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
TMP="$(mktemp -d)"
fehler=0

git init -q "$TMP/repo"
cp "$ROOT/.gitignore" "$TMP/repo/"
mkdir -p "$TMP/repo/.github/scripts"
cp "$ROOT/.github/scripts/originalschutz_pruefen.py" "$TMP/repo/.github/scripts/"

ignoriert() {  # $1 = path, $2 = expected (ja|nein)
  if git -C "$TMP/repo" check-ignore -q --no-index "$1"; then ist=ja; else ist=nein; fi
  if [ "$ist" = "$2" ]; then echo "ok: $1 ignoriert: $ist"
  else echo "FEHLER: $1 ignoriert: $ist, erwartet $2"; fehler=1; fi
}

# Original names (any case, any folder) and the protected folders
for f in gamedata/x BOMB.EXE sub/bomb.exe BOMBCFG.EXE BOMB.OVR bomb1.raw BOMB2.RAW BOMBCFG.HLP BOMB.ICO BOMBCFG.ICO \
         BOMB.ICP BOMBCFG.ICP BOMB.CFG BOMB.DOC BOMB.TXT REVISION.HST bomb32.zip spiel/GAME1.TWS 2026-12-24_110000.bombrec sub/x.BOMBREC \
         aufnahmen/sitzung_01_start.png aufnahmen/zweck.CFG capture/a.png bilder/runde-1/a.png videos/v1/00001.png ton/runde-1/s7_01.wav \
         analyse/bomb.lst export/BOMB1.png referenz/original/x original/x \
         userdata/window.json userdata/report-2026-12-24_190512.txt spiel/userdata/window.json; do
  ignoriert "$f" ja
done
# Own files must stay addable
for f in assets/BombRedone.ico eigene/BombWerkzeug.exe docs/analyse/re-grundlagen.md src/BombRedone.Formats/RawImage.cs \
         docs/bilder.md BombRedone.slnx src/BombRedone.Desktop/UserData.cs; do
  ignoriert "$f" nein
done

pruefung() {  # $1 = description, $2 = expected (bestanden|abgelehnt)
  git -C "$TMP/repo" add -A -f . >/dev/null 2>&1
  if python3 "$TMP/repo/.github/scripts/originalschutz_pruefen.py" "$TMP/repo" > "$TMP/out.txt" 2>&1
  then ist=bestanden; else ist=abgelehnt; fi
  if [ "$ist" = "$2" ]; then echo "ok: $1 → $ist"
  else echo "FEHLER: $1 → $ist, erwartet $2"; cat "$TMP/out.txt"; fehler=1; fi
}

mkdir -p "$TMP/repo/src" "$TMP/repo/docs"
echo "class A {}" > "$TMP/repo/src/A.cs"
pruefung "nur eigener Quelltext" bestanden
printf 'synthetic' > "$TMP/repo/docs/zweck.CFG"
pruefung "umbenannte Konfiguration außerhalb der Schutzordner (erzwungen hinzugefügt)" abgelehnt
rm "$TMP/repo/docs/zweck.CFG"; git -C "$TMP/repo" rm -q --cached docs/zweck.CFG
printf 'synthetic' > "$TMP/repo/docs/sitzung_01_start.png"
pruefung "Bildschirmfoto außerhalb der Schutzordner" abgelehnt
mkdir -p "$TMP/repo/.github"; echo "docs/sitzung_01_start.png" > "$TMP/repo/.github/originalschutz-erlaubt.txt"
pruefung "dieselbe Datei mit Eintrag in der Erlaubnisliste" bestanden
printf 'synthetic' > "$TMP/repo/docs/s7_01_flug.wav"
pruefung "Tonaufnahme außerhalb der Schutzordner" abgelehnt
rm "$TMP/repo/docs/s7_01_flug.wav"; git -C "$TMP/repo" rm -q --cached docs/s7_01_flug.wav
printf 'synthetic' > "$TMP/repo/docs/partie.bombrec"
pruefung "Aufzeichnung einer Partie (kann Spielstände enthalten)" abgelehnt
rm "$TMP/repo/docs/partie.bombrec"; git -C "$TMP/repo" rm -q --cached docs/partie.bombrec

# Release check (.github/scripts/release_pruefen.py): folder and ZIP, synthetic files only.
release() {  # $1 = description, $2 = expected (bestanden|abgelehnt), rest = arguments
  local text="$1" soll="$2"; shift 2
  if python3 "$ROOT/.github/scripts/release_pruefen.py" "$@" > "$TMP/out.txt" 2>&1
  then ist=bestanden; else ist=abgelehnt; fi
  if [ "$ist" = "$soll" ]; then echo "ok: Release-Prüfung $text → $ist"
  else echo "FEHLER: Release-Prüfung $text → $ist, erwartet $soll"; cat "$TMP/out.txt"; fehler=1; fi
}
mkdir -p "$TMP/rel/out/gamedata"
printf 'own program' > "$TMP/rel/out/BombRedone.exe"
printf 'own library' > "$TMP/rel/out/BombRedone.Formats.dll"
printf 'hint' > "$TMP/rel/out/gamedata/LIESMICH.txt"
verboten="$(printf 'synthetic original' | sha256sum | cut -d' ' -f1)"
release "eigene Dateien (Ordner)" bestanden "$TMP/rel/out" --verboten "$verboten=SYNTHETISCH"
(cd "$TMP/rel/out" && python3 -c "import shutil; shutil.make_archive('$TMP/rel/spiel', 'zip', '.')")
release "eigene Dateien (ZIP)" bestanden "$TMP/rel/spiel.zip" --verboten "$verboten=SYNTHETISCH"
printf 'synthetic original' > "$TMP/rel/out/gamedata/umbenannt.bin"
release "Datei mit verbotener Prüfsumme (Ordner)" abgelehnt "$TMP/rel/out" --verboten "$verboten=SYNTHETISCH"
(cd "$TMP/rel/out" && python3 -c "import shutil; shutil.make_archive('$TMP/rel/spiel2', 'zip', '.')")
release "Datei mit verbotener Prüfsumme (ZIP)" abgelehnt "$TMP/rel/spiel2.zip" --verboten "$verboten=SYNTHETISCH"
mkdir -p "$TMP/rel/lauf/userdata"
printf 'own program' > "$TMP/rel/lauf/BombRedone.exe"
release "leerer Ordner userdata" bestanden "$TMP/rel/lauf"
printf '{}' > "$TMP/rel/lauf/userdata/window.json"
release "gefüllter Ordner userdata (Ordner)" abgelehnt "$TMP/rel/lauf"
(cd "$TMP/rel/lauf" && python3 -c "import shutil; shutil.make_archive('$TMP/rel/spiel3', 'zip', '.')")
release "gefüllter Ordner userdata (ZIP)" abgelehnt "$TMP/rel/spiel3.zip"
mkdir -p "$TMP/rel/leer"
release "leerer Ordner" abgelehnt "$TMP/rel/leer"
release "ohne Ziel" abgelehnt
if python3 -c "
import sys; sys.path.insert(0, '$ROOT/.github/scripts')
import release_pruefen as r
f = r.forbidden()
assert len(f) == 16, len(f)
assert '75c79a7e7fa423dda67ec6d6d76cec86b63f85677726368750c75b0920ddf319' in f
assert 'c7dd5990fa5401649cf69e9bbb4c8a51f86865939b9318281a27de7f314eda3a' in f
"; then echo "ok: Release-Prüfung kennt 14 Originale und die beiden DOSBox-Schriften"
else echo "FEHLER: verbotene Prüfsummen der Release-Prüfung unvollständig"; fehler=1; fi

# 8x16 font: a synthetic file whose checksum is declared in a stand-in BossFont.cs must be found (the real font is never in the repo).
mkdir -p "$TMP/rel/boss"
printf 'synthetic 8x16 font' > "$TMP/rel/boss/font.bin"
printf 'public const string ReferenceSha256 = "%s";\n' "$(sha256sum "$TMP/rel/boss/font.bin" | cut -d' ' -f1)" > "$TMP/rel/BossFont.cs"
if python3 -c "
import sys, pathlib; sys.path.insert(0, '$ROOT/.github/scripts')
import release_pruefen as r
r.BOSS_FONT_SOURCE = pathlib.Path('$TMP/rel/BossFont.cs')
errors, count = r.check(pathlib.Path('$TMP/rel/boss'))
assert count == 1 and len(errors) == 1 and '8x16' in errors[0], errors
"; then echo "ok: Release-Prüfung erkennt die 8x16-Schrift (Stellvertreter)"
else echo "FEHLER: Release-Prüfung erkennt die 8x16-Schrift nicht"; fehler=1; fi

rm -rf "$TMP"
exit $fehler
