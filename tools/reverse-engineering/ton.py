#!/usr/bin/env python3
"""Probe for the sound of Tank Wars (spur ton, runde 5, R5-D2 = B): records every call of Crt.Sound (11F8:02C7, Hz),
Crt.NoSound (11F8:02F4) and Crt.Delay (11F8:029C, ms) with its call site, while the original code runs in the emulated
PC of feld_machine.py (cases of feld_schuss.py, tod.py and zug.py), and lists every Sound call of the program with the
option that guards it.

Docs: docs/analyse/ton.md. No bytes of the originals in this script (AGENTS.md section 2.1): code regions are checked
by SHA-256 only; the call sites are found in the own disassembly (runde.py, ndisasm); outputs go to analyse/ton/
(protected, git-ignored). Only bombre.py, runde.py, feld.py, feld_machine.py, feld_cpu.py, feld_schuss.py, tod.py and
zug.py are imported, nothing there is changed.

Usage:
  ton.py [--gamedata DIR] befunde [--print]      code regions (SHA-256) and the claims of ton.md about the call sites
  ton.py [...] verzeichnis                       every Sound call: block, procedure, site, file offset, guard, argument,
                                                 event -> analyse/ton/verzeichnis.tsv (with the hits of folgen.tsv)
  ton.py [...] folgen [--only I ...] [--jobs N]  fixed case list -> analyse/ton/folgen.tsv (one line per case) and
                                                 analyse/ton/folgen/<nr>.txt (the whole command sequence); with
                                                 --only the other lines of folgen.tsv are kept
  ton.py [...] run --case I                      one case of the list, command sequence on stdout
  ton.py [...] csharp                            C# test data (SoundProbeData.cs) from folgen.tsv

The command sequence of a case is the text of its Sound/NoSound/Delay calls in call order, joined by single spaces:
"S<hz>", "N", "D<ms>" (decimal). Its SHA-256 (UTF-8) and its length are what the C# tests compare (part 2 of the spur).
Crt.Delay is skipped (its argument is recorded); Sound and NoSound run unchanged (only port writes).

How the options are set: feld_schuss.py, tod.py and zug.py write opt.Sound (DS:E8B3) and force opt.FlySound (DS:E8B2) to
0 at O4:479A; this probe writes DS:E8B2 again at the entries of the weapons O4:01B7, O4:13D4, O4:3426 for the cases
with fly sound, and DS:E8B3 there and at O7:040C (so it also holds for the turn of zug.py).
"""
import argparse
import collections
import hashlib
import os
import re
import shutil
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import feld  # noqa: E402
import feld_machine as fm  # noqa: E402
import feld_schuss as fs  # noqa: E402
import runde  # noqa: E402
import tod  # noqa: E402
import zug  # noqa: E402
from feld_cpu import CS, SP, SS  # noqa: E402

CRT_SOUND = (0x11F8, 0x02C7)
CRT_NOSOUND = (0x11F8, 0x02F4)
CRT_DELAY = (0x11F8, 0x029C)
OPT_FLY, OPT_SOUND = 0xE8B2, 0xE8B3
WEAPON_ENTRIES = (0x01B7, 0x13D4, 0x3426)   # O4: ballistic, MIRV, laser (runde.md 5.1)
O7_TURN = 0x040C

REGIONS = {
    "Crt Delay, Sound, NoSound": ("seg", 0x11F8, 0x029C, 0x02FB),
    "O4 ganz": ("ovl", 4, 0x0000, None),
    "O5 ganz": ("ovl", 5, 0x0000, None),
    "O6 ganz": ("ovl", 6, 0x0000, None),
    "O7 ganz": ("ovl", 7, 0x0000, None),
}
REGION_HASHES = {
    "Crt Delay, Sound, NoSound": "73ec37c1d93253d05a76894ecfc86decab6a8acb3c9cb94e52c9e35690b553b4",
    "O4 ganz": "637394550667a159ba2778a84a0c399b3947667a40d5dde0c6fff32a9681b1f6",
    "O5 ganz": "986f91e15ffab866347a15555f2c112b94254105b60be4cb25cd57ef61f4f37b",
    "O6 ganz": "d58b9aecd1635788f76a91d32cff5b0cd2d8e8be2be5f163d0ea508211f6d6fb",
    "O7 ganz": "a900de59832fafd75becbb242875c0701013f62bf61718d2470ab5727b30c52a",
}

