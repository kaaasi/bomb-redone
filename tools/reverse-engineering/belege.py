#!/usr/bin/env python3
"""Evidence for the functions of BOMB.EXE / BOMB.OVR that the coverage map shows grey one by one (spur marker-abschluss,
round 6, decisions R6-D2 = B and R6-B1 = C).

Usage:
    python3 -I tools/reverse-engineering/belege.py befunde [--gamedata gamedata]
    python3 -I tools/reverse-engineering/belege.py liste

"befunde" checks the findings P1-P9 of docs/analyse/re-grundlagen.md section 10 against the original files and prints one
line per check (OK/FAIL, finding, claim, place) and the total; exit code 1 if a check fails. "liste" prints the grey
functions with their finding (the list GREY_FUNC of abdeckung_grafik.py must match it; the script checks that as well).

Only addresses, digests and instruction encodings built from known numbers (far calls, moves of a known address) are kept
here, never bytes or texts of the originals (AGENTS.md 2.1, decision R1-D2). The digests identify the code described in
words in re-grundlagen.md section 10; what each function does is checked by the encodings, not by the digest alone.
"""

from __future__ import annotations

import argparse
import hashlib
import os
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bombre  # noqa: E402

DATA_SEG = 0x14D5

# Grey functions: address -> (finding, start, end) with start/end as (segment or "On", offset); end is exclusive.
FUNCS = {
    "0129:00B7": ("P1", (0x0129, 0x00B7), (0x0129, 0x00C6)),
    "0129:2F4D": ("P2", (0x0129, 0x2F4D), (0x0129, 0x2FA1)),
    "0129:2FA1": ("P3", (0x0129, 0x2FA1), (0x0129, 0x3080)),
    "0431:0241": ("P4", (0x0431, 0x0241), (0x0431, 0x02A7)),
    "0C48:0000": ("P5", (0x0C48, 0x0000), (0x0C48, 0x0008)),
    "0C48:0097": ("P5", (0x0C48, 0x0097), (0x0C48, 0x0179)),
    "0C48:0179": ("P5", (0x0C48, 0x0179), (0x0C48, 0x0200)),
    "0C48:0200": ("P5", (0x0C48, 0x0200), (0x0C48, 0x0227)),
    "0C48:02FA": ("P5", (0x0C48, 0x02FA), (0x0C48, 0x0310)),
    "0C79:0000": ("P6", (0x0C79, 0x0000), (0x0C79, 0x001E)),
    "0C79:0346": ("P6", (0x0C79, 0x0346), (0x0C79, 0x03A7)),
    "0CC8:0000": ("P7", (0x0CC8, 0x0000), (0x0CC8, 0x0006)),
    "0CC8:0C6E": ("P8", (0x0CC8, 0x0C6E), (0x0CC8, 0x0C95)),
    "0CC8:0CC2": ("P8", (0x0CC8, 0x0CC2), (0x0CC8, 0x0CEB)),
    "0CC8:0CEB": ("P8", (0x0CC8, 0x0CEB), (0x0CC8, 0x0D08)),
    "0CC8:0D32": ("P8", (0x0CC8, 0x0D32), (0x0CC8, 0x0D59)),
    "0CC8:0D59": ("P8", (0x0CC8, 0x0D59), (0x0CC8, 0x0D71)),
    "0CC8:0D71": ("P8", (0x0CC8, 0x0D71), (0x0CC8, 0x0D98)),
    "0CC8:0D98": ("P8", (0x0CC8, 0x0D98), (0x0CC8, 0x0DB0)),
    "0CC8:0DB0": ("P8", (0x0CC8, 0x0DB0), (0x0CC8, 0x0DCF)),
    "0CC8:0DCF": ("P8", (0x0CC8, 0x0DCF), (0x0CC8, 0x0F17)),
    "0CC8:0F17": ("P8", (0x0CC8, 0x0F17), (0x0CC8, 0x0F50)),
    "O2:05D8": ("P9", ("O2", 0x05D8), ("O2", 0x06BD)),
}

