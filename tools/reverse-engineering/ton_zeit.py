#!/usr/bin/env python3
"""Picture against sound in a video with sound track (spur ton-zeit, issue #400; session 11 of the reference repo).

Measures for one clip (DOSBox .avi or the Windows game bar's .mp4) when the explosion picture appears and when the
explosion sound sets in, both on the clip's own time axis (presentation timestamps of the decoder, never frame number
times rate: the game bar records with a variable frame rate). Needs ffmpeg and ffprobe; only the Python standard library.
Recordings belong to protected folders (AGENTS.md section 2.1); this script holds no data of the originals.

Usage:
  ton_zeit.py reihe CLIP [--von S] [--bis S] [--ausschnitt A]
                                              time series as TSV: per picture pts and red pixels, per 5 ms window the
                                              sound level (mean |sample|, 16 bit)
  ton_zeit.py messen CLIP... [--rot N] [--pegel X] [--nach S] [--ausschnitt A]
                                              per clip: first picture with an explosion (red pixels above the clip's
                                              resting count by at least --rot, default 40 per 320 x 200), first window of
                                              the sound above --pegel times the clip's peak level (default 0.25) at or
                                              after --nach seconds, and the offset sound - picture in ms
  ton_zeit.py flug CLIP... [--ausschnitt A] [--liste]
                                              per clip: first picture of the flight, start of the firing tone and the
                                              distance between them (#411, #420; negative: tone first); --liste: every
                                              picture with the shell's marks on the frame
  ton_zeit.py selbsttest                      synthetic clip (ffmpeg lavfi): a red disc at 2.0 s in a game area with a
                                              black border, a 700 Hz tone at 2.0 s and a quiet 300 Hz tone before;
                                              expects the game area and an offset within one picture; two clips with
                                              the shell's marks as in the remake and as in the original for flug

How a picture is read: the clip is cut to its game area (--ausschnitt auto: ffmpeg cropdetect over the first second; the
remake's window holds a smaller picture with a black border, DOSBox fills its window; "voll" keeps the whole frame, W:H:X:Y
sets it) and scaled to 320 x 200, so the same --rot means the same area in both programs (#404); a pixel is "explosion red" with R >= 150, G <= 100, B <= 100. The resting count (header
text "Player 1", red tank, trail) is the median of the first 0.5 s. The explosion is the first picture whose count exceeds
the resting count by --rot. The first ring of the original is a filled red disc (O6:0265-035C, docs/analyse/ton.md), so
the first picture with the disc is the impact.

How the flight is read (flug): the original and the remake mark the shell on the frame of the field: its column on the rows
29 and 191, its row on the columns 9 and 311 (O4:11EE-128A). They are drawn one after another and the original clears the old
ones in between, so a picture of the original often lacks one of them or holds two neighbouring positions (#420). The first
picture with a mark on two of the four edges, one of them above or below, is the first flight picture seen.

How the sound is read: both channels mixed, decoded at the clip's own rate; the level of a window is the mean absolute
sample over 5 ms. The PC speaker (square wave, docs/analyse/ton.md section 6) gives a level near its amplitude while it
sounds and near 0 else; the explosion rings (500..1000 Hz) and palette runs are the loudest part of a shot. The onset is
the first window above --pegel times the peak level. The flight sound is off in session 11 (Flying OFF in both programs),
so nothing before the impact reaches that level; --nach lets a measurement skip an earlier sound.

Uncertainty: one picture interval (DOSBox 14.3 ms; game bar about 46 ms on average, variable) plus 5 ms for the sound
window; the game bar's AAC encoder may shift its sound track against the picture by a few tens of ms (not measured).
"""

from __future__ import annotations

import argparse
import importlib.util
import json
import math
import os
import statistics
import subprocess
import sys
import tempfile
from array import array

WIDTH, HEIGHT = 320, 200
WINDOW_MS = 5

_HI = bytes(1 if v >= 150 else 0 for v in range(256))
_LO = bytes(1 if v <= 100 else 0 for v in range(256))


def _run(args: list[str]) -> bytes:
    return subprocess.run(args, check=True, capture_output=True).stdout


def picture_times(clip: str) -> list[float]:
    """Presentation timestamps (s) of all video frames in decode order."""
    out = _run(["ffprobe", "-v", "error", "-select_streams", "v:0", "-show_entries",
                "frame=best_effort_timestamp_time", "-of", "json", clip])
    frames = json.loads(out)["frames"]
    return [float(f["best_effort_timestamp_time"]) for f in frames]