# Events of the Sound calls: (block, first site, last site) -> event. Every site of verzeichnis must fall into exactly
# one range (checked in befunde). Names follow runde.md, zug.md and feld.md; the tones are listed in ton.md.
EVENTS = [
    ("O4", 0x01F9, 0x02D1, "Abschuss (ballistische Waffen)"),
    ("O4", 0x0C2F, 0x0C2F, "Flugton (ballistisch)"),
    ("O4", 0x1194, 0x11CA, "Schuss oben aus dem Feld (iy < -5000)"),
    ("O4", 0x1B11, 0x1BE9, "Abschuss MIRV"),
    ("O4", 0x24C5, 0x24C5, "Flugton MIRV"),
    ("O4", 0x2C94, 0x2CCA, "MIRV oben aus dem Feld (iy < -5000)"),
    ("O4", 0x371E, 0x3879, "Laser: Aufladen"),
    ("O4", 0x38A1, 0x3979, "Abschuss Laser"),
    ("O4", 0x3D24, 0x40F1, "Laser: Strahl"),
    ("O5", 0x009C, 0x07F7, "Todesbild 0 (O5:001F, Splitter)"),
    ("O5", 0x0A1F, 0x0CAC, "Todesbilder 1 und 3 (O5:0DA0, Teilchen)"),
    ("O5", 0x1C5C, 0x246F, "Todesbild 2 (O5:1BDE, Splitter zugleich)"),
    ("O5", 0x288A, 0x288A, "Todesbild 4 (O5:2662, Erdfontäne)"),
    ("O5", 0x291D, 0x2962, "Todesbild 5 (O5:28DE, Energie)"),
    ("O5", 0x2A02, 0x2A4C, "Todesbild 6 (O5:29A0, Flackern)"),
    ("O6", 0x0305, 0x0305, "Explosion: Ringe"),
    ("O6", 0x03AF, 0x04D7, "Explosion: Palettenläufe"),
    ("O6", 0x090C, 0x0925, "CRI: Sirene (Panzer getroffen)"),
    ("O6", 0x0D42, 0x0D42, "CRI: Gelände"),
    ("O6", 0x0EBF, 0x0F38, "Sonic Blaster"),
    ("O6", 0x140B, 0x140B, "Xplosive Dirt"),
    ("O6", 0x181F, 0x181F, "Blitz"),
    ("O7", 0x0A3E, 0x0A57, "Zug: Winkel"),
    ("O7", 0x0B7F, 0x0B98, "Zug: Kraft"),
    ("O7", 0x0C59, 0x0C6B, "Zug: Laserkraft begrenzt"),
    ("O7", 0x0DDF, 0x0E15, "Zug: Richtung"),
]


def sha(b):
    return hashlib.sha256(b).hexdigest()


def event_of(block, ofs):
    hits = [e for b, lo, hi, e in EVENTS if b == block and lo <= ofs <= hi]
    return hits[0] if len(hits) == 1 else None


# ---------------------------------------------------------------------------------------------------------------------
# Static part: every Sound call with its guard

def _jump(text):
    m = re.match(r"(j\w+) (?:short )?0x([0-9a-f]+)$", text)
    return (m.group(1), int(m.group(2), 16)) if m else None


GUARD_NAME = {"e8b3": "Effect", "e8b2": "Flying"}


