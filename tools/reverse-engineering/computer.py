#!/usr/bin/env python3
"""Probe for the computer players (spur computer-grund, runde 4): runs the original code of the intelligence unit U0129
of BOMB.EXE, of O2:0078 (creating the intelligences), of the turn O7:040C with a computer and of the shop O3:0E1F in
the emulated PC of feld_machine.py and records what it computes.

Docs: docs/analyse/computer.md. No bytes of the originals in this script (AGENTS.md section 2.1): code regions are
checked by SHA-256 only; names of the intelligences are copied at run time from the data segment; outputs go to
analyse/computer/ (protected, git-ignored). Only feld.py, feld_machine.py, feld_cpu.py and tod.py are imported,
nothing there is changed.

Usage:
  computer.py [--gamedata DIR] befunde [--print]   check the code regions the probe relies on
  computer.py [...] init [--only I ...]            O2:0078(n) per intelligence name and seed: object fields, RandSeed
  computer.py [...] befehl [--only I ...]          0129:01D0 once per case: command, object and record after
  computer.py [...] plan [--only I ...]            Mr. Stupid's target method 0129:0578 once per case (planning)
  computer.py [...] zug [--only I ...]             one computer turn O7:040C in a feld.py case: commands, RandSeed
  computer.py [...] runde [--only I ...] [--jobs N] whole rounds with computers (checkpoints as tod.py)
  computer.py [...] einkauf [--only I ...]         the shop O3:0E1F with computer players
  computer.py [...] folge [--only I ...] [--jobs N] two games of O3:7847 with computers (round, rating, shop, shuffle)
  computer.py [...] all [--jobs N]                 everything above
  computer.py [...] csharp                         C# test data (ComputerProbeData.cs) from init/befehl/plan/einkauf.tsv
  computer.py [...] csharp-runden                  C# test data (ComputerRoundProbeData.cs) from zug.tsv and runde.json

Each list subcommand writes analyse/computer/<name>.tsv (one line per case, also on stdout); the C# tests
(tests/BombRedone.Core.Tests/Computer) compare against these values. Every case starts from a fresh boot.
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

import feld  # noqa: E402
import feld_machine as fm  # noqa: E402
import tod  # noqa: E402
from feld_cpu import AX, BX, BP, CS, SP, SS  # noqa: E402

U129 = 0x0129
U129_INIT, U129_BUY, U129_TARGET, U129_PLAYER, U129_COMMAND = 0x0000, 0x018D, 0x01A6, 0x01BF, 0x01D0
U129_STUPID_CTOR, U129_STUPID_PLAN = 0x050A, 0x0578
O2_CREATE = 0x0078
NAMES = 0x017C            # DS:017C + 100h * k: names of the intelligences (String), k = 0..6
INTEL = 0x3BE8            # DS:3BE8 + 4i: pointer to the intelligence of record i
CONTROL = 0xE5A6          # DS:E5A6 + 2i: control type (3 computer)
NUM_PLAYERS, WALLS_ROUND, WALL_OPT, RANDSEED = 0x47DA, 0x47EC, 0xE8AA, feld.RANDSEED
COMPU_BUY = 0xE8BA
OBJ_SIZE = 0x14           # fields +00h..+11h, VMT pointer +12h
O4_START_PLAYER, O4_CALL_TURN, O4_AFTER_TURN = 0x479A, 0x4960, 0x4965
O7_TURN, O7_POLL_RETURN = 0x040C, 0x0551
CRT_DELAY = (0x11F8, 0x029C)
RANDOM_N, RANDOM_REAL = feld.RANDOM_N, feld.RANDOM_REAL

REGIONS = {
    "0129 Init, Sichern, Laden, Uebergaben": ("seg", U129, 0x0000, 0x01D0),
    "0129 Befehlsumsetzung 01D0": ("seg", U129, 0x01D0, 0x04EA),
    "0129 Mr. Stupid": ("seg", U129, 0x04EA, 0x06A8),
    "O2 Intelligenzen anlegen": ("ovl", 2, 0x0078, 0x020E),
    "O7 Eingabe 0EF7": ("ovl", 7, 0x0EF7, 0x15C8),
    "O3 Einkauf": ("ovl", 3, 0x0DBF, 0x23E5),
    "O4 MIRV ohne Dialog fuer Computer": ("ovl", 4, 0x15A3, 0x15BE),
}
REGION_HASHES = {
    "0129 Init, Sichern, Laden, Uebergaben":
        "12c36853db7df7c91b5891ca0b98cee934f9c0384cb929284c3fc5ee5a6ed8b7",
    "0129 Befehlsumsetzung 01D0":
        "af731354541492e78496d6c36254b4338fbeca83eb72b0d948570cb32cb1665f",
    "0129 Mr. Stupid":
        "7cfa0417c209b88119b071ada54203ba67484fe1f49e52682fc6797e9d316850",
    "O2 Intelligenzen anlegen":
        "72e9211c90e3d43befe4b77552527941a4b4f3f14ddd2aceae192d1734f7a68e",
    "O7 Eingabe 0EF7":
        "a2698429c5228d578ff4e210276a70bc559b4648ccae4d099a777bf2bb964474",
    "O3 Einkauf":
        "afb9516b0689a763bafa8ff560f209b8066939ccd141cc112943928f4fa030ee",
    "O4 MIRV ohne Dialog fuer Computer":
        "0ff77124e37891be6121af64f6b4bf990db21c1d91ffd5aa51eecef8d2a3b330",
}

# Object fields (offset, size, signed); +02h and +0Bh are bytes.
OBJ = {"art": (0x00, 2, True), "plan": (0x02, 1, False), "power": (0x03, 2, True), "angle": (0x05, 2, True),
       "dir": (0x07, 2, True), "weapon": (0x09, 2, True), "b0b": (0x0B, 1, False), "target": (0x0C, 2, True),
       "buy": (0x0E, 2, True), "player": (0x10, 2, True)}
OBJ_ORDER = ("art", "plan", "power", "angle", "dir", "weapon", "b0b", "target", "buy", "player")
FIELDS = tod.FIELDS


def sha(b):
    return hashlib.sha256(b).hexdigest()


class Session:
    """One boot with the default records O2:0216(1..10) and counters for the Random calls."""

    def __init__(self, p, players=2):
        self.p = p
        self.m = m = p.boot()
        c = m.cpu
        for n in range(1, 11):
            m.far_call(p.ovseg[2], feld.O2_DEFAULT_PLAYER, args=(n,), limit=c.steps + 2_000_000)
        p.wds(m, NUM_PLAYERS, players)
        self.counts = {"random_n": 0, "random_real": 0}
        m.traps[feld.lin(fm.LOAD_SEG + RANDOM_N[0], RANDOM_N[1])] = self._count("random_n")
        m.traps[feld.lin(fm.LOAD_SEG + RANDOM_REAL[0], RANDOM_REAL[1])] = self._count("random_real")

    def _count(self, key):
        def f(mm):
            self.counts[key] += 1
            return False
        return f

    def randoms(self):
        return self.counts["random_n"] + self.counts["random_real"]

    def seed(self, v=None):
        if v is not None:
            self.p.wds(self.m, RANDSEED, v, 4)
        return self.p.rds(self.m, RANDSEED, 4)


def name_of(p, m, k):
    a = feld.lin(p.ds(), NAMES + 0x100 * k)
    return bytes(m.mem[a + 1:a + 1 + m.mem[a]]).decode("latin-1")


def set_name(p, m, player, k):
    """Writes the name k of the intelligence table (copied from DS:017C + 100h k at run time) into record +01h."""
    src = feld.lin(p.ds(), NAMES + 0x100 * k)
    n = m.mem[src]
    dst = feld.lin(p.ds(), feld.RECORD + feld.RECORD_SIZE * player + 1)
    m.mem[dst:dst + 1 + n] = m.mem[src:src + 1 + n]


def create(p, m, player, k):
    """O2:0078(player) after writing name k: creates the intelligence, returns its far pointer (segment, offset)."""
    set_name(p, m, player, k)
    m.far_call(p.ovseg[2], O2_CREATE, args=(player,), limit=m.cpu.steps + 2_000_000)
    return pointer(p, m, player)


def pointer(p, m, player):
    ofs, seg = struct.unpack_from("<HH", m.mem, feld.lin(p.ds(), INTEL + 4 * player))
    return seg, ofs


def read_obj(m, ptr):
    seg, ofs = ptr
    a = feld.lin(seg, ofs)
    out = {}
    for k, (o, n, s) in OBJ.items():
        out[k] = int.from_bytes(m.mem[a + o:a + o + n], "little", signed=s)
    return out


def write_obj(m, ptr, values):
    seg, ofs = ptr
    a = feld.lin(seg, ofs)
    for k, v in values.items():
        o, n, _ = OBJ[k]
        m.mem[a + o:a + o + n] = (v & ((1 << (8 * n)) - 1)).to_bytes(n, "little")


def obj_text(o):
    return ",".join(str(o[k]) for k in OBJ_ORDER)


def write_record(p, m, player, sets):
    for k, v in sets:
        off, n, _ = FIELDS[k]
        p.wds(m, feld.RECORD + feld.RECORD_SIZE * player + off, v, n)


def read_record(p, m, player):
    r = feld.RECORD + feld.RECORD_SIZE * player
    return {k: p.rds(m, r + o, n, s) for k, (o, n, s) in FIELDS.items()}


def record_text(r):
    stocks = ",".join(str(r["stock%d" % w]) for w in range(18))
    return "%d,%d,%d,%d,%d;%s" % (r["angle"], r["power"], r["dir"], r["energy"], r["weapon"], stocks)


def u129(p):
    return fm.LOAD_SEG + U129


def call_method(p, m, ofs, ptr):
    seg, o = ptr
    m.far_call(u129(p), ofs, args=(seg, o), limit=m.cpu.steps + 5_000_000)
    return m.cpu.R[AX]


# ---------------------------------------------------------------------------------------------------------------
# init: O2:0078(n) for the name k with RandSeed = seed (C1, Random(4) + 1 until in the set of the art)

INITS = [(k, s) for k in range(7) for s in (0x00000000, 0x12345678, 0x9E3779B9, 0xDEADBEEF, 0x00000001, 0x00000010, 0x00000014)]
INIT_HEADER = "nr\tname_index\tname\tseed\tplayer\tobject\trandseed\trandom_n\tvmt\tplan_method"


def run_init(p, k, seed, player=3):
    s = Session(p, players=4)
    s.seed(seed)
    n0 = s.counts["random_n"]
    ptr = create(p, s.m, player, k)
    o = read_obj(s.m, ptr)
    vmt = struct.unpack_from("<H", s.m.mem, feld.lin(ptr[0], ptr[1] + 0x12))[0]
    meth_ofs, meth_seg = struct.unpack_from("<HH", s.m.mem, feld.lin(p.ds(), vmt + 4))
    method = "%04X:%04X" % ((meth_seg - fm.LOAD_SEG) & 0xFFFF, meth_ofs)
    return {"name": name_of(p, s.m, k), "object": o, "randseed": s.seed(), "random_n": s.counts["random_n"] - n0,
            "vmt": vmt, "method": method}


def cmd_init(p, args):
    rows = []
    for i in selected(args, INITS):
        k, seed = INITS[i]
        r = run_init(p, k, seed)
        rows.append("\t".join(str(v) for v in (i, k, r["name"], "%08X" % seed, 3, obj_text(r["object"]),
                                                "%08X" % r["randseed"], r["random_n"], "%04X" % r["vmt"], r["method"])))
        print(rows[-1], flush=True)
    return write_tsv(args, "init.tsv", INIT_HEADER, rows)


# ---------------------------------------------------------------------------------------------------------------
# befehl: 0129:01D0 once (C2). Mr. Stupid of player 1 (2 players); object fields and record fields are set first.

BASE_STOCK = (("stock0", 99), ("stock11", 5))
BEFEHLE = [
    # (object fields, record fields)
    ({"angle": 45, "power": 300, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 0 fire
    ({"angle": 60, "power": 300, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 1 angle up r=1
    ({"angle": 60, "power": 300, "dir": -1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", -1), ("weapon", 0))),  # 2 r=-1
    ({"angle": 30, "power": 300, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 3 down r=1
    ({"angle": 30, "power": 300, "dir": -1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", -1), ("weapon", 0))),  # 4 r=-1
    ({"angle": 45, "power": 100, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 5 power -100
    ({"angle": 45, "power": 250, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 6 power -10
    ({"angle": 45, "power": 295, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 7 power -1
    ({"angle": 45, "power": 200, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 8 diff 100
    ({"angle": 45, "power": 291, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 9 diff 9
    ({"angle": 45, "power": 290, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 10 diff 10
    ({"angle": 45, "power": 800, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 11 power +100
    ({"angle": 45, "power": 315, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 12 power +10
    ({"angle": 45, "power": 302, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 13 power +1
    ({"angle": 45, "power": 300, "dir": -1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 14 direction
    ({"angle": 45, "power": 300, "dir": 1, "weapon": 11}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 15 weapon
    ({"angle": 60, "power": 100, "dir": -1, "weapon": 11}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 16 weapon wins
    ({"angle": 60, "power": 100, "dir": -1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 17 direction wins
    ({"angle": 60, "power": 100, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 18 power wins
    ({"angle": 45, "power": 5000, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 1000), ("dir", 1), ("weapon", 0), ("energy", 100))),  # 19 limit 10 E
    ({"angle": 45, "power": 5000, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0), ("energy", 37))),  # 20 limit 370
    ({"angle": 45, "power": -20, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 0), ("dir", 1), ("weapon", 0))),  # 21 negative -> 0
    ({"angle": 45, "power": 300, "dir": 1, "weapon": 5}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 5), ("stock5", 150))),  # 22 laser limit
    ({"angle": 45, "power": 300, "dir": 1, "weapon": 4}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 23 no stock: 4 -> 0
    ({"angle": 45, "power": 300, "dir": 1, "weapon": 3}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0), ("stock0", 0), ("stock1", 0), ("stock12", 2))),  # 24 wrap -> 12
    ({"angle": 45, "power": 300, "dir": 1, "weapon": 17}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0), ("stock17", 0), ("stock16", 1))),  # 25 17 -> 16
    ({"angle": 90, "power": 300, "dir": 1, "weapon": 0, "plan": 1}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 26 plan kept
    ({"angle": 45, "power": 300, "dir": 1, "weapon": 0, "plan": 1}, (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0))),  # 27 fire clears plan
    ({"angle": 45, "power": 300, "dir": 1, "weapon": 5}, (("angle", 45), ("power", 1000), ("dir", 1), ("weapon", 5), ("stock5", 80), ("energy", 50))),  # 28 laser 80 < 10 E
    ({"angle": 45, "power": 1000, "dir": 1, "weapon": 0}, (("angle", 45), ("power", 0), ("dir", 1), ("weapon", 0), ("energy", 0))),  # 29 energy 0
]
BEFEHL_HEADER = "nr\tobject_before\trecord_before\tcommand\tobject\trecord"


def run_befehl(p, obj, rec):
    s = Session(p, players=2)
    ptr = create(p, s.m, 1, 0)
    write_record(p, s.m, 1, BASE_STOCK + tuple(rec))
    write_obj(s.m, ptr, obj)
    o0, r0 = read_obj(s.m, ptr), read_record(p, s.m, 1)
    cmd = call_method(p, s.m, U129_COMMAND, ptr)
    return o0, r0, cmd, read_obj(s.m, ptr), read_record(p, s.m, 1)


def cmd_befehl(p, args):
    rows = []
    for i in selected(args, BEFEHLE):
        o0, r0, cmd, o, r = run_befehl(p, *BEFEHLE[i])
        rows.append("\t".join(str(v) for v in (i, obj_text(o0), record_text(r0), cmd, obj_text(o), record_text(r))))
        print(rows[-1], flush=True)
    return write_tsv(args, "befehl.tsv", BEFEHL_HEADER, rows)


# ---------------------------------------------------------------------------------------------------------------
# plan: Mr. Stupid's target method once (C3): RandSeed, players N, walls this round DS:47ECh, player, record fields.

PLANS = []
for _seed in (0x12345678, 0x9E3779B9, 0xDEADBEEF, 0x00000000):
    for _wall in range(6):
        PLANS.append((_seed, 4, _wall, 1, ()))
for _player, _n in ((2, 4), (3, 4), (5, 10), (6, 10), (1, 2), (2, 2), (3, 7), (4, 7)):
    PLANS.append((0x12345678, _n, 0, _player, ()))
for _stocks in ((("stock1", 1),), (("stock2", 3),), (("stock1", 1), ("stock3", 2)), (("stock4", 1), ("stock1", 2)),
                (("stock4", 1), ("stock3", 1), ("stock2", 1), ("stock1", 1)), (("stock11", 0),),
                (("stock11", 0), ("stock0", 0), ("stock12", 1)), (("stock5", 500),)):
    PLANS.append((0x12345678, 4, 0, 1, _stocks))
for _energy in (100, 50, 2, 0):
    PLANS.append((0x9E3779B9, 4, 1, 1, (("energy", _energy),)))
    PLANS.append((0x9E3779B9, 4, 0, 1, (("energy", _energy),)))
PLAN_HEADER = "nr\tseed\tplayers\twalls\tplayer\tsets\tcommand\tobject\tpower_after\trandseed\trandom_n\trecord_before"


def run_plan(p, seed, n, walls, player, sets):
    s = Session(p, players=n)
    ptr = create(p, s.m, player, 0)
    write_record(p, s.m, player, BASE_STOCK + (("angle", 45), ("power", 300), ("dir", 1), ("weapon", 0),
                                               ("energy", 100)) + tuple(sets))
    p.wds(s.m, WALLS_ROUND, walls)
    before = read_record(p, s.m, player)
    s.seed(seed)
    n0 = s.counts["random_n"]
    cmd = call_method(p, s.m, U129_STUPID_PLAN, ptr)
    return (cmd, read_obj(s.m, ptr), read_record(p, s.m, player)["power"], s.seed(), s.counts["random_n"] - n0,
            before)


def cmd_plan(p, args):
    rows = []
    for i in selected(args, PLANS):
        seed, n, walls, player, sets = PLANS[i]
        cmd, o, power, rs, rn, before = run_plan(p, seed, n, walls, player, sets)
        rows.append("\t".join(str(v) for v in (i, "%08X" % seed, n, walls, player, sets_text(sets), cmd, obj_text(o),
                                                power, "%08X" % rs, rn, record_text(before))))
        print(rows[-1], flush=True)
    return write_tsv(args, "plan.tsv", PLAN_HEADER, rows)


# ---------------------------------------------------------------------------------------------------------------
# zug: one computer turn. A feld.py case runs to O4:479A (start player chosen); there the intelligences of the
# computer players are created (O2:0078 with the name, RandSeed restored afterwards: in the game they exist before
# the battle), their control type set to 3 and the record fields written; then O4:44A7 runs on through Z1 and the
# turn O7:040C up to O4:4965. Recorded: every command (return of O7:0EF7), the Crt.Delay calls (skipped),
# RandSeed and Random calls since O4:479A, object and record of the shooter, screen and DAC at the end.

class Ctx:
    """Hooks shared by zug, runde and folge: command log, skipped Crt.Delay, INT 33h without mouse buttons."""

    def __init__(self, p, m):
        self.p, self.m = p, m
        self.commands = []
        self.delays = {"n": 0, "ms": 0}
        self.delay_sites = {}
        m.traps[feld.lin(p.ovseg[7], O7_POLL_RETURN)] = self._command
        m.traps[feld.lin(fm.LOAD_SEG + CRT_DELAY[0], CRT_DELAY[1])] = self._delay
        m.int_hooks[0x33] = self._int33

    def _command(self, mm):
        self.commands.append(mm.cpu.R[AX])
        return False

    def _delay(self, mm):
        c = mm.cpu
        ip, cs, ms = c.pop(), c.pop(), c.pop()
        self.delays["n"] += 1
        self.delays["ms"] += ms
        site = site_name(self.p, cs, ip)
        self.delay_sites[site] = self.delay_sites.get(site, 0) + 1
        c.S[CS], c.ip = cs, ip
        return False

    def _int33(self, mm):
        c = mm.cpu
        if c.R[AX] == 3:
            c.R[BX] = 0             # no button
        elif c.R[AX] == 0:
            c.R[AX] = 0
        return True


def site_name(p, cs, ip):
    """Return address as On:ofs (overlay) or SSSS:ofs (segment of the load image)."""
    for n, seg in p.ovseg.items():
        if seg == cs:
            return "O%d:%04X" % (n, ip)
    return "%04X:%04X" % ((cs - fm.LOAD_SEG) & 0xFFFF, ip)


FLAGS = ("cf", "pf", "af", "zf", "sf", "tf", "of", "iflag", "df")


def nested(m, fn):
    """Runs fn (far calls of the host) in the middle of a run and restores the registers and flags afterwards."""
    c = m.cpu
    saved = (list(c.R), list(c.S), c.ip, [getattr(c, f) for f in FLAGS])
    try:
        return fn()
    finally:
        c.R[:], c.S[:], c.ip = saved[0], saved[1], saved[2]
        for f, v in zip(FLAGS, saved[3]):
            setattr(c, f, v)


def make_computers(p, m, computers, sets):
    """computers: {player: name index}; sets [(player, field, value)]. RandSeed is kept."""
    seed = p.rds(m, RANDSEED, 4)
    for player, k in sorted(computers.items()):
        nested(m, lambda: create(p, m, player, k))
        p.wds(m, CONTROL + 2 * player, 3)
    p.wds(m, RANDSEED, seed, 4)
    for player, k, v in sets:
        write_record(p, m, player, ((k, v),))


A = (0x12345678, 2, 0, 0, 0xFFFF, 2, False, False)
B = (0x9E3779B9, 4, 2, 2, 0xFFFF, 1, False, False)
C5 = (0xDEADBEEF, 5, 3, 3, 0xFFFF, 3, False, False)
D = (0x0BADF00D, 3, 1, 0, 0xFFFF, 0, False, False)
E = (0x2468ACE0, 6, 0, 4, 0xFFFF, 4, False, False)

# (case, computers {player: name index}, sets (player, field, value), shooter or None = start player[, options]);
# sound is off (DS:E8B3 = 0) unless the options say so.
ZUEGE = [
    (A, {1: 0, 2: 0}, (), None),                                         # 0 two Mr. Stupid, no wall
    (A, {1: 0, 2: 0}, (), 1),                                            # 1 the other one
    (B, {1: 0, 2: 0, 3: 0, 4: 0}, (), None),                             # 2 wall 2 (random direction, power 5000)
    (B, {3: 0}, (), 3),                                                  # 3 one computer among humans
    (C5, {1: 0, 2: 0, 3: 0, 4: 0, 5: 0}, (), None),                      # 4 five players, wall 3
    (D, {1: 0, 2: 0, 3: 0}, (), None),                                   # 5 wall 1
    (E, {i: 0 for i in range(1, 7)}, (), None),                          # 6 six players, no wall
    (A, {1: 0, 2: 0}, ((1, "stock2", 2), (2, "stock2", 2)), None),       # 7 weapon 2 with stock
    (A, {1: 0, 2: 0}, ((1, "stock4", 1), (2, "stock4", 1)), None),       # 8 weapon 4
    (A, {1: 0, 2: 0}, ((1, "stock1", 0), (2, "stock1", 0)), None),       # 9 no weapon 1..4: Hand Grenade 11
    (A, {1: 0, 2: 0}, ((1, "stock1", 0), (2, "stock1", 0), (1, "stock11", 0), (2, "stock11", 0)), None),  # 10 none
    (A, {1: 0, 2: 0}, ((1, "energy", 7), (2, "energy", 7)), None),       # 11 power limit 10 * energy
    (B, {1: 0, 2: 0, 3: 0, 4: 0}, ((1, "energy", 20), (2, "energy", 20), (3, "energy", 20), (4, "energy", 20)), None),
    # 12 wall: power 5000 cut to 200
    (A, {1: 0, 2: 0}, ((1, "weapon", 5), (1, "stock5", 300), (2, "weapon", 5), (2, "stock5", 300)), None),
    # 13 laser selected: Z1 keeps it, the computer changes the weapon
    (A, {1: 0, 2: 0}, ((1, "weapon", 3), (2, "weapon", 3)), None),       # 14 weapon 3 without stock: Z1 changes it
    (A, {1: 0, 2: 0}, (), None, {"sound": True}),                        # 15 sound on: tones with Crt.Delay(10)
]
ZUG_HEADER = ("nr\tseed\tplayers\twall\tbackground\twind_opt\tcomputers\tsets\tshooter\tstatus\tcommands\tdelays\t"
              "object\trecord\toptions\trandseed_start\trandseed\trandom_n\trandom_real\tscreen\tfield\tdac_set")


def case_from(t):
    seed, n, wall, bg, mask, windopt, inv, nofall = t
    return {"seed": seed, "players": n, "wall": wall, "background": bg, "mask": mask, "wind": windopt,
            "invisible": inv, "no_fall": nofall}


def run_zug(p, case, computers, sets, shooter, opts=None):
    out = {}

    def after(m, counts, snaps):
        c = m.cpu
        p.wds(m, 0xE8B3, 1 if (opts or {}).get("sound") else 0, 1)
        make_computers(p, m, computers, sets)
        player = shooter or p.rds(m, 0x47EE, 1)
        if shooter:
            c.ww(c.S[SS], (c.R[BP] - 2) & 0xFFFF, player)
            p.wds(m, 0x47EE, player, 1)
        if p.rds(m, CONTROL + 2 * player) != 3:
            raise RuntimeError("shooter %d is no computer" % player)
        ctx = Ctx(p, m)
        m.dac_written.clear()
        n0, r0 = counts["random_n"], counts["random_real"]
        out["randseed_start"] = p.rds(m, RANDSEED, 4)
        m.traps[feld.lin(p.ovseg[4], O4_AFTER_TURN)] = lambda mm: True
        status = "ok"
        try:
            m.run(limit=c.steps + 300_000_000)
        except fm.EmuError as e:
            status = "error %s" % e
        screen = bytes(m.mem[0xA0000:0xA0000 + 64000])
        out.update({
            "player": player, "status": status, "commands": ctx.commands, "delays": ctx.delays,
            "delay_sites": ctx.delay_sites,
            "object": read_obj(m, pointer(p, m, player)), "record": read_record(p, m, player),
            "randseed": p.rds(m, RANDSEED, 4), "random_n": counts["random_n"] - n0,
            "random_real": counts["random_real"] - r0, "screen": screen,
            "dac_set": b"".join(bytes([i]) + bytes(m.dac[3 * i:3 * i + 3]) for i in sorted(m.dac_written)),
        })

    p.run_case(case, after=after)
    return out


def compress(seq):
    out = []
    for v in seq:
        if out and out[-1][0] == v:
            out[-1][1] += 1
        else:
            out.append([v, 1])
    return ",".join(str(v) if n == 1 else "%sx%d" % (v, n) for v, n in out) or "-"


def cmd_zug(p, args):
    rows = []
    for i in selected(args, ZUEGE):
        t, computers, sets, shooter = ZUEGE[i][:4]
        opts = ZUEGE[i][4] if len(ZUEGE[i]) > 4 else {}
        case = case_from(t)
        o = run_zug(p, case, computers, sets, shooter, opts)
        rows.append("\t".join(str(v) for v in (
            i, "%08X" % case["seed"], case["players"], case["wall"], case["background"], case["wind"],
            " ".join("%d:%d" % kv for kv in sorted(computers.items())), sets_text(sets), o["player"], o["status"],
            compress(o["commands"]), "%d/%d" % (o["delays"]["n"], o["delays"]["ms"]), obj_text(o["object"]),
            record_text(o["record"]), ",".join(sorted(opts)) or "-", "%08X" % o["randseed_start"], "%08X" % o["randseed"], o["random_n"],
            o["random_real"], sha(o["screen"]), sha(tod.field_crop(o["screen"])), sha(o["dac_set"]),
            " ".join("%s=%d" % kv for kv in sorted(o["delay_sites"].items())) or "-")))
        print(rows[-1], flush=True)
    return write_tsv(args, "zug.tsv", ZUG_HEADER, rows)


# ---------------------------------------------------------------------------------------------------------------
# runde / folge: whole rounds with computers. As zug, but O4:44A7 runs to its end: computer turns run O7:040C, human
# turns are skipped at O4:4960 with the scripted result (angle, power, weapon) as tod.py does. Checkpoints as tod.py
# (turn, post, death, bolt, next, end). folge goes on through the game sequence O3:7847 (rating O3:5AEF answered with
# Enter, shop O3:0E1F with Esc for humans, bonus, shuffle) into the next round (checkpoints rating, shop, start).

O3_SEQ_SHUFFLED = 0x7876       # after the shuffle O3:2417 (feld.py sets the seed there in the first game)
O3_AFTER_RATING, O3_AFTER_SHOP = 0x7984, 0x79B2
O3_RATING, O3_SHOP = 0x5AEF, 0x0E1F
GAMES, GAME_NO, ALL_COMPUTER, SAVE_DIALOG, LOADED, AUTOSAVE = 0xE8A6, 0x47E2, 0x4812, 0x4816, 0x4817, 0x4818
KEY_ENTER, KEY_ESC = 0x1C0D, 0x011B
SHORT = ("x", "y", "energy", "alive", "score", "shots", "turns", "roundsum", "weapon", "angle", "power", "dir")


class Stop(Exception):
    pass


def run_battle(p, case, spec):
    """spec: computers {player: name}, sets [(player, field, value)], turns [(angle, power, weapon)] for humans,
    games (1: up to the end of the round, 2: up to the end of the next round), sound, compubuy, limit."""
    out = {"checkpoints": [], "turns": [], "waits": [], "status": "ok"}

    def after(m, counts, snaps):
        c = m.cpu
        ds = p.ds()
        n = case["players"]
        del m.traps[feld.lin(p.ovseg[3], O3_SEQ_SHUFFLED)]     # feld.py: set the seed only in the first game
        p.wds(m, 0xE8B2, 0, 1)                                  # fly sound off
        p.wds(m, 0xE8B3, 1 if spec.get("sound") else 0, 1)
        if spec.get("compubuy") is not None:
            p.wds(m, COMPU_BUY, 1 if spec["compubuy"] else 0, 1)
        p.wds(m, GAMES, max(spec.get("games", 1), 1))
        for ofs in (SAVE_DIALOG, LOADED, AUTOSAVE):
            p.wds(m, ofs, 0, 1)
        make_computers(p, m, spec["computers"], spec.get("sets", ()))
        # O2:5A2C: DS:4812 = all players are computers (the status screens then have no buttons and do not wait).
        p.wds(m, ALL_COMPUTER, 1 if len(spec["computers"]) == n else 0, 1)
        ctx = Ctx(p, m)
        m.dac_written.clear()
        n0, r0 = counts["random_n"], counts["random_real"]
        humans = list(spec.get("turns", ()))
        state = {"turn": -1, "game": 1, "proc": None, "cmd0": 0}

        def records():
            raw = b""
            short = []
            for i in range(1, n + 1):
                a = feld.lin(ds, feld.RECORD + feld.RECORD_SIZE * i)
                raw += bytes(m.mem[a:a + feld.RECORD_SIZE])
                short.append(read_record(p, m, i))
            return raw, short

        def checkpoint(kind, **extra):
            screen = bytes(m.mem[0xA0000:0xA0000 + 64000])
            dac_set = b"".join(bytes([i]) + bytes(m.dac[3 * i:3 * i + 3]) for i in sorted(m.dac_written))
            raw, short = records()
            log = feld.lin(ds, tod.SHOT_LOG + tod.SHOT_LOG_SIZE)
            objs = []
            for i in range(1, n + 1):
                objs.append(obj_text(read_obj(m, pointer(p, m, i))) if p.rds(m, CONTROL + 2 * i) == 3 else "-")
            cp = {"kind": kind, "game": state["game"], "turn": state["turn"], "randseed": p.rds(m, RANDSEED, 4),
                  "random_n": counts["random_n"] - n0, "random_real": counts["random_real"] - r0,
                  "field": sha(tod.field_crop(screen)), "screen": sha(screen), "dac_set": sha(dac_set),
                  "records_raw": sha(raw), "records": short, "objects": objs,
                  "controls": [p.rds(m, CONTROL + 2 * i) for i in range(1, n + 1)],
                  "shot_log": sha(bytes(m.mem[log:log + tod.SHOT_LOG_SIZE * n])),
                  "pass": p.rds(m, 0x47EA), "to_move": p.rds(m, 0x47EE, 1), "winner": p.rds(m, 0x47E0, signed=True)}
            cp.update(extra)
            out["checkpoints"].append(cp)

        def on_call_turn(mm):
            state["turn"] += 1
            player = mm.cpu.rw(mm.cpu.S[SS], mm.cpu.R[SP])      # argument of O7:040C
            state["player"] = player
            state["seed0"] = p.rds(mm, RANDSEED, 4)
            state["cmd0"] = len(ctx.commands)
            if p.rds(mm, CONTROL + 2 * player) == 3:
                return False
            if not humans:
                raise Stop("turn %d" % state["turn"])
            a, pw, w = humans.pop(0)
            mm.cpu.pop()
            rec = feld.RECORD + feld.RECORD_SIZE * player
            for k, v in (("angle", a), ("power", pw), ("weapon", w)):
                p.wds(mm, rec + FIELDS[k][0], v)
            stock = rec + 0x2E + 2 * w
            p.wds(mm, stock, max(pw if w == 5 else 1, p.rds(mm, stock, signed=True)))
            mm.cpu.ip = O4_AFTER_TURN
            return on_after_turn(mm)

        def on_after_turn(mm):
            player = state["player"]
            cmds = ctx.commands[state["cmd0"]:]
            out["turns"].append({"game": state["game"], "turn": state["turn"], "player": player,
                                 "computer": p.rds(mm, CONTROL + 2 * player) == 3, "commands": compress(cmds),
                                 "seed_before": "%08X" % state["seed0"]})
            checkpoint("turn", player=player)
            return False

        def cp_at(kind):
            def f(mm):
                checkpoint(kind)
                return False
            return f

        def on_return(mm):
            checkpoint("end")
            if state["game"] >= spec.get("games", 1):
                return True
            return False

        def on_start(mm):
            # O4:479A also lies on the way of every next turn (O4:4770); only a new game starts a round here.
            if p.rds(mm, GAME_NO) == state["game"]:
                return False
            state["game"] = p.rds(mm, GAME_NO)
            state["turn"] = -1
            checkpoint("start")
            return False

        def enter(name):
            def f(mm):
                state["proc"] = name
                return False
            return f

        def int16(mm):
            ah = c.R[AX] >> 8
            if ah not in (0x00, 0x01, 0x10, 0x11):
                return False
            key = {"rating": KEY_ENTER, "shop": KEY_ESC}.get(state["proc"])
            if key is None:
                raise RuntimeError("key wait outside rating and shop (%s)" % state["proc"])
            if ah in (0x01, 0x11):
                c.R[AX] = key
                mm.ret_zf(False)
            else:
                c.R[AX] = key
                out["waits"].append({"game": state["game"], "proc": state["proc"]})
            return True

        o3, o4 = p.ovseg[3], p.ovseg[4]
        for ofs, f in ((O4_CALL_TURN, on_call_turn), (O4_AFTER_TURN, on_after_turn), (tod.O4_AFTER_POST, cp_at("post")),
                       (tod.O4_DEATH_DONE, cp_at("death")), (tod.O4_LIGHTNING_DONE, cp_at("bolt")),
                       (tod.O4_NOT_OVER, cp_at("next")), (tod.O4_RETURN, on_return), (O4_START_PLAYER, on_start)):
            m.traps[feld.lin(o4, ofs)] = f
        for ofs, f in ((O3_AFTER_RATING, cp_at("rating")), (O3_AFTER_SHOP, cp_at("shop")),
                       (O3_SEQ_SHUFFLED, cp_at("shuffle")), (O3_RATING, enter("rating")), (O3_SHOP, enter("shop"))):
            m.traps[feld.lin(o3, ofs)] = f
        m.int_hooks[0x16] = int16
        state["game"] = p.rds(m, GAME_NO)
        checkpoint("start")
        out["start"] = {"player": p.rds(m, 0x47EE, 1), "randseed": "%08X" % p.rds(m, RANDSEED, 4),
                        "wind": p.rds(m, 0xE8A2, signed=True), "wall_round": p.rds(m, WALLS_ROUND)}
        try:
            m.run(limit=c.steps + spec.get("limit", 20_000_000_000))
        except Stop as e:
            out["status"] = "exhausted at %s" % e.args[0]
        out["delays"] = dict(ctx.delays)
        out["delay_sites"] = dict(ctx.delay_sites)

    p.run_case(case, after=after)
    return out


def S(case, computers, turns="", sets=(), **kw):
    d = {"computers": computers, "turns": [tuple(int(x) for x in t.split(",")) for t in turns.split(";") if t],
         "turns_text": turns or "-", "sets": [(int(a), b, int(v)) for a, b, v in (x.replace(":", "=").split("=")
                                                                              for x in sets)],
         "sets_text": " ".join(sets) or "-"}
    d.update(kw)
    return case_from(case), d


ALL2 = {1: 0, 2: 0}
RUNDEN = [
    S(A, ALL2),                                                          # 0 two Mr. Stupid, no wall
    S(B, {1: 0, 2: 0, 3: 0, 4: 0}),                                      # 1 four, wall 2
    S(C5, {i: 0 for i in range(1, 6)}),                                  # 2 five, wall 3
    S(D, {1: 0, 2: 0, 3: 0}),                                            # 3 three, wall 1
    S(A, {2: 0}, "45,230,1;45,260,1;45,240,1;45,250,1;45,235,1;45,245,1;45,255,1;45,225,1;45,265,1;45,238,1"),
    # 4 human (player 1) against Mr. Stupid
    S(A, ALL2, sets=("1:energy=10", "2:energy=10")),                     # 5 low energy: power limits, early end
    S(E, {i: 0 for i in range(1, 7)}),                                   # 6 six, no wall, background 4
]
FOLGEN = [
    S(A, ALL2, games=2, compubuy=True),                                  # 0 two Mr. Stupid, two games, computers buy
    S(A, ALL2, games=2, compubuy=False),                                 # 1 without "Computers Can Buy"
    S(D, {1: 0, 2: 0, 3: 0}, games=2, compubuy=True),                    # 2 three, wall 1
    S(A, {2: 0}, "45,230,1;45,260,1;45,240,1;45,250,1;45,235,1;45,245,1;45,255,1;45,225,1;45,265,1;45,238,1;"
                 "45,230,1;45,260,1;45,240,1;45,250,1;45,235,1;45,245,1;45,255,1;45,225,1;45,265,1;45,238,1",
      games=2, compubuy=True),                                           # 3 human and computer
]
CP_HEADER = ("nr\tseed\tplayers\twall\tbackground\twind_opt\tcomputers\tturns\tsets\tgames\tcompubuy\tstatus\tstart\t"
             "delays\tcp\tkind\tgame\tturn\tplayer\tcommands\tpass\tto_move\twinner\trandseed\trandom_n\trandom_real\t"
             "field\tscreen\tdac_set\trecords_raw\tshot_log\tcontrols\tobjects\trecords")


def battle_rows(i, case, spec, o):
    rows = []
    head = (i, "%08X" % case["seed"], case["players"], case["wall"], case["background"], case["wind"],
            " ".join("%d:%d" % kv for kv in sorted(spec["computers"].items())), spec["turns_text"], spec["sets_text"],
            spec.get("games", 1), "-" if spec.get("compubuy") is None else int(spec["compubuy"]), o["status"],
            "%d/%s/%d/%d" % (o["start"]["player"], o["start"]["randseed"], o["start"]["wind"], o["start"]["wall_round"]),
            "%d/%d" % (o["delays"]["n"], o["delays"]["ms"]))
    turns = {(t["game"], t["turn"]): t for t in o["turns"]}
    for k, cp in enumerate(o["checkpoints"]):
        t = turns.get((cp["game"], cp["turn"])) if cp["kind"] == "turn" else None
        rows.append("\t".join(str(v) for v in head + (
            k, cp["kind"], cp["game"], cp["turn"], cp.get("player", "-"), t["commands"] if t else "-", cp["pass"],
            cp["to_move"], cp["winner"], "%08X" % cp["randseed"], cp["random_n"], cp["random_real"], cp["field"],
            cp["screen"], cp["dac_set"], cp["records_raw"], cp["shot_log"], ",".join(str(x) for x in cp["controls"]),
            " ".join(cp["objects"]),
            " ".join("/".join(str(r[f]) for f in SHORT) for r in cp["records"]))))
    return rows


def _battle_job(job):
    gamedata, font, lst, i = job
    p = feld.Probe(gamedata, font)
    case, spec = (RUNDEN if lst == "runde" else FOLGEN)[i]
    return i, run_battle(p, case, spec)


def cmd_battles(p, args, lst, name):
    cases = RUNDEN if lst == "runde" else FOLGEN
    sel = list(selected(args, cases))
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
                      "delays": o["delays"], "delay_sites": o["delay_sites"],
                      "checkpoints": [{k: v for k, v in cp.items()} for cp in o["checkpoints"]]}
        for r in battle_rows(i, case, spec, o):
            rows.append(r)
        last = o["checkpoints"][-1] if o["checkpoints"] else None
        print("%d %s turns %d checkpoints %d last %s %08X" % (i, o["status"], len(o["turns"]), len(o["checkpoints"]),
                                                             last["kind"] if last else "-",
                                                             last["randseed"] if last else 0), flush=True)
    os.makedirs(args.root_out, exist_ok=True)
    with open(os.path.join(args.root_out, name + ".json"), "w") as f:
        json.dump(summary, f, indent=1)
    return write_tsv(args, name + ".tsv", CP_HEADER, rows)


def cmd_runde(p, args):
    return cmd_battles(p, args, "runde", "runde")


def cmd_folge(p, args):
    return cmd_battles(p, args, "folge", "folge")


# ---------------------------------------------------------------------------------------------------------------
# einkauf: far call O3:0E1F after a fresh boot. Computers get a Mr. Stupid object (O2:0078) whose decision +0Eh is
# then overwritten with the case value (the shop reads only +0Eh through 0129:018D); humans leave with Esc.
# Recorded per player: score, spent +17h, stocks of weapons, guidance and defenses; Random calls; key waits.

STOCK_FIELDS = (["stock%d" % w for w in range(18)] + ["herb", "vick"] + ["shield", "inertia", "repulser"])
# (players, computers {player: decision +0Eh}, scores, spent, compubuy, sets (player, field, value))
EINKAEUFE = []
for _buy in (1, 2, 3, 4):
    for _score in (3000, 10000, 25000, 60000, 200000):
        EINKAEUFE.append((2, {1: _buy}, (_score, 0), (0, 0), True, ()))
EINKAEUFE += [
    (2, {1: 1}, (60000, 0), (0, 0), False, ()),                          # 20 without "Computers Can Buy"
    (2, {1: 0}, (60000, 0), (0, 0), True, ()),                           # 21 decision 0: never buys
    (3, {1: 1, 2: 2, 3: 4}, (30000, 30000, 30000), (0, 0, 0), True, ()),  # 22 three computers
    (3, {2: 3}, (30000, 30000, 30000), (0, 0, 0), True, ()),             # 23 computer between humans
    (2, {1: 2}, (60000, 0), (20000, 0), True, ()),                       # 24 money = score - spent
    (2, {1: 4}, (60000, 0), (0, 0), True, ((1, "stock2", 15), (1, "stock3", 9))),  # 25 with stocks
    (2, {1: 1}, (60000, 0), (0, 0), True, ((1, "shield", 500), (1, "herb", 3))),  # 26 with defenses
    (2, {1: 3}, (2000, 0), (0, 0), True, ()),                            # 27 too poor for the shop
    (2, {1: 2}, (1000000, 0), (0, 0), True, ()),                         # 28 very rich
    (2, {1: 3}, (1000000, 0), (0, 0), True, ()),                         # 29
    (2, {1: 4}, (1000000, 0), (0, 0), True, ()),                         # 30
    (2, {1: 1}, (1000000, 0), (0, 0), True, ()),                         # 31
    (2, {1: 2}, (25000, 0), (0, 0), True, ((1, "stock1", 20),)),         # 32 tile 1 at 20 units: not taken
    (2, {1: 2}, (25000, 0), (0, 0), True, ((1, "stock1", 19),)),         # 33 tile 1 at 19 units: taken once
]
SHOP_LIMIT = 15_000_000     # a visit of a computer takes a few million steps; more means the loop of O3:11FE never ends
EINKAUF_HEADER = ("nr\tplayers\tcomputers\tscores\tspent\tcompubuy\tsets\tstatus\twaits\trandom_n\trandom_real\tscreen\tresult"
                  "\tbefore")


def run_einkauf(p, n, computers, scores, spent, compubuy, sets):
    s = Session(p, players=n)
    m = s.m
    for i in range(1, n + 1):
        p.wds(m, CONTROL + 2 * i, 1)
    for player, buy in computers.items():
        ptr = create(p, m, player, 0)
        write_obj(m, ptr, {"buy": buy})
        p.wds(m, CONTROL + 2 * player, 3)
    for i in range(1, n + 1):
        write_record(p, m, i, (("score", scores[i - 1]), ))
        p.wds(m, feld.RECORD + feld.RECORD_SIZE * i + 0x17, spent[i - 1], 4)
    for player, k, v in sets:
        write_record(p, m, player, ((k, v),))
    p.wds(m, COMPU_BUY, 1 if compubuy else 0, 1)
    waits = []
    current = {"player": None}

    def frame(mm):
        current["bp"] = mm.cpu.R[BP]
        return False

    m.traps[feld.lin(p.ovseg[3], 0x0E22)] = frame

    def int16(mm):
        c = mm.cpu
        ah = c.R[AX] >> 8
        if ah not in (0x00, 0x01, 0x10, 0x11):
            return False
        who = c.rw(c.S[SS], (current["bp"] - 0x0C) & 0xFFFF)
        if p.rds(mm, CONTROL + 2 * who) == 3:
            raise RuntimeError("computer %d waits for a key" % who)
        c.R[AX] = KEY_ESC
        if ah in (0x01, 0x11):
            mm.ret_zf(False)
        elif not waits or waits[-1] != who:
            waits.append(who)
        return True

    m.int_hooks[0x16] = int16
    Ctx(p, m)
    before = accounts(p, m, n)
    n0, r0 = s.counts["random_n"], s.counts["random_real"]
    status = "ok"
    try:
        m.far_call(p.ovseg[3], O3_SHOP, limit=m.cpu.steps + SHOP_LIMIT)
    except fm.EmuError as e:
        if not str(e).startswith("step limit"):
            raise
        ds = p.ds()
        who = m.cpu.rw(m.cpu.S[SS], (current["bp"] - 0x0C) & 0xFFFF)
        tiles = []
        for t in range(1, m.mem[feld.lin(ds, 0x3FD8)] + 1):
            a = feld.lin(ds, 0x3BF8 + 32 * t)
            kind = struct.unpack_from("<H", m.mem, a)[0]
            group = struct.unpack_from("<I", m.mem, a + 4)[0]
            qty = struct.unpack_from("<I", m.mem, a + 0x1C)[0]
            if qty:
                tiles.append("%d/%d:%d" % (group, kind, qty))
        status = "hang player %d pending %d selected %s" % (who, p.rds(m, 0x3FDA, 4, True), ",".join(tiles))
    return {"status": status, "waits": waits, "random_n": s.counts["random_n"] - n0,
            "random_real": s.counts["random_real"] - r0, "screen": sha(bytes(m.mem[0xA0000:0xA0000 + 64000])),
            "before": before, "result": accounts(p, m, n)}


def accounts(p, m, n):
    """Per record "i:score/spent/stocks" (weapons 0..17, Herb, Vick, shield, inertia, repulser)."""
    out = []
    for i in range(1, n + 1):
        r = read_record(p, m, i)
        sp = p.rds(m, feld.RECORD + feld.RECORD_SIZE * i + 0x17, 4, signed=True)
        out.append("%d:%d/%d/%s" % (i, r["score"], sp, ",".join(str(r[k]) for k in STOCK_FIELDS)))
    return " ".join(out)


def cmd_einkauf(p, args):
    rows = []
    for i in selected(args, EINKAEUFE):
        n, computers, scores, spent, compubuy, sets = EINKAEUFE[i]
        o = run_einkauf(p, n, computers, scores, spent, compubuy, sets)
        rows.append("\t".join(str(v) for v in (
            i, n, " ".join("%d:%d" % kv for kv in sorted(computers.items())), ",".join(str(x) for x in scores),
            ",".join(str(x) for x in spent), int(compubuy), sets_text(sets), o["status"],
            ",".join(str(w) for w in o["waits"]) or "-", o["random_n"], o["random_real"], o["screen"], o["result"],
            o["before"])))
        print(rows[-1], flush=True)
    return write_tsv(args, "einkauf.tsv", EINKAUF_HEADER, rows)


# ---------------------------------------------------------------------------------------------------------------
# csharp: C# test data (tests/BombRedone.Core.Tests/Computer/ComputerProbeData.cs) from the TSV files of init, befehl,
# plan and einkauf; values only (numbers the game computed), no bytes of the originals.

def read_tsv(args, name):
    with open(os.path.join(args.root_out, name)) as f:
        lines = f.read().splitlines()
    head = lines[0].split("\t")
    return [dict(zip(head, ln.split("\t"))) for ln in lines[1:] if ln]


def cs(s):
    return '"%s"' % s.replace("\\", "\\\\").replace('"', '\\"')


def cmd_csharp(p, args):
    out = ["namespace BombRedone.Core.Tests.Computer;", "", "/// <summary>",
           "/// Generated from analyse/computer/init.tsv, befehl.tsv, plan.tsv and einkauf.tsv (<c>python3 -I",
           "/// tools/reverse-engineering/computer.py init</c>, <c>befehl</c>, <c>plan</c>, <c>einkauf</c>, then <c>csharp</c>); the",
           "/// cases are listed with comments in INITS, BEFEHLE, PLANS and EINKAEUFE of that script. Numbers the game computed, no",
           "/// bytes of the originals.", "/// </summary>",
           "internal static class ComputerProbeData", "{",
           "    /// <summary>nr, kind 1..7, seed, object after O2:0078 (kind,plan,power,angle,dir,weapon,0B,target,decision,player),",
           "    /// RandSeed after, Random calls.</summary>",
           "    public static readonly ComputerProbeTests.InitCase[] Inits =", "    ["]
    for r in read_tsv(args, "init.tsv"):
        out.append("        new(%s, %d, %s, %s, %s, %s)," % (r["nr"], int(r["name_index"]) + 1, cs(r["seed"]), cs(r["object"]),
                                                       cs(r["randseed"]), r["random_n"]))
    out += ["    ];", "", "    /// <summary>nr, object before, record before (angle,power,dir,energy,weapon;stocks), command of U129:01D0,",
            "    /// object after, record after.</summary>",
            "    public static readonly ComputerProbeTests.CommandCase[] Commands =", "    ["]
    for r in read_tsv(args, "befehl.tsv"):
        out.append("        new(%s, %s, %s, %s, %s, %s)," % (r["nr"], cs(r["object_before"]), cs(r["record_before"]), r["command"],
                                                       cs(r["object"]), cs(r["record"])))
    out += ["    ];", "", "    /// <summary>nr, seed, players N, walls of the round, player, record before, command, object after,",
            "    /// power of the record after, RandSeed after, Random calls (Mr. Stupid U129:0578 once).</summary>",
            "    public static readonly ComputerProbeTests.PlanCase[] Plans =", "    ["]
    for r in read_tsv(args, "plan.tsv"):
        out.append("        new(%s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s)," % (
            r["nr"], cs(r["seed"]), r["players"], r["walls"], r["player"], cs(r["record_before"]), r["command"],
            cs(r["object"]), r["power_after"], cs(r["randseed"]), r["random_n"]))
    out += ["    ];", "", "    /// <summary>nr, players, computers (player:decision), Computers Can Buy, status (ok or hang), accounts before and",
            "    /// after O3:0E1F (i:score/spent/weapons 0..17,Herb,Vick,shield,inertia,repulser), for hang the state of the endless",
            "    /// loop (player, selected money DS:3FDA, tiles group/index:bundles).</summary>",
            "    public static readonly ComputerShoppingTests.ShopCase[] Shops =", "    ["]
    for r in read_tsv(args, "einkauf.tsv"):
        hang = r["status"].startswith("hang")
        out.append("        new(%s, %s, %s, %s, %s, %s, %s, %s)," % (
            r["nr"], r["players"], cs(r["computers"]), "true" if r["compubuy"] == "1" else "false",
            cs("hang" if hang else r["status"]), cs(r["before"]), cs(r["result"]), cs(r["status"][5:] if hang else "")))
    out += ["    ];", "}"]
    print("\n".join(out))
    return 0


def cmd_csharp_runden(p, args):
    """C# test data (ComputerRoundProbeData.cs) from zug.tsv, runde.json and folge.json: every computer turn and every
    checkpoint."""
    out = ["namespace BombRedone.Core.Tests.Computer;", "", "/// <summary>",
           "/// Generated from analyse/computer/zug.tsv, runde.json and folge.json (<c>python3 -I tools/reverse-engineering/computer.py",
           "/// zug</c>, <c>runde</c>, <c>folge</c>, then <c>csharp-runden</c>); the cases are listed with comments in ZUEGE, RUNDEN and",
           "/// FOLGEN of that script.",
           "/// Numbers and hashes the game computed, no bytes of the originals.", "/// </summary>",
           "internal static class ComputerRoundProbeData", "{",
           "    public static readonly ComputerRoundProbeTests.TurnCase[] Turns =", "    ["]
    for r in read_tsv(args, "zug.tsv"):
        out.append("        new(%s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s)," % (
            r["nr"], cs(r["seed"]), r["players"], r["wall"], r["background"], r["wind_opt"], cs(r["computers"]),
            cs(r["sets"]), r["shooter"], cs(r["options"]), cs(r["status"]), cs(r["commands"]), cs(r["delays"]),
            cs(r["object"]), cs(r["record"]), cs(r["randseed_start"]), cs(r["randseed"]), cs(r["field"]),
            cs(r["dac_set"])))
    out += ["    ];", "", "    public static readonly ComputerRoundProbeTests.RoundCase[] Rounds =", "    ["]
    with open(os.path.join(args.root_out, "runde.json")) as f:
        runs = json.load(f)
    points = []
    for i, (case, spec) in enumerate(RUNDEN):
        o = runs[str(i)]
        out.append("        new(%d, %s, %d, %d, %d, %d, %s, %s, %s, %s, %s, %d, %d)," % (
            i, cs("%08X" % case["seed"]), case["players"], case["wall"], case["background"], case["wind"],
            cs(" ".join("%d:%d" % kv for kv in sorted(spec["computers"].items()))), cs(spec["turns_text"]),
            cs(spec["sets_text"]), cs(o["status"]), cs("%d/%s" % (o["start"]["player"], o["start"]["randseed"])),
            o["start"]["wind"], o["delays"]["n"]))
        turns = {t["turn"]: t for t in o["turns"]}
        k = 0
        for cp in o["checkpoints"]:
            if cp["kind"] == "start":
                continue
            t = turns.get(cp["turn"]) if cp["kind"] == "turn" else None
            recs = " ".join("/".join(str(r[f]) for f in SHORT) for r in cp["records"])
            points.append("        new(%d, %d, %s, %d, %s, %d, %d, %d, %s, %s, %s, %s, %s)," % (
                i, k, cs(cp["kind"]), cp["turn"], cs(t["commands"] if t else "-"), cp["pass"], cp["to_move"],
                cp["winner"], cs("%08X" % cp["randseed"]), cs(cp["field"]), cs(cp["dac_set"]), cs(cp["shot_log"]),
                cs(recs)))
            k += 1
    out += ["    ];", "", "    public static readonly ComputerRoundProbeTests.RoundPoint[] Points =", "    ["] + points
    out += ["    ];", "", "    /// <summary>Two games of O3:7847 (folge): round, rating, shop, shuffle, round.</summary>",
            "    public static readonly ComputerRoundProbeTests.BattleCase[] Battles =", "    ["]
    with open(os.path.join(args.root_out, "folge.json")) as f:
        runs = json.load(f)
    points = []
    for i, (case, spec) in enumerate(FOLGEN):
        o = runs[str(i)]
        out.append("        new(%d, %s, %d, %d, %d, %d, %s, %s, %s, %s, %s)," % (
            i, cs("%08X" % case["seed"]), case["players"], case["wall"], case["background"], case["wind"],
            cs(" ".join("%d:%d" % kv for kv in sorted(spec["computers"].items()))), cs(spec["turns_text"]),
            "true" if spec.get("compubuy") else "false", cs(o["status"]),
            cs("%d/%s" % (o["start"]["player"], o["start"]["randseed"]))))
        turns = {(t["game"], t["turn"]): t for t in o["turns"]}
        k = 0
        for cp in o["checkpoints"]:
            if cp["kind"] in ("rating", "shop") or (cp["kind"] == "start" and cp["game"] == 1):
                continue
            t = turns.get((cp["game"], cp["turn"])) if cp["kind"] == "turn" else None
            recs = " ".join("/".join(str(r[f]) for f in SHORT) for r in cp["records"])
            points.append("        new(%d, %d, %d, %s, %d, %s, %d, %d, %d, %s, %s, %s, %s, %s)," % (
                i, k, cp["game"], cs(cp["kind"]), cp["turn"], cs(t["commands"] if t else "-"), cp["pass"], cp["to_move"],
                cp["winner"], cs("%08X" % cp["randseed"]), cs(cp["field"]), cs(cp["dac_set"]), cs(cp["shot_log"]),
                cs(recs)))
            k += 1
    out += ["    ];", "", "    public static readonly ComputerRoundProbeTests.BattlePoint[] BattlePoints =", "    ["] + points
    out += ["    ];", "}"]
    print("\n".join(out))
    return 0


# ---------------------------------------------------------------------------------------------------------------
# helpers

def sets_text(sets):
    return " ".join("%s=%d" % kv if len(kv) == 2 else "%d:%s=%d" % kv for kv in sets) or "-"


def selected(args, lst):
    return range(len(lst)) if getattr(args, "only", None) is None else args.only


def write_tsv(args, name, header, rows):
    os.makedirs(args.root_out, exist_ok=True)
    with open(os.path.join(args.root_out, name), "w") as f:
        f.write(header + "\n" + "\n".join(rows) + "\n")
    return 0


def cmd_befunde(p, args):
    ok = True
    for key, (kind, which, s, e) in REGIONS.items():
        if kind == "seg":
            got = sha(p.game.seg_bytes(which)[s:e])
        else:
            got = sha(p.region_bytes(kind, which, s, e))
        if args.print:
            print(key, "%s %s %04X-%04X" % (kind, which, s, e), got)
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
    ap.add_argument("--root-out", default=os.path.join(root, "analyse", "computer"))
    sub = ap.add_subparsers(dest="cmd", required=True)
    b = sub.add_parser("befunde")
    b.add_argument("--print", action="store_true")
    sub.add_parser("all").add_argument("--jobs", type=int, default=1)
    sub.add_parser("csharp")
    sub.add_parser("csharp-runden")
    for name in ("init", "befehl", "plan", "zug", "runde", "folge", "einkauf"):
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
        for f in (cmd_befunde, cmd_init, cmd_befehl, cmd_plan, cmd_zug, cmd_einkauf, cmd_runde, cmd_folge):
            args.print = False
            rc |= f(p, args)
        return rc
    return {"befunde": cmd_befunde, "init": cmd_init, "befehl": cmd_befehl, "plan": cmd_plan,
            "zug": cmd_zug, "runde": cmd_runde, "folge": cmd_folge,
            "einkauf": cmd_einkauf, "csharp": cmd_csharp,
            "csharp-runden": cmd_csharp_runden}[args.cmd](p, args)


if __name__ == "__main__":
    sys.exit(main())
