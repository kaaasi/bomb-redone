#!/usr/bin/env python3
"""Probe for the computer players with sight lines (spur computer-sicht, runde 4, welle 2): Rifleman (0129:0F0A),
Lob & Shoot (0129:14D4) and the two arts whose descriptions were swapped in runde.md section 6.5, Wind Master
(0129:1B60) and Twanger (0129:2200). Runs the original code in the emulated PC of feld_machine.py through
computer.py and records what the target methods compute and draw.

Docs: docs/analyse/computer.md section 10. No bytes of the originals in this script (AGENTS.md section 2.1): code
regions are checked by SHA-256 only; outputs go to analyse/computer/ (protected, git-ignored). Only computer.py,
feld.py, feld_machine.py, feld_cpu.py and tod.py are imported, nothing there is changed.

Usage:
  computer_sicht.py [--gamedata DIR] befunde [--print]  check the code regions the probe relies on
  computer_sicht.py [...] runde [--only I ...] [--jobs N] whole rounds with these arts: checkpoints as computer.py runde
                                                          plus every call of a target method (plans.tsv)
  computer_sicht.py [...] csharp                          C# test data (ComputerSichtProbeData.cs) from sicht.json

Each round writes its checkpoints to analyse/computer/sicht.tsv and its plans to analyse/computer/sicht_plans.tsv;
sicht.json holds both. Every case starts from a fresh boot.
"""
import argparse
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
from feld_cpu import AX, BP, DX, SP, SS  # noqa: E402

# Target methods (VMT +4) per name index k of DS:017C (computer.md section 2).
METHODS = {2: 0x0F0A, 3: 0x14D4, 5: 0x2200, 6: 0x1B60}
METHOD_NAMES = {0x0578: "stupid", 0x06F6: "lobber", 0x0F0A: "rifleman", 0x14D4: "lobshoot", 0x1660: "windless",
                0x1B60: "windmaster", 0x2200: "twanger"}
SYS_MOVE = (0x12CE, 0x0A81)        # System.Move(src, dst, count)
BUFFER = 0xE5BC                    # DS:E5BC far pointer to the save buffer
# Lob & Shoot / Twanger: after the constructor of the helper object, after its target method, after the own 01D0.
HELPER_CREATED = {0x150A: "rifleman", 0x157E: "lobber", 0x2ED9: "rifleman"}
HELPER_PLANNED = (0x153B, 0x15AF, 0x2F0A)
OWN_COMMAND = (0x15E6, 0x2F41, 0x143A, 0x2166)
OBJ_DUMP = 0x2A                    # bytes of Self dumped: fields, VMT pointer, Rifleman values +16h..+29h

REGIONS = {
    "0129 Rifleman": ("seg", 0x0129, 0x0E9C, 0x1466),
    "0129 Lob & Shoot": ("seg", 0x0129, 0x1466, 0x1612),
    "0129 Wind Master": ("seg", 0x0129, 0x1B12, 0x2192),
    "0129 Twanger": ("seg", 0x0129, 0x2192, 0x2F4D),
}
REGION_HASHES = {
    "0129 Rifleman":
        "bd8e128a8beedda776e09fa53b3dbe397149cd6d39dc878dabb1cf4ff82ecee4",
    "0129 Lob & Shoot":
        "79abed3c91983eb9e54ae5c1a972e74ed8e4fc376887032f942f5036d8ceb929",
    "0129 Wind Master":
        "53240c5d673cd26723968ff3b0beb6aa92757b909eab80b0d226046d58390054",
    "0129 Twanger":
        "8048784365e7f8a4d8e5669be0a72e4ef40dc844cb850c89e227611698a3b6f4",
}


def far_ptr(m, lin_addr):
    ofs, seg = struct.unpack_from("<HH", m.mem, lin_addr)
    return seg, ofs