def game_area(clip: str) -> str | None:
    """The non-black part of the first second (ffmpeg cropdetect) as W:H:X:Y, or None if nothing was found.

    The remake draws its 320 x 200 picture once (320 x 240 with the 4:3 correction) in the middle of a larger window with
    a black border; DOSBox fills its window. Without cropping, the remake's explosion covers a quarter of the pixels of the
    original's after scaling, so the same --rot threshold is reached later in the palette run (ton.md section 12.4)."""
    out = subprocess.run(["ffmpeg", "-v", "info", "-t", "1", "-i", clip, "-map", "0:v:0",
                          "-vf", "cropdetect=limit=24:round=2:reset=0", "-f", "null", "-"],
                         check=True, capture_output=True, text=True).stderr
    found = [line.rsplit("crop=", 1)[1].split()[0] for line in out.splitlines() if "crop=" in line]
    return found[-1] if found else None


def red_counts(clip: str, area: str | None = None) -> list[int]:
    """Explosion-red pixels per frame (frames in decode order, the game area scaled to 320 x 200, no frame dropped or
    duplicated). area: W:H:X:Y of the game area in the clip, None for the whole frame."""
    scale = f"scale={WIDTH}:{HEIGHT}:flags=area"
    vf = f"crop={area},{scale}" if area else scale
    raw = _run(["ffmpeg", "-v", "error", "-i", clip, "-map", "0:v:0", "-fps_mode", "passthrough",
                "-vf", vf, "-pix_fmt", "rgb24", "-f", "rawvideo", "-"])
    size = WIDTH * HEIGHT * 3
    counts = []
    for start in range(0, len(raw) - size + 1, size):
        frame = raw[start:start + size]
        r = int.from_bytes(frame[0::3].translate(_HI), "big")
        g = int.from_bytes(frame[1::3].translate(_LO), "big")
        b = int.from_bytes(frame[2::3].translate(_LO), "big")
        counts.append((r & g & b).bit_count())
    return counts


def sample_rate(clip: str) -> int:
    out = _run(["ffprobe", "-v", "error", "-select_streams", "a:0", "-show_entries", "stream=sample_rate", "-of",
                "default=nw=1:nk=1", clip])
    return int(out.strip())


def sound_levels(clip: str) -> tuple[float, list[float]]:
    """Start time (s) of the first audio sample and the level per WINDOW_MS window (mean |sample|, mono)."""
    rate = sample_rate(clip)
    out = _run(["ffprobe", "-v", "error", "-select_streams", "a:0", "-show_entries", "stream=start_time", "-of",
                "default=nw=1:nk=1", clip]).strip()
    start = float(out) if out and out != b"N/A" else 0.0
    raw = _run(["ffmpeg", "-v", "error", "-i", clip, "-map", "0:a:0", "-ac", "1", "-f", "s16le", "-acodec", "pcm_s16le",
                "-"])
    samples = array("h")
    samples.frombytes(raw[:len(raw) // 2 * 2])
    if sys.byteorder == "big":
        samples.byteswap()
    n = rate * WINDOW_MS // 1000
    levels = [sum(map(abs, samples[i:i + n])) / n for i in range(0, len(samples) - n + 1, n)]
    return start, levels


def _ton_wav():
    """ton_wav.py next to this script (loaded by path: python3 -I keeps the script folder off sys.path)."""
    path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "ton_wav.py")
    spec = importlib.util.spec_from_file_location("ton_wav", path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def tones(clip: str) -> list[tuple[float, float, float, int]]:
    """Tones of the clip's sound track (ton_wav.py analyse, at least 2 periods) on the clip's time axis."""
    out = _run(["ffprobe", "-v", "error", "-select_streams", "a:0", "-show_entries", "stream=start_time", "-of",
                "default=nw=1:nk=1", clip]).strip()
    start = float(out) if out and out != b"N/A" else 0.0
    with tempfile.TemporaryDirectory() as tmp:
        wav = os.path.join(tmp, "ton.wav")
        subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", clip, "-map", "0:a:0", "-ac", "1", "-acodec", "pcm_s16le",
                        wav], check=True)
        found = _ton_wav().analyse(wav, 0.03, 2)
    return [(start + a, start + b, hz, n) for a, b, hz, n in found]


