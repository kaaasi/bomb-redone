#!/usr/bin/env python3
"""Probe for the computer players of spur computer-wurf (runde 4, welle 2): Lobber (U129:06F6), Windless Wit
(U129:1660) and Wind Master (U129:1B60); the Twanger cases (U129:2200) stay as the finding of computer.md section 9.4
(the kind belongs to spur computer-sicht since R4-D7). Runs the original target methods in the emulated PC of feld_machine.py through
the helpers of computer.py and records what they compute and draw.

Docs: docs/analyse/computer.md section 9. No bytes of the originals in this script (AGENTS.md section 2.1): code
regions are checked by SHA-256 only; outputs go to analyse/computer-wurf/ (protected, git-ignored). Only computer.py,
feld.py, feld_machine.py, feld_cpu.py and tod.py are imported, nothing there is changed.

Usage:
  computer_wurf.py [--gamedata DIR] befunde [--print]   check the code regions the probe relies on
  computer_wurf.py [...] plan [--only I ...]            the target method of one kind once per case (planning)
  computer_wurf.py [...] zug [--only I ...]             one computer turn O7:040C in a feld.py case
  computer_wurf.py [...] runde [--only I ...] [--jobs N] whole rounds with these kinds (checkpoints as computer.py)
  computer_wurf.py [...] folge [--only I ...] [--jobs N] two games of O3:7847 with these kinds
  computer_wurf.py [...] all [--jobs N]                 everything above
  computer_wurf.py [...] csharp                         C# test data (ComputerWurfProbeData.cs) from plan.tsv
  computer_wurf.py [...] csharp-runden                  C# test data (ComputerWurfRoundProbeData.cs) from zug.tsv,
                                                        runde.json and folge.json (computer.py csharp-runden)

plan: the feld.py case A with N players runs to O4:479A (graphics state of the game); there the intelligences are
created with O2:0078 (name index k), records 1..N get fixed values (x 40 + 60 (i − 1), y 150, team i, stocks 0, 30 and 5
of weapons 0, 1, 11), then records,
shot log, object fields, wall DS:47EC, wind DS:E8A2 and RandSeed are set. The screen A000:0000 and the save buffer
DS:E5BC are filled with fixed patterns (pattern_screen, pattern_buffer) so that every pixel the method draws or
restores is visible in the hashes. Every call of a drawing routine from U129 (Graph SetColor/Circle/Line, UCC8:017D,
UCC8:0687, UCC8:0BB6, UCC8:0BFF, System Move) is logged with its arguments and the SHA-256 of the screen at its
entry; the end state follows as a last entry.
"""
import argparse
import hashlib
import json
import os
import struct
import sys
from concurrent.futures import ProcessPoolExecutor

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import computer as cp  # noqa: E402
import feld  # noqa: E402
import feld_machine as fm  # noqa: E402
from feld_cpu import CS, SP, SS  # noqa: E402

U129 = cp.U129
# Target methods (VMT +4) by name index k (computer.md section 2).
PLAN_METHOD = {0: 0x0578, 1: 0x06F6, 2: 0x0F0A, 3: 0x14D4, 4: 0x1660, 5: 0x2200, 6: 0x1B60}
KIND_NAME = {0: "Mr. Stupid", 1: "Lobber", 2: "Rifleman", 3: "Lob & Shoot", 4: "Windless Wit", 5: "Twanger",
             6: "Wind Master"}
WIND = 0xE8A2
SAVE_BUFFER = 0xE5BC          # far pointer to the 64000-byte save buffer
VIEWPORT = 0xE8FA             # UCC8 copy of the BGI viewport: x1, y1, x2, y2 (words), clip (byte at E902; UCC8:0006)

# Drawing routines: (segment of the load image, offset) -> name. Logged only when called from U129.
DRAW = {(0x0E26, 0x1DC2): "SetColor", (0x0E26, 0x11EA): "Circle", (0x0E26, 0x1C86): "Line",
        (0x0CC8, 0x017D): "Ellipse017D", (0x0CC8, 0x0687): "Restore0687", (0x0CC8, 0x0BB6): "Pixel0BB6",
        (0x0CC8, 0x0BFF): "Get0BFF", (0x12CE, 0x0A81): "Move"}
# Number of word arguments (Pascal order, first argument first).
DRAW_ARGS = {"SetColor": 1, "Circle": 3, "Line": 4, "Ellipse017D": 5, "Restore0687": 6, "Pixel0BB6": 3,
             "Get0BFF": 2, "Move": 5}