def install(p, m, counts, log):
    """Traps for the target methods, the restore of the screen from the save buffer and the helper objects."""
    ds = p.ds()
    u = fm.LOAD_SEG + 0x0129
    state = {"plan": None}

    def obj_hex(seg, ofs):
        a = feld.lin(seg, ofs)
        return bytes(m.mem[a:a + OBJ_DUMP]).hex()

    def randoms():
        return counts["random_n"], counts["random_real"]

    def on_method(ofs):
        def f(mm):
            c = mm.cpu
            seg_self = c.rw(c.S[SS], (c.R[SP] + 6) & 0xFFFF)
            ofs_self = c.rw(c.S[SS], (c.R[SP] + 4) & 0xFFFF)
            a = feld.lin(seg_self, ofs_self)
            ev = {"method": METHOD_NAMES[ofs], "plan_flag": mm.mem[a + 2], "player": struct.unpack_from("<h", mm.mem, a + 0x10)[0],
                  "randseed": p.rds(mm, cp.RANDSEED, 4), "randoms": randoms(), "object_before": obj_hex(seg_self, ofs_self),
                  "to_move": p.rds(mm, 0x47EE, 1), "events": []}
            if state["plan"] is None or state["plan"].get("done"):
                if ofs not in METHODS.values():
                    return False
                state["plan"] = ev
                if ev["plan_flag"] == 0:     # later calls of the turn only run 01D0
                    log.append(ev)
            else:
                state["plan"]["events"].append({"nested": ev})
            return False
        return f

    def on_move(mm):
        c = mm.cpu
        sp = c.R[SP]
        ss = c.S[SS]
        ret_ip, ret_cs = c.rw(ss, sp), c.rw(ss, (sp + 2) & 0xFFFF)
        if ret_cs != u or state["plan"] is None:
            return False
        count = c.rw(ss, (sp + 4) & 0xFFFF)
        dst = (c.rw(ss, (sp + 8) & 0xFFFF), c.rw(ss, (sp + 6) & 0xFFFF))
        src = (c.rw(ss, (sp + 12) & 0xFFFF), c.rw(ss, (sp + 10) & 0xFFFF))
        buf = far_ptr(mm, feld.lin(ds, BUFFER))
        bp = c.R[BP]
        self_ptr = (c.rw(ss, (bp + 8) & 0xFFFF), c.rw(ss, (bp + 6) & 0xFFFF))
        if count != 0xFA00:
            return False
        if dst == (0xA000, 0) and src == buf:
            screen = bytes(mm.mem[0xA0000:0xA0000 + 64000])
            b = feld.lin(*buf)
            saved = bytes(mm.mem[b:b + 64000])
            diff = [(i, screen[i]) for i in range(64000) if screen[i] != saved[i]]
            state["plan"]["events"].append({
                "restore": "%04X" % ((ret_ip - 5) & 0xFFFF), "pixels": len(diff),
                "pixels_sha": cp.sha(b"".join(struct.pack("<HB", i, v) for i, v in diff)),
                "colors": sorted({v for _, v in diff}), "object": obj_hex(*self_ptr), "randoms": randoms(),
                "randseed": p.rds(mm, cp.RANDSEED, 4)})
        elif src == (0xA000, 0) and dst == buf:
            state["plan"]["events"].append({"save": "%04X" % ((ret_ip - 5) & 0xFFFF)})
        return False

    def on_helper_created(kind):
        def f(mm):
            c = mm.cpu
            if state["plan"] is not None:
                state["plan"]["events"].append({"helper": kind, "randoms": randoms(),
                                                "object": obj_hex(c.R[DX], c.R[AX])})
            return False
        return f

    def on_helper_planned(mm):
        c = mm.cpu
        bp = c.R[BP]
        ss = c.S[SS]
        # Lob & Shoot keeps the helper in [bp-1Eh], Twanger in [bp-34h].
        slot = 0x1E if (c.ip in (0x153B, 0x15AF)) else 0x34
        hp = (c.rw(ss, (bp - slot + 2) & 0xFFFF), c.rw(ss, (bp - slot) & 0xFFFF))
        if state["plan"] is not None:
            state["plan"]["events"].append({"helper_command": c.R[AX], "object": obj_hex(*hp), "randoms": randoms()})
        return False

    def on_own_command(mm):
        c = mm.cpu
        bp = c.R[BP]
        ss = c.S[SS]
        self_ptr = (c.rw(ss, (bp + 8) & 0xFFFF), c.rw(ss, (bp + 6) & 0xFFFF))
        if state["plan"] is not None and not state["plan"].get("done"):
            pl = state["plan"]
            # only the outermost method closes the plan (the helper's own 01D0 lies in the nested call)
            a = feld.lin(*self_ptr)
            if struct.unpack_from("<h", mm.mem, a + 0x10)[0] == pl["player"] and METHODS_AT.get(c.ip) == pl["method"]:
                pl.update({"command": c.R[AX], "object": obj_hex(*self_ptr), "randoms_after": randoms(),
                           "randseed_after": p.rds(mm, cp.RANDSEED, 4), "done": True})
        return False

    for k, ofs in list(METHODS.items()) + [(1, 0x06F6), (0, 0x0578)]:
        m.traps[feld.lin(u, ofs)] = on_method(ofs)
    m.traps[feld.lin(fm.LOAD_SEG + SYS_MOVE[0], SYS_MOVE[1])] = on_move
    for ofs, kind in HELPER_CREATED.items():
        m.traps[feld.lin(u, ofs)] = on_helper_created(kind)
    for ofs in HELPER_PLANNED:
        m.traps[feld.lin(u, ofs)] = on_helper_planned
    for ofs in OWN_COMMAND:
        m.traps[feld.lin(u, ofs)] = on_own_command