def firing_and_explosion(found: list[tuple[float, float, float, int]], nach: float):
    """Start of the firing chirp and of the first explosion tone after it (both None if not found).

    The firing chirp is a run of at least 5 tones with rising frequency that ends above 2000 Hz (heard in both programs
    as the first sound of a shot). The explosion tone is the first tone after the chirp's end with at most 1050 Hz: the
    rings sound at Random(500) + 500 Hz (O6:0305), the palette runs lower (O6:03AF, 0442, 04D7); the flight sound lies at
    1500 Hz and above while the shell is above the shooter (O4, docs/analyse/ton.md section 5) and so is skipped.
    """
    found = [t for t in found if t[0] >= nach]
    for i in range(len(found)):
        j = i
        while j + 1 < len(found) and found[j + 1][2] > found[j][2] and found[j + 1][0] - found[j][1] < 0.02:
            j += 1
        if j - i >= 4 and found[j][2] > 2000:
            explosion = next((t[0] for t in found[j + 1:] if t[2] <= 1050), None)
            return found[i][0], found[j][1], explosion
    return None, None, None


def _area(clip: str, ausschnitt: str) -> str | None:
    if ausschnitt == "voll":
        return None
    return game_area(clip) if ausschnitt == "auto" else ausschnitt


def measure(clip: str, rot: int, pegel: float, nach: float, ausschnitt: str = "auto") -> dict:
    times = picture_times(clip)
    area = _area(clip, ausschnitt)
    counts = red_counts(clip, area)
    if len(times) != len(counts):
        raise SystemExit(f"{clip}: {len(times)} timestamps, {len(counts)} pictures")
    rest = statistics.median([c for t, c in zip(times, counts) if t < times[0] + 0.5])
    picture = next(((i, t) for i, (t, c) in enumerate(zip(times, counts)) if c - rest >= rot), None)
    start, levels = sound_levels(clip)
    peak = max(levels) if levels else 0.0
    onset = next((start + k * WINDOW_MS / 1000 for k, v in enumerate(levels)
                  if v >= pegel * peak and start + k * WINDOW_MS / 1000 >= nach), None)
    frame_ms = (statistics.median(b - a for a, b in zip(times, times[1:])) * 1000) if len(times) > 1 else math.nan
    result = {
        "clip": os.path.basename(clip), "ausschnitt": area or "voll", "bilder": len(times),
        "bildabstand_ms": round(frame_ms, 1),
        "ruhe_rot": rest, "bild_nr": picture[0] if picture else None,
        "bild_s": round(picture[1], 3) if picture else None,
        "bild_davor_s": round(times[picture[0] - 1], 3) if picture and picture[0] > 0 else None,
        "ton_s": round(onset, 3) if onset is not None else None, "spitze": round(peak),
    }
    fire, chirp_end, explosion = firing_and_explosion(tones(clip), nach)
    result["abschuss_s"] = round(fire, 3) if fire is not None else None
    result["explosionston_s"] = round(explosion, 3) if explosion is not None else None
    result["ton_nach_abschuss_ms"] = (round((explosion - fire) * 1000) if explosion is not None else None)
    result["bild_nach_abschuss_ms"] = (round((picture[1] - fire) * 1000) if picture and fire is not None else None)
    result["versatz_ms"] = (round((explosion - picture[1]) * 1000) if picture and explosion is not None else None)
    return result


def cmd_reihe(args: argparse.Namespace) -> int:
    times = picture_times(args.clip)
    counts = red_counts(args.clip, _area(args.clip, args.ausschnitt))
    print("art\tzeit_s\twert")
    for t, c in zip(times, counts):
        if args.von <= t <= args.bis:
            print(f"bild\t{t:.4f}\t{c}")
    start, levels = sound_levels(args.clip)
    for k, v in enumerate(levels):
        t = start + k * WINDOW_MS / 1000
        if args.von <= t <= args.bis:
            print(f"ton\t{t:.4f}\t{v:.0f}")
    return 0


