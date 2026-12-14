#!/usr/bin/env python3
"""Probe for the key overview and the two messages (spur tastenhilfe, runde 6): runs the original code of the any-time
hook 0C02:0349, the key overview "Control List" 0431:1A63, the quit query 0431:0C98 with the message 0431:0C38 and the
DEBUG prompt 0431:0241 (with the key wait 0DBD:016F) in the emulated PC of feld_machine.py.

Docs: docs/analyse/tastenhilfe.md. The script holds no bytes of the originals (AGENTS.md section 2.1): code regions are
checked by SHA-256 only; outputs go to analyse/tastenhilfe/ (protected, git-ignored). feld.py and feld_machine.py are
imported, nothing there is changed.

Usage:
  tastenhilfe.py [--gamedata DIR] befunde [--print]   check the code regions the probe relies on
  tastenhilfe.py [...] cases [--png]                  fixed case list -> analyse/tastenhilfe/cases.json (+ screens)
  tastenhilfe.py [...] hook                           dispatch table of the any-time hook (stdout)
"""
import argparse
import hashlib
import json
import os
import struct
import sys
import zlib

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import feld  # noqa: E402
import feld_machine as fm  # noqa: E402
from feld_cpu import AX, BX, CX, DX, CS, SP, SS  # noqa: E402

KEYS = 0x452A             # held keys: DS:452A + scancode (+100h for E0 keys), set by the keyboard ISR 0C48:0008
ENABLED = 0x4766          # any-time keys active (0431:0006 sets 1, 0431:0000 sets 0)
PLAYER = 0x47EE           # player on turn
CONTROL = 0xE5A6          # control type per record: DS:E5A6 + 2i (1 keyboard, 2 mouse, 3 computer)
ROTATION_ON = 0xE8D4      # palette rotation counter (0C79:001E -1, 0C79:0027 +1 at most 1)
CYCLE_DELAY = 0xE8C2      # F3/F4: background speed (0..100), copied to DS:E8DD
SOUND_EFFECTS = 0xE8B3    # Ctrl-S toggles
MOUSE_PRESENT = 0xE94E
IN_OUT_RES = 0x3AD4
HALT = (0x12CE, 0x00E9)
READ_KEY = (0x11F8, 0x030D)   # Crt.ReadKey
HOOK = (0x0C02, 0x0349)
HELP = (0x0431, 0x1A63)
QUIT = (0x0431, 0x0C98)
ABORT = (0x0431, 0x0C38)
DEBUG_PROMPT = (0x0431, 0x0241)
# BGI entries (names as in docs/analyse/re-grundlagen.md, from the argument patterns)
MOVE_TO, SET_COLOR, OUT_TEXT, OUT_TEXT_XY = 0x1042, 0x1DC2, 0x13F2, 0x1F12
SET_TEXT_JUSTIFY, SET_TEXT_STYLE = 0x1454, 0x1496
# Targets of the hook (segment, offset) -> name
TARGETS = {
    (0x0C02, 0x00BC): "boss",
    (0x0431, 0x1A63): "key overview",
    (0x0431, 0x0A6F): "mass kill query",
    (0x0431, 0x0C98): "quit query",
    (0x0431, 0x0F1B): "game status",
    (0x0431, 0x000C): "random background colours",
    (0x11F8, 0x02F4): "NoSound",
}
SCAN = {"Esc": 0x01, "Q": 0x10, "P": 0x19, "R": 0x13, "Y": 0x15, "S": 0x1F, "M": 0x32, "N": 0x31, "A": 0x1E,
        "Enter": 0x1C, "Space": 0x39, "Ctrl": 0x1D, "RCtrl": 0x11D, "F1": 0x3B, "F2": 0x3C, "F3": 0x3D,
        "F4": 0x3E, "F10": 0x44}

