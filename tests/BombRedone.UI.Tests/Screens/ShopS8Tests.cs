using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Save;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// DOSBox session 8, block D2 (#312, docs/analyse/bildvergleich-s8.md §5): s7-2-schild-vorlauf loaded (s8_58), Player 1
/// wins the round, status screen (s8_60), shop of Player 1 with 4000 dollars (s8_61), Incinerator chosen with Space (s8_62)
/// and bought with P (s8_63). The course of the round was not recorded: the round is taken as won by the team of Player 1
/// with nothing else changed. Kauf and Done are silent in the recording (two WAV with peak 0) as in the remake: the shop
/// has no sound place (ton.md section 3, 108 places of the probe, none in the shop) and ShopScreen no sound output.
/// Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class ShopS8Tests(ITestOutputHelper output)
{
    private static readonly (int, int) Centre = (160, 100);

    private static (IScreen First, ScoreBattleFlow Flow) Load()
    {
        var storage = new MemorySaveStorage();
        storage.Write("GAME1", File.ReadAllBytes(S7Saves.PathOf("s7-2-schild-vorlauf.TWS")));
        var saving = new SaveSession(storage);
        var random = new TurboPascalRandom(0);
        var image = saving.Load("GAME1", random);
        var battle = BattleSequence.FromSave(image, saving, random, null, ItemCatalog.Original);
        var winner = battle.Records.InOrder.Single(r => r.Name == "Player 1").Team;
        var flow = new ScoreBattleFlow(S7Pictures.Fonts(), battle, ItemCatalog.Original, image.Globals.AllComputers,
            r => S7Pictures.Color(r.Account.Number), image.TeamName, () => null, complete => complete(winner));
        return (flow.Resume()!, flow);
    }

    private static byte[] Dac(IScreen screen) => screen switch
    {
        ScoreScreen s => s.Dac.ToArray(),
        ShopScreen s => s.Dac.ToArray(),
        _ => throw new InvalidOperationException(screen.GetType().Name),
    };

    [GameDataFact]
    public void Status_and_shop_of_block_D2_match_s8_58_to_s8_63()
    {
        var screen = Load().First;
        S7Pictures.AssertMenu("s8_58_d2-wertung-geladen.png", S8Pictures.Pixels(screen), Dac(screen), Centre, output);

        screen = S8Pictures.Press(screen, BiosKey.Enter)!;
        Assert.IsType<ScoreScreen>(screen);
        // The score of Player 2 (line 2, x 230..275) depends on the round, which was not recorded: in the original it lost
        // 1000 in it (-23000 in s8_60), here nothing happens in the round. Everything else matches.
        var (pixels, _) = S7Pictures.Read("s8_60_d2-wertung-nach-sieg.png");
        var ours = S8Pictures.Pixels(screen);
        var diff = S7Pictures.Differences(pixels, ours)
            .Where(d => !(d.X - 160 is >= 0 and < 11 && d.Y - 100 is >= 0 and < 16)).ToList();
        output.WriteLine($"s8_60: {diff.Count} pixels outside the cursor " + string.Join(" ", diff.Take(12)));
        Assert.All(diff, d => Assert.True(d.X is >= 230 and <= 275 && d.Y is >= 108 and <= 115, $"{d}"));

        screen = S8Pictures.Press(screen, BiosKey.Enter)!;
        Assert.IsType<ShopScreen>(screen);
        S7Pictures.AssertMenu("s8_61_d2-einkauf.png", S8Pictures.Pixels(screen), Dac(screen), null, output);
        screen = S8Pictures.Press(screen, BiosKey.Space)!;
        S7Pictures.AssertMenu("s8_62_d2-einkauf-auswahl.png", S8Pictures.Pixels(screen), Dac(screen), null, output);
        screen = S8Pictures.Press(screen, StatisticProbeTests.Key("P"))!;
        S7Pictures.AssertMenu("s8_63_d2-einkauf-gekauft.png", S8Pictures.Pixels(screen), Dac(screen), null, output);
    }
}