def cmd_messen(args: argparse.Namespace) -> int:
    keys = ["clip", "ausschnitt", "bilder", "bildabstand_ms", "ruhe_rot", "bild_nr", "bild_davor_s", "bild_s", "ton_s",
            "abschuss_s", "explosionston_s", "ton_nach_abschuss_ms", "bild_nach_abschuss_ms", "versatz_ms"]
    print("\t".join(keys))
    for clip in args.clip:
        r = measure(clip, args.rot, args.pegel, args.nach, args.ausschnitt)
        print("\t".join("–" if r[k] is None else str(r[k]) for k in keys))
    return 0


def frame_marks(clip: str, area: str | None = None) -> list[dict[str, int]]:
    """Per picture the marks of the shell on the frame of the field that differ from the clip's first picture: edge
    ("oben" row 29, "unten" row 191, "links" column 9, "rechts" column 311) to the position along it.

    A mark is one pixel; scaled it covers up to three neighbours. An edge with more changed pixels than that (header,
    terrain or an explosion next to the frame) gives no mark."""
    scale = f"scale={WIDTH}:{HEIGHT}:flags=area"
    vf = f"crop={area},{scale}" if area else scale
    raw = _run(["ffmpeg", "-v", "error", "-i", clip, "-map", "0:v:0", "-fps_mode", "passthrough",
                "-vf", vf, "-pix_fmt", "rgb24", "-f", "rawvideo", "-"])
    size = WIDTH * HEIGHT * 3
    edges = {"oben": [(x, 29) for x in range(12, 309)], "unten": [(x, 191) for x in range(12, 309)],
             "links": [(9, y) for y in range(32, 189)], "rechts": [(311, y) for y in range(32, 189)]}
    marks: list[dict[str, int]] = []
    for start in range(0, len(raw) - size + 1, size):
        found = {}
        for edge, points in edges.items():
            changed = []
            for x, y in points:
                k = (y * WIDTH + x) * 3
                difference = sum(abs(raw[start + k + c] - raw[k + c]) for c in range(3))
                if difference > 90:
                    changed.append((difference, x if edge in ("oben", "unten") else y))
            if changed and max(p for _, p in changed) - min(p for _, p in changed) <= 2:
                found[edge] = max(changed)[1]
        marks.append(found)
    return marks


def first_flight_picture(marks: list[dict[str, int]]) -> int | None:
    """Number of the first picture with marks on at least two edges, one of them above or below (the shell's column)."""
    return next((i for i, m in enumerate(marks) if len(m) >= 2 and ("oben" in m or "unten" in m)), None)


def cmd_flug(args: argparse.Namespace) -> int:
    print("clip\terstes_flugbild_s\tabschuss_s\tabschuss_minus_flugbild_ms")
    for clip in args.clip:
        times = picture_times(clip)
        marks = frame_marks(clip, _area(clip, args.ausschnitt))
        fire, _, _ = firing_and_explosion(tones(clip), 0.0)
        picture = first_flight_picture(marks)
        seen = None if picture is None else times[picture]
        offset = "–" if fire is None or seen is None else round((fire - seen) * 1000)
        print(f"{os.path.basename(clip)}\t{seen}\t{fire if fire is None else round(fire, 3)}\t{offset}")
        if args.liste:
            for t, m in zip(times, marks):
                if m:
                    print(f"  {t:.3f}\t" + " ".join(f"{edge}={at}" for edge, at in m.items()))
    return 0


def _synthetic(path: str, video: str) -> None:
    """A clip of 4 s: firing chirp 700..2100 Hz from 1.0 s (seven steps of 15 ms), flight sound 1600 Hz, explosion 700 Hz
    at 2.0 s."""
    chirp = "+".join(f"0.3*sgn(sin(2*PI*{700 + 233 * k}*t))*between(t,{1.0 + 0.015 * k:.3f},{1.015 + 0.015 * k:.3f})"
                     for k in range(7))
    audio = (f"aevalsrc='{chirp}+0.3*sgn(sin(2*PI*1600*t))*between(t,1.2,1.99)"
             "+0.3*sgn(sin(2*PI*700*t))*between(t,2.0,2.5)':s=48000:d=4")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "lavfi", "-i", video, "-f", "lavfi", "-i", audio,
                    "-c:v", "libx264", "-pix_fmt", "yuv420p", "-c:a", "aac", "-shortest", path], check=True)


def _marks(points: list[tuple[int, int]], start: float, end: float) -> str:
    """drawbox filters for white pixels of the 320 x 200 picture while start <= t < end."""
    return "".join(f",drawbox=x={x}:y={y}:w=1:h=1:color=white:t=fill:enable='gte(t,{start})*lt(t,{end})'" for x, y in points)