# Code regions: (segment, start, end) -> SHA-256 (computed with 'befunde --print'; the bytes are never stored here)
SEG_REGIONS = {
    "0C02 Jederzeit-Haken": (0x0C02, 0x0349, 0x044B),
    "0431 Freigabe aus/an": (0x0431, 0x0000, 0x000C),
    "0431 Meldung DEBUG": (0x0431, 0x0241, 0x02A7),
    "0431 Meldung Abbruch": (0x0431, 0x0C38, 0x0C74),
    "0431 Abfrage Beenden": (0x0431, 0x0C98, 0x0E30),
    "0431 Tastenuebersicht": (0x0431, 0x1A63, 0x2507),
    "0DBD Tastenwarten DEBUG": (0x0DBD, 0x016F, 0x01A1),
    "0C79 Rotation aus/an": (0x0C79, 0x001E, 0x003D),
}
OVL_REGIONS = {
    "O4 Freigabe an (Rundenbeginn)": (4, 0x44AE, 0x44B3),
    "O4 Freigabe aus (Rundenende)": (4, 0x4E6B, 0x4E70),
}
REGION_HASHES = {
    "0C02 Jederzeit-Haken":
        "b8b9b107f191dc5f9fcbdb1ac958e5611bb3bf53fbb7a6916240ec3dacaa820e",
    "0431 Freigabe aus/an":
        "90f091b3fa20352d71cb4e0222bfdbd02635141d4431b73273f9fcee5b373709",
    "0431 Meldung DEBUG":
        "77790ca7305deee8215b019a31b0fefb86f00820408d0364e35c68eff0ceb884",
    "0431 Meldung Abbruch":
        "a5cd6827a85271992be68bff09b62d3a7dea006b46f2c2c712ad2d26fac3b0a5",
    "0431 Abfrage Beenden":
        "c623cac081c9efff08f3a1364360a4850916171ba3c73be8c55974f0e8339a6a",
    "0431 Tastenuebersicht":
        "490f1f3c7ed2d2ef80f843418683c53ae62ea5612e23553c467401d99f26acc0",
    "0DBD Tastenwarten DEBUG":
        "00d8ed2d89d531e507f52ce694bd261beb5b00148cae41e0d5f61460b959e357",
    "0C79 Rotation aus/an":
        "8d22c4ddf7b82bc370af591562c66ef09e08778877cc23feded8bc3ab7393644",
    "O4 Freigabe an (Rundenbeginn)":
        "33548e4b0893eb01571d3a51d4e9d75198e5b84e9535767a235a81e876efe273",
    "O4 Freigabe aus (Rundenende)":
        "7cd4853a776968d54ea17a896792a429236ce58abeeac83b11bb9e5a9d791c00",
}


def sha(b):
    return hashlib.sha256(bytes(b)).hexdigest()


def lin(seg, ofs):
    return feld.lin(seg, ofs)


def png(path, screen, dac):
    """Indexed PNG of a 320 x 200 screen with the 6-bit DAC (v * 4 as Palette.cs)."""
    raw = b"".join(b"\x00" + bytes(screen[y * 320:(y + 1) * 320]) for y in range(200))
    pal = bytes(v * 4 for v in dac)

    def chunk(t, d):
        return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d))

    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", 320, 200, 8, 3, 0, 0, 0))
                + chunk(b"PLTE", pal) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))


class TextScreen:
    """BIOS text output for Crt with DirectVideo off (INT 10h 02h/03h/06h/09h/0Eh) into B800h; rows are read back."""

    def __init__(self, m):
        self.m = m
        m.int_hooks[0x10] = self.int10

    def cursor(self):
        return self.m.mem[0x451], self.m.mem[0x450]

    def int10(self, m):
        c = m.cpu
        ah, al = c.R[AX] >> 8, c.R[AX] & 0xFF
        if m.mem[0x449] == 0x13 or ah not in (0x02, 0x03, 0x06, 0x09, 0x0E):
            return False
        if ah == 0x02:
            m.mem[0x451], m.mem[0x450] = c.R[DX] >> 8, c.R[DX] & 0xFF
        elif ah == 0x03:
            row, col = self.cursor()
            c.R[DX] = (row << 8) | col
            c.R[CX] = 0x0607
        elif ah == 0x06:
            rows = al or 25
            text = bytearray(m.mem[0xB8000:0xB8000 + 4000])
            del text[:160 * rows]
            text += bytes([0x20, (c.R[BX] >> 8) & 0xFF]) * (80 * rows)
            m.mem[0xB8000:0xB8000 + 4000] = text[:4000]
        else:
            row, col = self.cursor()
            a = 0xB8000 + 2 * (80 * row + col)
            n = c.R[CX] if ah == 0x09 else 1
            for k in range(n):
                m.mem[a + 2 * k] = al
                if ah == 0x09:
                    m.mem[a + 2 * k + 1] = c.R[BX] & 0xFF
            if ah == 0x0E:
                m.mem[0x450] = min(col + 1, 79)
        return True

    def rows(self):
        out = []
        for r in range(25):
            line = bytes(self.m.mem[0xB8000 + 160 * r:0xB8000 + 160 * r + 160:2]).decode("latin-1")
            out.append(line.replace("\x00", " ").rstrip())
        while out and not out[-1]:
            out.pop()
        return out