# 01D0 return sites of the outermost target methods
METHODS_AT = {0x15E6: "lobshoot", 0x2F41: "twanger", 0x143A: "rifleman", 0x2166: "windmaster"}


class HookedProbe(feld.Probe):
    """feld.Probe whose run_case installs the traps of this script before the continuation of computer.py."""

    def __init__(self, gamedata, font):
        super().__init__(gamedata, font)
        self.plans = []

    def run_case(self, case, after=None):
        def wrapped(m, counts, snaps):
            install(self, m, counts, self.plans)
            return after(m, counts, snaps)
        return super().run_case(case, after=wrapped)


S = cp.S
A, B, C5, D, E = cp.A, cp.B, cp.C5, cp.D, cp.E
R, L, T, W = 2, 3, 5, 6            # name indices: Rifleman, Lob & Shoot, Twanger (2200), Wind Master (1B60)
F = (0x13579BDF, 4, 0, 2, 0xFFFF, 2, False, False)
G = (0x2468ACE0, 6, 2, 4, 0xFFFF, 4, False, False)
H = (0x0BADF00D, 3, 4, 0, 0xFFFF, 0, False, False)  # as D, wall 4 (warp): no wall for the computers
WEAPONS = ("1:stock2=3", "1:stock3=2", "1:stock4=1", "2:stock2=3", "2:stock3=2", "2:stock4=1")