def sound_sites(g, tmp):
    """Every far call of Crt.Sound / NoSound / Delay in the code blocks: dicts with block, proc, ofs, file offset, kind,
    guard (options whose 'cmp byte [opt],0' skips the call when 0: jz past the site, or jnz over a jmp past the site) and
    argument (decimal constant or the four instructions before the call)."""
    dis = runde.dis(g, tmp)
    tab = runde.proc_table(g, tmp)
    kinds = {CRT_SOUND: "Sound", CRT_NOSOUND: "NoSound", CRT_DELAY: "Delay"}
    out = []
    for name, (lines, data, f, base) in dis.items():
        starts = list(tab[name][0])
        code = [(o, t) for o, _h, t in lines if o is not None]
        guards = []
        for i, (o, t) in enumerate(code):
            m = re.match(r"cmp byte \[0x(e8b3|e8b2)\],0x0$", t)
            if not m or i + 2 >= len(code):
                continue
            j = _jump(code[i + 1][1])
            if j and j[0] == "jz":
                guards.append((o, j[1], GUARD_NAME[m.group(1)]))
            elif j and j[0] == "jnz" and i + 3 < len(code) and j[1] == code[i + 3][0]:
                j2 = _jump(code[i + 2][1])
                if j2 and j2[0] == "jmp":
                    guards.append((o, j2[1], GUARD_NAME[m.group(1)]))
        for i, (o, t) in enumerate(code):
            k = runde.far_target(t)
            if k not in kinds:
                continue
            p = max([s for s in starts if s <= o], default=0)
            gs = sorted(set(v for c, end, v in guards if p <= c < o < end))
            prev = [x[1] for x in code[max(0, i - 4):i]]
            arg = "-"
            if kinds[k] != "NoSound":
                if len(prev) >= 2 and prev[-1] == "push ax" and re.match(r"mov ax,0x[0-9a-f]+$", prev[-2]):
                    arg = str(int(prev[-2][7:], 16))
                else:
                    arg = " ; ".join(prev)
            out.append({"block": runde.short(name), "proc": p, "ofs": o, "file": f, "fileofs": base + o,
                        "kind": kinds[k], "guard": "+".join(gs) or "-", "arg": arg})
    return out


def cmd_befunde(p, args):
    g = p.game
    ok = True
    for key, (kind, which, s, e) in REGIONS.items():
        data = p.region_bytes(kind, which, s, e if e is not None else 1 << 20)
        got = sha(data)
        if args.print:
            print(key, "%s %s %04X" % (kind, which if kind == "ovl" else "%04X" % which, s), got)
            continue
        good = got == REGION_HASHES[key]
        ok &= good
        print("%-28s %s" % (key, "ok" if good else "ABWEICHUNG %s" % got))
    if args.print:
        return 0
    sites = sound_sites(g, args.tmp)
    snd = [s for s in sites if s["kind"] == "Sound"]
    blocks = collections.Counter(s["block"] for s in snd)
    checks = [
        ("T1", "108 Aufrufe von Crt.Sound, alle in O4-O7 (O4 57, O5 30, O6 11, O7 10); die Bytesuche von bombre.py H4 "
               "fand bis #306 105, weil sie 'mov ax,029Ah' (666 Hz) vor O4:0253, O4:1B6B, O4:38FB als Fernaufruf las",
         len(snd) == 108 and dict(blocks) == {"O4": 57, "O5": 30, "O6": 11, "O7": 10}),
        ("T2", "jeder Sound-Aufruf liegt hinter einer Prüfung von Effect (DS:E8B3)",
         all("Effect" in s["guard"].split("+") for s in snd)),
        ("T3", "genau zwei Sound-Aufrufe hängen zusätzlich an Flying (DS:E8B2): Flugton O4:0C2F und MIRV O4:24C5",
         sorted("%s:%04X" % (s["block"], s["ofs"]) for s in snd if "Flying" in s["guard"]) == ["O4:0C2F", "O4:24C5"]),
        ("T4", "jeder Sound-Aufruf gehört zu genau einem Ereignis (EVENTS)",
         all(event_of(s["block"], s["ofs"]) for s in snd)),
        ("T5", "43 Aufrufe von Crt.NoSound (davon 7 außerhalb O4-O7: U431 5, UC02 2) und 84 von Crt.Delay",
         sum(s["kind"] == "NoSound" for s in sites) == 43
         and sum(s["kind"] == "NoSound" and s["block"] in ("0431", "0C02") for s in sites) == 7
         and sum(s["kind"] == "Delay" for s in sites) == 84),
    ]
    for fid, claim, good in checks:
        ok &= good
        print("%-3s %s %s" % (fid, "OK  " if good else "FEHL", claim))
    return 0 if ok else 1


def load_hits(args):
    path = os.path.join(args.out, "folgen.tsv")
    hits = collections.Counter()
    if os.path.exists(path):
        with open(path, encoding="utf-8") as f:
            head = f.readline().rstrip("\n").split("\t")
            col = head.index("sites")
            for line in f:
                for item in line.rstrip("\n").split("\t")[col].split():
                    if item == "-":
                        continue
                    site, n = item.split("=")
                    hits[site] += int(n)
    return hits


