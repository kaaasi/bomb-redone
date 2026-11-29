#!/usr/bin/env python3
"""Probe of the palette rotation (spur bilder-s4-feld, #39, #188, #189): runs the original unit 0C79 ("CYCLER") of
BOMB.EXE in the emulated PC of feld.py and records the DAC entries it writes per interrupt tick.

Docs: docs/analyse/feld.md section 10. The script holds no bytes of the originals (AGENTS.md section 2.1): code
regions are checked by SHA-256 only; outputs go to analyse/feld/rotation/ (protected, git-ignored).

Usage:
  feld_rotation.py [--gamedata DIR] befunde [--print]   check the code regions the probe relies on
  feld_rotation.py [...] run --menu | --seed HEX [--background B] [--players N]
                     [--retrace] [--no-retrace-flag] [--speed S] [--ticks T]
                                                        one case; prints the rotor state and the DAC per tick
  feld_rotation.py [...] hashes [--only I ...]          fixed case list -> TSV (stdout and analyse/feld/rotation/
                                                        hashes.tsv); the C# tests compare against these
  feld_rotation.py [...] entfernen [--retrace] [--speed S]
                                                        removing the rotor (0C79:03A7, #194): state, vector and DAC
                                                        after every step of a fixed sequence (stdout)

How a case runs (all original code):
  1. Boot as feld.py (BOMB.EXE up to the main menu). The rotor installed at 0000:0440 is removed (0C79:03A7), then
     DS:E8C2 (Palette Speed) is set and the rotor installed again with 0C79:0244(PV): handler 0C79:00E3 on INT 0Ah
     (IRQ2, "PV") or on INT 1Ch (timer, "PT").
  2. Menu: far call O2:3B96(0) (background of the main menu, rotor on). Playfield: feld.py run_case up to O4:479A
     (O8:0984 turned the rotor off at its start and on with the values of the background at O8:125B; O8:08F9 may
     have called 0C79:0428).
  3. T times the interrupt the rotor hangs on is raised (INT 1Ch, or INT 0Ah with Input Status 0 = port 3C2h bit 7
     set as a VGA does on the vertical retrace; --no-retrace-flag leaves it clear). After every tick the DAC entries
     30..59 are recorded.
"""
import argparse
import hashlib
import os
import struct
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import feld  # noqa: E402
import feld_machine as fm  # noqa: E402

ROTOR_SEG = 0x0C79
ROTOR_REMOVE = 0x03A7
ROTOR_INSTALL = 0x0244
ROTOR_TURN = 0x0428
O2_MENU_BACKGROUND = 0x3B96
FIRST_ENTRY, LAST_ENTRY = 30, 59

# Rotor variables of unit 0C79 in DS (docs/analyse/feld.md section 10).
STATE = [("first", 0xE8CE, 2), ("span", 0xE8D2, 2), ("enabled", 0xE8D4, 2), ("position", 0xE8DA, 2),
         ("speed", 0xE8DD, 1), ("counter", 0xE8DE, 1), ("forward_flag", 0xE8EC, 1), ("retrace", 0xE8ED, 1)]

REGIONS = {
    "Einheit 0C79 (Rotation)": ("seg", ROTOR_SEG, 0x0000, 0x04E3),
    "O2 Hintergrund Hauptmenue": ("ovl", 2, 0x3B96, 0x3D35),
    "Hauptprogramm Einbau 0C79:0244": ("seg", 0x0000, 0x0435, 0x0445),
}
REGION_HASHES = {
    "Einheit 0C79 (Rotation)": "a8374c9b4fca59c2ec9b64e2e84037a041c34126f52873c862b0be3dddcc6d76",
    "O2 Hintergrund Hauptmenue": "7bcde989af2e6d82a4afbbc5eed9dc8eb16a0158ec6d43b3e3c4d1ac2afba742",
    "Hauptprogramm Einbau 0C79:0244": "ca2d4ae1e50f9b61c1b46809d50f4e66a7edfcc9609b066f97b7f69d7b9a9531",
}


