#!/usr/bin/env python3
"""Probe for the statistics of a player (O3:2508) and of a team (O3:2C8B) and the dialog "# TO ADD:" (O3:5717)
(spur statistik, runde 6): runs the original code of the status screens O3:5AEF and O3:6696 of BOMB.OVR in the
emulated PC of feld_machine.py with a list of keys and records the screen, the DAC and the state at every key wait.

Docs: docs/analyse/statistik.md. The script holds no bytes of the originals (AGENTS.md section 2.1): code regions are
checked by SHA-256 only; outputs go to analyse/statistik/ (protected, git-ignored). feld.py, feld_machine.py and
folge.py are imported, nothing there is changed.

Usage:
  statistik.py [--gamedata DIR] befunde [--print]   check the code regions the probe relies on
  statistik.py [...] cases [--only I ...]           fixed case list -> analyse/statistik/cases.json and one screen
                                                    dump per wait (analyse/statistik/screens/<case>-<wait>.bin:
                                                    64000 bytes video memory, 768 bytes DAC); one line per case
  statistik.py [...] strings                        Str(a / b [* 100]:w:d) of the runtime (12CE:1BDE) for a grid of
                                                    fractions -> analyse/statistik/strings.json
  statistik.py [...] csharp                         C# test data (StatisticsProbeData.cs) from both JSON files

Keys: names of BIOS keys (see KEYS) or single characters. Crt.KeyPressed (INT 16h AH=1) at an empty buffer is a wait:
the screen is recorded and the next key of the case is put into the buffer; Crt.ReadKey (AH=0) takes it. The
statistics screens empty the BIOS buffer themselves (0040:001A := 0040:001C, O3:2BA4 and O3:3440); the probe empties
its buffer there too. No mouse (INT 33h reset answers 0).
"""
import argparse
import hashlib
import json
import os
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import feld  # noqa: E402
import feld_machine as fm  # noqa: E402
import folge  # noqa: E402
from feld_cpu import AX, BX, CX, DX, SI, DI, SS, SP  # noqa: E402

O3_STATS, O3_TEAM_STATS, O3_ADD = 0x2508, 0x2C8B, 0x5717
O3_STATS_END, O3_TEAM_STATS_END, O3_ADD_END = 0x2C03, 0x352F, 0x5A63
O3_STATS_FLUSH, O3_TEAM_STATS_FLUSH = 0x2BA4, 0x3440
O3_RATING, O3_TEAM = folge.O3_RATING, folge.O3_TEAM
GAME_NO, GAMES, NUM_PLAYERS, ALL_COMPUTER = folge.GAME_NO, folge.GAMES, folge.NUM_PLAYERS, folge.ALL_COMPUTER
SAVE_DIALOG, LEAVE = 0x4816, 0x4751
TEAM, TEAM_SIZE = folge.TEAM, folge.TEAM_SIZE
STR_REAL = (0x12CE, 0x1BDE)      # System.@Str(Real:w:d)
REAL_FLOAT = (0x12CE, 0x11DC)    # System.@RealFloat(LongInt) DX:AX -> DX:BX:AX
REAL_DIV = (0x12CE, 0x11CE)      # System.@RealDiv DX:BX:AX / DI:SI:CX
REAL_MUL = (0x12CE, 0x11C8)      # System.@RealMul
REAL_TRUNC = (0x12CE, 0x11E0)    # System.@RealTrunc -> DX:AX
STR_SEG = 0xE700

KEYS = {"Enter": 0x1C0D, "Esc": 0x011B, "Space": 0x3920, "Back": 0x0E08,
        "Left": 0x4B00, "Right": 0x4D00, "Home": 0x4700, "End": 0x4F00, "Del": 0x5300, "Up": 0x4800}
for _ch, _sc in zip("QWERTYUIOP", range(0x10, 0x1A)):
    KEYS[_ch] = (_sc << 8) | ord(_ch.lower())
for _ch, _sc in zip("ASDFGHJKL", range(0x1E, 0x27)):
    KEYS[_ch] = (_sc << 8) | ord(_ch.lower())
for _ch, _sc in zip("ZXCVBNM", range(0x2C, 0x33)):
    KEYS[_ch] = (_sc << 8) | ord(_ch.lower())