def cmd_verzeichnis(p, args):
    hits = load_hits(args)
    rows = ["block\tproc\tsite\tdatei\tdateioffset\tguard\targ\tevent\thits"]
    for s in sound_sites(p.game, args.tmp):
        if s["kind"] != "Sound":
            continue
        site = "%s:%04X" % (s["block"], s["ofs"])
        rows.append("%s\t%04X\t%s\t%s\t0x%05X\t%s\t%s\t%s\t%d" % (
            s["block"], s["proc"], site, s["file"], s["fileofs"], s["guard"], s["arg"],
            event_of(s["block"], s["ofs"]) or "?", hits.get(site, 0)))
    write(args, "verzeichnis.tsv", rows)
    for r in rows:
        print(r)
    return 0


def write(args, name, rows):
    os.makedirs(args.out, exist_ok=True)
    with open(os.path.join(args.out, name), "w", encoding="utf-8") as f:
        f.write("\n".join(rows) + "\n")


# ---------------------------------------------------------------------------------------------------------------------
# Dynamic part: the command sequence of a case

class ChainTraps(dict):
    """m.traps that keeps the recorder at the Crt entries when another probe sets its own trap there (tod.py and zug.py
    skip Crt.Delay themselves): the recorder runs first, then the other handler."""

    def __init__(self, base, own):
        super().__init__(base)
        self.own = own                      # address -> recorder (called first, never consumes the call)
        self.other = {}
        for a, f in own.items():
            super().__setitem__(a, self._chain(a))

    def _chain(self, a):
        def f(mm):
            self.own[a](mm)
            h = self.other.get(a)
            return h(mm) if h is not None else False
        return f

    def __setitem__(self, a, f):
        if a in self.own:
            self.other[a] = f
        else:
            super().__setitem__(a, f)

    def __delitem__(self, a):
        if a in self.own:
            self.other.pop(a, None)
        else:
            super().__delitem__(a)


class Recorder:
    """Installs itself into every machine the probe boots."""

    def __init__(self, p, sound, fly, tank_y=None):
        self.p, self.sound, self.fly, self.tank_y = p, sound, fly, tank_y
        self.commands = []          # (kind, value, site)
        self._boot = p.boot
        p.boot = self.boot

    def site(self, mm, at):
        ip, cs = struct.unpack_from("<HH", mm.mem, at)
        for n, seg in self.p.ovseg.items():
            if seg == cs:
                return "O%d:%04X" % (n, (ip - 5) & 0xFFFF)
        return "%04X:%04X" % ((cs - fm.LOAD_SEG) & 0xFFFF, (ip - 5) & 0xFFFF)

    def boot(self):
        m = self._boot()
        load = fm.LOAD_SEG

        def stack(mm):
            return feld.lin(mm.cpu.S[SS], mm.cpu.R[SP])

        def on_sound(mm):
            at = stack(mm)
            self.commands.append(("S", struct.unpack_from("<H", mm.mem, at + 4)[0], self.site(mm, at)))

        def on_nosound(mm):
            self.commands.append(("N", 0, self.site(mm, stack(mm))))

        def on_delay(mm):
            at = stack(mm)
            self.commands.append(("D", struct.unpack_from("<H", mm.mem, at + 4)[0], self.site(mm, at)))

        own = {feld.lin(load + CRT_SOUND[0], CRT_SOUND[1]): on_sound,
               feld.lin(load + CRT_NOSOUND[0], CRT_NOSOUND[1]): on_nosound,
               feld.lin(load + CRT_DELAY[0], CRT_DELAY[1]): on_delay}

        def set_options(mm):
            self.p.wds(mm, OPT_FLY, 1 if self.fly else 0, 1)
            self.p.wds(mm, OPT_SOUND, 1 if self.sound else 0, 1)
            if self.tank_y is not None and mm.cpu.S[CS] == self.p.ovseg[4]:
                # shooter = argument of the weapon procedure (far call: return IP, CS, then the word)
                at = feld.lin(mm.cpu.S[SS], mm.cpu.R[SP])
                shooter = struct.unpack_from("<H", mm.mem, at + 4)[0]
                self.p.wds(mm, feld.RECORD + feld.RECORD_SIZE * shooter + 0x11, self.tank_y)

        for e in WEAPON_ENTRIES:
            own[feld.lin(self.p.ovseg[4], e)] = set_options
        own[feld.lin(self.p.ovseg[7], O7_TURN)] = set_options
        traps = ChainTraps(m.traps, own)
        delay = feld.lin(load + CRT_DELAY[0], CRT_DELAY[1])
        traps[delay] = self._skip_delay
        m.traps = traps
        return m

    @staticmethod
    def _skip_delay(mm):
        c = mm.cpu
        ip, cs, _ms = c.pop(), c.pop(), c.pop()
        c.S[CS], c.ip = cs, ip
        return False

    def text(self):
        return " ".join("S%d" % v if k == "S" else "D%d" % v if k == "D" else "N" for k, v, _s in self.commands)