class RotationProbe(feld.Probe):
    def __init__(self, gamedata, font, retrace, speed):
        super().__init__(gamedata, font)
        self.retrace = retrace
        self.speed = speed

    def boot(self):
        m = super().boot()
        load = fm.LOAD_SEG
        m.far_call(load + ROTOR_SEG, ROTOR_REMOVE, limit=m.cpu.steps + 100_000)
        self.wds(m, 0xE8BE, 1 if self.retrace else 0, 1)
        self.wds(m, 0xE8C2, self.speed)
        m.far_call(load + ROTOR_SEG, ROTOR_INSTALL, args=(1 if self.retrace else 0,), limit=m.cpu.steps + 100_000)
        return m

    def state(self, m):
        s = {k: self.rds(m, ofs, size) for k, ofs, size in STATE}
        vector = 0x0A if self.retrace else 0x1C
        ofs, seg = struct.unpack_from("<HH", m.mem, vector * 4)
        s["handler"] = "%04X:%04X" % ((seg - fm.LOAD_SEG) & 0xFFFF, ofs)
        return s

    def ticks(self, m, count, retrace_flag=True):
        """Raise the interrupt of the rotor count times; DAC 30..59 (90 bytes) after every tick."""
        c = m.cpu
        vector = 0x0A if self.retrace else 0x1C
        m.ports[0x3C2] = 0x80 if retrace_flag else 0x00
        rows = []
        for _ in range(count):
            c.S[feld.CS], c.ip = fm.TRAP_SEG, fm.RET_TRAP
            c.interrupt(vector)
            m.run(limit=c.steps + 100_000)
            rows.append(bytes(m.dac[3 * FIRST_ENTRY:3 * (LAST_ENTRY + 1)]))
        return rows


def run(p, case):
    """case: menu (bool), seed, background, players, ticks, retrace_flag -> (state before, state after, rows, dac0)."""
    if case["menu"]:
        m = p.boot()
        m.far_call(p.ovseg[2], O2_MENU_BACKGROUND, args=(0,), limit=m.cpu.steps + 50_000_000)
        before = p.state(m)
        dac0 = bytes(m.dac[3 * FIRST_ENTRY:3 * (LAST_ENTRY + 1)])
        rows = p.ticks(m, case["ticks"], case["retrace_flag"])
        return before, p.state(m), rows, dac0, {}
    out = {}

    def after(m, counts, snaps):
        out["before"] = p.state(m)
        out["dac0"] = bytes(m.dac[3 * FIRST_ENTRY:3 * (LAST_ENTRY + 1)])
        out["rows"] = p.ticks(m, case["ticks"], case["retrace_flag"])
        out["after"] = p.state(m)

    fcase = {"seed": case["seed"], "players": case["players"], "wall": 0, "background": case["background"],
             "mask": 0xFFFF, "wind": 2, "invisible": False, "no_fall": False}
    result, _ = p.run_case(fcase, after=after)
    return out["before"], out["after"], out["rows"], out["dac0"], {"background_drawn": result["background_drawn"]}


def sha(b):
    return hashlib.sha256(b).hexdigest()


def fmt_state(s):
    return " ".join("%s=%s" % (k, s[k]) for k in ("first", "span", "enabled", "position", "speed", "counter",
                                                    "forward_flag", "retrace", "handler"))


def clip(state, rows):
    """Only the entries the rotor writes (first..first + span; Stars 30..49), all 30 when it is off."""
    if state["enabled"] != 1:
        return rows
    n = 3 * (state["span"] + 1)
    return [r[:n] for r in rows]


def window(rows_first, row):
    """Offset of row in the 30 entries of the first DAC (rotation step), or None."""
    triples = [row[3 * i:3 * i + 3] for i in range(30)]
    base = [rows_first[3 * i:3 * i + 3] for i in range(30)]
    for n in (30, 20):
        for k in range(n):
            if all(triples[i] == base[(i + k) % n] for i in range(n)) and triples[n:] == base[n:]:
                return k
    return None


def cmd_befunde(args):
    game = feld.bombre.Game(args.gamedata)
    ok = True
    for key, (kind, which, s, e) in REGIONS.items():
        data = game.overlays[which - 1]["code"][s:e] if kind == "ovl" else game.seg_bytes(which)[s:e]
        got = sha(data)
        if args.print:
            print(key, "%s %s %04X-%04X" % (kind, which, s, e), got)
            continue
        good = got == REGION_HASHES[key]
        ok &= good
        print(("ok    " if good else "FEHLT ") + key)
    return 0 if ok else 1