def start_screen():
    """Synthetic screen before the call: pixel (x, y) = (x + 3y) mod 256, so every row and column differs."""
    return bytes((x + 3 * y) & 0xFF for y in range(200) for x in range(320))


class Run:
    """One boot of the emulated PC with traps for keys, mouse, BGI text calls, rotation, halt."""

    def __init__(self, probe):
        self.p = probe
        self.m = probe.boot()
        # see speichern.py: the boot of feld.py leaves InOutRes at 5; in the real game it is 0 here
        self.wds(IN_OUT_RES, 0)
        self.load = fm.LOAD_SEG
        self.calls = []
        self.texts = []
        self.halt = None
        self.mouse_buttons = 0
        self.m.traps[lin(self.load + HALT[0], HALT[1])] = self._halt
        self.m.int_hooks[0x33] = self._int33
        self.text = TextScreen(self.m)
        self._bgi_traps()

    def rds(self, ofs, size=2):
        return self.p.rds(self.m, ofs, size)

    def wds(self, ofs, value, size=2):
        self.p.wds(self.m, ofs, value, size)

    def ds(self):
        return self.p.ds()

    def set_keys(self, names):
        a = lin(self.ds(), KEYS)
        self.m.mem[a:a + 0x200] = bytes(0x200)
        for n in names:
            self.m.mem[a + SCAN[n]] = 1

    def screen(self):
        return bytes(self.m.mem[0xA0000:0xA0000 + 64000])

    def put_screen(self, data):
        self.m.mem[0xA0000:0xA0000 + 64000] = data

    def _halt(self, m):
        self.halt = m.cpu.R[AX]
        return True

    def _int33(self, m):
        c = m.cpu
        ax = c.R[AX]
        if ax in (1, 2):
            self.calls.append("mouse %s" % ("show" if ax == 1 else "hide"))
            return True
        if ax == 3:
            c.R[BX] = self.mouse_buttons
            return True
        return False

    def _stack(self, k):
        c = self.m.cpu
        a = lin(c.S[SS], c.R[SP] + 2 * k)
        return self.m.mem[a] | (self.m.mem[a + 1] << 8)

    def _pstr(self, seg, ofs):
        a = lin(seg, ofs)
        return bytes(self.m.mem[a + 1:a + 1 + self.m.mem[a]]).decode("latin-1")

    def _bgi_traps(self):
        """Logs the text calls of the game code (calls from inside the BGI kernel, e.g. OutText -> OutTextXY, are
        left out: the return segment is checked)."""
        seg = self.load + 0x0E26

        def game(f):
            def g(m):
                if self._stack(1) != seg:
                    f(m)
                return False
            return g

        def move_to(m):
            self.texts.append(["MoveTo", self._stack(3), self._stack(2)])
            return False

        def set_color(m):
            self.texts.append(["SetColor", self._stack(2)])
            return False

        def out_text(m):
            self.texts.append(["OutText", self._pstr(self._stack(3), self._stack(2))])
            return False

        def out_text_xy(m):
            self.texts.append(["OutTextXY", self._stack(5), self._stack(4), self._pstr(self._stack(3), self._stack(2))])
            return False

        def justify(m):
            self.texts.append(["SetTextJustify", self._stack(3), self._stack(2)])
            return False

        def style(m):
            self.texts.append(["SetTextStyle", self._stack(4), self._stack(3), self._stack(2)])
            return False

        for ofs, f in ((MOVE_TO, move_to), (SET_COLOR, set_color), (OUT_TEXT, out_text),
                       (OUT_TEXT_XY, out_text_xy), (SET_TEXT_JUSTIFY, justify), (SET_TEXT_STYLE, style)):
            self.m.traps[lin(seg, ofs)] = game(f)

    def stub(self, targets):
        """Calls to the given (seg, ofs) are logged and return at once (far procedures without arguments)."""
        for (s, o) in targets:
            def f(m, name=TARGETS.get((s, o), "%04X:%04X" % (s, o))):
                self.calls.append(name)
                c = m.cpu
                ip = c.pop()
                cs = c.pop()
                c.S[CS], c.ip = cs, ip
                return False
            self.m.traps[lin(self.load + s, o)] = f

    def log(self, targets):
        for (s, o) in targets:
            def f(m, name=TARGETS.get((s, o), "%04X:%04X" % (s, o))):
                self.calls.append(name)
                return False
            self.m.traps[lin(self.load + s, o)] = f

    def call(self, target, limit=300_000_000):
        self.m.far_call(self.load + target[0], target[1], limit=self.m.cpu.steps + limit)