A = fs.A
WALL = fs.wall


def S(case, sound=True, fly=False, note="", tank_y=None, **kw):
    spec = {"shooter": 1, "angle": 45, "power": 262, "weapon": 0, "ss": None, "trail": False, "wind_value": None}
    spec.update(kw)
    return {"kind": "schuss", "case": case, "spec": spec, "sound": sound, "fly": fly, "note": note, "tank_y": tank_y}


def W(i, sound=True, fly=False, note=""):
    return {"kind": "waffe", "index": i, "sound": sound, "fly": fly, "note": note}


def R(i, sound=True, fly=False, note=""):
    return {"kind": "runde", "index": i, "sound": sound, "fly": fly, "note": note}


def Z(i, sound=True, note="", **kw):
    return {"kind": "zug", "index": i, "sound": sound, "fly": False, "note": note, "extra": kw}


def cases():
    t = []
    for w in range(18):                                     # every weapon into the terrain next to tank 2
        t.append(S(A, weapon=w, note="Waffe %d Gelände" % w))
    t.append(S(A, weapon=0, fly=True, note="Lead Ball mit Flugton"))
    t.append(S(A, weapon=1, power=270, note="Baby Missile Volltreffer"))
    for w in (6, 8, 9, 10):
        t.append(S(A, weapon=w, power=270, note="CRI %d auf Panzer 2 (Sirene)" % w))
    # iy < -5000 is out of reach from the field (|vy| <= 30 gives at most 4500 pixels); the shooter stands at y = -4980
    # (record +11h, written at the weapon entry) so that the shot crosses the line.
    t.append(S(A, weapon=0, angle=89, power=300, tank_y=-4980, note="Lead Ball oben aus dem Feld"))
    t.append(S(A, weapon=0, angle=89, power=300, tank_y=-4980, fly=True, note="oben aus dem Feld mit Flugton"))
    t.append(S(A, weapon=7, angle=60, power=300, pattern=0, detonation=0, note="MIRV"))
    t.append(S(A, weapon=7, angle=60, power=300, pattern=0, detonation=0, fly=True, note="MIRV mit Flugton"))
    t.append(S(A, weapon=7, angle=89, power=300, pattern=0, detonation=2, tank_y=-4980, note="MIRV oben aus dem Feld"))
    t.append(S(A, weapon=5, angle=4, power=500, note="Laser auf Panzer 2"))
    t.append(S(A, weapon=5, angle=3, power=500, note="Laser durch das Gelände"))
    t.append(S(A, weapon=5, angle=4, power=500, defense={2: (50, 0, 0)}, note="Laser auf Schild"))
    t.append(S(WALL(2), weapon=5, angle=30, power=900, note="Laser Elastic"))
    t.append(S(A, weapon=0, sound=False, fly=True, note="Lead Ball, Ton aus, Flugton an"))
    t.append(S(A, weapon=1, sound=False, note="Baby Missile ohne Ton"))
    for k in range(7):                                      # every death picture with sound (tod.py rounds 8..12 and more)
        t.append(R(1 + k, note="Todesbild %d" % k))
    t.append(R(17, note="Blitz"))
    t.append(R(18, note="Blitz tötet"))
    t.append(R(1, sound=False, note="Todesbild 0 ohne Ton"))
    t.append(Z(39, note="Winkel, Richtung"))
    t.append(Z(3, note="Kraft"))
    t.append(Z(16, note="Laserkraft begrenzt"))
    t.append(Z(8, note="Winkel über 90"))
    t.append(Z(10, note="Richtung"))
    t.append(Z(3, sound=False, note="Kraft ohne Ton"))
    return t