REGIONS = {
    "0129 Lobber": ("seg", U129, 0x06A8, 0x0E9C),
    "0129 Windless Wit": ("seg", U129, 0x1612, 0x1B12),
    "0129 Twanger": ("seg", U129, 0x2192, 0x2F4D),
    "0129 Wind Master": ("seg", U129, 0x1B12, 0x2192),
    "0CC8 Ellipse 017D": ("seg", 0x0CC8, 0x017D, 0x0351),
    "0B25 Tan in Grad": ("seg", 0x0B25, 0x00BD, 0x00F4),
    "12CE LongInt-Division": ("seg", 0x12CE, 0x0AB8, 0x0B26),
}
REGION_HASHES = {
    "0129 Lobber":
        "8f113985c0568897fa3192525bcbb03dc6017f31abbe9366527d587670b58954",
    "0129 Windless Wit":
        "bec249a5b93d4dc14df9fc0a0da43274453a45290b9936b4195083e25e8952ab",
    "0129 Twanger":
        "8048784365e7f8a4d8e5669be0a72e4ef40dc844cb850c89e227611698a3b6f4",
    "0129 Wind Master":
        "53240c5d673cd26723968ff3b0beb6aa92757b909eab80b0d226046d58390054",
    "0CC8 Ellipse 017D":
        "38ca7300f25cd411ef382b5fe97cd6ce9715248466c49c18af17176e430489c1",
    "0B25 Tan in Grad":
        "263708620f15a53a7941c689e124ec7bc5603d13580abb97a80b7561c0aa0cad",
    "12CE LongInt-Division":
        "0c82a0b58e0af4db2df4931977203ee377d2704edbb4cf75019a60442263bfd2",
}


def sha(b):
    return hashlib.sha256(b).hexdigest()


def pattern_screen():
    return bytes(((x * 7 + y * 13) & 0xFF) for y in range(200) for x in range(320))


def pattern_buffer():
    return bytes(((x * 3 + y * 5 + 128) & 0xFF) for y in range(200) for x in range(320))


SCREEN0, BUFFER0 = pattern_screen(), pattern_buffer()


# ---------------------------------------------------------------------------------------------------------------
# plan

class DrawLog:
    """Traps the drawing routines; logs calls whose return address lies in U129."""

    def __init__(self, p, m):
        self.p, self.m = p, m
        self.calls = []
        for (seg, ofs), name in DRAW.items():
            m.traps[feld.lin(fm.LOAD_SEG + seg, ofs)] = self._trap(name)

    def _trap(self, name):
        def f(mm):
            c = mm.cpu
            sp = c.R[SP]
            ret_cs = c.rw(c.S[SS], (sp + 2) & 0xFFFF)
            if ret_cs != fm.LOAD_SEG + U129:
                return False
            n = DRAW_ARGS[name]
            words = [c.rw(c.S[SS], (sp + 4 + 2 * i) & 0xFFFF) for i in range(n)]
            args = [struct.unpack("<h", struct.pack("<H", w))[0] for w in reversed(words)]
            ret_ip = c.rw(c.S[SS], sp)
            self.calls.append({"name": name, "at": "%04X" % ret_ip, "args": args,
                               "screen": sha(bytes(mm.mem[0xA0000:0xA0000 + 64000]))[:16]})
            return False
        return f


def write_log(p, m, player, entries):
    """entries: [(index, angle, power, x, impact_x, impact_y)] of the shot log of record player."""
    for idx, a, pw, x, ix, iy in entries:
        base = cp.tod.SHOT_LOG + cp.tod.SHOT_LOG_SIZE * player + 10 * idx
        for k, v in enumerate((a, pw, x, ix, iy)):
            p.wds(m, base + 2 * k, v)


def buffer_addr(p, m):
    ofs, seg = struct.unpack_from("<HH", m.mem, feld.lin(p.ds(), SAVE_BUFFER))
    return feld.lin(seg, ofs)


