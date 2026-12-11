#!/usr/bin/env python3
"""Probe for saving and loading (spur speichern, runde 4): runs the original code of the autosave/save O3:3B54, the
load O3:3FE4, the dialogs "SAVE GAME" O3:46DE and "Select Game to Load:" O3:4D97, the boss key 0C02:00BC and the game
sequence O3:7847 after a load in the emulated PC of feld_machine.py and records files, state, RandSeed and screens.

Docs: docs/analyse/speichern.md, docs/formate/spielstand.md. The script holds no bytes of the originals (AGENTS.md
section 2.1): code regions are checked by SHA-256 only; outputs go to analyse/speichern/ (protected, git-ignored).
feld.py, feld_machine.py and folge.py are imported, nothing there is changed.

Usage:
  speichern.py [--gamedata DIR] befunde [--print]   check the code regions the probe relies on
  speichern.py [...] cases [--only I ...]           fixed case list -> analyse/speichern/cases.json, one line per case
  speichern.py [...] stand <datei.TWS>              load one saved game in the original code and save it again;
                                                    prints the state after the load and whether the file comes back
                                                    byte for byte (nothing is written)
  speichern.py [...] csharp                         C# test data (SaveProbeData.cs) from cases.json on stdout

Files: a virtual directory per case (name -> bytes) answers DOS create, open, close, delete and find first/next for
names ending in .TWS; saved games of the reference clone (~/referenz/original/spielstaende) are read from there and
only enter the virtual directory, nothing is written to disk except cases.json.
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
from feld_cpu import AX, BX, CX, DX, SI, CS, DS, SS, SP, BP  # noqa: E402

RECORD, RECORD_SIZE = feld.RECORD, feld.RECORD_SIZE
TEAM, TEAM_SIZE = folge.TEAM, folge.TEAM_SIZE
CONTROL, INTEL = folge.CONTROL, folge.INTEL
NUM_PLAYERS, GAME_NO, GAMES = folge.NUM_PLAYERS, folge.GAME_NO, folge.GAMES
SAVE_DIALOG, LOADED, AUTOSAVE, AUTOSAVE_NAME = 0x4816, 0x4817, 0x4818, 0x4822
O3_SAVE, O3_LOAD, O3_DIALOG, O3_LOAD_DIALOG, O3_SEQUENCE = 0x3B54, 0x3FE4, 0x46DE, 0x4D97, 0x7847
BOSS_SEG, BOSS_PROC = 0x0C02, 0x00BC
MAX_AVAIL = (0x12CE, 0x02B8)
HALT = (0x12CE, 0x00E9)
IN_OUT_RES = 0x3AD4       # System.InOutRes
STR_SEG = 0xE700          # free memory for string arguments
KEYS = 0x452A             # held keys: DS:452A + scancode (+100h for E0 keys), set by the keyboard ISR 0C48:0008
SCAN = {"Esc": 0x01, "Enter": 0x1C, "Space": 0x39, "Left": 0x4B, "Right": 0x4D, "KpEnter": 0x11C,
        "Left2": 0x14B, "Right2": 0x14D, "F10": 0x44}
# BIOS keys for Crt.KeyPressed/ReadKey (INT 16h word: scancode, ASCII)
KEYS_BIOS = {"Enter": 0x1C0D, "Esc": 0x011B, "Space": 0x3920, "Back": 0x0E08}
for _ch, _sc in zip("QWERTYUIOP", range(0x10, 0x1A)):
    KEYS_BIOS[_ch] = (_sc << 8) | ord(_ch.lower())
for _ch, _sc in zip("ASDFGHJKL", range(0x1E, 0x27)):
    KEYS_BIOS[_ch] = (_sc << 8) | ord(_ch.lower())
for _ch, _sc in zip("ZXCVBNM", range(0x2C, 0x33)):
    KEYS_BIOS[_ch] = (_sc << 8) | ord(_ch.lower())
for _ch, _sc in zip("1234567890", range(0x02, 0x0C)):
    KEYS_BIOS[_ch] = (_sc << 8) | ord(_ch)
# Poll sites of the held-key waits: (overlay "O3" or segment, offset) -> ("step", name) or ("release", scancodes)
STEP_SITES = {
    ("O3", 0x5128): ("step", "load dialog"),
    ("O3", 0x517E): ("release", (0x4D,)),
    ("O3", 0x5185): ("release", (0x14D,)),
    ("O3", 0x51E1): ("release", (0x4B,)),
    ("O3", 0x51E8): ("release", (0x14B,)),
    (BOSS_SEG, 0x0203): ("step", "boss"),
}


class Exhausted(Exception):
    pass

# Globals of a saved game in file order (docs/formate/spielstand.md): (DS offset, size)
GLOBALS = [(0x47D8, 2), (0x47DA, 2), (0x47E2, 2), (0x47E4, 2), (0x47E6, 2), (0x47E8, 2), (0x47EA, 2), (0x47EC, 2),
           (0x47EE, 1), (0x4812, 1), (0x4814, 1), (0x4815, 1), (0xE8A2, 2), (0xE8A4, 2), (0xE8A6, 2), (0xE8A8, 2),
           (0xE8AA, 2), (0xE8AC, 2), (0xE8AE, 2), (0xE8B2, 1), (0xE8B3, 1), (0xE8B4, 1), (0xE8B5, 1), (0xE8B8, 1),
           (0xE8BA, 1), (0xE8BC, 1)]
INTEL_SIZE = 0x14

REGIONS = {
    "O3 Sichern": (3, 0x3B54, 0x3FE4),
    "O3 Laden": (3, 0x3FE4, 0x46DE),
    "O3 Dialog SAVE GAME": (3, 0x46DE, 0x4D97),
    "O3 Dialog Laden": (3, 0x4D97, 0x5443),
    "O3 Spielfolge": (3, 0x7847, 0x7A7D),
}
SEG_REGIONS = {
    "0C02 Boss-Taste": (0x0C02, 0x00BC, 0x044B),
}
REGION_HASHES = {
    "O3 Sichern": "1e3f575bb127a954ae75c51506be60496ef24dfae4889be24e94564105bc44a5",
    "O3 Laden": "04a34ab28a700c11ec6ce4f6e5aabe21e37914915e2b98993dac5832ebe3d2c9",
    "O3 Dialog SAVE GAME": "e0afb768d7eb1a357c2645a4195eb0a83cfd1a72040b4e01fa77372acabb6ac3",
    "O3 Dialog Laden": "00ddf7feec1b74fc57b98ba9d40a54184cce84944af1764c73933627f83c042c",
    "O3 Spielfolge": "963e1ecc39a0d113a02cf01561db5780c20702d0880ecd93630540a927acb342",
    "0C02 Boss-Taste": "ef5e7b3e2930d0b4d27ea0b54639ac72fddb95e795443b17f4478ec2a73369ec",
}


def sha(b):
    return hashlib.sha256(bytes(b)).hexdigest()


def lin(seg, ofs):
    return feld.lin(seg, ofs)


class Files:
    """Virtual directory for *.TWS: answers INT 21h before feld_machine does."""

    def __init__(self, m, files, vanish=()):
        self.m = m
        self.dir = {k.upper(): bytes(v) for k, v in (files or {}).items()}
        # names FindFirst/FindNext list but Reset does not find (file removed between the list and the open)
        self.vanish = [n.upper() + ".TWS" for n in vanish]
        self.handles = {}
        self.events = []
        self.finds = []
        self.cwd = "BOMB"          # current directory without drive and leading backslash, as GetDir/INT 21h 47h
        m.int_hooks[0x21] = self.int21

    @staticmethod
    def base(name):
        return name.replace("/", "\\").split("\\")[-1].upper()

    def ours(self, name):
        return self.base(name).endswith(".TWS") or self.base(name) == "*.TWS"

    def int21(self, m):
        c = m.cpu
        ah, al = c.R[AX] >> 8, c.R[AX] & 0xFF
        if ah in (0x3C, 0x3D, 0x41, 0x4E):
            name = m.asciiz(c.S[DS], c.R[DX])
            if not self.ours(name):
                return False
            key = self.base(name)
            if ah == 0x3C:
                h = m.next_handle
                m.next_handle += 1
                m.files[h] = [bytearray(), 0, key]
                self.handles[h] = key
                self.events.append({"op": "create", "name": name})
                c.R[AX] = h
                m.ret_cf(False)
            elif ah == 0x3D:
                if key not in self.dir:
                    self.events.append({"op": "open-missing", "name": name})
                    c.R[AX] = 2
                    m.ret_cf(True)
                else:
                    h = m.next_handle
                    m.next_handle += 1
                    m.files[h] = [bytearray(self.dir[key]), 0, key]
                    self.handles[h] = key
                    self.events.append({"op": "open", "name": name})
                    c.R[AX] = h
                    m.ret_cf(False)
            elif ah == 0x41:
                existed = self.dir.pop(key, None) is not None
                self.events.append({"op": "delete", "name": name, "existed": existed})
                if existed:
                    m.ret_cf(False)
                else:
                    c.R[AX] = 2
                    m.ret_cf(True)
            else:
                import fnmatch
                pat = key
                self.finds = [k for k in list(self.dir) + self.vanish if fnmatch.fnmatchcase(k, pat)]   # directory order
                self.events.append({"op": "find", "pattern": name, "names": list(self.finds)})
                self.find_next(m)
            return True
        if ah == 0x3B:
            path = m.asciiz(c.S[DS], c.R[DX]).replace("/", "\\")
            if len(path) >= 2 and path[1] == ":":
                path = path[2:]
            self.cwd = path.strip("\\") if path.startswith("\\") else "\\".join(x for x in (self.cwd, path) if x)
            self.events.append({"op": "chdir", "name": path, "cwd": self.cwd})
            m.ret_cf(False)
            return True
        if ah == 0x47:
            a = m.lin(c.S[DS], c.R[SI])
            raw = self.cwd.upper().encode("latin-1")
            m.mem[a:a + len(raw) + 1] = raw + b"\x00"
            m.ret_cf(False)
            return True
        if ah == 0x4F and self.finds is not None:
            self.find_next(m)
            return True
        if ah == 0x3E and c.R[BX] in self.handles:
            h = c.R[BX]
            key = self.handles.pop(h)
            f = m.files.pop(h, None)
            if f is not None:
                data = bytes(f[0])
                if self.dir.get(key) != data:
                    self.events.append({"op": "write", "name": key, "size": len(data), "sha": sha(data), "data": data.hex()})
                self.dir[key] = data
            m.ret_cf(False)
            return True
        return False

    def find_next(self, m):
        c = m.cpu
        if not self.finds:
            c.R[AX] = 0x12
            m.ret_cf(True)
            return
        name = self.finds.pop(0)
        a = m.lin(*m.dta)
        rec = bytearray(43)
        rec[0x15] = 0x20
        struct.pack_into("<HHI", rec, 0x16, 0, 0x1821, len(self.dir.get(name, b"")))
        nm = name.encode()[:12]
        rec[0x1E:0x1E + len(nm)] = nm
        m.mem[a:a + 43] = rec
        c.R[AX] = 0
        m.ret_cf(False)


class Speichern:
    def __init__(self, probe):
        self.p = probe
        self.f = folge.Folge(probe)

    # ---- memory helpers ----
    def rds(self, m, ofs, size=2, signed=False):
        return self.p.rds(m, ofs, size, signed)

    def wds(self, m, ofs, value, size=2):
        self.p.wds(m, ofs, value, size)

    def dsbytes(self, m, ofs, n):
        a = lin(self.p.ds(), ofs)
        return bytes(m.mem[a:a + n])

    def put_string(self, m, text, slot=0):
        raw = text.encode("latin-1")
        a = lin(STR_SEG, 0x100 * slot)
        m.mem[a:a + 1 + len(raw)] = bytes([len(raw)]) + raw
        return (STR_SEG, 0x100 * slot)

    def state(self, m):
        """Everything a saved game holds, read from memory, plus the intelligence objects (all 14h bytes)."""
        n = self.rds(m, NUM_PLAYERS)
        g = {"%04X" % ofs: self.rds(m, ofs, size) for ofs, size in GLOBALS}
        recs = []
        for i in range(1, min(n, 10) + 1):
            raw = self.dsbytes(m, RECORD + RECORD_SIZE * i, RECORD_SIZE)
            ctrl = self.rds(m, CONTROL + 2 * i)
            ptr = self.rds(m, INTEL + 4 * i, 4)
            intel = None
            if ptr:
                a = lin(ptr >> 16, ptr & 0xFFFF)
                intel = bytes(m.mem[a:a + INTEL_SIZE]).hex()
            recs.append({"raw": raw.hex(), "control": ctrl, "intel": intel,
                         "name": raw[2:2 + min(raw[1], 13)].decode("latin-1")})
        return {"globals": g, "records": recs, "teams": self.dsbytes(m, TEAM, 11 * TEAM_SIZE).hex(),
                "randseed": "%08X" % self.rds(m, feld.RANDSEED, 4)}

    def instrument(self, m, keys, events):
        """Counts Random calls, answers INT 16h from the key list, logs each wait with a hash of the screen."""
        c = m.cpu
        load = fm.LOAD_SEG
        st = {"random_n": 0, "random_real": 0, "waiting": False, "key": None, "halt": None}

        def count(k):
            def f(mm):
                st[k] += 1
                return False
            return f

        m.traps[lin(load + feld.RANDOM_N[0], feld.RANDOM_N[1])] = count("random_n")
        m.traps[lin(load + feld.RANDOM_REAL[0], feld.RANDOM_REAL[1])] = count("random_real")

        def int16(mm):
            ah = c.R[AX] >> 8
            if ah not in (0x00, 0x01, 0x10, 0x11):
                return False
            if not st["waiting"]:
                if not keys:
                    if ah in (0x01, 0x11):
                        mm.ret_zf(True)
                        st["idle"] = st.get("idle", 0) + 1
                        if st["idle"] > 200000:
                            raise RuntimeError("endless key poll without keys")
                        return True
                    raise RuntimeError("wait without a key")
                st["waiting"] = True
                k = keys.pop(0)
                st["key"] = k
                events.append({"event": "wait", "key": "%04X" % k,
                               "screen": sha(mm.mem[0xA0000:0xA0000 + 64000]),
                               "text": sha(mm.mem[0xB8000:0xB8000 + 4000]),
                               "dac": sha(mm.dac), "random_n": st["random_n"]})
            if ah in (0x01, 0x11):
                c.R[AX] = st["key"]
                mm.ret_zf(False)
            else:
                c.R[AX] = st["key"]
                st["waiting"] = False
            return True

        m.int_hooks[0x16] = int16

        def halt(mm):
            st["halt"] = c.R[AX]
            return True

        m.traps[lin(load + HALT[0], HALT[1])] = halt
        return st


    # ---- poll sites of the held-key waits (DS:452A + scancode) ----
    def install_steps(self, m, steps, polls):
        """Held-key input like zug.py: a step sets the held keys at each poll site; release loops let go."""
        p = self.p
        st = {"used": 0}

        def set_keys(keys):
            for sc in range(0x200):
                m.mem[lin(p.ds(), KEYS + sc)] = 1 if sc in keys else 0

        def step(name):
            def f(mm):
                polls.append({"site": name, "screen": sha(mm.mem[0xA0000:0xA0000 + 64000]),
                              "text": sha(mm.mem[0xB8000:0xB8000 + 4000])})
                if st["used"] >= len(steps):
                    raise Exhausted(name)
                keys = steps[st["used"]]
                st["used"] += 1
                set_keys({SCAN[k] for k in keys})
                return False
            return f

        def release(what):
            def f(mm):
                for sc in what:
                    m.mem[lin(p.ds(), KEYS + sc)] = 0
                return False
            return f

        for (where, ofs), (kind, arg) in STEP_SITES.items():
            seg = p.ovseg[3] if where == "O3" else fm.LOAD_SEG + where
            m.traps[lin(seg, ofs)] = step(arg) if kind == "step" else release(arg)
        return st

    # ---- cases ----
    def boot_with(self, case, files):
        p = self.p
        m = p.boot()
        # The boot of feld.py leaves InOutRes (DS:3AD4) at 5 from a refused DOS call; in the real game it is 0 here,
        # and with it set every Write to Output (boss key text) would be skipped.
        self.wds(m, IN_OUT_RES, 0)
        fs = Files(m, files, case.get("vanish", ()))
        if "stand" in case:
            seg, ofs = self.put_string(m, "STAND", 1)
            fs.dir["STAND.TWS"] = files[case["stand_key"]]
            self.wds(m, feld.RANDSEED, case.get("load_seed", 0x12345678), 4)
            m.far_call(p.ovseg[3], O3_LOAD, args=(seg, ofs), limit=m.cpu.steps + 50_000_000)
            del fs.dir["STAND.TWS"]
            fs.events.clear()
        for ofs, size, v in case.get("set", []):
            self.wds(m, ofs, v, size)
        if "name" in case:
            raw = case["name"].encode("latin-1")
            a = lin(p.ds(), AUTOSAVE_NAME)
            m.mem[a:a + 1 + len(raw)] = bytes([len(raw)]) + raw
        return m, fs

    def run(self, case, saves):
        p = self.p
        files = {}
        for vname, k in case.get("files", {}).items():
            files[vname.upper() + ".TWS"] = SYNTHETIC[k] if k in SYNTHETIC else saves[k]
        if "stand" in case:
            case = dict(case, stand_key="__STAND__")
            files["__STAND__"] = saves[case["stand"]]
        m, fs = self.boot_with(case, files)
        self.fs = fs
        files.pop("__STAND__", None)
        fs.dir.pop("__STAND__", None)
        c = m.cpu
        events, polls = [], []
        keys = [KEYS_BIOS[k] if isinstance(k, str) else k for k in case.get("keys", [])]
        st = self.instrument(m, keys, events)
        steps = [set(s.split("+")) if s else set() for s in case.get("steps", [])]
        ss = self.install_steps(m, steps, polls)
        if "seed" in case:
            self.wds(m, feld.RANDSEED, case["seed"], 4)
        before = self.state(m)
        kind = case["kind"]
        o3 = p.ovseg[3]
        limit = c.steps + 600_000_000
        result = {"case": {k: v for k, v in case.items() if k != "stand_key"}}
        exhausted = None
        try:
            if kind == "save":
                seg, ofs = self.put_string(m, case["file"])
                m.far_call(o3, O3_SAVE, args=(seg, ofs), limit=limit)
            elif kind == "load":
                seg, ofs = self.put_string(m, case["file"])
                m.far_call(o3, O3_LOAD, args=(seg, ofs), limit=limit)
            elif kind == "dialog":
                m.far_call(o3, O3_DIALOG, limit=limit)
            elif kind == "load_dialog":
                m.far_call(o3, O3_LOAD_DIALOG, limit=limit)
            elif kind == "boss":
                if case.get("short"):
                    def short(mm):
                        ip, cs = mm.cpu.pop(), mm.cpu.pop()
                        mm.cpu.R[AX], mm.cpu.R[DX] = 0x100, 0
                        mm.cpu.S[CS], mm.cpu.ip = cs, ip
                        return False
                    m.traps[lin(fm.LOAD_SEG + MAX_AVAIL[0], MAX_AVAIL[1])] = short
                m.far_call(fm.LOAD_SEG + BOSS_SEG, BOSS_PROC, limit=limit)
            elif kind == "menu":
                # from the boot point (before O2[2], the main menu) on until the game sequence O3:7847 is entered
                entry = {}

                def at_sequence(mm):
                    entry.update(randseed="%08X" % self.rds(mm, feld.RANDSEED, 4), random_n=st["random_n"],
                                 random_real=st["random_real"], state=self.state(mm), name=self.pstring(mm, AUTOSAVE_NAME),
                                 flags=[self.rds(mm, x, 1) for x in (SAVE_DIALOG, LOADED, AUTOSAVE)])
                    return True

                m.traps[lin(o3, O3_SEQUENCE)] = at_sequence
                m.run(limit=limit)
                result["entry"] = entry
                if entry and case.get("rounds") is not None:
                    del m.traps[lin(o3, O3_SEQUENCE)]
                    result["phases"] = self.run_sequence(m, case, st, call=False)
            elif kind == "sequence":
                result["phases"] = self.run_sequence(m, case, st)
            else:
                raise ValueError(kind)
            if case.get("then_save") and st["halt"] is None:
                seg, ofs = self.put_string(m, case["then_save"])
                m.far_call(o3, O3_SAVE, args=(seg, ofs), limit=limit)
        except Exhausted as e:
            exhausted = str(e)
        result["exhausted"] = exhausted
        result["halt"] = st["halt"]
        result["keys_left"] = len(keys)
        result["steps_left"] = len(steps) - ss["used"]
        result["events"] = events
        result["polls"] = polls
        result["files"] = fs.events
        result["dir"] = {k: {"size": len(v), "sha": sha(v)} for k, v in sorted(fs.dir.items())}
        result["written"] = {e["name"]: fs.dir.get(e["name"], b"").hex() for e in fs.events if e["op"] == "write"}
        result["before"] = before
        result["after"] = self.state(m)
        result["name_4822"] = self.pstring(m, AUTOSAVE_NAME)
        result["flags"] = {"4816": self.rds(m, SAVE_DIALOG, 1), "4817": self.rds(m, LOADED, 1),
                           "4818": self.rds(m, AUTOSAVE, 1)}
        result["random_n"] = st["random_n"]
        result["random_real"] = st["random_real"]
        result["screen"] = sha(m.mem[0xA0000:0xA0000 + 64000])
        result["text"] = sha(m.mem[0xB8000:0xB8000 + 4000])
        result["text_rows"] = self.text_rows(m)
        result["stdout"] = bytes(m.stdout).decode("latin-1")
        result["log"] = [x for x in m.log if not x.startswith(("open ", "find ", "int 10 ax=10"))][:50]
        return result

    def pstring(self, m, ofs):
        a = lin(self.p.ds(), ofs)
        return bytes(m.mem[a + 1:a + 1 + m.mem[a]]).decode("latin-1")

    @staticmethod
    def text_rows(m):
        rows = []
        for r in range(25):
            a = 0xB8000 + 160 * r
            t = bytes(m.mem[a:a + 160:2]).decode("latin-1").rstrip(" \x00")
            if t:
                rows.append(t)
        return rows

    def run_sequence(self, m, case, st, call=True):
        """O3:7847 with the round O4[0] replaced by a test double (folge.py); phases with the file events."""
        p = self.p
        o3 = p.ovseg[3]
        results = list(case.get("rounds", []))
        phases = []

        def snap(label):
            def f(mm):
                phases.append({"after": label, "game": self.rds(mm, GAME_NO),
                               "randseed": "%08X" % self.rds(mm, feld.RANDSEED, 4),
                               "random_n": st["random_n"],
                               "flags": [self.rds(mm, x, 1) for x in (SAVE_DIALOG, LOADED, AUTOSAVE)],
                               "order": [self.f.name(mm, i) for i in range(1, self.rds(mm, NUM_PLAYERS) + 1)],
                               "records_sha": sha(self.dsbytes(mm, RECORD + RECORD_SIZE,
                                                               RECORD_SIZE * self.rds(mm, NUM_PLAYERS))),
                               "files": list(self.fs.events)})
                return False
            return f

        def round_stub(mm):
            snap("shuffle")(mm)
            if not results:
                raise Exhausted("round")
            r = results.pop(0)
            n = self.rds(mm, NUM_PLAYERS)
            by_name = {self.f.name(mm, i): i for i in range(1, n + 1)}
            for who, (alive, score, wins) in r["players"].items():
                i = by_name[who]
                self.wds(mm, RECORD + RECORD_SIZE * i + 0x23, alive, 1)
                self.wds(mm, RECORD + RECORD_SIZE * i + 0x13, self.rds(mm, RECORD + RECORD_SIZE * i + 0x13, 4) + score, 4)
                self.wds(mm, RECORD + RECORD_SIZE * i + 0x6A, self.rds(mm, RECORD + RECORD_SIZE * i + 0x6A) + wins)
            self.wds(mm, folge.WINNER_TEAM, r["winner"])
            ip, cs = mm.cpu.pop(), mm.cpu.pop()
            mm.cpu.ip, mm.cpu.S[CS] = ip, cs
            return False

        m.traps[lin(p.ovseg[4], folge.O4_ROUND)] = round_stub
        m.traps[lin(o3, 0x796B)] = snap("enter 796B")
        m.traps[lin(o3, 0x7980)] = snap("autosave")
        m.traps[lin(o3, 0x7984)] = snap("rating")
        m.traps[lin(o3, 0x79A5)] = snap("team")
        m.traps[lin(o3, 0x79B2)] = snap("shop")
        m.traps[lin(o3, 0x7A0D)] = snap("end")
        if call:
            m.far_call(fm.LOAD_SEG + p.game.overlays[2]["stub"], 0x20, limit=m.cpu.steps + 2_000_000_000)
        else:
            m.traps[lin(o3, 0x7A7C)] = lambda mm: True    # retf of O3:7847: stop before the final screen O3[1]
            m.run(limit=m.cpu.steps + 2_000_000_000)
        return phases


def load_saves(path):
    out = {}
    if os.path.isdir(path):
        for f in sorted(os.listdir(path)):
            if f.upper().endswith(".TWS"):
                with open(os.path.join(path, f), "rb") as fh:
                    out[f[:-4]] = fh.read()
    return out


# Synthetic files (no bytes of the originals): a wrong header and a header only.
SYNTHETIC = {"@falsch": b"Kein Spielstand" + bytes(100)}

S0 = 0x12345678
ALL = ["ablauf1-GAME1", "ablauf1-GAME2", "frisch-GAME1", "frisch-GAME2", "s5-1-grundfall", "s5-2-autosave",
       "s5-2-dialog", "s5-3-computer", "s5-4-teams", "s5-5-einkauf", "s5-6-optionen", "s5-7-boss", "s6-3-computer",
       "s6-4-teams"]
# Fixed case list (docs/analyse/speichern.md). "stand" = state loaded before the case (RandSeed 12345678), "set" =
# [DS offset, size, value] written afterwards, "name" = DS:4822, "files" = virtual directory (name -> saved game),
# "keys" = BIOS keys (Crt.ReadKey), "steps" = held keys at the poll sites (STEP_SITES).
CASES = (
    # L: load each saved game in the original code, save it again (bytes equal?), RandSeed after the load
    [{"kind": "load", "files": {"GAME1": s}, "file": "GAME1", "seed": S0, "then_save": "WIEDER"} for s in ALL]
    + [{"kind": "load", "files": {"GAME1": "s6-3-computer"}, "file": "GAME1", "seed": seed, "then_save": "WIEDER"}
       for seed in (0x00000000, 0xDEADBEEF, 0x9E3779B9)]
    + [{"kind": "load", "files": {"GAME1": "s6-4-teams"}, "file": "GAME1", "seed": 0xDEADBEEF, "then_save": "WIEDER"}]
    # D: load dialog "Select Game to Load:" (names sorted, Right/Left wrap round, Enter/Space take)
    + [{"kind": "load_dialog", "seed": S0, "files": {"GAME2": "s5-2-dialog", "GAME1": "s5-1-grundfall",
                                                       "BOSS": "s5-7-boss"}, "steps": steps}
       for steps in (["Enter"], ["Right", "Enter"], ["Left", "Enter"], ["Right", "Right", "Right", "Space"],
                     ["", "Left", "Left", "KpEnter"])]
    + [{"kind": "load_dialog", "seed": S0, "files": {}, "keys": ["Space"]},
       {"kind": "load_dialog", "seed": S0, "files": {"GAME1": "@falsch"}, "steps": ["Enter"], "keys": ["Space"]}]
    # G: dialog "SAVE GAME" (S save, N new name, C cancel, A autosave, Q save and quit)
    + [{"kind": "dialog", "stand": "s5-1-grundfall", "name": "QWERTYUI", "files": {"GAME1": "s5-2-dialog"},
        "keys": ["S"]},
       {"kind": "dialog", "stand": "s5-1-grundfall", "name": "GAME1", "files": {"GAME1": "s5-2-dialog"},
        "keys": ["S"]},
       {"kind": "dialog", "stand": "s5-1-grundfall", "name": "QWERTYUI", "keys": ["A", "C"]},
       {"kind": "dialog", "stand": "s5-1-grundfall", "name": "QWERTYUI", "keys": ["A", "A", "S"]},
       {"kind": "dialog", "stand": "s5-1-grundfall", "name": "QWERTYUI",
        "keys": ["N", "Back", "Back", "Back", "Back", "Back", "X", "Y", "Z", "Enter", "S"]},
       {"kind": "dialog", "stand": "s6-3-computer", "name": "QWERTYUI", "files": {"GAME1": "s5-1-grundfall",
                                                                                 "GAME2": "s5-2-dialog"},
        "keys": ["Q"]}]
    # B: boss key 0C02:00BC (Esc saves BOSS and quits, Space returns; with too little memory the messages)
    + [{"kind": "boss", "stand": "s5-7-boss", "steps": ["", "Esc"]},
       {"kind": "boss", "stand": "s5-7-boss", "steps": ["", "Space"]},
       {"kind": "boss", "stand": "s5-7-boss", "short": True, "steps": ["Space"]},
       {"kind": "boss", "stand": "s6-4-teams", "short": True, "steps": ["Esc"]}]
    # M: main menu "L" -> load dialog -> game sequence O3:7847 (entry state, then the rest of the battle)
    + [{"kind": "menu", "seed": S0, "files": {"GAME4": "s5-5-einkauf"}, "keys": ["L", "Enter", "Esc", "Enter"],
        "steps": ["Enter"], "rounds": [{"winner": 1, "players": {"Player 1": [1, 1500, 1]}}]}]
    + [{"kind": "menu", "seed": S0, "files": {"GAME1": s}, "keys": ["L"], "steps": ["Enter"]}
       for s in ("s5-1-grundfall", "s5-7-boss", "s6-3-computer", "s6-4-teams")]
    # A: autosave in the game sequence (before the rating), save from the rating ("S" -> dialog), end of battle
    + [{"kind": "sequence", "stand": "s5-1-grundfall", "seed": S0, "name": "GAME2",
        "set": [[AUTOSAVE, 1, 1], [GAMES, 2, 2], [GAME_NO, 2, 1]],
        "keys": ["Enter", "Esc", "Esc", "Enter"],
        "rounds": [{"winner": 2, "players": {"Player 2": [1, 1500, 1]}},
                   {"winner": 1, "players": {"Player 1": [1, 2000, 1]}}]},
       {"kind": "sequence", "stand": "s5-1-grundfall", "seed": S0, "name": "QWERTYUI",
        "set": [[GAMES, 2, 2], [GAME_NO, 2, 1]],
        "keys": ["S", "S", "Esc", "Esc", "Enter"],
        "rounds": [{"winner": 2, "players": {"Player 2": [1, 1500, 1]}},
                   {"winner": 1, "players": {"Player 1": [1, 2000, 1]}}]}]
    # A2: autosave with the winner on place 2 after the shuffle (the sort of the rating moves him) and energy below 100
    # (record 1 = Player 1: 50, record 2 = Player 2: 60): binds SP10 (autosave before the sort) and SP12 (energy 100)
    + [{"kind": "sequence", "stand": "s5-1-grundfall", "seed": S0, "name": "GAME2",
        "set": [[AUTOSAVE, 1, 1], [GAMES, 2, 2], [GAME_NO, 2, 1], [RECORD + RECORD_SIZE + 0x21, 2, 50],
                [RECORD + 2 * RECORD_SIZE + 0x21, 2, 60]],
        "keys": ["Enter", "Esc", "Esc", "Enter"],
        "rounds": [{"winner": 1, "players": {"Player 1": [1, 1500, 1]}},
                   {"winner": 2, "players": {"Player 2": [1, 2000, 1]}}]}]
)


def cmd_befunde(p, args):
    ok = True
    for key, (ovl, s, e) in REGIONS.items():
        got = sha(p.region_bytes("ovl", ovl, s, e))
        if args.print:
            print(key, "O%d %04X-%04X" % (ovl, s, e), got)
            continue
        good = got == REGION_HASHES.get(key)
        ok &= good
        print(("ok    " if good else "FEHLT ") + key)
    for key, (seg, s, e) in SEG_REGIONS.items():
        got = sha(p.region_bytes("seg", seg, s, e))
        if args.print:
            print(key, "%04X:%04X-%04X" % (seg, s, e), got)
            continue
        good = got == REGION_HASHES.get(key)
        ok &= good
        print(("ok    " if good else "FEHLT ") + key)
    return 0 if ok else 1


def summary(i, r):
    c = r["case"]
    files = ",".join("%s:%s" % (e["op"], e.get("name", e.get("pattern", ""))) for e in r["files"])
    return "%d\t%s\t%s\t%s\t%s\t%d\t%s\t%s" % (i, c["kind"], c.get("stand", "-"), r["after"]["randseed"],
                                              r["halt"], r["random_n"], r["exhausted"], files)


def cmd_cases(p, args):
    saves = load_saves(args.saves)
    s = Speichern(p)
    out = []
    cases = CASES if not args.case else [json.loads(args.case)]
    for i, case in enumerate(cases):
        if args.only and i not in args.only:
            continue
        if any(k not in saves and k not in SYNTHETIC for k in list(case.get("files", {}).values()) + ([case["stand"]] if "stand" in case else [])):
            print("%d\tübersprungen (Spielstand fehlt)" % i)
            continue
        r = s.run(case, saves)
        r["index"] = i
        out.append(r)
        print(summary(i, r))
        if args.case:
            print(json.dumps({k: r[k] for k in ("files", "polls", "events", "text_rows", "stdout", "halt", "entry", "name_4822", "flags",
                                                "phases", "log", "exhausted", "keys_left", "steps_left")
                              if k in r}, indent=1)[:args.show])
    if not args.case:
        os.makedirs(args.root_out, exist_ok=True)
        path = os.path.join(args.root_out, "cases.json")
        with open(path, "w", encoding="utf-8") as fh:
            json.dump(out, fh, indent=1, sort_keys=True)
        print("%s: %d Fälle" % (path, len(out)), file=sys.stderr)
    return 0


def cmd_stand(p, args):
    with open(args.datei, "rb") as fh:
        data = fh.read()
    s = Speichern(p)
    r = s.run({"kind": "save", "stand": "x", "file": "WIEDER"}, {"x": data})
    back = bytes.fromhex(r["written"].get("WIEDER.TWS", ""))
    st = r["before"]
    print("RandSeed nach dem Laden (Start 12345678): %s" % st["randseed"])
    for k, v in st["globals"].items():
        print("DS:%s = %d" % (k, v))
    for i, rec in enumerate(st["records"], 1):
        print("Satz %d: %-13s Steuerart %d Intelligenz %s" % (i, rec["name"], rec["control"], rec["intel"]))
    print("bytegleich zurückgeschrieben: %s" % ("ja" if back == data else "NEIN"))
    return 0 if back == data else 1


def cmd_csharp(p, args):
    """C# test data (values only, no bytes of the originals) from analyse/speichern/cases.json on stdout."""
    with open(os.path.join(args.root_out, "cases.json"), encoding="utf-8") as fh:
        results = json.load(fh)
    print("namespace BombRedone.Core.Tests.Save;")
    print()
    print("/// <summary>")
    print("/// Generated from analyse/speichern/cases.json (<c>python3 -I tools/reverse-engineering/speichern.py cases</c>, then")
    print("/// <c>speichern.py csharp</c>); the cases are listed in CASES of that script (docs/analyse/speichern.md).")
    print("/// </summary>")
    print("internal static class SaveProbeData")
    print("{")
    print("    /// <summary>Load in the original code: saved game, RandSeed before and after, Random calls, saved again equal.</summary>")
    print("    public static readonly (int Case, string File, uint SeedBefore, uint SeedAfter, int RandomCalls, bool SavedEqual)[] Loads =")
    print("    [")
    saves = load_saves(args.saves)
    for r in results:
        c = r["case"]
        if c["kind"] != "load":
            continue
        stand = c["files"]["GAME1"]
        equal = stand in saves and bytes.fromhex(r["written"]["WIEDER.TWS"]) == saves[stand]
        print('        (%d, "%s", 0x%08X, 0x%s, %d, %s),' % (r["index"], stand, c["seed"], r["after"]["randseed"],
                                                          r["random_n"], "true" if equal else "false"))
    print("    ];")
    print()
    print("    /// <summary>Main menu \"L\" up to the entry of O3:7847: RandSeed at the boot point, at the entry, Random calls, DS:4822.</summary>")
    print("    public static readonly (int Case, string File, uint Seed, uint EntrySeed, int RandomCalls, string Name)[] MenuLoads =")
    print("    [")
    for r in results:
        c = r["case"]
        if c["kind"] != "menu":
            continue
        e = r["entry"]
        print('        (%d, "%s", 0x%08X, 0x%s, %d, "%s"),' % (r["index"], list(c["files"].values())[0], c["seed"],
                                                           e["randseed"], e["random_n"], e["name"]))
    print("    ];")
    print()
    print("    /// <summary>")
    print("    /// Main menu load, then the battle on with the round test double: RandSeed and record order at the round of the next")
    print("    /// game, SHA-256 of the records 1..N (116 bytes each) there.")
    print("    /// </summary>")
    print("    public static readonly (int Case, string File, uint Seed, uint RoundSeed, string Order, string RecordsSha)[] Resumes =")
    print("    [")
    for r in results:
        c = r["case"]
        if c["kind"] != "menu" or not r.get("phases"):
            continue
        ph = next(x for x in r["phases"] if x["after"] == "shuffle")
        print('        (%d, "%s", 0x%08X, 0x%s, "%s", "%s"),' % (r["index"], list(c["files"].values())[0], c["seed"],
                                                             ph["randseed"], ",".join(ph["order"]), ph["records_sha"]))
    print("    ];")
    print()
    print("    /// <summary>File operations of the dialog, sequence and boss cases: op:NAME[:sha-256 of the bytes written], joined by '|'.</summary>")
    print("    public static readonly (int Case, string Kind, string Files, string Name, bool Autosave, int? Halt)[] FileCases =")
    print("    [")
    for r in results:
        c = r["case"]
        if c["kind"] not in ("dialog", "sequence", "boss", "load_dialog"):
            continue
        ops = []
        for e in r["files"]:
            if e["op"] == "write":
                ops.append("write:%s:%s" % (e["name"].upper(), e["sha"]))
            elif e["op"] in ("create", "find", "chdir"):
                continue
            else:
                ops.append("%s:%s" % (e["op"], Files.base(e["name"])))
        print('        (%d, "%s", "%s", "%s", %s, %s),' % (r["index"], c["kind"], "|".join(ops), r["name_4822"],
                                                       "true" if r["flags"]["4818"] else "false",
                                                       "null" if r["halt"] is None else r["halt"]))
    print("    ];")
    print("}")
    return 0