# ---- hook ----
HOOK_CASES = [
    # (name, held keys, DS:4766)
    ("F1", ["F1"], 1), ("F1 inaktiv", ["F1"], 0), ("F10", ["F10"], 1), ("F10 inaktiv", ["F10"], 0),
    ("F1+F10", ["F1", "F10"], 1), ("F2", ["F2"], 1), ("F3", ["F3"], 1), ("F4", ["F4"], 1),
    ("Strg+S", ["Ctrl", "S"], 1), ("Strg+M", ["Ctrl", "M"], 1), ("Strg+Q", ["Ctrl", "Q"], 1),
    ("Strg rechts+Q", ["RCtrl", "Q"], 1), ("Strg+P", ["Ctrl", "P"], 1), ("Strg+R", ["Ctrl", "R"], 1),
    ("Q ohne Strg", ["Q"], 1), ("Strg+Q inaktiv", ["Ctrl", "Q"], 0), ("F1+Strg+Q", ["F1", "Ctrl", "Q"], 1),
]


def hook_case(p, name, keys, enabled):
    r = Run(p)
    r.stub(list(TARGETS))
    r.log([(0x0431, 0x0000), (0x0431, 0x0006)])
    r.wds(CYCLE_DELAY, 50)
    r.wds(SOUND_EFFECTS, 1, 1)
    r.wds(ENABLED, enabled, 1)
    r.set_keys(keys)
    r.call(HOOK, limit=1_000_000)
    calls = [{"0431:0000": "off", "0431:0006": "on"}.get(c, c) for c in r.calls]
    left = sorted(k for k in keys if r.m.mem[lin(r.ds(), KEYS + SCAN[k])])
    return {"case": name, "keys": keys, "enabled_before": enabled, "calls": calls,
            "enabled_after": r.rds(ENABLED, 1), "cycle_delay": r.rds(CYCLE_DELAY), "sound": r.rds(SOUND_EFFECTS, 1),
            "keys_still_held": left}


def cmd_hook(p, args):
    out = [hook_case(p, *c) for c in HOOK_CASES]
    for h in out:
        print("%-16s aktiv=%d  Aufrufe=%s  danach aktiv=%d  E8C2=%d  E8B3=%d  gehalten=%s" % (
            h["case"], h["enabled_before"], ",".join(h["calls"]) or "-", h["enabled_after"], h["cycle_delay"],
            h["sound"], ",".join(h["keys_still_held"]) or "-"))
    return out


# ---- key overview ----
HELP_CASES = [
    # (name, control type of the player on turn, close input, mouse present)
    ("Tastatur, Esc", 1, "Esc", 0), ("Maus, Esc", 2, "Esc", 0), ("Computer, Esc", 3, "Esc", 0),
    ("Steuerart 0, Esc", 0, "Esc", 0), ("Tastatur, Enter", 1, "Enter", 0), ("Tastatur, Leertaste", 1, "Space", 0),
    ("Tastatur, Maustaste links", 1, "mouse1", 1), ("Tastatur, Maustaste rechts", 1, "mouse2", 1),
    ("Maus, Maus vorhanden", 2, "Esc", 1),
]
HELP_POLL, HELP_RELEASE = 0x2421, 0x2466
OTHER_KEYS = ["F1", "A", "Q", "F10"]       # held during the first polls: must not close the overview