CASES = cases()


def run(p, c):
    rec = Recorder(p, c["sound"], c["fly"], c.get("tank_y"))
    try:
        if c["kind"] in ("schuss", "waffe"):
            if c["kind"] == "waffe":
                case_t, spec = fs.WEAPON_SHOTS[c["index"]]
            else:
                case_t, spec = c["case"], c["spec"]
            case = dict(zip(("seed", "players", "wall", "background", "mask", "wind", "invisible", "no_fall"), case_t))
            shot = dict(spec)
            shot["sound"] = c["sound"]
            post = None if shot.get("post") is None else {"crumble": shot["post"]}
            _r, out = fs.run_shot(p, case, shot, post=post)
            after = out.get("post") or out["after"]
            seed = after["randseed"]
            status = "ok"
        elif c["kind"] == "runde":
            case_t, rnd = tod.ROUNDS[c["index"]]
            case = dict(zip(("seed", "players", "wall", "background", "mask", "wind", "invisible", "no_fall"), case_t))
            rnd = dict(rnd)
            if "pass_" in rnd:
                rnd["pass"] = rnd.pop("pass_")
            rnd["sound"] = c["sound"]
            out = tod.run_round(p, case, rnd)
            seed = out["checkpoints"][-1]["randseed"] if out["checkpoints"] else 0
            status = out["status"]
        else:
            case, turn = zug.turn_from(zug.TURNS[c["index"]])
            turn["sound"] = c["sound"]
            _r, out = zug.run_turn(p, case, turn)
            seed = out["randseed"]
            status = out["status"]
    finally:
        p.boot = rec._boot
    return rec, seed, status


HEADER = "nr\tkind\tindex\tsound\tfly\tnote\tstatus\tcommands\tsha\trandseed\tsites"


def row(p, i):
    c = CASES[i]
    rec, seed, status = run(p, c)
    text = rec.text()
    sites = collections.Counter(s for k, _v, s in rec.commands if k == "S")
    idx = c.get("index", "-")
    return text, "\t".join(str(x) for x in (
        i, c["kind"], idx, int(c["sound"]), int(c["fly"]), c["note"], status, len(rec.commands),
        sha(text.encode()), "%08X" % seed, " ".join("%s=%d" % kv for kv in sorted(sites.items())) or "-"))


_worker = {}


def _job(job):
    gamedata, font, i = job
    if "p" not in _worker:
        _worker["p"] = feld.Probe(gamedata, font)
    return i, row(_worker["p"], i)


def cmd_folgen(p, args):
    selected = list(range(len(CASES))) if args.only is None else args.only
    res = {}
    print(HEADER)
    if args.jobs > 1:
        import multiprocessing
        with multiprocessing.Pool(args.jobs) as pool:
            for i, r in pool.imap_unordered(_job, [(args.gamedata, p.font, i) for i in selected]):
                res[i] = r
                print(r[1], flush=True)
    else:
        for i in selected:
            res[i] = row(p, i)
            print(res[i][1], flush=True)
    os.makedirs(os.path.join(args.out, "folgen"), exist_ok=True)
    for i, (text, _r) in res.items():
        with open(os.path.join(args.out, "folgen", "%02d.txt" % i), "w") as f:
            f.write(text + "\n")
    rows = {}
    path = os.path.join(args.out, "folgen.tsv")
    if args.only is not None and os.path.exists(path):
        with open(path, encoding="utf-8") as f:
            for line in f.read().splitlines()[1:]:
                rows[int(line.split("\t")[0])] = line
    rows.update({i: r for i, (_t, r) in res.items()})
    if all(i in rows for i in range(len(CASES))):
        write(args, "folgen.tsv", [HEADER] + [rows[i] for i in range(len(CASES))])
    return 0


