namespace BombRedone.Core.Graphics;

/// <summary>
/// The 16-byte record unit 0C79 takes and returns (0C79:003D / 0C79:008D; DS:A0DE, "off" DS:3706). [ORIGINAL]
/// docs/analyse/feld.md section 10: +0 first entry, +2 last entry, +4 span (entries − 1), +6 on (1), +8 position, +0Ah
/// ticks per step (byte), +0Ch buffer (3 bytes per entry, read from buffer + 3 · position).
/// </summary>
/// <param name="First">First DAC entry written (DS:E8CE).</param>
/// <param name="Span">Number of entries − 1 (DS:E8D2).</param>
/// <param name="Enabled">Word DS:E8D4; the handler steps only when it is 1.</param>
/// <param name="Position">Window position in the buffer (DS:E8DA).</param>
/// <param name="Speed">Ticks per step (DS:E8DD, only the low byte is stored).</param>
/// <param name="Buffer">Doubled colour buffer, 6-bit R, G, B per entry; null for "off".</param>
public sealed record RotationSetting(int First, int Span, int Enabled, int Position, int Speed, byte[]? Buffer)
{
    /// <summary>[ORIGINAL] DS:3706 (BOMB.EXE 0x19AF6): all zero, ticks 1, no buffer – rotation off.</summary>
    public static RotationSetting Off { get; } = new(0, 0, 0, 0, 1, null);

    /// <summary>
    /// Rotation of the entries <paramref name="first"/>..<paramref name="last"/> over their current values (doubled,
    /// position 0, on), as O2:3C37 and O8 build it: the buffer holds the entries twice (U431:000C, UCC8:0C20).
    /// </summary>
    public static RotationSetting Over(ReadOnlySpan<byte> dac, int first, int last, int speed)
    {
        if (first < 0 || last < first || last >= VgaPalette.Entries)
            throw new ArgumentOutOfRangeException(nameof(last));
        var count = last - first + 1;
        var colours = dac.Slice(3 * first, 3 * count);
        var buffer = new byte[6 * count];
        colours.CopyTo(buffer);
        colours.CopyTo(buffer.AsSpan(3 * count));
        return new RotationSetting(first, last - first, 1, 0, speed, buffer);
    }
}

/// <summary>
/// Palette rotation of the original: unit 0C79 ("CYCLER", BOMB.EXE 0x0DE30) with the interrupt handlers 0C79:00E3
/// (forwards) and 0C79:0195 (backwards); docs/analyse/feld.md section 10. One instance lives for the whole program run
/// like the unit's variables (direction, tick counter); screens hand it on. Checked against the original code in the
/// probe <c>tools/reverse-engineering/feld_rotation.py</c> (PaletteRotationProbeTests).
/// </summary>
/// <remarks>
/// [ORIGINAL] Step and direction. [APPROX] Frequency (#188, #189): the program sets no timer rate; with "PT" the handler
/// runs on INT 1Ch at the BIOS default of the timer (<see cref="TimerTick"/>), with "PV" on IRQ2 once per vertical
/// retrace of mode 13h (<see cref="RetraceTick"/>). DOSBox 0.74-3 raises no IRQ2 (the rotation stands still there);
/// the remake rotates with both settings (R3-D4 = A).
/// </remarks>
public sealed class PaletteRotation
{
    /// <summary>[APPROX] INT 1Ch: 1193182 / 65536 Hz, the BIOS default of PIT channel 0 (not set by the program).</summary>
    public static readonly TimeSpan TimerTick = TimeSpan.FromTicks(549254);

    /// <summary>[APPROX] Vertical retrace of VGA mode 13h: 25.175 MHz / (800 · 449) ≈ 70.09 Hz (hardware, not measured).</summary>
    public static readonly TimeSpan RetraceTick = TimeSpan.FromTicks(142682);

    private byte[]? _buffer;
    private TimeSpan _clock;

    /// <summary>[ORIGINAL] 0C79:04B9 (unit start): direction flag DS:E8EC = 1, not installed.</summary>
    public PaletteRotation() => ForwardFlag = true;

    /// <summary>DS:E8DC: installed by <see cref="Install"/>.</summary>
    public bool Installed { get; private set; }

    /// <summary>A handler hangs on the interrupt (after <see cref="Install"/>; 0C79:0428 hangs one on as well).</summary>
    public bool Hooked { get; private set; }

    /// <summary>DS:E8ED: "PV" (INT 0Ah, vertical retrace) instead of "PT" (INT 1Ch, timer).</summary>
    public bool Retrace { get; private set; }

    /// <summary>The handler on the vector runs forwards (0C79:00E3) or backwards (0C79:0195).</summary>
    public bool Forward { get; private set; } = true;

    /// <summary>DS:E8EC: direction 0C79:0428 turns to (1 = forwards).</summary>
    public bool ForwardFlag { get; private set; }

    public int First { get; private set; }

    public int Span { get; private set; }

    /// <summary>DS:E8D4 (word): 1 = on.</summary>
    public int Enabled { get; private set; }

    /// <summary>DS:E8DA (word).</summary>
    public int Position { get; private set; }

    /// <summary>DS:E8DD (byte).</summary>
    public int Speed { get; private set; } = 1;

    /// <summary>DS:E8DE (byte): ticks since the last step; never reset by <see cref="Set"/>.</summary>
    public int Counter { get; private set; }

    /// <summary>Length of one interrupt tick for the installed setting.</summary>
    public TimeSpan Tick => Retrace ? RetraceTick : TimerTick;