def help_case(p, name, control, close, mouse, out_dir=None):
    r = Run(p)
    r.log([(0x0C79, 0x001E), (0x0C79, 0x0027), (0x11F8, 0x02F4)])
    r.wds(PLAYER, 1, 1)
    r.wds(CONTROL + 2, control)
    r.wds(MOUSE_PRESENT, mouse, 1)
    r.wds(ROTATION_ON, 1)
    r.wds(ENABLED, 0, 1)            # as inside the hook (0431:0000 before the call)
    before = start_screen()
    r.put_screen(before)
    dac = bytes(r.m.dac)
    ds_before = bytes(r.m.mem[lin(r.ds(), 0):lin(r.ds(), 0) + 0x10000])
    st = {"polls": 0, "shot": None, "rotation_during": None, "releases": 0}
    load = r.load

    def poll(m):
        st["polls"] += 1
        if st["shot"] is None:
            st["shot"] = r.screen()
            st["rotation_during"] = r.rds(ROTATION_ON)
            st["texts"] = list(r.texts)
            st["dac"] = bytes(m.dac)
        if st["polls"] <= len(OTHER_KEYS):
            r.set_keys([OTHER_KEYS[st["polls"] - 1]])
        elif st["polls"] == len(OTHER_KEYS) + 1:
            r.set_keys([] if close.startswith("mouse") else [close])
            r.mouse_buttons = {"mouse1": 1, "mouse2": 2}.get(close, 0)
        if st["polls"] > 50:
            raise RuntimeError("key overview does not close")
        return False

    def release(m):
        st["releases"] += 1
        if st["releases"] == 2:
            r.set_keys([])
            r.mouse_buttons = 0
        return False

    r.m.traps[lin(load + 0x0431, HELP_POLL)] = poll
    r.m.traps[lin(load + 0x0431, HELP_RELEASE)] = release
    r.call(HELP)
    after = r.screen()
    ds_after = bytes(r.m.mem[lin(r.ds(), 0):lin(r.ds(), 0) + 0x10000])
    changed = [i for i in range(0x10000) if ds_before[i] != ds_after[i] and not (KEYS <= i < KEYS + 0x200)]
    shot = st["shot"]
    res = {"case": name, "control": control, "close": close, "mouse": mouse,
           "screen": sha(shot), "dac_unchanged": st["dac"] == dac, "dac": sha(dac),
           "start_screen_restored": after == before,
           "untouched_pixels": sum(1 for i in range(64000) if shot[i] == before[i]),
           "row0_col0_untouched": all(shot[x] == before[x] for x in range(320))
           and all(shot[320 * y] == before[320 * y] for y in range(200)),
           "polls": st["polls"], "polls_with_other_keys": len(OTHER_KEYS),
           "rotation_before": 1, "rotation_during": st["rotation_during"], "rotation_after": r.rds(ROTATION_ON),
           "calls": r.calls, "texts": st["texts"], "enabled_after": r.rds(ENABLED, 1),
           "ds_changed": ["%04X" % i for i in changed]}
    if out_dir:
        base = os.path.join(out_dir, "hilfe-%d-%s" % (control, close))
        with open(base + ".bin", "wb") as f:
            f.write(shot)
        with open(base + "-dac.bin", "wb") as f:
            f.write(st["dac"])
        png(base + ".png", shot, st["dac"])
    return res


# ---- quit query and abort message ----
QUIT_POLL = 0x0DBD


def quit_case(p, answer, out_dir=None):
    r = Run(p)
    r.log([(0x0C79, 0x001E), (0x0C79, 0x0027), (0x11F8, 0x02F4), ABORT])
    before = start_screen()
    r.put_screen(before)
    st = {"shot": None, "polls": 0}

    def poll(m):
        st["polls"] += 1
        if st["shot"] is None:
            st["shot"] = r.screen()
            st["texts"] = list(r.texts)
            st["dac"] = bytes(m.dac)
        r.set_keys(["A"] if st["polls"] == 1 else [answer])
        if st["polls"] > 20:
            raise RuntimeError("quit query does not end")
        return False

    r.m.traps[lin(r.load + 0x0431, QUIT_POLL)] = poll
    r.call(QUIT)
    res = {"case": "Abfrage Beenden, " + answer, "answer": answer, "screen": sha(st["shot"]),
           "texts": st["texts"], "polls": st["polls"], "calls": r.calls, "halt": r.halt,
           "video_mode": r.m.mem[0x449], "stdout": bytes(r.m.stdout).decode("latin-1"),
           "text_rows": r.text.rows(), "cursor": list(r.text.cursor()),
           "start_screen_restored": r.screen() == before if r.halt is None else None}
    if out_dir:
        png(os.path.join(out_dir, "beenden-%s.png" % answer), st["shot"], st["dac"])
    return res