def cmd_csharp(p, args):
    """analyse/ton/folgen.tsv -> tests/BombRedone.Core.Tests/Sound/SoundProbeData.cs (numbers and hashes only)."""
    root = os.path.normpath(os.path.join(HERE, "..", ".."))
    with open(os.path.join(args.out, "folgen.tsv"), encoding="utf-8") as f:
        head = f.readline().rstrip("\n").split("\t")
        rows = [dict(zip(head, line.rstrip("\n").split("\t"))) for line in f if line.strip()]
    lines = []
    for r in rows:
        c = CASES[int(r["nr"])]
        shot = "null"
        if c["kind"] == "schuss":
            sp = c["spec"]
            defense = " ".join("%d:%d,%d,%d" % ((k,) + v) for k, v in sorted((sp.get("defense") or {}).items()))
            shot = 'new(0x%08X, %d, %d, %d, %d, %s, %s, %d, %d, %d, %d, %d, %d, %s, %s)' % (
                c["case"][0], c["case"][1], c["case"][2], c["case"][3], c["case"][5], str(c["case"][6]).lower(),
                str(c["case"][7]).lower(), sp["shooter"], sp["angle"], sp["power"], sp["weapon"], sp.get("pattern", 0),
                sp.get("detonation", 0), '"%s"' % defense if defense else "null",
                "null" if c.get("tank_y") is None else str(c["tank_y"]))
        lines.append('        new(%s, "%s", %s, %s, %s, "%s", %s, "%s", "%s", %s),' % (
            r["nr"], c["kind"], -1 if r["index"] == "-" else r["index"], str(c["sound"]).lower(), str(c["fly"]).lower(),
            c["note"], r["commands"], r["sha"], r["randseed"], shot))
    text = """namespace BombRedone.Core.Tests.Sound;

/// <summary>
/// Generated from analyse/ton/folgen.tsv (<c>python3 -I tools/reverse-engineering/ton.py folgen</c>, then <c>csharp</c>); the
/// cases are listed in cases() of that script. Numbers and hashes only, no bytes of the originals.
/// </summary>
internal static class SoundProbeData
{
    public static readonly SoundProbeTests.SoundCase[] All =
    [
%s
    ];
}
""" % "\n".join(lines)
    out = os.path.join(root, "tests", "BombRedone.Core.Tests", "Sound", "SoundProbeData.cs")
    os.makedirs(os.path.dirname(out), exist_ok=True)
    with open(out, "w", encoding="utf-8") as f:
        f.write(text)
    print(out)
    return 0


def cmd_run(p, args):
    rec, seed, status = run(p, CASES[args.case])
    print("status %s, RandSeed %08X, %d Befehle" % (status, seed, len(rec.commands)))
    for k, v, s in rec.commands:
        print("%s\t%s\t%s" % (s, k, "" if k == "N" else v))
    return 0


def main():
    root = os.path.normpath(os.path.join(HERE, "..", ".."))
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--gamedata", default=os.path.join(root, "gamedata"))
    ap.add_argument("--font", default=os.path.expanduser("~/referenz/schriften/dosbox-0.74-3-vga-8x8.bin"))
    ap.add_argument("--out", default=os.path.join(root, "analyse", "ton"))
    sub = ap.add_subparsers(dest="cmd", required=True)
    b = sub.add_parser("befunde")
    b.add_argument("--print", action="store_true")
    sub.add_parser("verzeichnis")
    f = sub.add_parser("folgen")
    f.add_argument("--only", type=int, nargs="*")
    f.add_argument("--jobs", type=int, default=1)
    r = sub.add_parser("run")
    r.add_argument("--case", type=int, required=True)
    sub.add_parser("csharp", help="folgen.tsv -> tests/BombRedone.Core.Tests/Sound/SoundProbeData.cs")
    args = ap.parse_args()
    args.tmp = os.path.join(args.out, ".tmp")
    font = None
    if os.path.exists(args.font):
        with open(args.font, "rb") as fh:
            font = fh.read()
    p = feld.Probe(args.gamedata, font)
    p.font = font
    try:
        return {"befunde": cmd_befunde, "verzeichnis": cmd_verzeichnis, "folgen": cmd_folgen, "run": cmd_run,
                "csharp": cmd_csharp}[args.cmd](
            p, args)
    finally:
        shutil.rmtree(args.tmp, ignore_errors=True)


if __name__ == "__main__":
    sys.exit(main())