def run_plan(p, case):
    """Runs the feld.py case A with N players up to O4:479A (graphics state of the game: viewport, aspect ratio, save
    buffer), then sets up the case there and calls the target method once (nested far call)."""
    out = {}
    feld_case = cp.case_from(cp.A)
    feld_case["players"] = case["n"]

    def after(m, counts, snaps):
        c = m.cpu
        player = case["player"]
        cp.make_computers(p, m, case["computers"], ())
        for i in range(1, case["n"] + 1):
            if i not in case["computers"]:
                p.wds(m, cp.CONTROL + 2 * i, 0)
            base = (("x", 40 + 60 * (i - 1)), ("y", 150), ("alive", 1), ("team", i), ("energy", 100), ("shots", 1),
                    ("weapon", 0), ("angle", 45), ("power", 300), ("dir", 1)) + cp.BASE_STOCK
            base += tuple(("stock%d" % w, 0) for w in range(1, 18) if w != 11)
            base += (("stock1", 30),)
            cp.write_record(p, m, i, base)
        for i, sets in case.get("recs", {}).items():
            cp.write_record(p, m, i, tuple(sets.items()))
        for i, entries in case.get("log", {}).items():
            write_log(p, m, i, entries)
        ptr = cp.pointer(p, m, player)
        if case.get("obj"):
            cp.write_obj(m, ptr, case["obj"])
        p.wds(m, cp.WALLS_ROUND, case.get("wall", 0))
        p.wds(m, WIND, case.get("wind", 0))
        m.mem[0xA0000:0xA0000 + 64000] = SCREEN0
        buf = buffer_addr(p, m)
        m.mem[buf:buf + 64000] = BUFFER0
        before = cp.read_obj(m, ptr)
        p.wds(m, cp.RANDSEED, case["seed"], 4)
        n = {"random_n": 0, "random_real": 0}

        def count(key):
            def f(mm):
                n[key] += 1
                return False
            return f

        m.traps[feld.lin(fm.LOAD_SEG + cp.RANDOM_N[0], cp.RANDOM_N[1])] = count("random_n")
        m.traps[feld.lin(fm.LOAD_SEG + cp.RANDOM_REAL[0], cp.RANDOM_REAL[1])] = count("random_real")
        log = DrawLog(p, m)
        planned = {}

        def at_command(mm):
            if not planned:
                planned.update(cp.read_obj(mm, ptr))
            return False

        m.traps[feld.lin(fm.LOAD_SEG + U129, cp.U129_COMMAND)] = at_command
        status = "ok"
        try:
            cmd = cp.nested(m, lambda: cp.call_method(p, m, PLAN_METHOD[case["computers"][player]], ptr))
        except fm.EmuError as e:
            status, cmd = "error %s" % e, -1
        screen = bytes(m.mem[0xA0000:0xA0000 + 64000])
        out.update({
            "status": status, "command": cmd, "object_before": before, "object": cp.read_obj(m, ptr),
            "planned": planned, "record": cp.read_record(p, m, player), "randseed": p.rds(m, cp.RANDSEED, 4),
            "random_n": n["random_n"], "random_real": n["random_real"],
            "draws": log.calls, "screen": sha(screen), "screen_restored": screen == SCREEN0,
            "buffer": sha(bytes(m.mem[buf:buf + 64000])),
            "buffer_is_screen0": bytes(m.mem[buf:buf + 64000]) == SCREEN0,
            "viewport": [p.rds(m, VIEWPORT + 2 * i, signed=True) for i in range(4)] + [p.rds(m, VIEWPORT + 8, 1)],
        })
        for k in list(m.traps):
            del m.traps[k]
        c.ip = 0xFFFF  # nothing else runs: the case ends here
        raise StopPlan()

    try:
        p.run_case(feld_case, after=after)
    except StopPlan:
        pass
    return out


class StopPlan(Exception):
    pass


def P(k, n, player, seed, recs=None, log=None, obj=None, wall=0, wind=0, computers=None, note=""):
    comps = dict(computers or {})
    comps[player] = k
    return {"k": k, "n": n, "player": player, "seed": seed, "recs": recs or {}, "log": log or {}, "obj": obj or {},
            "wall": wall, "wind": wind, "computers": comps, "note": note}


S1, S2, S3, S4 = 0x12345678, 0x9E3779B9, 0xDEADBEEF, 0x00000000
LOB, WIT, TWA, WMA = 1, 4, 5, 6


def lobber_log(*rows):
    """rows: (power, impact_x) for shots 1, 2, ...; angle 75, x 40, impact y 150."""
    return [(i, 75, pw, 40, ix, 150) for i, (pw, ix) in enumerate(rows, 1)]


