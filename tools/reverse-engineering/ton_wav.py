#!/usr/bin/env python3
"""WAV evaluator for the sound of Tank Wars (spur ton, part 5; used by spur abgleich-s7 for the DOSBox recordings of
session 7): finds the tones of a PC speaker recording (square waves) and compares their frequencies and order with a
command sequence of Core or of the probe ton.py ("S<hz> N D<ms> ...", docs/analyse/ton.md section 2).

Only the Python standard library; reads 8/16/24/32-bit PCM WAV, mono or more channels (mixed). Recordings belong to
protected folders (ton/, AGENTS.md section 2.1); this script holds no data of the originals.

Usage:
  ton_wav.py analyse WAV [--min-periods N] [--tolerance PCT]   tones as TSV: start_ms, duration_ms, hz, periods
  ton_wav.py erwartet FOLGE                                    tones a command sequence gives (TSV, with 'sichtbar':
                                                              ja, evtl., nein)
  ton_wav.py vergleich WAV FOLGE [--min-periods N] [--tolerance PCT]
                                                              frequency order of the recording against the sequence;
                                                              exit code 0 if they agree
  ton_wav.py selbsttest                                        synthetic recordings (silence at both ends, DC offset,
                                                              noise, 8-bit stereo) through analyse and vergleich

How a recording is read:
  - DC and slow drift are removed with a running mean over 20 ms; the signal must leave a band of +-25 % of its peak
    amplitude (hysteresis) to count as high or low, so noise and silence give no edges.
  - The rising edges give periods; consecutive periods within the tolerance (default 3 %) form one tone. A gap longer than
    1/18 s (below the lowest tone of Crt.Sound, 19 Hz) or a different period ends it. Tones with fewer than --min-periods
    (default 3) periods are dropped. Leading and trailing silence therefore never form tones.
  - A tone's frequency is its number of periods divided by the time from the first to the last rising edge.

How a sequence is read (model of Crt.Sound 11F8:02C7): Sound(hz) with hz >= 19 sets the PIT divisor 1234DDh div hz (the
speaker sounds at 1193181 / divisor Hz), hz <= 18 changes nothing; NoSound stops; Delay(ms) lets time pass. A tone lasts
as long as the delays while it sounds; the computing time of the original is unknown, so a tone without a delay has
duration 0. A tone with at least 2 · --min-periods periods must be found ('ja'), one with at least one period may be
('evtl.'), shorter ones are not looked for ('nein'); vergleich checks the order (same divisor in a row counts once) and
the frequency within the tolerance, and that no other tone appears. [APPROX] DOSBox emulates the
speaker itself; durations are not compared (Delay depends on DelayCnt, docs/analyse/re-grundlagen.md section 5).
"""
import argparse
import math
import os
import random
import struct
import sys
import tempfile
import wave

PIT_CLOCK = 0x1234DD
MAX_GAP_S = 1.0 / 18


# ---------------------------------------------------------------------------------------------------------------------
# Reading