# SHA-256 of the function bytes [start, end) (digest only, see the module doc).
DIGESTS = {
    "0129:00B7": "59951003adc1b90cfcfc3c240a9936e881c38147f99987e2d6444b7a884708af",
    "0129:2F4D": "29a287b4fb7bd4ed9ff13fafeb6a6f8c99a1eca68e3b9fb5555d163ca354ba35",
    "0129:2FA1": "1a1462e81a8cd2d4a1d2d891e69bbc789f6f67f5af64b446d9fdae5e85082404",
    "0431:0241": "77790ca7305deee8215b019a31b0fefb86f00820408d0364e35c68eff0ceb884",
    "0C48:0000": "e82ae94f6dc590cee71c0f89bf5c5d6d76cda69490ab52ef68362456ef1866b8",
    "0C48:0097": "c9d10029093d753a0b34bfd23fc43531d0b066eebdb32447e4926bfbb0ca093f",
    "0C48:0179": "bfd791677fc2f99f8c768b68ef16f470bf396a39c60b9159353b673a368d0d4a",
    "0C48:0200": "5f432dc774bab55633775d3940c6e333c8dac736b68ac63f8066e9f25da170d8",
    "0C48:02FA": "19ef64e686c662ae3924ceb9103cc385b9651f772cdfd313a84d300d5c6620b2",
    "0C79:0000": "fba26c0f71f58469652d47240f02f78b4fa9d5833aa6f7ffd7076ae7bef42b04",
    "0C79:0346": "c9d462895904439ce8fb73cee8c4731bbb7b3c2357e7898e7ed9c4b9b0b0b7a1",
    "0CC8:0000": "537d754909fcdaab96b19340d00940bd29b1e508671d26a85fac1202bd5b32fd",
    "0CC8:0C6E": "e6bd9312b6883886cd9344826ecea59f3d3c8b28dd93f0430aaf520cb61a9633",
    "0CC8:0CC2": "5c79677098a86c422ea70cd2d7036ca9d9eb066b8805f815f6a789d6ab15fdc5",
    "0CC8:0CEB": "60d35f8d6742bd3bd92f041a459042affc1a4bac99c2abed06e21cfbfa6a846b",
    "0CC8:0D32": "fb0066d6e780eabca87719a7028f5b7288afaa7524f441b6be3e24de2b061bdd",
    "0CC8:0D59": "cd7e3c13eb1182f63d20c60e61c781f5be1b124fc1325b834dcd2f990a27c0d2",
    "0CC8:0D71": "8705502120b702d3d0671841b882027a2ada045a499f7eff4b809c611e4be491",
    "0CC8:0D98": "cd7e3c13eb1182f63d20c60e61c781f5be1b124fc1325b834dcd2f990a27c0d2",
    "0CC8:0DB0": "c4e5d50f85e92d3879350c6033e46b0ce4ff56a9b69d74a5ce835c0844199cff",
    "0CC8:0DCF": "42e11696c367fd8cc68e544fa72be2fd1ca939c43363200a32e813fa905abcfe",
    "0CC8:0F17": "0c3b0326720b72dc18057e8ba580b83ea3d1a1e7517a5a13b7f5bb4715ee3fe6",
    "O2:05D8": "58d1bbb9d1141edc88841728f0539a3fe227f05aaa4a1250d526d469c1af080a",
}


def far_call(seg, ofs):
    return bombre.far_call(seg, ofs)


def le(v):
    return struct.pack("<H", v)


class Files:
    def __init__(self, gamedata):
        self.g = bombre.Game(gamedata)
        self.blocks = [(name, data) for name, data, _, _ in self.g.code_blocks()]

    def code(self, where):
        kind, ofs = where
        if isinstance(kind, str):
            return self.g.overlays[int(kind[1:]) - 1]["code"], ofs
        return self.g.seg_bytes(kind), ofs

    def func(self, addr):
        _, start, end = FUNCS[addr]
        data, a = self.code(start)
        _, b = self.code(end)
        return data[a:b]

    def find_all(self, pattern):
        """(block name, offset) of every occurrence of `pattern` in all code blocks (overlapping)."""
        out = []
        for name, data in self.blocks:
            i = data.find(pattern)
            while i >= 0:
                out.append((name, i))
                i = data.find(pattern, i + 1)
        return out

    def ds_word(self, ofs):
        return self.g.word(self.g.img, DATA_SEG * 16 + ofs)


