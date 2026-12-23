using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Sound;

namespace BombRedone.Core.Shot;

/// <summary>
/// What the round does right after the weapon (docs/analyse/runde.md sections 5.8 and 5.9 K11): all tanks anew, landslide
/// with Crumble, falling tanks. Bit-identical to the probe (<c>feld_schuss.py post</c>, AfterShotProbeTests).
/// </summary>
public static class AfterShot
{
    // [ORIGINAL] O7:03DC: 100 (Real48 87 00 00 00 00 48).
    private static readonly Real48 Hundred = Real48.FromHex("870000000048");

    /// <summary>
    /// [APPROX] Instructions of the original between two pictures of the landslide: 1/60 s on the machine of the reference
    /// (cycles=fixed 3000, 3000 per millisecond). The original has no pictures, the screen changes with every pixel; finer
    /// steps are not visible at 60 Hz and only take memory (docs/analyse/ton.md section 12.9).
    /// </summary>
    internal const int PictureWork = 50_000;

    /// <summary>
    /// [ORIGINAL] O4:49CB (BOMB.OVR 0x156D0): U431:07BA for every record, Crumble (DS:E8A4) &gt; 0 → O7:03C1, FallDown
    /// (DS:E8B8) → O7:0020. The shot protocol and the death loop that follow belong to the turn (round 3).
    /// </summary>
    public static void Run(Playfield.Playfield field, int crumble, bool fallDown, TurboPascalRandom random,
        Action<ShotFrame>? frame = null, ISoundOutput? output = null, int fallDelay = 5)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(random);
        foreach (var tank in field.Tanks)
            field.DrawTank(tank);
        if (crumble > 0)
            Crumble(field, crumble, random, frame);
        if (fallDown)
            Fall(field, random, frame, output, fallDelay);
    }

    /// <summary>
    /// [ORIGINAL] O7:03C1 (BOMB.OVR 0x1AD57): frames anew (O7:0364), then Random:Real · 100 ≤ Crumble → landslide.
    /// </summary>
    public static void Crumble(Playfield.Playfield field, int crumble, TurboPascalRandom random, Action<ShotFrame>? frame = null)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(random);
        field.RedrawFrame();
        if (Real48.Compare(random.NextReal() * Hundred, Real48.FromInt32(crumble)) <= 0)
        {
            Landslide(field.Screen.Pixels, field.Background.Pixels, frame);
        }
    }

    /// <summary>
    /// Landslide. [ORIGINAL] U431:0496 (BOMB.EXE 0x05E46): scan the screen backwards from address 64000 for colour 2; a
    /// pixel with "air" below (0 or 30..99) moves down at once (below := 2, itself from the background buffer) and its new
    /// address goes into the list. Then passes over the list: each entry moves one row further while there is air below,
    /// otherwise it leaves the list; until the list is empty. No Random, no delay.
    /// </summary>
    /// <remarks>
    /// [APPROX] Reads beyond the 64000 screen bytes give 0 and writes there are dropped; the original reaches the rest of
    /// the video segment only for terrain in the last row, which the playfield never has.
    /// <para>
    /// The original draws every move at once into the video memory, so the terrain is seen sliding (#428). The pictures reported
    /// are its screen in exactly this order, one after every <see cref="PictureWork"/> instructions if something moved. The
    /// instructions counted here are those of the original code, a repetition of a REP each as one (AfterShotProbeTests).
    /// </para>
    /// </remarks>
    /// <param name="frame">Optional: gets the pictures on the way and the last one; it must not change the screen.</param>
    public static void Landslide(Span<byte> screen, ReadOnlySpan<byte> background, Action<ShotFrame>? frame = null)
    {
        var work = 26;                       // U431:0496–04B4 with the 10 words of REP STOSW
        var shown = 0;                       // work at the last picture reported
        frame?.Invoke(new ShotFrame(ShotFrameKind.LandslideStep));
        var list = new List<int>();
        int di = IndexBuffer.Size, count = IndexBuffer.Size;
        while (true)
        {
            // repne scasb with the direction flag set: compare, then di - 1, until equal or count = 0.
            work += 4;                       // U431:04B7–04BF
            while (count > 0)
            {
                count--;
                work++;
                var value = Read(screen, di);
                di--;
                if (value == Playfield.Playfield.TerrainColor)
                    break;
            }

            if (di == 0)
                break;
            var below = Read(screen, di + IndexBuffer.Width + 1);
            work += Compares(below);
            if (IsAir(below))
            {
                var at = di + 1;
                list.Add(at + IndexBuffer.Width);
                Write(screen, at + IndexBuffer.Width, Playfield.Playfield.TerrainColor);
                Write(screen, at, background[at]);
                work += 17;                  // U431:04D9–04F7
                Show();
            }
        }

        work += 4;                           // U431:04F9–0502
        var start = 0;
        while (true)
        {
            work += 16;                      // U431:0504–051B with the REPE SCASW up to the first entry
            while (start < list.Count && list[start] == 0)
            {
                start++;
                work++;
            }

            if (start == list.Count)
                break;
            work += 4;                       // U431:051D–0522
            for (var j = start; j < list.Count; j++)
            {
                var at = list[j];
                work += 7;                   // U431:0523–0530
                if (at == 0)
                    continue;
                var below = Read(screen, at + IndexBuffer.Width);
                work += Compares(below) + 1;
                if (IsAir(below))
                {
                    Write(screen, at + IndexBuffer.Width, Playfield.Playfield.TerrainColor);
                    Write(screen, at, background[at]);
                    list[j] = at + IndexBuffer.Width;
                    work += below == 0 ? 11 : 12;  // U431:054B–0564, for 30..99 also the jump 0543
                    Show();
                }
                else
                {
                    list[j] = 0;
                    work += 2;               // U431:0545–0549
                }
            }

            work += 4;                       // end of the list, U431:0523–0529
        }

        frame?.Invoke(new ShotFrame(ShotFrameKind.Landslide, work - shown));

        // Instructions of the comparisons with 0, 30 and 99 (U431:04C1–04D7, 0537–0541).
        static int Compares(byte value) => value == 0 ? 2 : value < 30 ? 4 : 6;

        void Show()
        {
            if (frame is null || work - shown < PictureWork)
                return;
            frame(new ShotFrame(ShotFrameKind.LandslideStep, work - shown));
            shown = work;
        }
    }

    /// <summary>
    /// Falling tanks. [ORIGINAL] O7:0020 (BOMB.OVR 0x1A9B6): frames anew; a tank stands on colour 2 or 13 (set O7:0000) at one of
    /// (x − 3 .. x + 3, y + 1) or at both (x ± 4, y + 1). Otherwise the barrel is removed, then per row: body drawn, colour,
    /// y + 1, slide away from a solid (x ± 4, y + 1), done when all nine pixels below are solid, Random(3) + 1 damage on
    /// inertia (O10:0000 with defence 1), Delay(FS), old body from the buffer. Every tank is drawn anew (U431:07BA).
    /// </summary>
    public static void Fall(Playfield.Playfield field, TurboPascalRandom random, Action<ShotFrame>? frame = null,
        ISoundOutput? output = null, int fallDelay = 5)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(random);
        field.RedrawFrame();
        var screen = field.Screen.Pixels.AsSpan();
        var background = field.Background.Pixels;
        foreach (var tank in field.Tanks)
        {
            var falls = tank.Active;
            for (var dx = -3; dx <= 3; dx++)
            {
                if (IsSolid(screen, tank.X + dx, tank.Y + 1))
                    falls = false;
            }

            if (IsSolid(screen, tank.X + 4, tank.Y + 1) && IsSolid(screen, tank.X - 4, tank.Y + 1))
                falls = false;
            if (falls)
            {
                var (bx, by) = Playfield.Playfield.BarrelOffset(tank.Angle);
                VgaDraw.CopyLine(background, screen, tank.X, tank.Y, tank.X + bx * tank.Direction, tank.Y - by);
                bool landed;
                do
                {
                    int ox = tank.X, oy = tank.Y;
                    VgaDraw.TankBody(screen, tank.X, tank.Y, tank.Color);
                    field.UpdateColor(tank);
                    landed = true;
                    tank.Y++;
                    if (IsSolid(screen, tank.X + 4, tank.Y + 1))
                        tank.X--;
                    if (IsSolid(screen, tank.X - 4, tank.Y + 1))
                        tank.X++;
                    for (var dx = -4; dx <= 4; dx++)
                    {
                        if (!IsSolid(screen, tank.X + dx, tank.Y + 1))
                            landed = false;
                    }

                    Damage.Apply(field, tank, random.Next(3) + 1, Damage.Inertia, random);
                    frame?.Invoke(ShotFrame.Fall);
                    output?.Play(SoundCommand.Delay(fallDelay));  // O7:030C: Delay(FS)
                    VgaDraw.CopyTankBody(background, screen, ox, oy);
                }
                while (!landed);
            }

            field.DrawTank(tank);
        }
    }

    private static bool IsSolid(ReadOnlySpan<byte> screen, int x, int y) =>
        Read(screen, (ushort)VgaDraw.Address(x, y)) is Playfield.Playfield.TerrainColor or Playfield.Playfield.FrameColor;

    private static bool IsAir(byte value) => value == 0 || value is >= 30 and <= 99;

    private static byte Read(ReadOnlySpan<byte> screen, int address) =>
        address is >= 0 and < IndexBuffer.Size ? screen[address] : (byte)0;

    private static void Write(Span<byte> screen, int address, byte value)
    {
        if (address is >= 0 and < IndexBuffer.Size)
            screen[address] = value;
    }
}