RUNDEN = [
    S(A, {1: R, 2: R}),                                                  # 0 two Rifleman, no wall
    S(B, {1: R, 2: R, 3: R, 4: R}),                                      # 1 four Rifleman, wall 2
    S(C5, {i: R for i in range(1, 6)}),                                  # 2 five Rifleman, wall 3
    S(D, {1: R, 2: R, 3: R}),                                            # 3 three Rifleman, wall 1
    S(E, {i: R for i in range(1, 7)}),                                   # 4 six Rifleman, no wall
    S(A, {1: R, 2: R}, sets=WEAPONS),                                    # 5 Rifleman with weapons 2..4
    S(A, {1: R, 2: R}, sets=("1:stock5=300", "2:stock5=300")),           # 6 Rifleman with laser
    S(F, {1: R, 2: R, 3: R, 4: R}, sets=("1:team=1", "2:team=1", "3:team=2", "4:team=2")),  # 7 teams
    S(A, {2: R}, "45,230,1;45,260,1;45,240,1;45,250,1;45,235,1;45,245,1;45,255,1;45,225,1;45,265,1;45,238,1"),
    # 8 human (player 1) against Rifleman
    S(A, {1: L, 2: L}),                                                  # 9 two Lob & Shoot, no wall (helper Lobber)
    S(B, {1: L, 2: L, 3: L, 4: L}),                                      # 10 four Lob & Shoot, wall 2 (helper Rifleman)
    S(D, {1: L, 2: L, 3: L}),                                            # 11 three Lob & Shoot, wall 1
    S(D, {1: R, 2: L, 3: 0}),                                            # 12 Rifleman, Lob & Shoot, Mr. Stupid
    S(A, {1: T, 2: T}),                                                  # 13 two Twanger, no wall (helper Rifleman)
    S(B, {1: T, 2: T, 3: T, 4: T}),                                      # 14 four Twanger, wall 2
    S(D, {1: T, 2: T, 3: T}),                                            # 15 three Twanger, wall 1
    S(A, {1: W, 2: W}),                                                  # 16 two Wind Master, no wall
    S(B, {1: W, 2: W, 3: W, 4: W}),                                      # 17 four Wind Master, wall 2
    S(B, {1: R, 2: R, 3: R, 4: R}, sets=tuple("%d:stock%d=%d" % (i, w, 4 - w + 1) for i in range(1, 5) for w in (2, 3, 4))),
    # 18 four Rifleman with weapons 2..4: free sight picks by distance
    S(E, {i: R for i in range(1, 7)}, sets=("1:stock2=5", "1:stock4=1", "4:stock3=2", "4:stock4=1", "6:stock2=2")),
    # 19 six Rifleman, some with weapons 2..4
    S(C5, {i: T for i in range(1, 6)}),                                  # 20 five Twanger, wall 3
    S(B, {1: T, 2: T, 3: T, 4: T}, sets=tuple("%d:stock%d=%d" % (i, w, 4 - w + 1) for i in range(1, 5) for w in (2, 3, 4))),
    # 21 four Twanger with weapons 2..4, wall 2
    S(D, {1: T, 2: T, 3: T}, sets=("1:stock5=300", "2:stock5=300", "3:stock5=300")),  # 22 three Twanger with laser, wall 1
    S(G, {i: T for i in range(1, 7)}, sets=("1:team=1", "2:team=1", "3:team=2", "4:team=2", "5:team=3", "6:team=3")),
    # 23 six Twanger in three teams, wall 2
    S(D, {1: R, 2: T, 3: 0}),                                            # 24 Rifleman, Twanger, Mr. Stupid, wall 1
    S(H, {1: R, 2: R, 3: R}),                                            # 25 three Rifleman, wall 4 (warp, #238)
    S(H, {1: L, 2: L, 3: L}),                                            # 26 three Lob & Shoot, wall 4 (helper Lobber, #238)
]


def plan_text(pl):
    ev = []
    for e in pl["events"]:
        if "restore" in e:
            ev.append("restore@%s:%d:%s:%s" % (e["restore"], e["pixels"], e["pixels_sha"][:16],
                                               "/".join(str(x) for x in e["colors"])))
        elif "save" in e:
            ev.append("save@%s" % e["save"])
        elif "helper" in e:
            ev.append("helper:%s:%d+%d:%s" % (e["helper"], e["randoms"][0], e["randoms"][1], e["object"][:40]))
        elif "helper_command" in e:
            ev.append("helpercmd:%d:%s" % (e["helper_command"], e["object"][:40]))
        elif "nested" in e:
            ev.append("nested:%s" % e["nested"]["method"])
    return " ".join(ev) or "-"


PLAN_HEADER = ("nr\tk\tmethod\tplayer\tto_move\tplan_flag\trandseed\trandseed_after\trandom_n\trandom_real\tcommand\t"
               "object_before\tobject\tevents")