def abort_case(p):
    r = Run(p)
    r.call(ABORT)
    return {"case": "Meldung Abbruch direkt", "halt": r.halt, "video_mode": r.m.mem[0x449],
            "stdout": bytes(r.m.stdout).decode("latin-1"), "text_rows": r.text.rows(), "cursor": list(r.text.cursor())}


# ---- DEBUG prompts ----
def debug_case(p, keys, name):
    """Start BOMB.EXE with the parameter DEBUG from its entry point up to the main menu; keys answer the prompts."""
    m = fm.Machine(p.gamedata, font8x8=p.font, cmdline=b" DEBUG", extra_files={"BOMB.CFG": feld.default_cfg()})
    c = m.cpu
    load = fm.LOAD_SEG
    text = TextScreen(m)
    st = {"halt": None, "waits": [], "queue": list(keys), "pending": None}

    def skip_title(mm):
        mm.cpu.ip = feld.MAIN_SKIP_TITLE[1]
        return False

    def halt(mm):
        st["halt"] = c.R[AX]
        return True

    def int16(mm):
        ah = c.R[AX] >> 8
        if ah in (0x01, 0x11):
            if st["pending"] is None:
                if not st["queue"]:
                    raise RuntimeError("program waits for a key")
                st["pending"] = st["queue"].pop(0)
            c.R[AX] = st["pending"]
            mm.ret_zf(False)
            return True
        if ah in (0x00, 0x10):
            if st["pending"] is None:
                raise RuntimeError("ReadKey without KeyPressed")
            c.R[AX] = st["pending"]
            st["pending"] = None
            return True
        return False

    def clear_io(mm):
        # As in boot_with of speichern.py: a DOS call the emulator refuses leaves InOutRes at 5 and every Write to
        # Output would be skipped; in the real program it is 0 here.
        a = lin(c.S[SS], c.R[SP] + 4)
        ofs, seg = struct.unpack_from("<HH", mm.mem, a)
        b = lin(seg, ofs)
        st.setdefault("steps", []).append({"text": bytes(mm.mem[b + 1:b + 1 + mm.mem[b]]).decode("latin-1"),
                                           "mode": mm.mem[0x449], "waits_before": len(st["waits"])})
        p.wds(mm, IN_OUT_RES, 0)
        return False

    def read_key(mm):
        ip, cs = struct.unpack_from("<HH", mm.mem, lin(c.S[SS], c.R[SP]))
        st["waits"].append({"caller": "%04X:%04X" % ((cs - load) & 0xFFFF, ip), "rows": text.rows()})
        return False

    m.traps[lin(load, feld.MAIN_SKIP_TITLE[0])] = skip_title
    m.traps[lin(load + HALT[0], HALT[1])] = halt
    m.traps[lin(load + DEBUG_PROMPT[0], DEBUG_PROMPT[1])] = clear_io
    m.traps[lin(load + READ_KEY[0], READ_KEY[1])] = read_key
    m.int_hooks[0x16] = int16
    stop = lin(load, feld.MAIN_BEFORE_MENU)
    m.run(stop=lambda mm: lin(c.S[CS], c.ip) == stop or st["halt"] is not None, limit=60_000_000)
    return {"case": name, "keys": ["%04X" % k for k in keys], "halt": st["halt"], "waits": len(st["waits"]),
            "prompts": len(st.get("steps", [])), "steps": st.get("steps", []),
            "read_key_callers": [w["caller"] for w in st["waits"]], "rows_at_waits": [w["rows"] for w in st["waits"]],
            "stdout": bytes(m.stdout).decode("latin-1"),
            "video_mode": m.mem[0x449], "reached_menu": st["halt"] is None}


