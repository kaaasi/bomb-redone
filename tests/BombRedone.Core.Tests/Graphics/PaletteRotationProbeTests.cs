using System.Security.Cryptography;
using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;

namespace BombRedone.Core.Tests.Graphics;

/// <summary>
/// Palette rotation at the start of a round against the original unit 0C79 run in the probe (docs/analyse/feld.md
/// section 10). Expected values from <c>python3 -I tools/reverse-engineering/feld_rotation.py hashes</c>
/// (analyse/feld/rotation/hashes.tsv, cases "feld-…"): the record O8:0984 starts the rotor with, the handler on the vector
/// (0C79:00E3 forwards, 0C79:0195 backwards), SHA-256 of the entries the rotor writes (30..59, Stars 30..49) before the first tick and after every tick, position
/// and tick counter after the last tick. The menu cases are in MenuScreenRotationProbeTests.
/// </summary>
public sealed class PaletteRotationProbeTests
{
    public sealed record ProbeCase(
        string Name, string Seed, int Background, int Players, bool Retrace, int PaletteSpeed, int Ticks,
        int First, int Span, int Enabled, int Speed, bool ForwardFlag, bool Forward, string Dac0, string TicksSha,
        int PositionAfter, int CounterAfter)
    {
        public override string ToString() => Name;
    }

    public static readonly TheoryData<ProbeCase> Cases =
    [
        new("feld-b0", "12345678", 0, 2, false, 0, 10, 0, 0, 0, 1, true, true, "", "", 0, 0),
        new("feld-b1", "00000001", 1, 3, false, 0, 130, 30, 19, 1, 3, false, false, "2143fe36230a94ad090bf9dc12c399823ca41e64dc872761f66774471c998e5b", "8de94cdb11d9873efe0b30708618f1deb839428977a87b1a2cdcb4f94fd416c7", 17, 1),
        new("feld-b2", "9E3779B9", 2, 4, false, 0, 70, 30, 29, 1, 0, true, true, "511c7b5cf0ac8e47a066d99a389d00716c511a3f668aaf09340c8d11bbc426f0", "290313862d269a2ece95842ff7d09f4d12d89d106f7f108e2bda2e256a651b8b", 10, 0),
        new("feld-b3", "DEADBEEF", 3, 5, false, 0, 70, 30, 29, 1, 0, true, true, "34f808daf519354fe8886948aa9782c19dd33fa9e95e4f97e80d7e6430d888c5", "d2c3a858c2cad2f9b249f31bbee5320e971b543d0280badafaad9a6212945f7e", 10, 0),
        new("feld-b4", "0BADF00D", 4, 6, false, 0, 70, 30, 29, 1, 0, false, false, "7b099e8dfe1842b252308571e660b223940a527f5f5b2d8bf7922ab5007d2eeb", "00d737f3e65dd62196f26b98b4b6670f6813478c938f0735d4acfe7626c9c4b9", 20, 0),
        new("feld-b5", "7FFFFFFF", 5, 7, false, 0, 10, 0, 0, 0, 1, false, false, "", "", 0, 0),
        new("feld-b6", "80000000", 6, 8, false, 0, 70, 30, 29, 1, 0, false, false, "897550ffd683642e98a77b96d6eaf6f01edf26247d7d9dd4e4020d8b15563322", "3c97888ed647e43560c59d944a4352a3a020b4e2112155f844b9210bd4cad0c9", 20, 0),
        new("feld-b7", "CAFEBABE", 7, 9, false, 0, 70, 30, 29, 1, 0, true, true, "92b54b04d3eb002a91a6c1b389a4c29667675d57f7d8195da0c75da83ce9750f", "42878e4ba5dff2c279a194f22ec6c4b186e55932d0a10f80212993956c3b8ab9", 10, 0),
        new("feld-b8", "13579BDF", 8, 10, false, 0, 70, 30, 29, 1, 0, true, true, "37fba775cdda0eb75361f1529055cb18ddb09772c5e897949a0aedc0ddc80f24", "1479c84a27a37c7b8d7a0da794a1047b9e69bfb5408e9dd49198ece6ce9f03ab", 10, 0),
        new("feld-b2-pt-2", "2468ACE0", 2, 2, false, 2, 100, 30, 29, 1, 2, true, true, "950df115ab173599ae4abdc6b03d91c5052e05b13f29a8044e72414e14a4fc15", "f9fa7cd01d7352e17d9d9ca2d9ba05c18195b78b8eed399a3c96809489dcf366", 20, 0),
        new("feld-b1-pt-1", "2468ACE0", 1, 2, false, 1, 130, 30, 19, 1, 6, true, true, "2143fe36230a94ad090bf9dc12c399823ca41e64dc872761f66774471c998e5b", "620daa135e42f4be5e9c7028d04210cf521acdab371ee7e95cb47f8cbe50d902", 1, 4),
        new("feld-b3-pv-0", "FEDCBA98", 3, 3, true, 0, 70, 30, 29, 1, 0, true, true, "ea0f87810142f83bbd01889c1f7ee3748ed6375980e7a4533bcbebb04ccefc60", "8eca0972b7847884249cd9f8cd74e5f8b3d2a9f5a271c925d48290f77b948e9b", 10, 0),
    ];