def _job(job):
    gamedata, font, i = job
    p = HookedProbe(gamedata, font)
    case, spec = RUNDEN[i]
    o = cp.run_battle(p, case, spec)
    for pl in p.plans:
        pl.pop("done", None)
    o["plans"] = p.plans
    return i, o


def cmd_runde(p, args):
    sel = list(cp.selected(args, RUNDEN))
    jobs = [(p.gamedata, p.font, i) for i in sel]
    if args.jobs > 1:
        with ProcessPoolExecutor(args.jobs) as ex:
            results = dict(ex.map(_job, jobs))
    else:
        results = dict(_job(j) for j in jobs)
    path = os.path.join(args.root_out, "sicht.json")
    summary = {}
    if os.path.exists(path) and args.only is not None:
        with open(path) as f:
            summary = json.load(f)
    rows, prow = [], []
    for i in sel:
        case, spec = RUNDEN[i]
        o = results[i]
        summary[str(i)] = {"status": o["status"], "start": o["start"], "turns": o["turns"], "delays": o["delays"],
                           "checkpoints": o["checkpoints"], "plans": o["plans"]}
        print("%d %s turns %d plans %d last %08X" % (i, o["status"], len(o["turns"]), len(o["plans"]),
                                                    o["checkpoints"][-1]["randseed"]), flush=True)
    for key in sorted(summary, key=int):
        i = int(key)
        case, spec = RUNDEN[i]
        o = summary[key]
        rows += cp.battle_rows(i, case, spec, o)
        for k, pl in enumerate(o["plans"]):
            prow.append("\t".join(str(v) for v in (
                i, k, pl["method"], pl["player"], pl["to_move"], pl["plan_flag"], "%08X" % pl["randseed"],
                "%08X" % pl.get("randseed_after", 0), pl.get("randoms_after", [0, 0])[0] - pl["randoms"][0],
                pl.get("randoms_after", [0, 0])[1] - pl["randoms"][1], pl.get("command", "-"), pl["object_before"][:40],
                pl.get("object", "-")[:84], plan_text(pl))))
    os.makedirs(args.root_out, exist_ok=True)
    with open(path, "w") as f:
        json.dump(summary, f, indent=1)
    cp.write_tsv(args, "sicht_plans.tsv", PLAN_HEADER, prow)
    return cp.write_tsv(args, "sicht.tsv", cp.CP_HEADER, rows)


OBJ_WORDS = (("art", 0x00, 2), ("plan", 0x02, 1), ("power", 0x03, 2), ("angle", 0x05, 2), ("dir", 0x07, 2),
             ("weapon", 0x09, 2), ("b0b", 0x0B, 1), ("target", 0x0C, 2), ("buy", 0x0E, 2), ("player", 0x10, 2))


def obj_fields(hexdump, plan=None):
    b = bytes.fromhex(hexdump)
    v = [int.from_bytes(b[o:o + n], "little", signed=(n == 2)) for _, o, n in OBJ_WORDS]
    if plan is not None:
        v[1] = plan
    return ",".join(str(x) for x in v)


def obj_values(hexdump, n):
    b = bytes.fromhex(hexdump)
    return ",".join(str(int.from_bytes(b[0x16 + 2 * i:0x18 + 2 * i], "little", signed=True)) for i in range(n))