def read_wav(path):
    """Samples as floats (channels mixed) and the sample rate."""
    with wave.open(path, "rb") as w:
        rate, width, channels, n = w.getframerate(), w.getsampwidth(), w.getnchannels(), w.getnframes()
        raw = w.readframes(n)
    if width == 1:
        values = [b - 128 for b in raw]
    elif width == 2:
        values = list(struct.unpack("<%dh" % (len(raw) // 2), raw))
    elif width == 3:
        values = [int.from_bytes(raw[i:i + 3], "little", signed=True) for i in range(0, len(raw), 3)]
    elif width == 4:
        values = list(struct.unpack("<%di" % (len(raw) // 4), raw))
    else:
        raise ValueError("sample width %d" % width)
    mono = [sum(values[i:i + channels]) / channels for i in range(0, len(values), channels)]
    return mono, rate


def rising_edges(samples, rate):
    """Times (s) of the rising edges with hysteresis around a running mean (20 ms)."""
    if not samples:
        return []
    half = max(1, int(rate * 0.010))
    prefix = [0.0]
    for s in samples:
        prefix.append(prefix[-1] + s)
    centred = []
    for i, s in enumerate(samples):
        a, b = max(0, i - half), min(len(samples), i + half + 1)
        centred.append(s - (prefix[b] - prefix[a]) / (b - a))
    peak = max(abs(v) for v in centred) or 1.0
    band = 0.25 * peak
    edges = []
    state = None
    for i, v in enumerate(centred):
        if v > band and state != "high":
            if state == "low":
                # interpolate the crossing of +band between i - 1 and i
                prev = centred[i - 1]
                frac = (band - prev) / (v - prev) if v != prev else 0.0
                edges.append((i - 1 + frac) / rate)
            state = "high"
        elif v < -band:
            state = "low"
    return edges


def tones_of_edges(edges, tolerance, min_periods, rate):
    """[(start_s, end_s, hz, periods)] from the rising edges.

    A tone goes on while the mean of the next k periods (k periods last at least 4 ms, k >= 3) stays within the tolerance of
    the tone's mean period; the tolerance grows by the quantisation of the edges (one sample over the k periods and one
    over the periods of the tone so far)."""
    periods = [b - a for a, b in zip(edges, edges[1:])]
    tones = []
    i = 0
    while i < len(periods):
        if periods[i] > MAX_GAP_S:
            i += 1
            continue
        start = i
        j = i + 1  # periods start..j-1 belong to the tone
        while j < len(periods):
            mean = (edges[j] - edges[start]) / (j - start)
            k = max(3, int(math.ceil(0.004 / mean)))
            window = periods[j:j + k]
            if any(p > MAX_GAP_S for p in window):
                break
            local = sum(window) / len(window)
            allowed = tolerance + 1.0 / (rate * mean * len(window)) + 1.0 / (rate * mean * (j - start))
            if abs(local - mean) > allowed * mean:
                break
            j += 1
        tones.append((start, j))
        i = j

    # A window that straddles a change ends the tone up to k - 1 periods early; the rest of it forms a piece of the same
    # frequency right after it. Such neighbours are joined again.
    def hz(a, b):
        return (b - a) / (edges[b] - edges[a])

    joined = []
    for a, b in tones:
        if b - a < 2:
            continue
        if joined and joined[-1][1] == a:
            shorter = min(edges[b] - edges[a], edges[joined[-1][1]] - edges[joined[-1][0]])
            ref = hz(*joined[-1])
            if abs(hz(a, b) - ref) <= (tolerance + 1.0 / (rate * shorter)) * ref:
                joined[-1] = (joined[-1][0], b)
                continue
        joined.append((a, b))
    return [(edges[a], edges[b], hz(a, b), b - a) for a, b in joined if b - a >= min_periods]


def analyse(path, tolerance=0.03, min_periods=3):
    samples, rate = read_wav(path)
    return tones_of_edges(rising_edges(samples, rate), tolerance, min_periods, rate)


# ---------------------------------------------------------------------------------------------------------------------
# Command sequences

def parse_sequence(text):
    out = []
    for item in text.split():
        if item == "N":
            out.append(("N", 0))
        elif item[0] in "SD" and item[1:].isdigit():
            out.append((item[0], int(item[1:])))
        else:
            raise ValueError("unknown command %r" % item)
    return out


def expected_tones(commands, min_periods=3):
    """[(divisor, hz, duration_ms, visibility)]: one entry per stretch the speaker sounds with one divisor; visibility
    'ja' (at least 2 · min_periods periods: must be found), 'evtl.' (at least one period: may be found) or 'nein'."""
    tones = []
    divisor, on = 0, False
    for kind, value in commands:
        if kind == "S":
            if value > PIT_CLOCK >> 16:
                d = PIT_CLOCK // value
                if not on or d != divisor:
                    tones.append([d, PIT_CLOCK / d, 0])
                divisor, on = d, True
        elif kind == "N":
            on = False
        elif on:
            tones[-1][2] += value
    out = []
    for d, hz, ms in tones:
        n = ms * hz / 1000.0
        out.append((d, hz, ms, "ja" if n >= 2 * min_periods else "evtl." if n >= 1 else "nein"))
    return out


def compare(found, expected, tolerance, min_periods=3):
    """(ok, lines): the found tones in order against the expected ones (equal divisors in a row merged); every 'ja' tone
    must be found, an 'evtl.' tone may be; anything else may only be a short piece (fewer than 2 · min_periods periods)
    where two tones meet."""
    want = []
    for d, hz, ms, visible in expected:
        if visible == "nein":
            continue
        if want and want[-1][0] == d:
            if visible == "ja":
                want[-1] = (d, hz, "ja")
            continue
        want.append((d, hz, visible))

    def match(w, f):
        return abs(f[2] - w[1]) <= tolerance * w[1]

    lines = []
    ok = True
    i = 0
    for k, f in enumerate(found):
        m = next((n for n in range(i, len(want)) if match(want[n], f)), None)
        if m is None:
            # a short piece that matches nothing lies where one tone changes into the next (the edges of both mix)
            short = f[3] < 2 * min_periods
            ok &= short
            lines.append("%d\t-\t%.1f\t%s" % (k, f[2], "Übergang" if short else "UNERWARTET"))
            continue
        for w in want[i:m]:
            if w[2] == "ja":
                ok = False
                lines.append("-\t%.1f\t-\tFEHLT" % w[1])
        lines.append("%d\t%.1f\t%.1f\tok" % (k, want[m][1], f[2]))
        i = m + 1
    for w in want[i:]:
        if w[2] == "ja":
            ok = False
            lines.append("-\t%.1f\t-\tFEHLT" % w[1])
    return ok, lines


# ---------------------------------------------------------------------------------------------------------------------
# Synthetic recordings (self test)

def synthesize(commands, rate, lead_ms=0, tail_ms=0, amplitude=8000, dc=0, noise=0, seed=1):
    """Square wave of the PIT as SpeakerSynth (BombRedone.Audio) renders it, with silence, DC offset and noise."""
    rnd = random.Random(seed)
    out = [0.0] * int(rate * lead_ms / 1000)
    divisor, on, phase, carry = 0, False, 0, 0
    for kind, value in commands:
        if kind == "S":
            if value > PIT_CLOCK >> 16:
                divisor, on = PIT_CLOCK // value, True
                phase %= divisor * rate
        elif kind == "N":
            on, phase = False, 0
        else:
            total = value * rate + carry
            carry = total % 1000
            for _ in range(total // 1000):
                if on:
                    high = (divisor + 1) // 2 * rate
                    out.append(amplitude if phase < high else -amplitude)
                    phase = (phase + PIT_CLOCK) % (divisor * rate)
                else:
                    out.append(0.0)
    out += [0.0] * int(rate * tail_ms / 1000)
    return [v + dc + (rnd.uniform(-noise, noise) if noise else 0) for v in out]


def write_wav(path, samples, rate, width=2, channels=1):
    with wave.open(path, "wb") as w:
        w.setnchannels(channels)
        w.setsampwidth(width)
        w.setframerate(rate)
        frames = bytearray()
        for v in samples:
            for _ in range(channels):
                if width == 1:
                    frames.append(max(0, min(255, int(round(v / 256)) + 128)))
                else:
                    frames += struct.pack("<h", max(-32768, min(32767, int(round(v)))))
        w.writeframes(bytes(frames))


SELFTEST = [
    # (name, sequence, rate, width, channels, lead_ms, tail_ms, dc, noise)
    ("Zug: Winkel und Richtung", "D8 S1750 D10 N D8 S2000 D10 N D8 S1750 D5 S2000 D5 S1500 D5 S1250 D5 N D8",
     44100, 2, 1, 300, 500, 0, 0),
    ("Schuss oben aus dem Feld", "S1525 D15 S4674 D5 S222 D10 S121 D14 N", 44100, 2, 1, 250, 250, 1500, 300),
    ("Abschuss, kurze Töne unsichtbar", "S111 D3 S222 D3 S333 D5 S444 D5 S555 D5 S666 D5 S777 D5 S888 D5 S999 D5 "
     "S1111 D9 S1333 D13 S1777 D17 S2111 D20 N", 22050, 2, 1, 100, 100, 0, 0),
    ("Todesbild 5, 8 Bit Stereo", " ".join("S%d D8" % (100 * i + 2000) for i in range(0, 101, 10)) + " N",
     44100, 1, 2, 400, 600, -2000, 500),
    ("Flugton in Schritten von 20 Hz", " ".join("S%d D20" % (600 - 2 * y) for y in range(100, 40, -10)) + " N",
     22050, 2, 1, 200, 200, 0, 100),
    ("Sound unter 19 Hz ändert nichts", "S440 D20 S18 D20 S0 D20 N D30 S880 D25 N", 44100, 2, 1, 50, 50, 0, 0),
]


def cmd_selbsttest(_args):
    ok_all = True
    with tempfile.TemporaryDirectory() as tmp:
        for name, seq, rate, width, channels, lead, tail, dc, noise in SELFTEST:
            commands = parse_sequence(seq)
            path = os.path.join(tmp, "t.wav")
            write_wav(path, synthesize(commands, rate, lead, tail, dc=dc, noise=noise), rate, width, channels)
            found = analyse(path)
            ok, lines = compare(found, expected_tones(commands), 0.03)
            # silence at both ends: the first tone starts after the lead, the last ends before the tail
            total = len(synthesize(commands, rate, lead, tail)) / rate
            ok &= bool(found) and found[0][0] >= lead / 1000.0 - 0.002 and found[-1][1] <= total - tail / 1000.0 + 0.002
            ok_all &= ok
            print("%s %s (%d Töne, %d Hz, %d Bit, %d Kanäle)" % ("OK  " if ok else "FEHL", name, len(found), rate,
                                                                  8 * width, channels))
            if not ok:
                print("\n".join("    " + line for line in lines))
    # the order matters: a swapped sequence must not match
    with tempfile.TemporaryDirectory() as tmp:
        path = os.path.join(tmp, "t.wav")
        write_wav(path, synthesize(parse_sequence("S1000 D20 S2000 D20 N"), 44100, 100, 100), 44100)
        swapped, _ = compare(analyse(path), expected_tones(parse_sequence("S2000 D20 S1000 D20 N")), 0.03)
        print("%s vertauschte Reihenfolge wird erkannt" % ("OK  " if not swapped else "FEHL"))
        ok_all &= not swapped
        missing, _ = compare(analyse(path), expected_tones(parse_sequence("S1000 D20 S1500 D20 S2000 D20 N")), 0.03)
        print("%s fehlender Ton wird erkannt" % ("OK  " if not missing else "FEHL"))
        ok_all &= not missing
        detuned, _ = compare(analyse(path), expected_tones(parse_sequence("S1000 D20 S2100 D20 N")), 0.03)
        print("%s falsche Frequenz (5 %%) wird erkannt" % ("OK  " if not detuned else "FEHL"))
        ok_all &= not detuned
    print("Ergebnis: %s" % ("bestanden" if ok_all else "NICHT bestanden"))
    return 0 if ok_all else 1


def read_sequence(path):
    with open(path, encoding="utf-8") as f:
        return parse_sequence(f.read())


def cmd_analyse(args):
    print("start_ms\tdauer_ms\thz\tperioden")
    for start, end, hz, periods in analyse(args.wav, args.tolerance / 100, args.min_periods):
        print("%.1f\t%.1f\t%.1f\t%d" % (1000 * start, 1000 * (end - start), hz, periods))
    return 0


def cmd_erwartet(args):
    print("teiler\thz\tdauer_ms\tsichtbar")
    for d, hz, ms, visible in expected_tones(read_sequence(args.folge), args.min_periods):
        print("%d\t%.1f\t%d\t%s" % (d, hz, ms, visible))
    return 0


def cmd_vergleich(args):
    found = analyse(args.wav, args.tolerance / 100, args.min_periods)
    ok, lines = compare(found, expected_tones(read_sequence(args.folge), args.min_periods), args.tolerance / 100,
                        args.min_periods)
    print("nr\terwartet_hz\tgefunden_hz\tergebnis")
    print("\n".join(lines))
    print("Ergebnis: %s" % ("gleich" if ok else "ABWEICHUNG"))
    return 0 if ok else 1


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    for name in ("analyse", "vergleich"):
        p = sub.add_parser(name)
        p.add_argument("wav")
        if name == "vergleich":
            p.add_argument("folge")
        p.add_argument("--min-periods", type=int, default=3)
        p.add_argument("--tolerance", type=float, default=3.0, help="percent")
    e = sub.add_parser("erwartet")
    e.add_argument("folge")
    e.add_argument("--min-periods", type=int, default=3)
    sub.add_parser("selbsttest")
    args = ap.parse_args()
    return {"analyse": cmd_analyse, "erwartet": cmd_erwartet, "vergleich": cmd_vergleich,
            "selbsttest": cmd_selbsttest}[args.cmd](args)


if __name__ == "__main__":
    sys.exit(main())