for _ch, _sc in zip("1234567890", range(0x02, 0x0C)):
    KEYS[_ch] = (_sc << 8) | ord(_ch)

REGIONS = {
    "O3 Statistik Spieler": (3, 0x2474, 0x2C06),
    "O3 Statistik Team": (3, 0x2C06, 0x3532),
    "O3 Dialog TO ADD": (3, 0x5443, 0x5A64),
    "O3 Wertung Tasten und Maus": (3, 0x61DE, 0x6631),
    "O3 Teamwertung Tasten und Maus": (3, 0x7288, 0x7470),
}
REGION_HASHES = {
    "O3 Statistik Spieler":
        "0a4187a6a5f5f17e1741de95a8fa399b0b44e0694f21258f5c6ad9c67711f100",
    "O3 Statistik Team":
        "f369a2efa8836c1be9f0c4b3eec26cf7ce8e7c146d52e1c577fcee90f36173d3",
    "O3 Dialog TO ADD":
        "d563b045d57fac36fbd53680b8f8e93505d8a89952e7a6d288b545801ba5edad",
    "O3 Wertung Tasten und Maus":
        "1c55c17f51590dbbb5b1c7f13ff89573a60e5477c7697f2ca8fad4c59ae93423",
    "O3 Teamwertung Tasten und Maus":
        "4e71ff32a4d1681806436a1e1e8e0f099d1f8c3bbef126472f50c36bf85f3dbf",
}

PROCS = {O3_RATING: "rating", O3_TEAM: "team", O3_STATS: "stats", O3_TEAM_STATS: "teamstats", O3_ADD: "add"}
ENDS = {O3_STATS_END: "stats", O3_TEAM_STATS_END: "teamstats", O3_ADD_END: "add"}


def sha(b):
    return hashlib.sha256(bytes(b)).hexdigest()