    private static string Sha(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    /// <summary>Program start (0C79:04B9, 0000:0440), then the round start as O8:0984 drives the rotor.</summary>
    private static (Core.Playfield.Playfield Field, PaletteRotation Rotation) Start(ProbeCase c)
    {
        var rotation = new PaletteRotation();
        rotation.Install(c.Retrace);
        var field = Core.Playfield.Playfield.Build(
            new PlayfieldOptions(c.Players, 0, c.Background, 0xFFFF, 2, false), new TurboPascalRandom(Convert.ToUInt32(c.Seed, 16)));
        rotation.Set(RotationSetting.Off);
        if (field.TurnsRotation)
            rotation.TurnDirection();
        rotation.Set(field.Rotation(c.PaletteSpeed));
        return (field, rotation);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void The_rotor_starts_like_the_original(ProbeCase c)
    {
        var (_, rotation) = Start(c);

        Assert.Equal((c.First, c.Span, c.Enabled, 0, c.Speed, 0), (rotation.First, rotation.Span, rotation.Enabled,
            rotation.Position, rotation.Speed, rotation.Counter));
        Assert.Equal((c.ForwardFlag, c.Forward), (rotation.ForwardFlag, rotation.Forward));
        Assert.Equal(c.Retrace, rotation.Retrace);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Every_tick_writes_the_DAC_like_the_original(ProbeCase c)
    {
        var (field, rotation) = Start(c);
        var dac = field.Palette.Rgb.ToArray();
        var rows = new List<byte>();
        var written = false;
        for (var t = 0; t < c.Ticks; t++)
        {
            written |= rotation.Interrupt(dac);
            rows.AddRange(dac.AsSpan(3 * c.First, 3 * (c.Span + 1)).ToArray());
        }

        if (c.Dac0.Length == 0)
        {
            // None and Sky: the rotor stays off and writes nothing.
            Assert.False(written);
            Assert.Equal(field.Palette.Rgb.ToArray(), dac);
            return;
        }

        Assert.Equal(c.Dac0, Sha(field.Palette.Rgb.Slice(3 * c.First, 3 * (c.Span + 1))));
        Assert.Equal(c.TicksSha, Sha(rows.ToArray()));
        Assert.Equal((c.PositionAfter, c.CounterAfter), (rotation.Position, rotation.Counter));
    }

    [Fact]
    public void Each_call_of_0C79_0428_turns_the_direction_and_it_stays_for_the_next_round()
    {
        var rotation = new PaletteRotation();
        rotation.Install(retrace: false);
        Assert.True(rotation.Forward);

        rotation.TurnDirection();
        Assert.False(rotation.Forward);
        rotation.Set(RotationSetting.Off);
        Assert.False(rotation.Forward);

        rotation.TurnDirection();
        Assert.True(rotation.Forward);
    }

    [Fact]
    public void Installing_hangs_the_forward_handler_even_after_a_turn()
    {
        // [ORIGINAL] 0C79:0244 hangs 0C79:00E3 on the vector without looking at DS:E8EC.
        var rotation = new PaletteRotation();
        rotation.TurnDirection();
        rotation.Install(retrace: true);

        Assert.True(rotation.Forward);
        Assert.False(rotation.ForwardFlag);
        rotation.TurnDirection();
        Assert.True(rotation.Forward);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Removing_the_rotor_resets_like_0C79_03A7(bool retrace)
    {
        // Expected values from python3 -I tools/reverse-engineering/feld_rotation.py entfernen [--retrace] (#194): the
        // main menu rotor (30..59, Palette Speed 2) is removed after 7 ticks, a turn and 4 ticks, then installed again.
        var rotation = new PaletteRotation();
        rotation.Install(retrace);
        var colours = Enumerable.Range(0, 768).Select(i => (byte)(i / 3 % 64)).ToArray();
        var setting = RotationSetting.Over(colours, 30, 59, 2);
        rotation.Set(setting);
        var dac = (byte[])colours.Clone();
        Ticks(7);
        Assert.Equal((3, 1), (rotation.Position, rotation.Counter));
        rotation.TurnDirection();
        Ticks(4);
        Assert.Equal((1, 1, false), (rotation.Position, rotation.Counter, rotation.Forward));

        rotation.Remove();
        var removed = (byte[])dac.Clone();

        // 03A7: first, last, span, on, position 0, ticks 1; tick counter DS:E8DE, direction DS:E8EC and the buffer
        // pointer DS:E8D6:E8D8 stay; the old vector is back, so no tick reaches the rotor.
        Assert.Equal((0, 0, 0, 0, 1, 1), (rotation.First, rotation.Span, rotation.Enabled, rotation.Position, rotation.Speed,
            rotation.Counter));
        Assert.Equal((false, false, false), (rotation.Installed, rotation.Hooked, rotation.ForwardFlag));
        Assert.Same(setting.Buffer, rotation.Get().Buffer);
        Assert.False(Ticks(5));
        Assert.Equal(removed, dac);

        // A second 03A7 does nothing (DS:E8DC = 0).
        rotation.Remove();
        Assert.Equal((0, 1, false), (rotation.Enabled, rotation.Counter, rotation.Installed));

        // 0244 again: handler 00E3 whatever DS:E8EC says; off, so the ticks change neither counter nor DAC.
        rotation.Install(retrace);
        Assert.Equal((true, true, false, retrace), (rotation.Installed, rotation.Forward, rotation.ForwardFlag,
            rotation.Retrace));
        Assert.False(Ticks(5));
        Assert.Equal((0, 1), (rotation.Position, rotation.Counter));
        Assert.Equal(removed, dac);
        rotation.TurnDirection();
        Assert.Equal((true, true), (rotation.ForwardFlag, rotation.Forward));

        bool Ticks(int count)
        {
            var written = false;
            for (var t = 0; t < count; t++)
                written |= rotation.Interrupt(dac);
            return written;
        }
    }

    [Fact]
    public void Without_installation_no_tick_writes_the_DAC()
    {
        var rotation = new PaletteRotation();
        var dac = new byte[768];
        rotation.Set(RotationSetting.Over(Enumerable.Range(0, 768).Select(i => (byte)(i % 64)).ToArray(), 30, 59, 0));

        Assert.False(rotation.Advance(TimeSpan.FromSeconds(1), dac));
        Assert.All(dac, v => Assert.Equal(0, v));
    }

    [Fact]
    public void Advance_runs_one_interrupt_per_tick_length()
    {
        var rotation = new PaletteRotation();
        rotation.Install(retrace: false);
        var dac = new byte[768];
        var colours = Enumerable.Range(0, 768).Select(i => (byte)(i / 3 % 64)).ToArray();
        rotation.Set(RotationSetting.Over(colours, 30, 59, 0));

        rotation.Advance(PaletteRotation.TimerTick * 3 - TimeSpan.FromTicks(1), dac);
        Assert.Equal(2, rotation.Position);
        rotation.Advance(TimeSpan.FromTicks(1), dac);
        Assert.Equal(3, rotation.Position);

        // Position 2 written last: DAC 30 + m = colour 30 + (m + 2) mod 30.
        Assert.Equal(32, dac[90]);
        Assert.Equal(30, dac[3 * 58]);
    }

    [Fact]
    public void Disable_and_enable_count_like_the_original()
    {
        var rotation = new PaletteRotation();
        rotation.Install(retrace: false);
        rotation.Set(RotationSetting.Over(new byte[768], 30, 59, 0));

        rotation.Disable();
        rotation.Disable();
        rotation.Enable();
        Assert.Equal(0, rotation.Enabled);
        rotation.Enable();
        rotation.Enable();
        Assert.Equal(1, rotation.Enabled);
    }
}