def cmd_cases(p, args):
    out_dir = args.out
    os.makedirs(out_dir, exist_ok=True)
    res = {"hook": [hook_case(p, *c) for c in HOOK_CASES]}
    res["help"] = [help_case(p, *c, out_dir=out_dir if args.png else None) for c in HELP_CASES]
    res["quit"] = [quit_case(p, a, out_dir if args.png else None) for a in ("Y", "N")]
    res["abort"] = abort_case(p)
    enter = 0x1C0D
    res["debug"] = [debug_case(p, [enter] * 30, "DEBUG, je Abfrage Enter"),
                    debug_case(p, [0x011B], "DEBUG, Esc an der ersten Abfrage")]
    with open(os.path.join(out_dir, "cases.json"), "w") as f:
        json.dump(res, f, indent=1, ensure_ascii=False)
    for h in res["help"]:
        print("Hilfe  %-28s Bild %s  zurück %s  Rotation %d/%d/%d  Polls %d  Aufrufe %s  DS %s" % (
            h["case"], h["screen"][:12], h["start_screen_restored"], h["rotation_before"], h["rotation_during"],
            h["rotation_after"], h["polls"], ",".join(h["calls"]), ",".join(h["ds_changed"]) or "-"))
    for q in res["quit"]:
        print("Beenden %s: Bild %s  Halt %s  Modus %s  Ausgabe %r  Aufrufe %s  zurück %s" % (
            q["answer"], q["screen"][:12], q["halt"], q["video_mode"], q["stdout"], ",".join(q["calls"]),
            q["start_screen_restored"]))
    a = res["abort"]
    print("Abbruch direkt: Halt %s  Modus %s  Ausgabe %r  Text %r  Cursor %s" % (
        a["halt"], a["video_mode"], a["stdout"], a["text_rows"], a["cursor"]))
    for q in res["quit"]:
        print("Beenden %s: Text %r" % (q["answer"], q["text_rows"]))
    for d in res["debug"]:
        print("   ReadKey aus %s" % ", ".join(d["read_key_callers"]))
        print("%s: Halt %s  Aufrufe 0431:0241 %d  ReadKey %d  Menü erreicht %s  DOS-Ausgabe %r" % (
            d["case"], d["halt"], d["prompts"], d["waits"], d["reached_menu"], d["stdout"]))
        for x in d["steps"]:
            print("   0431:0241 %-18r Modus %02Xh, ReadKey davor %d" % (x["text"], x["mode"], x["waits_before"]))
    return 0


def cmd_befunde(p, args):
    ok = True
    items = [(k, "seg", v) for k, v in SEG_REGIONS.items()] + [(k, "ovl", v) for k, v in OVL_REGIONS.items()]
    for key, kind, (which, s, e) in items:
        got = sha(p.region_bytes(kind, which, s, e))
        if args.print:
            print(key, kind, which if kind == "ovl" else "%04X" % which, "%04X-%04X" % (s, e), got)
            continue
        good = got == REGION_HASHES.get(key)
        ok &= good
        print(("ok    " if good else "FEHLT ") + key)
    return 0 if ok else 1


def main():
    root = os.path.normpath(os.path.join(HERE, "..", ".."))
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--gamedata", default=os.path.join(root, "gamedata"))
    ap.add_argument("--font", default=os.path.expanduser("~/referenz/schriften/dosbox-0.74-3-vga-8x8.bin"))
    ap.add_argument("--out", default=os.path.join(root, "analyse", "tastenhilfe"))
    sub = ap.add_subparsers(dest="cmd", required=True)
    b = sub.add_parser("befunde")
    b.add_argument("--print", action="store_true")
    k = sub.add_parser("cases")
    k.add_argument("--png", action="store_true", help="also write screens (.bin, .png) of the overview and the query")
    sub.add_parser("hook")
    args = ap.parse_args()
    font = None
    if os.path.exists(args.font):
        with open(args.font, "rb") as fh:
            font = fh.read()
    p = feld.Probe(args.gamedata, font)
    r = {"befunde": cmd_befunde, "cases": cmd_cases, "hook": cmd_hook}[args.cmd](p, args)
    return r if isinstance(r, int) else 0


if __name__ == "__main__":
    sys.exit(main())