class Statistik:
    def __init__(self, probe, out):
        self.p = probe
        self.f = folge.Folge(probe)
        self.out = out

    def prepare(self, case):
        p, f = self.p, self.f
        m = f.prepare(case)
        for key, ofs in (("fatalities", 0x68), ("hits", 0x6C), ("kills", 0x6E), ("shots", 0x70)):
            for i, v in enumerate(case.get(key) or [], 1):
                f.wds(m, f.rec(i, ofs), v)
        for i, name in enumerate(case.get("names") or [], 1):
            a = feld.lin(p.ds(), f.rec(i, 0x01))
            text = name.encode("latin-1")
            m.mem[a:a + 1 + len(text)] = bytes([len(text)]) + text
        if case.get("all_computer"):
            f.wds(m, ALL_COMPUTER, 1, 1)
        if case.get("teams"):
            # +0Eh "all computers" like O2:35D6-374C (1 unless a member is not a computer; also 1 without members)
            n = case["players"]
            controls = case.get("controls") or [1] * n
            for t in range(1, 11):
                flag = all(controls[i] == 3 for i in range(n) if case["teams"][i] == t)
                f.wds(m, TEAM + TEAM_SIZE * t + 0x0E, 1 if flag else 0, 1)
            for t, name in (case.get("team_names") or {}).items():
                a = feld.lin(p.ds(), TEAM + TEAM_SIZE * int(t))
                text = name.encode("latin-1")
                m.mem[a:a + 1 + len(text)] = bytes([len(text)]) + text
        return m

    def run(self, index, case):
        p, f = self.p, self.f
        m = self.prepare(case)
        c = m.cpu
        o3 = p.ovseg[3]
        keys = list(case["keys"])
        events = []
        state = {"stack": [], "buffer": []}

        for ofs, name in PROCS.items():
            def enter(mm, name=name, ofs=ofs):
                arg = None
                if ofs in (O3_STATS, O3_TEAM_STATS):
                    arg = c.rw(c.S[SS], (c.R[SP] + 4) & 0xFFFF)
                state["stack"].append(name)
                events.append({"event": "enter", "proc": name, "arg": arg})
                return False
            m.traps[feld.lin(o3, ofs)] = enter
        for ofs, name in ENDS.items():
            def leave(mm, name=name):
                if state["stack"] and state["stack"][-1] == name:
                    state["stack"].pop()
                events.append({"event": "leave", "proc": name, "games": f.rds(mm, GAMES)})
                return False
            m.traps[feld.lin(o3, ofs)] = leave
        for ofs in (O3_STATS_FLUSH, O3_TEAM_STATS_FLUSH):
            def flush(mm):
                state["buffer"].clear()
                return False
            m.traps[feld.lin(o3, ofs)] = flush

        def int16(mm):
            ah = c.R[AX] >> 8
            if ah not in (0x00, 0x01, 0x10, 0x11):
                return False
            if not state["buffer"]:
                k = len([e for e in events if e["event"] == "wait"])
                screen = bytes(mm.mem[0xA0000:0xA0000 + 64000])
                dac = bytes(mm.dac)
                name = "%02d-%02d.bin" % (index, k)
                with open(os.path.join(self.out, "screens", name), "wb") as fh:
                    fh.write(screen + dac)
                proc = state["stack"][-1] if state["stack"] else None
                if not keys:
                    raise RuntimeError("wait without a key in %s" % proc)
                key = keys.pop(0)
                events.append({"event": "wait", "proc": proc, "screen": sha(screen), "dac": sha(dac),
                               "screen_dac": sha(screen + dac), "dump": name, "key": key,
                               "games": f.rds(mm, GAMES), "all_computer": f.rds(mm, ALL_COMPUTER, 1)})
                state["buffer"].append(KEYS[key] if key in KEYS else ord(key))
            if ah in (0x01, 0x11):
                c.R[AX] = state["buffer"][0]
                mm.ret_zf(False)
            else:
                c.R[AX] = state["buffer"].pop(0)
            return True

        m.int_hooks[0x16] = int16
        entries = {"rating": [O3_RATING], "team": [O3_TEAM], "rating+team": [O3_RATING, O3_TEAM]}[case["kind"]]
        for entry in entries:
            m.far_call(o3, entry, limit=c.steps + 600_000_000)
            events.append({"event": "return", "proc": PROCS[entry], "all_computer": f.rds(m, ALL_COMPUTER, 1),
                           "games": f.rds(m, GAMES)})
        n = case["players"]
        result = {"index": index, "case": case, "events": events, "keys_left": len(keys),
                  "games": f.rds(m, GAMES), "save_dialog": f.rds(m, SAVE_DIALOG, 1),
                  "records": [{"name": f.name(m, i), "score": f.rds(m, f.rec(i, 0x13), 4, signed=True)}
                              for i in range(1, n + 1)]}
        if case["kind"] != "rating":
            result["teams"] = []
            for t in range(1, 11):
                a = feld.lin(p.ds(), TEAM + TEAM_SIZE * t)
                rec = bytes(m.mem[a:a + TEAM_SIZE])
                result["teams"].append({"number": t, "name": rec[1:1 + rec[0]].decode("latin-1"),
                                        "computer": rec[0x0E], "members": struct.unpack_from("<H", rec, 0x0F)[0],
                                        "sums": [rec[0x11 + 6 * k:0x17 + 6 * k].hex() for k in range(6)]})
        return result

    # ---- Str(Real:w:d) of the runtime ----
    def real_of(self, m, a, b, percent):
        """a / b (* 100) with the runtime's RealFloat, RealDiv and RealMul; returns (ax, bx, dx)."""
        c = m.cpu
        load = fm.LOAD_SEG

        def call(proc):
            m.far_call(load + proc[0], proc[1], limit=c.steps + 200_000)

        c.R[AX], c.R[DX] = b & 0xFFFF, (b >> 16) & 0xFFFF
        call(REAL_FLOAT)
        den = (c.R[AX], c.R[BX], c.R[DX])
        c.R[AX], c.R[DX] = a & 0xFFFF, (a >> 16) & 0xFFFF
        call(REAL_FLOAT)
        if b != 1:
            c.R[CX], c.R[SI], c.R[DI] = den
            call(REAL_DIV)
        if percent:
            c.R[CX], c.R[SI], c.R[DI] = 0x0087, 0x0000, 0x4800
            call(REAL_MUL)
        return c.R[AX], c.R[BX], c.R[DX]

    def str_real(self, m, r, w, d):
        c = m.cpu
        a = feld.lin(STR_SEG, 0)
        m.mem[a:a + 256] = bytes(256)
        m.far_call(fm.LOAD_SEG + STR_REAL[0], STR_REAL[1], args=(r[2], r[1], r[0], w, d, STR_SEG, 0, 0xFF),
                   limit=c.steps + 2_000_000)
        return bytes(m.mem[a + 1:a + 1 + m.mem[a]]).decode("latin-1")

    def trunc(self, m, r):
        c = m.cpu
        c.R[AX], c.R[BX], c.R[DX] = r
        m.far_call(fm.LOAD_SEG + REAL_TRUNC[0], REAL_TRUNC[1], limit=c.steps + 200_000)
        return struct.unpack("<i", struct.pack("<HH", c.R[AX], c.R[DX]))[0]