    /// <summary>
    /// [ORIGINAL] 0C79:0244(PV), called once at the start when "Palette" (DS:E8B1) is on: state 0, ticks 1, handler
    /// 0C79:00E3 (forwards, whatever DS:E8EC says) on INT 0Ah (PV) or INT 1Ch (PT). A second call does nothing.
    /// </summary>
    public void Install(bool retrace)
    {
        if (Installed)
            return;
        Installed = true;
        Hooked = true;
        Retrace = retrace;
        Forward = true;
        ResetState();
    }

    /// <summary>
    /// [ORIGINAL] 0C79:03A7 (BOMB.EXE 0x0E1D7): only when installed (DS:E8DC); state 0, ticks 1, old vector back, not
    /// installed. Tick counter, direction DS:E8EC and the buffer pointer stay. The original calls it only at program end;
    /// checked in the probe <c>feld_rotation.py entfernen</c> (#194).
    /// </summary>
    public void Remove()
    {
        if (!Installed)
            return;
        ResetState();
        Installed = false;
        Hooked = false;
    }

    /// <summary>[ORIGINAL] 0C79:003D: takes the record; the tick counter DS:E8DE stays.</summary>
    public void Set(RotationSetting setting)
    {
        ArgumentNullException.ThrowIfNull(setting);
        First = setting.First & 0xFFFF;
        Span = setting.Span & 0xFFFF;
        Enabled = setting.Enabled & 0xFFFF;
        Position = setting.Position & 0xFFFF;
        Speed = setting.Speed & 0xFF;
        _buffer = setting.Buffer;
    }

    /// <summary>[ORIGINAL] 0C79:008D: the current state as a record (Cycle Delay O2:1C05 changes the ticks and sets it back).</summary>
    public RotationSetting Get() => new(First, Span, Enabled, Position, Speed, _buffer);

    /// <summary>[ORIGINAL] 0C79:001E (BOMB.EXE 0x0DE4E): DS:E8D4 − 1.</summary>
    public void Disable() => Enabled = (Enabled - 1) & 0xFFFF;

    /// <summary>[ORIGINAL] 0C79:0027 (BOMB.EXE 0x0DE57): DS:E8D4 + 1, at most 1.</summary>
    public void Enable()
    {
        Enabled = (Enabled + 1) & 0xFFFF;
        if ((short)Enabled > 1)
            Enabled = 1;
    }

    /// <summary>
    /// [ORIGINAL] 0C79:0428 (called by O8:08F9 when Random:Real &lt; 0.5): turns DS:E8EC and hangs 0C79:00E3 (flag 1) or
    /// 0C79:0195 on the vector of DS:E8ED.
    /// </summary>
    /// <remarks>
    /// [APPROX] Without <see cref="Install"/> ("Palette" off) the original hooks the handler anyway and chains to the vector
    /// DS:E8E0 it never saved; the remake then keeps the rotation off (<see cref="Hooked"/> stays false).
    /// </remarks>
    public void TurnDirection()
    {
        ForwardFlag = !ForwardFlag;
        Forward = ForwardFlag;
    }

    /// <summary>
    /// One interrupt of the handler on the vector. [ORIGINAL] 0C79:00E3/0195 (BOMB.EXE 0x0DF13/0x0DFC5): only when DS:E8D4
    /// = 1: counter + 1; from counter ≥ ticks per step: counter 0, position &gt; span (unsigned) → 0 forwards / span
    /// backwards, DAC entries first..first + span from buffer + 3 · position (DS:E8EE, 0CC8:0D08), position ± 1.
    /// </summary>
    /// <param name="dac">The 6-bit DAC (768 bytes) the handler writes.</param>
    /// <returns>Whether DAC entries were written.</returns>
    public bool Interrupt(Span<byte> dac)
    {
        if (!Hooked || Enabled != 1)
            return false;
        Counter = (Counter + 1) & 0xFF;
        if (Counter < Speed)
            return false;
        Counter = 0;
        if (Forward)
        {
            if (Position > Span)
                Position = 0;
        }
        else if (Position > Span)
        {
            Position = Span;
        }

        var written = false;
        if (_buffer is not null)
        {
            // 0CC8:0D08: CX = (entries mod 256) · 3 bytes from 3C8h = first.
            var bytes = ((Span + 1) & 0xFF) * 3;
            var source = 3 * Position;
            for (var i = 0; i < bytes; i++)
            {
                var target = 3 * (First & 0xFF) + i;
                if (target >= dac.Length || source + i >= _buffer.Length)
                    break;
                dac[target] = (byte)(_buffer[source + i] & 0x3F);
                written = true;
            }
        }

        Position = (Position + (Forward ? 1 : -1)) & 0xFFFF;
        return written;
    }

    /// <summary>Runs the interrupts that fall into <paramref name="elapsed"/> (<see cref="Tick"/> each).</summary>
    /// <returns>Whether DAC entries were written.</returns>
    public bool Advance(TimeSpan elapsed, Span<byte> dac)
    {
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed), "Time cannot run backwards.");
        if (!Hooked)
            return false;
        var written = false;
        _clock += elapsed;
        while (_clock >= Tick)
        {
            _clock -= Tick;
            written |= Interrupt(dac);
        }

        return written;
    }

    /// <summary>The entries the rotation writes (first..first + span) while it is on; empty otherwise.</summary>
    public Range Window => Hooked && Enabled == 1 && _buffer is not null
        ? new Range(First, Math.Min(VgaPalette.Entries, First + Span + 1))
        : new Range(0, 0);

    /// <summary>
    /// [ORIGINAL] 0C79:0244/03A7: DS:E8D4, E8D2, E8CE, E8D0 and E8DA 0, E8DD 1; the buffer pointer DS:E8D6:E8D8 is
    /// not touched (unused while off; 0C79:008D returns it).
    /// </summary>
    private void ResetState()
    {
        Enabled = 0;
        Span = 0;
        First = 0;
        Position = 0;
        Speed = 1;
    }
}