def cmd_run(args, font):
    case = {"menu": args.menu, "seed": int(args.seed or "0", 16), "background": args.background,
            "players": args.players, "ticks": args.ticks, "retrace_flag": not args.no_retrace_flag}
    p = RotationProbe(args.gamedata, font, args.retrace, args.speed)
    before, after, rows, dac0, extra = run(p, case)
    print("vorher ", fmt_state(before), extra)
    for t, row in enumerate(rows, 1):
        print("Takt %3d Schritt %s %s" % (t, window(dac0, row), row[:12].hex()))
    print("nachher", fmt_state(after))
    print("dac0", sha(clip(before, [dac0])[0]), "takte", sha(b"".join(clip(before, rows))))
    return 0


# Fixed cases (tests/BombRedone.Core.Tests/Graphics/PaletteRotationProbeTests.cs): name, menu, seed, background,
# players, retrace (PV), retrace flag (port 3C2h bit 7), Palette Speed, ticks.
CASES = [
    ("menu-pt-0", True, 0, 0, 2, False, True, 0, 70),
    ("menu-pt-3", True, 0, 0, 2, False, True, 3, 130),
    ("menu-pv-0", True, 0, 0, 2, True, True, 0, 70),
    ("menu-pv-ohne-bit7", True, 0, 0, 2, True, False, 0, 10),
    ("feld-b0", False, 0x12345678, 0, 2, False, True, 0, 10),
    ("feld-b1", False, 0x00000001, 1, 3, False, True, 0, 130),
    ("feld-b2", False, 0x9E3779B9, 2, 4, False, True, 0, 70),
    ("feld-b3", False, 0xDEADBEEF, 3, 5, False, True, 0, 70),
    ("feld-b4", False, 0x0BADF00D, 4, 6, False, True, 0, 70),
    ("feld-b5", False, 0x7FFFFFFF, 5, 7, False, True, 0, 10),
    ("feld-b6", False, 0x80000000, 6, 8, False, True, 0, 70),
    ("feld-b7", False, 0xCAFEBABE, 7, 9, False, True, 0, 70),
    ("feld-b8", False, 0x13579BDF, 8, 10, False, True, 0, 70),
    ("feld-b2-pt-2", False, 0x2468ACE0, 2, 2, False, True, 2, 100),
    ("feld-b1-pt-1", False, 0x2468ACE0, 1, 2, False, True, 1, 130),
    ("feld-b3-pv-0", False, 0xFEDCBA98, 3, 3, True, True, 0, 70),
]


def cmd_hashes(args, font):
    header = "name\tmenu\tseed\tbackground\tplayers\tretrace\tretrace_flag\tspeed\tticks\tbackground_drawn\t" \
             "first\tspan\tenabled\tposition\tspeed_byte\tcounter\tforward_flag\thandler\tdac0\tticks_sha\t" \
             "position_after\tcounter_after\tsteps"
    print(header)
    rows_out = []
    selected = CASES if args.only is None else [CASES[i] for i in args.only]
    for name, menu, seed, bg, n, retrace, flag, speed, ticks in selected:
        p = RotationProbe(args.gamedata, font, retrace, speed)
        case = {"menu": menu, "seed": seed, "background": bg, "players": n, "ticks": ticks, "retrace_flag": flag}
        before, after, rows, dac0, extra = run(p, case)
        steps = ",".join("-" if window(dac0, r) is None else str(window(dac0, r)) for r in rows)
        dac0_c, rows_c = clip(before, [dac0] + rows)[0], clip(before, rows)
        row = "%s\t%d\t%08X\t%d\t%d\t%d\t%d\t%d\t%d\t%s\t%d\t%d\t%d\t%d\t%d\t%d\t%d\t%s\t%s\t%s\t%d\t%d\t%s" % (
            name, menu, seed, bg, n, retrace, flag, speed, ticks,
            ",".join(map(str, extra.get("background_drawn", []))), before["first"], before["span"], before["enabled"],
            before["position"], before["speed"], before["counter"], before["forward_flag"], before["handler"],
            sha(dac0_c), sha(b"".join(rows_c)), after["position"], after["counter"], steps)
        rows_out.append(row)
        print(row, flush=True)
    out = os.path.join(args.root_out, "rotation")
    os.makedirs(out, exist_ok=True)
    with open(os.path.join(out, "hashes.tsv"), "w") as f:
        f.write(header + "\n" + "\n".join(rows_out) + "\n")
    return 0