# Format pairs (w, d) of the screens: kills per round 5:2, fatalities 5:1, kill rate 3:0, team sums 3:0 and 3:1.
FORMATS = [(5, 2), (5, 1), (3, 0), (3, 1)]


def string_inputs():
    out = []
    for b in range(1, 41):
        for a in range(-5, 3 * b + 1):
            out.append((a, b, False))
    for b in range(1, 101):
        for a in range(0, b + 1):
            out.append((a, b, True))
    for a in (0, 1, 7, 99, 100, 999, 1000, 9999, 32767, 65535, 100000, -1, -99, -32768, 2147483647):
        out.append((a, 1, False))
    return out


# Fixed case list. Values per record 1..N: score +13h, spent +17h, wins +6Ah, fatalities +68h, hits +6Ch, kills +6Eh,
# shots +70h; controls DS:E5A6 + 2i; teams +66h (kind "team": the team status screen O3:6696).
CASES = [
    # 0: three players, statistics of every line (control 1, 2, 3), shots 0 -> "Undefined"
    {"kind": "rating", "players": 3, "game": 2, "games": 5, "controls": [1, 2, 3],
     "score": [12345, 800, -250], "spent": [2345, 900, 0], "wins": [1, 0, 1],
     "fatalities": [57, 100, 0], "hits": [3, 0, 7], "kills": [1, 0, 2], "shots": [9, 0, 7],
     "keys": ["1", "Space", "2", "Enter", "3", "X", "Enter"]},
    # 1: ten players, line 10 with key 0, large values; digit above the count is ignored in a 3-player case (2)
    {"kind": "rating", "players": 10, "game": 7, "games": 20, "controls": [1, 2, 3, 3, 1, 2, 3, 1, 3, 2],
     "score": [0, 100, -100, 100, 7000, 0, -32768, 65536, 100, 123456789], "spent": [0] * 9 + [1],
     "wins": [0, 1, 1, 1, 0, 3, 3, 0, 1, 7], "fatalities": [0, 13, 700, 1, 2, 3, 4, 5, 6, 699],
     "hits": [0, 1, 2, 3, 4, 5, 6, 7, 8, 999], "kills": [0, 1, 1, 3, 4, 5, 2, 7, 8, 333],
     "shots": [0, 3, 3, 3, 8, 6, 7, 21, 9, 1000],
     "keys": ["0", "Enter", "7", "Enter", "1", "Enter", "Enter"]},
    {"kind": "rating", "players": 3, "game": 1, "games": 3, "score": [5, 6, 7], "wins": [0, 0, 1],
     "keys": ["5", "9", "Enter"]},
    # 3: statistics with Team Play (team name box), names of different width
    {"kind": "rating", "players": 4, "game": 3, "games": 4, "teams": [2, 1, 2, 1], "controls": [1, 3, 1, 3],
     "names": ["Al", "WWWWWWWWWW", "Mo", "Kenneth Morse"], "team_names": {"1": "Blue Devils", "2": "Team 2"},
     "score": [100, 200, 300, 400], "wins": [1, 0, 1, 1], "fatalities": [10, 20, 30, 40],
     "hits": [1, 2, 3, 4], "kills": [1, 1, 1, 1], "shots": [2, 3, 4, 5],
     "keys": ["1", "Enter", "2", "Enter", "Enter"]},
    # 4..: dialog "# TO ADD:"
    {"kind": "rating", "players": 2, "game": 1, "games": 3, "score": [10, 20], "wins": [0, 1],
     "keys": ["A", "5", "Enter", "Enter"]},
    {"kind": "rating", "players": 2, "game": 2, "games": 3, "score": [10, 20], "wins": [0, 1],
     "keys": ["A", "1", "2", "3", "4", "Enter", "A", "Esc", "Enter"]},
    {"kind": "rating", "players": 2, "game": 1, "games": 1, "score": [10, 20], "wins": [0, 1],
     "keys": ["A", "1", "2", "Back", "3", "Enter", "Enter"]},
    {"kind": "rating", "players": 2, "game": 1, "games": 3, "score": [10, 20], "wins": [0, 1],
     "keys": ["A", "1", "2", "3", "Left", "Del", "Enter", "Enter"]},
    {"kind": "rating", "players": 2, "game": 1, "games": 3, "score": [10, 20], "wins": [0, 1],
     "keys": ["A", "1", "2", "3", "Home", "4", "Enter", "Enter"]},
    {"kind": "rating", "players": 2, "game": 1, "games": 3, "score": [10, 20], "wins": [0, 1],
     "keys": ["A", "1", "2", "Left", "Left", "Left", "9", "End", "Right", "7", "Enter", "Enter"]},
    {"kind": "rating", "players": 2, "game": 1, "games": 3, "score": [10, 20], "wins": [0, 1],
     "keys": ["A", "X", "Space", "9", "9", "9", "Enter", "Enter"]},
    {"kind": "rating", "players": 2, "game": 1, "games": 3, "score": [10, 20], "wins": [0, 1],
     "keys": ["A", "Back", "Del", "Left", "Right", "Home", "End", "0", "Enter", "Enter"]},
    {"kind": "rating", "players": 2, "game": 1, "games": 3, "score": [10, 20], "wins": [0, 1],
     "keys": ["A", "1", "Left", "2", "Enter", "S"]},
    # 13: Add, then the statistics of line 1
    {"kind": "rating", "players": 2, "game": 3, "games": 3, "score": [10, 20], "wins": [0, 1],
     "keys": ["A", "2", "Enter", "1", "Enter", "Enter"]},
    # 14..: team statistics
    {"kind": "team", "players": 6, "game": 2, "games": 4, "teams": [1, 2, 3, 1, 2, 3], "controls": [1, 3, 3, 2, 3, 3],
     "score": [1000, 200, 300, 0, 900, 300], "wins": [1, 0, 1, 0, 1, 1], "fatalities": [10, 0, 99, 5, 3, 100],
     "hits": [3, 0, 1, 2, 5, 0], "kills": [1, 0, 1, 1, 2, 0], "shots": [4, 0, 2, 6, 7, 0],
     "keys": ["1", "Enter", "2", "Enter", "3", "Enter", "5", "Enter", "Enter"]},
    {"kind": "team", "players": 10, "game": 3, "games": 9, "teams": [1, 1, 1, 1, 1, 1, 1, 2, 2, 2],
     "controls": [3] * 7 + [1, 3, 3], "names": ["P1", "Player Two", "WWWWWWWWWWWW", "Kenneth Morse", "x",
                                                  "Player 6", "Player 7", "A", "B", "C"],
     "score": [1, 2, 3, 4, 5, 6, 7, 8, 9, 10], "wins": [1, 0, 0, 0, 0, 1, 1, 0, 0, 0],
     "fatalities": [1, 2, 3, 4, 5, 6, 7, 8, 9, 10], "hits": [1, 1, 1, 1, 1, 1, 2, 0, 0, 0],
     "kills": [1, 0, 0, 0, 0, 0, 1, 0, 0, 0], "shots": [3, 3, 3, 3, 3, 3, 3, 0, 0, 0],
     "keys": ["1", "Enter", "2", "Enter", "Enter"]},
    {"kind": "team", "players": 4, "game": 5, "games": 5, "teams": [1, 1, 3, 3], "controls": [3, 3, 1, 3],
     "score": [-100, 50, 0, 0], "wins": [2, 1, 1, 1], "fatalities": [100, 0, 1, 2], "hits": [7, 1, 0, 0],
     "kills": [3, 1, 0, 0], "shots": [8, 3, 0, 0],
     "keys": ["1", "Enter", "2", "Enter", "3", "Enter", "0", "Enter"]},
    # 17, 18: all computers (DS:4812 = 1) after the last game: the status screen clears DS:4812 (O3:5B06) and sets it
    # back only after "Add" (O3:6349); the team status screen then has buttons (17) or not (18, continues after 5 s)
    {"kind": "rating+team", "players": 4, "game": 2, "games": 2, "all_computer": True, "teams": [1, 2, 1, 2],
     "controls": [3, 3, 3, 3], "score": [1, 2, 3, 4], "wins": [1, 0, 1, 0], "keys": ["Enter", "Enter"]},
    {"kind": "rating+team", "players": 4, "game": 2, "games": 2, "all_computer": True, "teams": [1, 2, 1, 2],
     "controls": [3, 3, 3, 3], "score": [1, 2, 3, 4], "wins": [1, 0, 1, 0], "keys": ["A", "1", "Enter", "Enter"]},
]