PLANS = [
    # Lobber, shots 1 and 2: direction, Random:Real, target walk (C4)
    P(LOB, 4, 1, S1, note="Schuss 1, 4 Spieler"),
    P(LOB, 4, 1, S2, note="Schuss 1, anderer Startwert"),
    P(LOB, 4, 1, S3, note="Schuss 1"),
    P(LOB, 4, 1, S4, note="Schuss 1, Startwert 0"),
    P(LOB, 4, 3, S1, note="Schuss 1, mittlerer Spieler"),
    P(LOB, 4, 3, S2, note="Schuss 1, mittlerer Spieler"),
    P(LOB, 4, 4, S1, note="Schuss 1, letzter Spieler"),
    P(LOB, 2, 1, S1, note="zwei Spieler"),
    P(LOB, 2, 2, S2, note="zwei Spieler, Spieler 2"),
    P(LOB, 4, 2, S1, recs={2: {"shots": 2}}, note="Schuss 2"),
    P(LOB, 4, 2, S1, recs={2: {"shots": 2}}, obj={"dir": -1}, note="Schuss 2, Richtung -1"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 2}}, obj={"dir": -1}, note="Schuss 2, Richtung -1 vom ersten: zyklisch"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 2}}, obj={"dir": 5}, note="Schuss 2, Richtung 5 -> 1"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 2}, 2: {"alive": 0}}, note="Schuss 2, Nachbar tot"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 2}, 2: {"team": 1}}, note="Schuss 2, Nachbar im Team"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 2}, 2: {"alive": 0}, 3: {"team": 1}}, note="Schuss 2, 4 als Ziel"),
    P(LOB, 6, 4, S2, recs={4: {"shots": 2}}, obj={"dir": -1}, note="Schuss 2, sechs Spieler, links"),
    P(LOB, 4, 1, S1, obj={"plan": 1, "target": 3, "dir": 1, "angle": 75, "power": 150, "weapon": 1},
      note="Plan offen: nur Richtung und 01D0"),
    P(LOB, 4, 3, S1, obj={"plan": 1, "target": 1, "dir": 1, "angle": 75, "power": 150, "weapon": 1},
      recs={3: {"shots": 4}}, note="Plan offen, Ziel links bei Richtung +1: Schuss -> 1"),
    P(LOB, 4, 1, S1, recs={1: {"weapon": 1, "stock1": 5}}, note="Schuss 1 mit Bestand Waffe 1"),
    P(LOB, 4, 1, S1, recs={1: {"energy": 5}}, note="Schuss 1, Energie 5"),
    # Lobber, shot 3 and later: nearest to the last impact, interpolation, weapon by miss (C4)
    P(LOB, 4, 1, S1, recs={1: {"shots": 3}}, log={1: lobber_log((150, 100), (300, 200))}, note="Schuss 3"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3}}, log={1: lobber_log((150, 160), (300, 200))}, note="Schuss 3, nahe 160"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3}}, log={1: lobber_log((150, 100), (300, 230))}, note="Schuss 3, Spieler 4"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3}, 4: {"alive": 0}}, log={1: lobber_log((150, 100), (300, 230))},
      note="Schuss 3, naechster tot"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3}, 4: {"team": 1}}, log={1: lobber_log((150, 100), (300, 230))},
      note="Schuss 3, naechster im Team"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3}}, log={1: lobber_log((150, 100), (150, 120))}, note="gleiche Kraft"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3}}, log={1: lobber_log((150, 100), (300, 100))}, note="gleiches x"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3}}, log={1: lobber_log((300, 250), (150, 120))}, note="negative Steigung"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3}}, log={1: lobber_log((100, 150), (50, 151))},
      note="Kraft negativ -> -2 Kraft"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3, "energy": 3000}}, log={1: lobber_log((100, 10), (1000, 11))},
      note="grosser Wert: mod 32767"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3, "energy": 3000}}, log={1: lobber_log((1000, 10), (100, 11))},
      note="grosser negativer Wert: mod 32767, dann -2 Kraft"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3, "energy": 3000}}, log={1: lobber_log((100, 10), (30000, 11))},
      note="sehr grosser Wert: mod 32767"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 5}}, log={1: lobber_log((150, 60), (300, 90), (250, 120), (280, 140))},
      note="Schuss 5: letzte zwei"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 6}}, log={1: lobber_log((150, 60), (300, 90), (250, 120), (280, 140), (200, 70))},
      note="Schuss 6"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3, "stock2": 3, "stock3": 3, "stock4": 3}},
      log={1: lobber_log((150, 100), (300, 160))}, note="Fehlweite <= 5: Waffe 1"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3, "stock2": 3, "stock3": 3, "stock4": 3}},
      log={1: lobber_log((150, 100), (300, 150))}, note="Fehlweite 10: Waffe 2"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3, "stock2": 3, "stock3": 3, "stock4": 3}},
      log={1: lobber_log((150, 100), (300, 130))}, note="Fehlweite 30: Waffe 3"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3, "stock2": 3, "stock3": 3, "stock4": 3}},
      log={1: lobber_log((150, 60), (300, 70))}, note="Fehlweite gross: Waffe 4"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3, "stock2": 3}}, log={1: lobber_log((150, 60), (300, 70))},
      note="Waffe 4 ohne Bestand -> 2"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3, "stock1": 0}}, log={1: lobber_log((150, 60), (300, 70))},
      note="ohne 1..4 -> 11"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3, "stock1": 0, "stock11": 0}}, log={1: lobber_log((150, 60), (300, 70))},
      note="ohne 1..4 und 11 -> 0"),
    P(LOB, 4, 3, S1, recs={3: {"shots": 3}}, log={3: lobber_log((150, 60), (300, 50))},
      note="Schuss 3, Ziel links: Richtung -1"),
    P(LOB, 4, 3, S1, recs={3: {"shots": 3}}, obj={"dir": -1}, log={3: lobber_log((150, 200), (300, 230))},
      note="Schuss 3, Ziel rechts bei Richtung -1: Schuss -> 1"),
    P(LOB, 4, 1, S1, recs={1: {"shots": 3, "x": 5, "y": 10}, 2: {"x": 2, "y": 3}},
      log={1: lobber_log((150, 2), (300, 1))}, note="Zeichnen am Rand"),
    # Windless Wit (C7)
    P(WIT, 4, 1, S1, note="4 Spieler"),
    P(WIT, 4, 1, S2, note="anderer Startwert"),
    P(WIT, 4, 1, S3, note=""),
    P(WIT, 4, 1, S4, note="Startwert 0"),
    P(WIT, 4, 3, S1, note="Spieler 3"),
    P(WIT, 2, 2, S2, note="zwei Spieler"),
    P(WIT, 4, 1, S1, recs={2: {"alive": 0}, 3: {"team": 1}}, note="Ziel nur 4"),
    P(WIT, 4, 1, S1, recs={2: {"y": 60}, 3: {"y": 60}, 4: {"y": 60}}, note="Ziele hoch"),
    P(WIT, 4, 1, S1, recs={2: {"y": 190}, 3: {"y": 190}, 4: {"y": 190}}, note="Ziele tief"),
    P(WIT, 4, 1, S1, recs={1: {"energy": 10}}, note="Energie 10: viele Versuche"),
    P(WIT, 4, 1, S2, recs={1: {"energy": 1}}, note="Energie 1: 41 Versuche"),
    P(WIT, 4, 1, S1, recs={1: {"stock2": 2, "stock4": 1}}, note="Waffe 4"),
    P(WIT, 4, 1, S1, recs={1: {"stock1": 0}}, note="ohne 1..4 -> 11"),
    P(WIT, 4, 1, S1, recs={1: {"stock1": 0, "stock11": 0}}, note="ohne 1..4 und 11"),
    P(WIT, 4, 1, S1, obj={"plan": 1, "angle": 40, "power": 300, "dir": 1, "weapon": 0}, note="Plan offen"),
    P(WIT, 4, 1, S1, wind=50, wall=2, note="Wind und Wand ohne Wirkung"),
    P(WIT, 4, 4, S3, recs={1: {"x": 2, "y": 8}, 2: {"x": 2, "y": 8}, 3: {"x": 2, "y": 8}},
      note="Zielkreuz am Rand"),
    P(WIT, 6, 2, S2, note="sechs Spieler"),
    # Twanger (U129:2200; content see computer.md section 9.4)
    P(TWA, 4, 1, S1, note="ohne Wand"),
    P(TWA, 4, 1, S1, wall=1, note="Wand 1"),
    P(TWA, 4, 1, S2, wall=2, wind=30, note="Wand 2, Wind"),
    P(TWA, 4, 1, S3, wall=3, note="Wand 3"),
    # Wind Master (U129:1B60, text C8; computer.md section 9.7)
    P(WMA, 4, 1, S1, note="ohne Wind"),
    P(WMA, 4, 1, S2, note="anderer Startwert"),
    P(WMA, 4, 1, S3, note=""),
    P(WMA, 4, 1, S4, note="Startwert 0"),
    P(WMA, 4, 1, S1, wind=50, note="Wind 50"),
    P(WMA, 4, 1, S1, wind=-50, note="Wind -50"),
    P(WMA, 4, 3, S2, wind=200, note="Wind 200, Spieler 3"),
    P(WMA, 4, 4, S3, wind=-200, note="Wind -200, Spieler 4"),
    P(WMA, 2, 2, S2, wind=10, note="zwei Spieler"),
    P(WMA, 6, 3, S1, wind=-30, note="sechs Spieler"),
    P(WMA, 4, 1, S1, recs={2: {"y": 60}, 3: {"y": 60}, 4: {"y": 60}}, wind=20, note="Ziele hoch"),
    P(WMA, 4, 1, S2, recs={2: {"y": 190}, 3: {"y": 190}, 4: {"y": 190}}, note="Ziele tief"),
    P(WMA, 4, 1, S1, recs={1: {"energy": 10}}, wind=40, note="Energie 10: viele Versuche"),
    P(WMA, 4, 1, S2, recs={1: {"energy": 1}}, note="Energie 1: 41 Versuche"),
    P(WMA, 4, 1, S3, recs={1: {"stock2": 2, "stock4": 1}}, note="Waffe 4"),
    P(WMA, 4, 1, S1, recs={1: {"stock1": 0}}, note="ohne 1..4 -> 11"),
    P(WMA, 4, 1, S1, obj={"plan": 1, "angle": 40, "power": 300, "dir": 1, "weapon": 0}, note="Plan offen"),
    P(WMA, 4, 1, S1, wind=50, wall=2, note="Wand ohne Wirkung"),
    P(WMA, 4, 4, S3, recs={1: {"x": 2, "y": 8}, 2: {"x": 2, "y": 8}, 3: {"x": 2, "y": 8}},
      note="Zielkreuz am Rand"),
    P(WMA, 4, 1, S4, recs={2: {"x": 40, "y": 100}, 3: {"alive": 0}, 4: {"alive": 0}}, wind=-100,
      note="Ziel ueber dem Spieler"),
    P(WMA, 4, 2, S2, recs={1: {"x": 300}, 3: {"alive": 0}, 4: {"alive": 0}}, wind=500, note="Ziel rechts, starker Wind"),
    # Ways out of the tries (#232): power exactly 10 * energy fits, just above does not; negative power (Wind Master)
    P(WIT, 4, 1, 0xEA33EE14, recs={1: {"energy": 12}}, note="Kraft genau 10 * Energie (120): passt"),
    P(WIT, 4, 1, 0xF8A8184E, recs={1: {"energy": 10}}, note="Kraft 110 > 10 * Energie: verworfen"),
    P(WMA, 4, 1, 0xEA33EE14, recs={1: {"energy": 12}}, note="Kraft genau 10 * Energie (120): passt"),
    P(WMA, 4, 1, 0xF8A8184E, recs={1: {"energy": 10}}, note="Kraft 110 > 10 * Energie: verworfen"),
    P(WMA, 4, 1, S4, recs={1: {"y": 30}}, note="Schuetze hoch: negative Kraft verworfen"),
]
PLAN_HEADER = ("nr\tkind\tplayers\tplayer\tseed\twall\twind\trecs\tlog\tobj\tstatus\tcommand\tobject_before\tplanned\tobject\t"
               "record\trandseed\trandom_n\trandom_real\tscreen\tscreen_restored\tbuffer\tbuffer_is_screen0\tviewport\t"
               "draws\tnote")