def cmd_entfernen(args, font):
    """#194: what 0C79:03A7 resets and keeps (PaletteRotationProbeTests.Removing_the_rotor_…).

    Sequence (menu background, Palette Speed S): 7 ticks, 0428 (turn), 4 ticks, 03A7, 5 ticks, 03A7 again, 0244 again,
    5 ticks, 0428. After every step: rotor state, "last" DS:E8D0, buffer pointer DS:E8D6:E8D8, installed DS:E8DC, the
    vector of the rotor (unit-relative when it points into 0C79, else absolute) and whether DAC 30..59 changed since the
    step before.
    """
    p = RotationProbe(args.gamedata, font, args.retrace, args.speed)
    m = p.boot()
    load = fm.LOAD_SEG
    vector = 0x0A if args.retrace else 0x1C
    m.far_call(p.ovseg[2], O2_MENU_BACKGROUND, args=(0,), limit=m.cpu.steps + 50_000_000)
    saved = None
    last_dac = [bytes(m.dac[3 * FIRST_ENTRY:3 * (LAST_ENTRY + 1)])]

    def show(step):
        nonlocal saved
        s = p.state(m)
        ofs, seg = struct.unpack_from("<HH", m.mem, vector * 4)
        if (seg - load) & 0xFFFF != ROTOR_SEG:
            s["handler"] = "abs %04X:%04X" % (seg, ofs)
        saved = (p.rds(m, 0xE8E2), p.rds(m, 0xE8E0))
        dac = bytes(m.dac[3 * FIRST_ENTRY:3 * (LAST_ENTRY + 1)])
        changed = dac != last_dac[0]
        last_dac[0] = dac
        print("%-14s %s last=%d buffer=%04X:%04X installed=%d saved=%04X:%04X dac_changed=%d" % (
            step, fmt_state(s), p.rds(m, 0xE8D0), p.rds(m, 0xE8D8), p.rds(m, 0xE8D6), p.rds(m, 0xE8DC, 1),
            saved[0], saved[1], changed))

    def call(ofs, a=()):
        m.far_call(load + ROTOR_SEG, ofs, args=a, limit=m.cpu.steps + 100_000)

    show("menu")
    p.ticks(m, 7)
    show("7 ticks")
    call(ROTOR_TURN)
    show("0428")
    p.ticks(m, 4)
    show("4 ticks")
    call(ROTOR_REMOVE)
    show("03A7")
    p.ticks(m, 5)
    show("5 ticks")
    call(ROTOR_REMOVE)
    show("03A7 again")
    call(ROTOR_INSTALL, (1 if args.retrace else 0,))
    show("0244 again")
    p.ticks(m, 5)
    show("5 ticks")
    call(ROTOR_TURN)
    show("0428")
    return 0


def main():
    root = os.path.normpath(os.path.join(HERE, "..", ".."))
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--gamedata", default=os.path.join(root, "gamedata"))
    ap.add_argument("--font", default=os.path.expanduser("~/referenz/schriften/dosbox-0.74-3-vga-8x8.bin"))
    ap.add_argument("--root-out", default=os.path.join(root, "analyse", "feld"))
    sub = ap.add_subparsers(dest="cmd", required=True)
    b = sub.add_parser("befunde")
    b.add_argument("--print", action="store_true")
    r = sub.add_parser("run")
    r.add_argument("--menu", action="store_true")
    r.add_argument("--seed")
    r.add_argument("--background", type=int, default=2)
    r.add_argument("--players", type=int, default=2)
    r.add_argument("--retrace", action="store_true", help="PV: rotor on INT 0Ah (IRQ2)")
    r.add_argument("--no-retrace-flag", action="store_true", help="port 3C2h bit 7 clear on INT 0Ah")
    r.add_argument("--speed", type=int, default=0)
    r.add_argument("--ticks", type=int, default=40)
    h = sub.add_parser("hashes")
    h.add_argument("--only", type=int, nargs="*")
    e = sub.add_parser("entfernen")
    e.add_argument("--retrace", action="store_true", help="PV: rotor on INT 0Ah (IRQ2)")
    e.add_argument("--speed", type=int, default=2)
    args = ap.parse_args()
    if args.cmd == "befunde":
        return cmd_befunde(args)
    font = None
    if os.path.exists(args.font):
        with open(args.font, "rb") as f:
            font = f.read()
    return {"run": cmd_run, "hashes": cmd_hashes, "entfernen": cmd_entfernen}[args.cmd](args, font)


if __name__ == "__main__":
    sys.exit(main())
