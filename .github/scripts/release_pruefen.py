#!/usr/bin/env python3
"""Checks a release before it is published: no file may be an original file of Tank Wars 3.2 or the DOSBox font, and none may
lie in a folder userdata (settings, recordings and error reports of somebody's own runs, R8-D4).

Usage: release_pruefen.py <folder or .zip> [--verboten <sha256>=<name> ...]

Every file of the folder (recursively) or of the ZIP archive is hashed with SHA-256 and compared with
ORIGINAL_SHA256 of originalschutz_pruefen.py (package of release 3.2) and with the SHA-256 of the DOSBox reference
font 8x8 (BitmapFontSource.ReferenceSha256 in src/BombRedone.Formats/BitmapFontSource.cs) and of the 8x16 font
(BossFont.ReferenceSha256 in src/BombRedone.UI/Screens/BossFont.cs). --verboten adds further
forbidden checksums (used by the self-test and the counter-check of the release workflow with synthetic files).
Exit code 0: no match; 1: at least one match; 2: wrong call.
"""
import hashlib
import pathlib
import re
import sys
import zipfile

ROOT = pathlib.Path(__file__).resolve().parents[2]
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parent))
from originalschutz_pruefen import ORIGINAL_SHA256  # noqa: E402

FONT_SOURCE = ROOT / "src" / "BombRedone.Formats" / "BitmapFontSource.cs"
USER_DATA = "userdata"  # UserData.FolderName in src/BombRedone.Desktop/UserData.cs
BOSS_FONT_SOURCE = ROOT / "src" / "BombRedone.UI" / "Screens" / "BossFont.cs"


def font_sha256(source=FONT_SOURCE):
    """SHA-256 of the DOSBox font, read from the C# constant so there is one source."""
    match = re.search(r'ReferenceSha256\s*=\s*"([0-9a-f]{64})"', source.read_text(encoding="utf-8"))
    if not match:
        raise SystemExit(f"ReferenceSha256 nicht gefunden in {source}")
    return match.group(1)


def forbidden(extra=()):
    result = dict(ORIGINAL_SHA256)
    result[font_sha256()] = "DOSBox-Schrift dosbox-0.74-3-vga-8x8.bin"
    result[font_sha256(BOSS_FONT_SOURCE)] = "DOSBox-Schrift dosbox-0.74-3-vga-8x16.bin"
    for item in extra:
        digest, _, name = item.partition("=")
        if not re.fullmatch(r"[0-9a-f]{64}", digest):
            raise ValueError(f"keine SHA-256: {digest}")
        result[digest] = name or "verboten"
    return result


def entries(target):
    """(name, bytes) of every file in a folder or a ZIP archive."""
    if target.is_dir():
        for path in sorted(p for p in target.rglob("*") if p.is_file()):
            yield path.relative_to(target).as_posix(), path.read_bytes()
    elif zipfile.is_zipfile(target):
        with zipfile.ZipFile(target) as archive:
            for info in archive.infolist():
                if not info.is_dir():
                    yield info.filename, archive.read(info)
    else:
        raise ValueError(f"weder Ordner noch ZIP: {target}")


def check(target, extra=()):
    hashes = forbidden(extra)
    errors, count = [], 0
    for name, data in entries(target):
        count += 1
        digest = hashlib.sha256(data).hexdigest()
        if digest in hashes:
            errors.append(f"{name}: Inhalt ist {hashes[digest]}")
        if USER_DATA in pathlib.PurePosixPath(name.lower()).parts[:-1]:
            errors.append(f"{name}: eigene Datei eines Programmlaufs (Ordner {USER_DATA})")
    return errors, count


def main(argv):
    args, extra = [], []
    it = iter(argv)
    for arg in it:
        if arg == "--verboten":
            extra.append(next(it, ""))
        else:
            args.append(arg)
    if len(args) != 1:
        print(__doc__)
        return 2
    target = pathlib.Path(args[0])
    try:
        errors, count = check(target, extra)
    except ValueError as e:
        print(f"::error title=Release-Prüfung::{e}")
        return 2
    for e in errors:
        print(f"::error title=Release-Prüfung::{e}")
    print(f"{count} Dateien geprüft gegen {len(forbidden(extra))} verbotene Prüfsummen: "
          + ("keine Originaldatei, keine DOSBox-Schrift, kein gefüllter Ordner userdata." if not errors else f"{len(errors)} Treffer."))
    if count == 0:
        print("::error title=Release-Prüfung::keine Dateien gefunden")
        return 1
    return 1 if errors else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