def recs_text(recs):
    return " ".join("%d:%s=%d" % (i, k, v) for i, d in sorted(recs.items()) for k, v in d.items()) or "-"


def log_text(log):
    return " ".join("%d:%s" % (i, "|".join(",".join(str(v) for v in e) for e in es)) for i, es in sorted(log.items())) or "-"


def draws_text(draws):
    return " ".join("%s@%s(%s)#%s" % (d["name"], d["at"], ",".join(str(a) for a in d["args"]), d["screen"])
                    for d in draws) or "-"


def cmd_plan(p, args):
    rows = []
    for i in cp.selected(args, PLANS):
        c = PLANS[i]
        o = run_plan(p, c)
        rows.append("\t".join(str(v) for v in (
            i, KIND_NAME[c["k"]], c["n"], c["player"], "%08X" % c["seed"], c["wall"], c["wind"], recs_text(c["recs"]),
            log_text(c["log"]), " ".join("%s=%d" % kv for kv in c["obj"].items()) or "-", o["status"], o["command"],
            cp.obj_text(o["object_before"]), cp.obj_text(o["planned"]) if o["planned"] else "-",
            cp.obj_text(o["object"]), cp.record_text(o["record"]) + ";shots=%d" %
            o["record"]["shots"], "%08X" % o["randseed"], o["random_n"], o["random_real"], o["screen"],
            int(o["screen_restored"]), o["buffer"], int(o["buffer_is_screen0"]), ",".join(str(v) for v in o["viewport"]),
            draws_text(o["draws"]), c["note"] or "-")))
        print(rows[-1][:400], flush=True)
    return cp.write_tsv(args, "plan.tsv", PLAN_HEADER, rows)