def checks(f: Files):
    """Yield (finding, claim, condition, place)."""
    g = f.g
    vmts = [0x0002, 0x000E, 0x001A, 0x0026, 0x0032, 0x003E, 0x004A]

    # P1: destructor of the computer objects
    yield ("P1", "VMT +8 aller sieben Computerarten zeigt auf 0129:00B7",
           all(f.ds_word(v + 8) == 0x00B7 and f.ds_word(v + 10) == 0x0129 for v in vmts), "DS:0002–0054")
    yield ("P1", "kein direkter Aufruf von 0129:00B7 (nur über die VMT)", not f.find_all(far_call(0x0129, 0x00B7)),
           "BOMB.EXE, BOMB.OVR")
    body = f.func("0129:00B7")
    yield ("P1", "Rumpf: nur der Destruktor-Ausgang der Laufzeit (12CE:0539), 15 Byte, retf 6",
           len(body) == 15 and far_call(0x12CE, 0x0539) in body and body.endswith(b"\xca\x06\x00"), "0129:00B7")

    # P2: freeing the computer objects at the program end
    calls = f.find_all(far_call(0x0129, 0x2F4D))
    yield ("P2", "0129:2F4D: genau ein Aufruf, im Hauptprogramm vor CloseGraph (0E26:0EB5)",
           len(calls) == 1 and calls[0][0] == "seg_0000"
           and g.seg_bytes(0)[calls[0][1] + 5:calls[0][1] + 10] == far_call(0x0E26, 0x0EB5), "0000:0518")
    body = f.func("0129:2F4D")
    yield ("P2", "für 1..10: Done über VMT +8 (call far [di+8]) mit Freigabe, Zeiger DS:3BE8 + 4n := nil",
           b"\xff\x5d\x08" in body and b"\x89\x85" + le(0x3BE8) in body and b"\x89\x85" + le(0x3BEA) in body
           and b"\x83\x3e" + le(0x4740) + b"\x0a" in body, "0129:2F4D")

    # P3: largest object size for the memory summary
    calls = f.find_all(far_call(0x0129, 0x2FA1))
    main = g.seg_bytes(0)
    yield ("P3", "0129:2FA1: genau ein Aufruf, in der Init des Hauptprogramms direkt vor 0059:0B82",
           len(calls) == 1 and calls[0][0] == "seg_0000"
           and main[calls[0][1] + 5:calls[0][1] + 10] == far_call(0x0059, 0x0B82), "0000:0131")
    body = f.func("0129:2FA1")
    sizes = {struct.unpack("<H", body[i + 4:i + 6])[0] for i in range(len(body) - 5)
             if body[i:i + 4] == b"\xc7\x06" + le(0x3C14)}
    yield ("P3", "schreibt nur DS:3C14/3C16, das Maximum der Objektgrößen 14h, 2Ah, 40h",
           sizes == {0x14, 0x2A, 0x40} and body.count(b"\xc7\x06") == body.count(b"\xc7\x06" + le(0x3C14))
           + body.count(b"\xc7\x06" + le(0x3C16)), "0129:2FA1")
    readers = set()
    for p in (b"\xa1" + le(0x3C14), b"\x8b\x16" + le(0x3C16), b"\xff\x36" + le(0x3C14), b"\xff\x36" + le(0x3C16)):
        readers |= {n for n, _ in f.find_all(p)}
    yield ("P3", "DS:3C14 ohne Index liest nur die Speicherübersicht 0059", readers == {"seg_0059"}, "seg_0059")

    # P4: start query of DEBUG
    calls = f.find_all(far_call(0x0431, 0x0241))
    yield ("P4", "0431:0241: acht Aufrufe, alle im Hauptprogramm", len(calls) == 8 and {n for n, _ in calls} == {"seg_0000"},
           "0000:01B5–045B")
    body = f.func("0431:0241")
    yield ("P4", "schreibt eine Zeile (Writeln, 12CE:08EC) und wartet auf eine Taste (0DBD:016F)",
           far_call(0x12CE, 0x08EC) in body and far_call(0x0DBD, 0x016F) in body, "0431:0241")
    dbg = f.find_all(b"\xc6\x06" + le(0xE8C0) + b"\x01")
    yield ("P4", "DS:E8C0 := 1 nur in O2 (Befehlszeile)", len(dbg) == 1 and dbg[0][0].startswith("ovl_O2_"), "O2")

    # P5: keyboard handler INT 09h
    hk = g.seg_bytes(0x0C48)
    yield ("P5", "0C48:0000 sichert die Register und läuft in 0C48:0008 (Prolog) weiter",
           hk[0:8] == bytes([0x50, 0x53, 0x51, 0x52, 0x56, 0x57, 0x1E, 0x06]) and hk[8:11] == b"\x55\x89\xe5",
           "0C48:0000")
    yield ("P5", "0C48:008F sichert die Register und läuft in 0C48:0097 weiter",
           hk[0x8F:0x97] == hk[0:8] and hk[0x97:0x9A] == b"\x55\x89\xe5", "0C48:008F")
    body = f.func("0C48:0097")
    yield ("P5", "0C48:0097: löscht die Tabelle DS:452A (200h), ruft den alten INT 09h (DS:472C), endet mit iret",
           far_call(0x12CE, 0x1ED4) in body and b"\xbf" + le(0x452A) in body and b"\xff\x1e" + le(0x472C) in body
           and body.endswith(b"\xcf"), "0C48:0097")
    body = f.func("0C48:0179")
    yield ("P5", "0C48:0179 hängt 0C48:0000 oder 0C48:008F an INT 09h (GetIntVec/SetIntVec)",
           far_call(0x11E6, 0x00E7) in body and body.count(far_call(0x11E6, 0x00FF)) == 2
           and b"\xbf\x00\x00\xb8\x48\x0c" in body and b"\xbf\x8f\x00\xb8\x48\x0c" in body, "0C48:0179")
    calls = f.find_all(far_call(0x0C48, 0x0179))
    yield ("P5", "genau ein Aufruf im Hauptprogramm, Variante aus DS:E8B0",
           len(calls) == 1 and calls[0][0] == "seg_0000"
           and b"\xa0" + le(0xE8B0) in main[calls[0][1] - 8:calls[0][1]], "0000:0343")
    xk = f.find_all(b"\xc6\x06" + le(0xE8B0))
    yield ("P5", "DS:E8B0 schreibt nur O2 (Voreinstellung 1, Befehlszeile X+/X-)",
           len(xk) == 3 and all(n.startswith("ovl_O2_") for n, _ in xk), "O2")
    body = f.func("0C48:0200")
    calls = f.find_all(far_call(0x0C48, 0x0200))
    yield ("P5", "0C48:0200 setzt den alten Vektor zurück; Aufrufer Hauptprogramm und Abbruch 0431:0C38",
           far_call(0x11E6, 0x00FF) in body and b"\xff\x36" + le(0x472C) in body
           and sorted(n for n, _ in calls) == ["seg_0000", "seg_0431"], "0C48:0200")
    body = f.func("0C48:02FA")
    calls = f.find_all(far_call(0x0C48, 0x02FA))
    yield ("P5", "0C48:02FA (Start der Einheit): nicht eingehängt, Haken nil; nur Hauptprogramm",
           b"\xc6\x06" + le(0x472A) + b"\x00" in body and b"\xa3" + le(0x4734) in body
           and [n for n, _ in calls] == ["seg_0000"], "0C48:02FA")

    # P6: palette rotation, exit procedure and retrace interrupt
    cy = g.seg_bytes(0x0C79)
    yield ("P6", "0C79:04B9 trägt 0C79:0000 als ExitProc (DS:3AC6) ein und merkt den alten",
           b"\xb8\x00\x00\xba\x79\x0c\xa3" + le(0x3AC6) in cy[0x4B9:0x4E3] and b"\xa3" + le(0xE8E8) in cy[0x4B9:0x4E3],
           "0C79:04B9")
    body = f.func("0C79:0000")
    rel = struct.unpack("<h", body[0x0C:0x0E])[0] if len(body) > 0x0E else 0
    yield ("P6", "0C79:0000 ruft bei DS:E8DC den Ausbau 0C79:03A7 und setzt ExitProc zurück",
           body[0x0B:0x0C] == b"\xe8" and 0x0E + rel == 0x03A7 and b"\xa3" + le(0x3AC6) in body
           and not f.find_all(far_call(0x0C79, 0x0000)), "0C79:0000")
    calls = f.find_all(far_call(0x0C79, 0x0346))
    body = f.func("0C79:0346")
    yield ("P6", "0C79:0346: CRTC-Register 11h und PIC-Maske (Port 21h), einziger Aufruf im Boss-Bildschirm",
           b"\xc6\x06" + le(0xE8E6) + b"\x11" in body and b"\xe4\x21" in body and b"\xe6\x21" in body
           and len(calls) == 1 and calls[0][0] == "seg_0C02", "0C02:031A")

    # P7: mode 13h
    calls = f.find_all(far_call(0x0CC8, 0x0000))
    body = f.func("0CC8:0000")
    yield ("P7", "0CC8:0000: Modus 13h über INT 10h, einziger Aufruf im Hauptprogramm",
           body == b"\xb8\x13\x00\xcd\x10\xcb" and len(calls) == 1 and calls[0][0] == "seg_0000", "0000:0415")

    # P8: DAC output through pointers, selection, unit start
    sel = f.func("0CC8:0DCF")
    for ptr, routines in ((0xE8F2, (0x0C6E, 0x0C95, 0x0CC2, 0x0CEB, 0x0D08, 0x0D32)), (0xE8EE, (0x0CEB, 0x0D08, 0x0D32)),
                          (0xE8F6, (0x0D59, 0x0D71, 0x0D98, 0x0DB0))):
        ok = all(b"\xb8" + le(r) + b"\xba\xc8\x0c\xa3" + le(ptr) in sel for r in routines)
        yield ("P8", "0CC8:0DCF trägt in DS:%04X ein: %s" % (ptr, ", ".join("%04X" % r for r in routines)), ok,
               "0CC8:0DCF")
    dac = ("0CC8:0C6E", "0CC8:0CC2", "0CC8:0CEB", "0CC8:0D32", "0CC8:0D59", "0CC8:0D71", "0CC8:0D98", "0CC8:0DB0")
    yield ("P8", "die acht Routinen haben keinen direkten Aufruf",
           not any(f.find_all(far_call(0x0CC8, int(a[5:], 16))) for a in dac), "BOMB.EXE, BOMB.OVR")
    ports = [a for a in dac if b"\xba\xc8\x03" in f.func(a)]
    bios = [a for a in dac if b"\xcd\x10" in f.func(a)]
    yield ("P8", "jede schreibt den DAC: Port 3C8h (0CC2, 0D32, 0D71, 0DB0) oder INT 10h (0C6E, 0CEB, 0D59, 0D98)",
           sorted(ports) == ["0CC8:0CC2", "0CC8:0D32", "0CC8:0D71", "0CC8:0DB0"]
           and sorted(bios) == ["0CC8:0C6E", "0CC8:0CEB", "0CC8:0D59", "0CC8:0D98"], "0CC8:0C6E–0DCF")
    wait = [a for a in dac if b"\xba\xda\x03\xec" in f.func(a)]
    yield ("P8", "auf den Rücklauf (3DAh Bit 3) warten nur 0C6E, 0CC2, 0D71",
           sorted(wait) == ["0CC8:0C6E", "0CC8:0CC2", "0CC8:0D71"], "0CC8:0C6E–0DCF")
    o2 = f.find_all(b"\xff\x36" + le(0x477C) + b"\xa0" + le(0xE8BD) + b"\x50\xa0" + le(0xE8B7) + b"\x50"
                    + far_call(0x0CC8, 0x0DCF))
    yield ("P8", "0CC8:0DCF(DS:477C, DS:E8BD, DS:E8B7) aus O2 nach der Konfiguration",
           len(o2) == 1 and o2[0][0].startswith("ovl_O2_"), "O2:737A")
    body = f.func("0CC8:0F17")
    calls = f.find_all(far_call(0x0CC8, 0x0F17))
    yield ("P8", "0CC8:0F17 (Start der Einheit): 0DCF(56h, 0, 0), Fenster 0..319 × 0..199, VideoSeg A000h, Bild löschen",
           b"\xb8\x56\x00" in body and b"\xc7\x06" + le(0xE8FE) + le(0x013F) in body
           and b"\xc7\x06" + le(0xE900) + le(0x00C7) in body and b"\xc7\x06" + le(0xE904) + le(0xA000) in body
           and [n for n, _ in calls] == ["seg_0000"], "0CC8:0F17")

    # P9: processor test
    o2stub = g.overlays[1]["stub"]
    calls = f.find_all(far_call(o2stub, 0x20))
    body = f.func("O2:05D8")
    yield ("P9", "O2[0] = O2:05D8, einziger Aufruf im Hauptprogramm",
           g.overlays[1]["entries"][0] == 0x05D8 and len(calls) == 1 and calls[0][0] == "seg_0000", "0000:013B")
    yield ("P9", "O2:05D8: Prozessortyp aus 0DBD:04EE nach DS:477C, je Wert eine Textzeile (56h, BAh, 11Eh, 182h, …)",
           far_call(0x0DBD, 0x04EE) in body and b"\xa3" + le(0x477C) in body
           and all(b"\x3d" + le(v) in body for v in (0x56, 0xBA, 0x11E, 0x182)), "O2:05D8")
    readers = f.find_all(b"\xa1" + le(0x477C)) + f.find_all(b"\xff\x36" + le(0x477C))
    yield ("P9", "DS:477C lesen nur O2 (Test, Auswahl der DAC-Ausgabe, Ausgabe der Einstellungen)",
           {n for n, _ in readers} == {"ovl_O2_0B02"} and len(readers) == 3, "O2")

    # digests
    for addr, digest in DIGESTS.items():
        yield (FUNCS[addr][0], "Prüfsumme %s" % addr, hashlib.sha256(f.func(addr)).hexdigest() == digest, addr)


def grey_list_matches() -> bool:
    import abdeckung_grafik as ag
    return set(ag.GREY_FUNC) == set(FUNCS) and all(ag.GREY_FUNC[a][1].endswith(FUNCS[a][0]) for a in FUNCS)


def main() -> int:
    root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("cmd", choices=["befunde", "liste"])
    ap.add_argument("--gamedata", default=os.path.join(root, "gamedata"))
    args = ap.parse_args()
    if args.cmd == "liste":
        for addr, (fid, _, _) in FUNCS.items():
            print(f"{addr}\t{fid}")
        return 0
    f = Files(args.gamedata)
    results = list(checks(f))
    results.append(("–", "Liste GREY_FUNC in abdeckung_grafik.py passt zu FUNCS", grey_list_matches(),
                    "abdeckung_grafik.py"))
    for fid, claim, cond, where in results:
        print(f"{'OK  ' if cond else 'FAIL'} {fid:3} {claim}  [{where}]")
    n = sum(1 for r in results if r[2])
    print(f"Belege: {n} von {len(results)} bestätigt")
    return 0 if n == len(results) else 1


if __name__ == "__main__":
    sys.exit(main())