def cmd_befunde(p, args):
    ok = True
    for key, (ovl, s, e) in REGIONS.items():
        got = sha(p.region_bytes("ovl", ovl, s, e))
        if args.print:
            print(key, "O%d %04X-%04X" % (ovl, s, e), got)
            continue
        good = got == REGION_HASHES[key]
        ok &= good
        print(("ok    " if good else "FEHLT ") + key)
    return 0 if ok else 1


def cmd_cases(p, args):
    os.makedirs(os.path.join(args.root_out, "screens"), exist_ok=True)
    s = Statistik(p, args.root_out)
    out = []
    print("nr\tart\tspieler\twarten\tablauf\tspiele\ttasten_uebrig")
    for i, case in enumerate(CASES):
        if args.only and i not in args.only:
            continue
        r = s.run(i, case)
        out.append(r)
        flow = " ".join("%s:%s" % (e["proc"], e["key"]) for e in r["events"] if e["event"] == "wait")
        print("%d\t%s\t%d\t%d\t%s\t%d\t%d" % (i, case["kind"], case["players"],
                                               sum(1 for e in r["events"] if e["event"] == "wait"), flow,
                                               r["games"], r["keys_left"]))
    path = os.path.join(args.root_out, "cases.json")
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(out, fh, indent=1, sort_keys=True)
    print("%s: %d Fälle" % (path, len(out)), file=sys.stderr)
    return 0