# ---------------------------------------------------------------------------------------------------------------
# zug, runde, folge: as computer.py with these kinds

A, B, C5, D, E = cp.A, cp.B, cp.C5, cp.D, cp.E
ZUEGE = [
    (A, {1: LOB, 2: LOB}, (), None),                                     # 0 two Lobbers, first shot
    (A, {1: LOB, 2: LOB}, (), 1),                                        # 1 the other one
    (B, {1: LOB, 2: LOB, 3: LOB, 4: LOB}, (), None),                     # 2 four Lobbers, wall 2
    (A, {1: WIT, 2: WIT}, (), None),                                     # 3 two Windless Wits
    (B, {1: WIT, 2: WIT, 3: WIT, 4: WIT}, (), None),                     # 4 four, wall 2
    (E, {i: WIT for i in range(1, 7)}, (), None),                        # 5 six
    (A, {1: WIT, 2: WIT}, ((1, "energy", 7), (2, "energy", 7)), None),   # 6 low energy: many tries
    (A, {1: WIT, 2: WIT}, (), None, {"sound": True}),                    # 7 sound on
    (A, {1: TWA, 2: TWA}, (), None),                                     # 8 two Twangers
    (B, {1: TWA, 2: TWA, 3: TWA, 4: TWA}, (), None),                     # 9 four Twangers, wall 2
    (B, {1: LOB, 2: LOB, 3: LOB, 4: LOB}, tuple((i, k, v) for i in range(1, 5) for k, v in (("guidance", 1), ("herb", 5)))
     + ((1, "shots", 2), (2, "shots", 2), (3, "shots", 2), (4, "shots", 2)), None),
    # 10 Herb guidance: the target selection gets the target +0Ch of the Lobber (U129:01A6, #219)
    (A, {1: WMA, 2: WMA}, (), None),                                     # 11 two Wind Masters
    (B, {1: WMA, 2: WMA, 3: WMA, 4: WMA}, (), None),                     # 12 four, wall 2
    (A, {1: WMA, 2: WMA}, ((1, "energy", 7), (2, "energy", 7)), None),   # 13 low energy: many tries
]