def _selftest_flight(tmp: str) -> bool:
    """First flight picture at 0.95 s (remake before #420) and at 1.1 s (original) with the chirp at 1.0 s."""
    base = "color=c=0x302020:s=320x200:r=60:d=4"
    # a star in the field and a change of the header before the shot are no marks
    noise = (",drawbox=x=150:y=60:w=2:h=2:color=white:t=fill:enable='gte(t,0.5)'"
             ",drawbox=x=40:y=5:w=60:h=8:color=white:t=fill:enable='gte(t,0.6)'")
    cases = {
        # all four marks at once
        "remake": (0.95, _marks([(80, 29), (80, 191), (9, 120), (311, 120)], 0.95, 2)),
        # the picture is taken between clearing and drawing: row 191 is missing, later it is one step ahead of row 29
        "original": (1.1, _marks([(36, 29), (9, 126), (311, 126)], 1.1, 1.13)
                     + _marks([(46, 29), (48, 191), (9, 118)], 1.13, 2)),
    }
    ok = True
    for name, (start, marks) in cases.items():
        clip = os.path.join(tmp, name + ".mp4")
        _synthetic(clip, base + noise + marks + ",scale=640:400:flags=neighbor")
        picture = first_flight_picture(frame_marks(clip, _area(clip, "voll")))
        seen = None if picture is None else picture_times(clip)[picture]
        fire, _, _ = firing_and_explosion(tones(clip), 0.0)
        good = seen is not None and abs(seen - start) <= 0.02 and fire is not None and abs(fire - 1.0) <= 0.01
        print(f"selbsttest flug ({name}): erstes Flugbild {seen} s (Soll {start}), Abschuss {fire} s: "
              + ("ok" if good else "FEHLER"))
        ok = ok and good
    return ok


def cmd_selbsttest(_: argparse.Namespace) -> int:
    with tempfile.TemporaryDirectory() as tmp:
        clip = os.path.join(tmp, "probe.mp4")
        # the game area 320 x 240 in a black 640 x 400 window, as the remake's 4:3 picture in session 12 (#404)
        _synthetic(clip, "color=c=0x302020:s=320x240:r=21.5:d=4,"
                   "drawbox=x=140:y=100:w=40:h=40:color=red:t=fill:enable='gte(t,2.0)',pad=640:400:160:80:black")
        r = measure(clip, 40, 0.25, 0.0)
        flight = _selftest_flight(tmp)
    ok = r["ausschnitt"] == "320:240:160:80" and r["bild_s"] is not None and abs(r["bild_s"] - 2.0) <= 0.05 and r["abschuss_s"] is not None \
        and abs(r["abschuss_s"] - 1.0) <= 0.01 and r["versatz_ms"] is not None and abs(r["versatz_ms"]) <= 50
    print(f"selbsttest: Ausschnitt {r['ausschnitt']}, Abschuss {r['abschuss_s']} s, Bild {r['bild_s']} s, Explosionston {r['explosionston_s']} s, "
          f"Versatz {r['versatz_ms']} ms: "
          + ("ok" if ok else "FEHLER"))
    return 0 if ok and flight else 1


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest="cmd", required=True)
    p = sub.add_parser("reihe")
    p.add_argument("clip")
    p.add_argument("--von", type=float, default=0.0)
    p.add_argument("--bis", type=float, default=1e9)
    p.add_argument("--ausschnitt", default="auto")
    p.set_defaults(func=cmd_reihe)
    p = sub.add_parser("messen")
    p.add_argument("clip", nargs="+")
    p.add_argument("--rot", type=int, default=40)
    p.add_argument("--pegel", type=float, default=0.25)
    p.add_argument("--nach", type=float, default=0.0)
    p.add_argument("--ausschnitt", default="auto")
    p.set_defaults(func=cmd_messen)
    p = sub.add_parser("flug")
    p.add_argument("clip", nargs="+")
    p.add_argument("--ausschnitt", default="auto")
    p.add_argument("--liste", action="store_true")
    p.set_defaults(func=cmd_flug)
    p = sub.add_parser("selbsttest")
    p.set_defaults(func=cmd_selbsttest)
    args = parser.parse_args()
    return args.func(args)


if __name__ == "__main__":
    sys.exit(main())