def cmd_csharp(p, args):
    """C# test data (ComputerSichtProbeData.cs) from sicht.json: rounds, checkpoints and plans."""
    with open(os.path.join(args.root_out, "sicht.json")) as f:
        runs = json.load(f)
    out = ["namespace BombRedone.Core.Tests.Computer;", "", "/// <summary>",
           "/// Generated from analyse/computer/sicht.json (<c>python3 -I tools/reverse-engineering/computer_sicht.py runde</c>,",
           "/// then <c>csharp</c>); the cases are listed with comments in RUNDEN of that script. Numbers and hashes the game",
           "/// computed, no bytes of the originals.", "/// </summary>",
           "internal static class ComputerSichtProbeData", "{",
           "    public static readonly ComputerSichtProbeTests.RoundCase[] Rounds =", "    ["]
    points, plans = [], []
    for i, (case, spec) in enumerate(RUNDEN):
        if str(i) not in runs:
            continue
        o = runs[str(i)]
        out.append("        new(%d, %s, %d, %d, %d, %d, %s, %s, %s, %s, %s, %d, %d)," % (
            i, cp.cs("%08X" % case["seed"]), case["players"], case["wall"], case["background"], case["wind"],
            cp.cs(" ".join("%d:%d" % kv for kv in sorted(spec["computers"].items()))), cp.cs(spec["turns_text"]),
            cp.cs(spec["sets_text"]), cp.cs(o["status"]), cp.cs("%d/%s" % (o["start"]["player"], o["start"]["randseed"])),
            o["start"]["wind"], o["delays"]["n"]))
        turns = {t["turn"]: t for t in o["turns"]}
        k = 0
        for c in o["checkpoints"]:
            if c["kind"] == "start":
                continue
            t = turns.get(c["turn"]) if c["kind"] == "turn" else None
            recs = " ".join("/".join(str(r[f]) for f in cp.SHORT) for r in c["records"])
            points.append("        new(%d, %d, %s, %d, %s, %d, %d, %d, %s, %s, %s, %s, %s)," % (
                i, k, cp.cs(c["kind"]), c["turn"], cp.cs(t["commands"] if t else "-"), c["pass"], c["to_move"],
                c["winner"], cp.cs("%08X" % c["randseed"]), cp.cs(c["field"]), cp.cs(c["dac_set"]), cp.cs(c["shot_log"]),
                cp.cs(recs)))
            k += 1
        for k, pl in enumerate(o["plans"]):
            restores = [e for e in pl["events"] if "restore" in e]
            pixels = ";".join("%d:%s" % (e["pixels"], e["pixels_sha"]) for e in restores) or "-"
            plans.append("        new(%d, %d, %s, %d, %s, %s, %s, %s, %s, %s)," % (
                i, k, cp.cs(pl["method"]), pl["player"], cp.cs("%08X" % pl["randseed"]),
                cp.cs("%08X" % pl.get("randseed_after", 0)), cp.cs(obj_fields(pl.get("object", pl["object_before"]), 0)),
                cp.cs(obj_values(pl.get("object", pl["object_before"]), case["players"])), cp.cs(pixels),
                cp.cs(plan_text(pl))))
    out += ["    ];", "", "    public static readonly ComputerSichtProbeTests.RoundPoint[] Points =", "    ["] + points
    out += ["    ];", "", "    /// <summary>Round, index, method, player, RandSeed before and after the plan, object after the first",
            "    /// U129:01D0 (plan flag as 0), values +16h.. per player, restores of the screen (pixels:SHA-256 of address,",
            "    /// colour), events.</summary>",
            "    public static readonly ComputerSichtProbeTests.PlanCase[] Plans =", "    ["] + plans
    out += ["    ];", "}"]
    print("\n".join(out))
    return 0


def cmd_befunde(p, args):
    ok = True
    for key, (kind, which, s, e) in REGIONS.items():
        got = cp.sha(p.game.seg_bytes(which)[s:e])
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
    ap.add_argument("--root-out", default=os.path.join(root, "analyse", "computer"))
    sub = ap.add_subparsers(dest="cmd", required=True)
    b = sub.add_parser("befunde")
    b.add_argument("--print", action="store_true")
    q = sub.add_parser("runde")
    q.add_argument("--only", type=int, nargs="*")
    q.add_argument("--jobs", type=int, default=1)
    sub.add_parser("csharp")
    args = ap.parse_args()
    font = None
    if os.path.exists(args.font):
        with open(args.font, "rb") as f:
            font = f.read()
    p = HookedProbe(args.gamedata, font)
    return {"befunde": cmd_befunde, "runde": cmd_runde, "csharp": cmd_csharp}[args.cmd](p, args)


if __name__ == "__main__":
    sys.exit(main())