def cmd_zug(p, args):
    rows = []
    for i in cp.selected(args, ZUEGE):
        t, computers, sets, shooter = ZUEGE[i][:4]
        opts = ZUEGE[i][4] if len(ZUEGE[i]) > 4 else {}
        case = cp.case_from(t)
        o = cp.run_zug(p, case, computers, sets, shooter, opts)
        rows.append("\t".join(str(v) for v in (
            i, "%08X" % case["seed"], case["players"], case["wall"], case["background"], case["wind"],
            " ".join("%d:%d" % kv for kv in sorted(computers.items())), cp.sets_text(sets), o["player"], o["status"],
            cp.compress(o["commands"]), "%d/%d" % (o["delays"]["n"], o["delays"]["ms"]), cp.obj_text(o["object"]),
            cp.record_text(o["record"]), ",".join(sorted(opts)) or "-", "%08X" % o["randseed_start"],
            "%08X" % o["randseed"], o["random_n"], o["random_real"], sha(o["screen"]),
            sha(cp.tod.field_crop(o["screen"])), sha(o["dac_set"]),
            " ".join("%s=%d" % kv for kv in sorted(o["delay_sites"].items())) or "-")))
        print(rows[-1], flush=True)
    return cp.write_tsv(args, "zug.tsv", cp.ZUG_HEADER, rows)


S = cp.S
RUNDEN = [
    S(A, {1: LOB, 2: LOB}),                                              # 0 two Lobbers, no wall
    S(D, {1: LOB, 2: LOB, 3: LOB}),                                      # 1 three Lobbers, wall 1
    S(B, {1: LOB, 2: LOB, 3: LOB, 4: LOB}),                              # 2 four, wall 2
    S(A, {1: WIT, 2: WIT}),                                              # 3 two Windless Wits
    S(C5, {1: WIT, 2: WIT, 3: WIT, 4: WIT, 5: WIT}),                     # 4 five, wall 3
    S(E, {1: LOB, 2: WIT, 3: 0, 4: LOB, 5: WIT, 6: 0}),                  # 5 mixed with Mr. Stupid
    S(A, {2: LOB}, "45,230,1;45,260,1;45,240,1;45,250,1;45,235,1;45,245,1;45,255,1;45,225,1;45,265,1;45,238,1"),
    # 6 human (player 1) against a Lobber
    S(A, {1: LOB, 2: WIT}, sets=("1:energy=10", "2:energy=10")),         # 7 low energy
    S(A, {1: TWA, 2: TWA}),                                              # 8 two Twangers
    S(A, {1: WMA, 2: WMA}),                                              # 9 two Wind Masters
    S(E, {1: WMA, 2: LOB, 3: WIT, 4: WMA, 5: 0, 6: WIT}),                # 10 mixed, six players
    S(B, {1: LOB, 2: LOB, 3: LOB, 4: LOB}, sets=tuple("%d:%s" % (i, f) for i in range(1, 5) for f in ("guidance=1", "herb=5"))),
    # 11 Lobbers with Herb: the guided shots fly to the target +0Ch the Lobber gave (U129:01A6, #219)
]
FOLGEN = [
    S(A, {1: LOB, 2: LOB}, games=2, compubuy=True),                      # 0 two Lobbers over two games (shot log)
    S(D, {1: LOB, 2: WIT, 3: LOB}, games=2, compubuy=True),              # 1 three, wall 1
    S(A, {1: WMA, 2: WIT}, games=2, compubuy=True),                      # 2 Wind Master and Windless Wit
]


def _battle_job(job):
    gamedata, font, lst, i = job
    p = feld.Probe(gamedata, font)
    case, spec = (RUNDEN if lst == "runde" else FOLGEN)[i]
    return i, cp.run_battle(p, case, spec)


def cmd_battles(p, args, lst, name):
    cases = RUNDEN if lst == "runde" else FOLGEN
    sel = list(cp.selected(args, cases))
    jobs = [(p.gamedata, p.font, lst, i) for i in sel]
    if args.jobs > 1:
        with ProcessPoolExecutor(args.jobs) as ex:
            results = dict(ex.map(_battle_job, jobs))
    else:
        results = dict(_battle_job(j) for j in jobs)
    rows = []
    summary = {}
    for i in sel:
        case, spec = cases[i]
        o = results[i]
        summary[i] = {"status": o["status"], "start": o["start"], "turns": o["turns"], "waits": o["waits"],
                      "delays": o["delays"], "delay_sites": o["delay_sites"], "checkpoints": o["checkpoints"]}
        rows.extend(cp.battle_rows(i, case, spec, o))
        last = o["checkpoints"][-1] if o["checkpoints"] else None
        print("%d %s turns %d checkpoints %d last %s %08X" % (i, o["status"], len(o["turns"]), len(o["checkpoints"]),
                                                             last["kind"] if last else "-",
                                                             last["randseed"] if last else 0), flush=True)
    os.makedirs(args.root_out, exist_ok=True)
    with open(os.path.join(args.root_out, name + ".json"), "w") as f:
        json.dump(summary, f, indent=1)
    return cp.write_tsv(args, name + ".tsv", cp.CP_HEADER, rows)


def cmd_runde(p, args):
    return cmd_battles(p, args, "runde", "runde")


def cmd_folge(p, args):
    return cmd_battles(p, args, "folge", "folge")


