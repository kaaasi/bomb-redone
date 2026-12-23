using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Setup;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Turn;

/// <summary>
/// What a command of the turn computes and draws between its delays, in order with them (#444, docs/analyse/zug.md section 9).
/// Core names the work, <c>TurnTiming</c> of the UI its time.
/// </summary>
public sealed class TurnWorkTests
{
    [Theory]
    [InlineData(Scancode.Left, false, 45, 200, "D8 Barrel Number2")]
    [InlineData(Scancode.Left, true, 45, 200, "D8 Barrel S1750 D10 N Number2")]
    [InlineData(Scancode.Right, true, 10, 200, "D8 Barrel S2000 D10 N Number1")]
    [InlineData(Scancode.Up, true, 45, 99, "D8 S2500 D10 N Number3")]
    [InlineData(Scancode.PageDown, false, 45, 200, "D8 Number3")]
    [InlineData(Scancode.I, true, 45, 200, "D8 Flip S1750 D5 S2000 D5 S1500 D5 S1250 D5 N Arrow")]
    [InlineData(Scancode.Tab, true, 45, 200, "D8 Weapon")]
    [InlineData(Scancode.H, true, 45, 200, "D8 Guidance")]
    [InlineData(Scancode.V, false, 45, 200, "D8 Guidance")]
    [InlineData(Scancode.Esc, true, 45, 200, "D8")]
    [InlineData(null, true, 45, 200, "D8")]
    public void A_command_reports_its_work(int? key, bool sound, int angle, int power, string expected)
    {
        var random = new TurboPascalRandom(0x12345678);
        var field = Core.Playfield.Playfield.Build(new PlayfieldOptions(2, 0, 0, 0xFFFF, 2, false), random);
        var players = field.Tanks.Select(t => new TurnPlayer(t)).ToList();
        foreach (var p in players)
            p.SetDefaultStocks();
        players[0].Tank.Aim(angle, power);
        var input = new TurnInput();
        var turn = new TurnSession(field, players, input, new TurnSettings(sound)).Play(1, PlayerControl.Keyboard).GetEnumerator();
        Assert.True(turn.MoveNext());
        if (key is { } k)
            input[k] = true;

        var seen = new List<string>();
        while (turn.MoveNext() && turn.Current.Kind != TurnWaitKind.Poll)
        {
            var w = turn.Current;
            if (w.Kind != TurnWaitKind.ReleaseKeys)
                seen.Add(w.Kind switch
                {
                    TurnWaitKind.Delay => "D" + w.Value,
                    TurnWaitKind.Sound => "S" + w.Value,
                    TurnWaitKind.NoSound => "N",
                    _ => w.Work + (w.Work == TurnWork.Number ? w.Value.ToString() : ""),
                });
        }

        Assert.Equal(expected, string.Join(' ', seen));
    }
}