def cmd_strings(p, args):
    s = Statistik(p, args.root_out)
    m = p.boot()
    rows = []
    for a, b, percent in string_inputs():
        r = s.real_of(m, a, b, percent)
        row = {"a": a, "b": b, "percent": percent, "real": "%04X%04X%04X" % (r[2], r[1], r[0]),
               "trunc": s.trunc(m, r)}
        for w, d in FORMATS:
            row["%d:%d" % (w, d)] = s.str_real(m, r, w, d)
        rows.append(row)
    os.makedirs(args.root_out, exist_ok=True)
    path = os.path.join(args.root_out, "strings.json")
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(rows, fh, indent=0)
    print("%s: %d Werte" % (path, len(rows)), file=sys.stderr)
    return 0


def main():
    root = os.path.normpath(os.path.join(HERE, "..", ".."))
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--gamedata", default=os.path.join(root, "gamedata"))
    ap.add_argument("--font", default=os.path.expanduser("~/referenz/schriften/dosbox-0.74-3-vga-8x8.bin"),
                    help="8x8 VGA font (2048 bytes) for the BIOS font area; default from the reference clone")
    ap.add_argument("--root-out", default=os.path.join(root, "analyse", "statistik"))
    sub = ap.add_subparsers(dest="cmd", required=True)
    b = sub.add_parser("befunde")
    b.add_argument("--print", action="store_true")
    k = sub.add_parser("cases")
    k.add_argument("--only", type=int, nargs="*", help="indices into the case list")
    sub.add_parser("strings")
    cs_ = sub.add_parser("csharp")
    cs_.add_argument("what", choices=["strings", "screens"])
    args = ap.parse_args()
    font = None
    if os.path.exists(args.font):
        with open(args.font, "rb") as fh:
            font = fh.read()
    p = feld.Probe(args.gamedata, font)
    return {"befunde": cmd_befunde, "cases": cmd_cases, "strings": cmd_strings,
            "csharp": cmd_csharp}[args.cmd](p, args)