# ---------------------------------------------------------------------------------------------------------------
# csharp: test data for tests/BombRedone.Core.Tests/Computer (ComputerWurfProbeData.cs) from plan.tsv

def cmd_csharp(p, args):
    cs = cp.cs
    kinds = {v: k + 1 for k, v in KIND_NAME.items()}
    out = ["namespace BombRedone.Core.Tests.Computer;", "", "/// <summary>",
           "/// Generated from analyse/computer-wurf/plan.tsv (<c>python3 -I tools/reverse-engineering/computer_wurf.py plan</c>,",
           "/// then <c>csharp</c>); the cases are listed with comments in PLANS of that script. Numbers the game computed, no",
           "/// bytes of the originals.", "/// </summary>",
           "internal static class ComputerWurfProbeData", "{",
           "    /// <summary>nr, kind 1..7, players N, player, seed, wall DS:47EC, wind DS:E8A2, record fields (player:field=value),",
           "    /// shot log (player:entry,angle,power,x,impact x,impact y|...), object before, command, object at U129:01D0, object",
           "    /// after, record after (angle,power,dir,energy,weapon;stocks;shots=+5Eh), RandSeed after, Random(n) and Random:Real",
           "    /// calls, SHA-256 of screen and save buffer after, drawing calls (name@return(args)#screen SHA-256 at entry, 16",
           "    /// digits).</summary>",
           "    public static readonly ComputerWurfProbeTests.PlanCase[] Plans =", "    ["]
    for r in cp.read_tsv(args, "plan.tsv"):
        if r["status"] != "ok":
            raise SystemExit("case %s: %s" % (r["nr"], r["status"]))
        out.append("        new(%s, %d, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s)," % (
            r["nr"], kinds[r["kind"]], r["players"], r["player"], cs(r["seed"]), r["wall"], r["wind"], cs(r["recs"]),
            cs(r["log"]), cs(r["object_before"]), r["command"], cs(r["planned"]), cs(r["object"]), cs(r["record"]),
            cs(r["randseed"]), r["random_n"], r["random_real"], cs(r["screen"]), cs(r["buffer"]), cs(r["draws"])))
    out += ["    ];", "}"]
    print("\n".join(out))
    return 0


def cmd_csharp_runden(p, args):
    """The generator of computer.py with the cases of this script; only the class name and the header differ."""
    import contextlib
    import io
    cp.RUNDEN, cp.FOLGEN = RUNDEN, FOLGEN
    buf = io.StringIO()
    with contextlib.redirect_stdout(buf):
        rc = cp.cmd_csharp_runden(p, args)
    text = buf.getvalue()
    text = text.replace("internal static class ComputerRoundProbeData", "internal static class ComputerWurfRoundProbeData")
    text = text.replace("analyse/computer/zug.tsv", "analyse/computer-wurf/zug.tsv")
    text = text.replace("tools/reverse-engineering/computer.py", "tools/reverse-engineering/computer_wurf.py")
    sys.stdout.write(text)
    return rc


def cmd_befunde(p, args):
    ok = True
    for key, (kind, which, s, e) in REGIONS.items():
        got = sha(p.game.seg_bytes(which)[s:e])
        if args.print:
            print(key, "%s %04X %04X-%04X" % (kind, which, s, e), got)
            continue
        good = got == REGION_HASHES[key]
        ok &= good
        print(("ok    " if good else "FEHLT ") + key)
    return 0 if ok else 1


def main():
    root = os.path.normpath(os.path.join(HERE, "..", ".."))
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--gamedata", default=os.path.join(root, "gamedata"))
    ap.add_argument("--font", default=os.path.expanduser("~/referenz/schriften/dosbox-0.74-3-vga-8x8.bin"))
    ap.add_argument("--root-out", default=os.path.join(root, "analyse", "computer-wurf"))
    sub = ap.add_subparsers(dest="cmd", required=True)
    b = sub.add_parser("befunde")
    b.add_argument("--print", action="store_true")
    sub.add_parser("all").add_argument("--jobs", type=int, default=1)
    sub.add_parser("csharp")
    sub.add_parser("csharp-runden")
    for name in ("plan", "zug", "runde", "folge"):
        q = sub.add_parser(name)
        q.add_argument("--only", type=int, nargs="*")
        q.add_argument("--jobs", type=int, default=1)
    args = ap.parse_args()
    font = None
    if os.path.exists(args.font):
        with open(args.font, "rb") as f:
            font = f.read()
    p = feld.Probe(args.gamedata, font)
    if args.cmd == "all":
        args.only = None
        rc = 0
        for f in (cmd_befunde, cmd_plan, cmd_zug, cmd_runde, cmd_folge):
            args.print = False
            rc |= f(p, args)
        return rc
    return {"befunde": cmd_befunde, "plan": cmd_plan, "zug": cmd_zug, "runde": cmd_runde,
            "folge": cmd_folge, "csharp": cmd_csharp, "csharp-runden": cmd_csharp_runden}[args.cmd](p, args)


if __name__ == "__main__":
    sys.exit(main())