def main():
    root = os.path.normpath(os.path.join(HERE, "..", ".."))
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--gamedata", default=os.path.join(root, "gamedata"))
    ap.add_argument("--font", default=os.path.expanduser("~/referenz/schriften/dosbox-0.74-3-vga-8x8.bin"))
    ap.add_argument("--saves", default=os.path.expanduser("~/referenz/original/spielstaende"))
    ap.add_argument("--root-out", default=os.path.join(root, "analyse", "speichern"))
    sub = ap.add_subparsers(dest="cmd", required=True)
    b = sub.add_parser("befunde")
    b.add_argument("--print", action="store_true")
    k = sub.add_parser("cases")
    k.add_argument("--only", type=int, nargs="*")
    k.add_argument("--case", help="one case as JSON instead of the list (prints details, writes nothing)")
    k.add_argument("--show", type=int, default=6000)
    s = sub.add_parser("stand")
    s.add_argument("datei")
    sub.add_parser("csharp")
    args = ap.parse_args()
    font = None
    if os.path.exists(args.font):
        with open(args.font, "rb") as fh:
            font = fh.read()
    p = feld.Probe(args.gamedata, font)
    return {"befunde": cmd_befunde, "cases": cmd_cases, "stand": cmd_stand, "csharp": cmd_csharp}[args.cmd](p, args)


if __name__ == "__main__":
    sys.exit(main())