def string_line(row):
    return "%d;%d;%d;%s;%d;%s;%s;%s;%s\n" % (row["a"], row["b"], 1 if row["percent"] else 0, row["real"], row["trunc"],
                                         row["5:2"], row["5:1"], row["3:0"], row["3:1"])


def cs(text):
    return '"' + text.replace("\\", "\\\\").replace('"', '\\"') + '"'


def cmd_csharp(p, args):
    """C# test data on stdout: 'strings' for Core.Tests/Battle/StatisticTextProbeData.cs (hash over all values of the
    runtime and every 97th line), 'screens' for UI.Tests/Screens/StatisticProbeData.cs (inputs and screen hashes)."""
    if args.what == "strings":
        with open(os.path.join(args.root_out, "strings.json"), encoding="utf-8") as fh:
            rows = json.load(fh)
        lines = [string_line(r) for r in rows]
        print("namespace BombRedone.Core.Tests.Battle;")
        print()
        print("/// <summary>")
        print("/// Generated from analyse/statistik/strings.json (<c>python3 -I tools/reverse-engineering/statistik.py strings</c>,")
        print("/// then <c>statistik.py csharp strings</c>): Str(a / b [· 100]:w:d) of the runtime 12CE:1BDE. Values only.")
        print("/// </summary>")
        print("internal static class StatisticTextProbeData")
        print("{")
        print("    /// <summary>Lines \"a;b;percent;real;trunc;5:2;5:1;3:0;3:1\\n\" of all %d inputs, SHA-256.</summary>" % len(rows))
        print('    public const string Hash = "%s";' % sha("".join(lines).encode("latin-1")))
        print()
        print("    /// <summary>Every 97th line, for readable failures.</summary>")
        print("    public static readonly string[] Samples =")
        print("    [")
        for line in lines[::97]:
            print("        %s," % cs(line.rstrip("\n")))
        print("    ];")
        print("}")
        return 0
    with open(os.path.join(args.root_out, "cases.json"), encoding="utf-8") as fh:
        results = json.load(fh)
    print("namespace BombRedone.UI.Tests.Screens;")
    print()
    print("/// <summary>")
    print("/// Generated from analyse/statistik/cases.json (<c>python3 -I tools/reverse-engineering/statistik.py cases</c>, then")
    print("/// <c>statistik.py csharp screens</c>); the cases are listed in CASES of that script. Inputs, the key waits as")
    print("/// \"procedure:key:SHA-256 of the 64000 pixels\" and the games after the case. Values only, no bytes of the originals.")
    print("/// </summary>")
    print("internal static class StatisticProbeData")
    print("{")
    print("    public static readonly StatisticProbeTests.Case[] All =")
    print("    [")

    def csv(values):
        return ",".join(str(v) for v in values)

    for r in results:
        c = r["case"]
        n = c["players"]
        waits = "|".join("%s:%s:%s" % (e["proc"], e["key"], e["screen"]) for e in r["events"] if e["event"] == "wait")
        team_names = "|".join("%s:%s" % (k, v) for k, v in sorted((c.get("team_names") or {}).items()))
        print("        new(%d, %s, %d, %d, %d, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s,"
              % (r["index"], cs(c["kind"]), n, c.get("game", 1), c.get("games", 3),
                 "true" if c.get("all_computer") else "false",
                 cs(csv(c.get("controls") or [1] * n)), cs(csv(c.get("teams") or []).replace(" ", "")),
                 cs("|".join(c.get("names") or [])), cs(team_names),
                 cs(csv(c.get("score") or [0] * n)), cs(csv(c.get("spent") or [0] * n)),
                 cs(csv(c.get("wins") or [0] * n)), cs(csv(c.get("fatalities") or [0] * n)),
                 cs(csv(c.get("hits") or [0] * n)), cs(csv(c.get("kills") or [0] * n)),
                 cs(csv(c.get("shots") or [0] * n)), cs(" ".join(c["keys"]))))
        print("            %s, %d)," % (cs(waits), r["games"]))
    print("    ];")
    print("}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
