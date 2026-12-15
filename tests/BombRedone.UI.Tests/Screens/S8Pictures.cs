using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Save;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The status screens of the saved games of DOSBox session 8 (reference repository <c>original/spielstaende/s8-*.TWS</c> and
/// <c>bilder/runde-1/s8_*</c>, never in this repository; spur abgleich-s8, docs/analyse/bildvergleich-s8.md): the saved game
/// is loaded like "Load Game" (<see cref="BattleSequence.FromSave"/>) and its screens come from <see cref="ScoreBattleFlow"/>.
/// </summary>
internal static class S8Pictures
{
    /// <summary>A loaded saved game: the battle, its flow and the first screen (the status screen of the saved game).</summary>
    public sealed record Loaded(SaveImage Image, BattleSequence Battle, ScoreBattleFlow Flow, IScreen First);

    /// <param name="file">Saved game in the reference repository.</param>
    /// <param name="name">
    /// Name it is loaded as: the dialog "SAVE GAME" then proposes this name (docs/analyse/speichern.md SP9), as the
    /// recording proposed it when the game was saved.
    /// </param>
    public static Loaded Load(string file, string name = "GAME1")
    {
        var storage = new MemorySaveStorage();
        storage.Write(name, File.ReadAllBytes(S7Saves.PathOf(file)));
        var saving = new SaveSession(storage);
        var random = new TurboPascalRandom(0);
        var image = saving.Load(name, random);
        var battle = BattleSequence.FromSave(image, saving, random, null, ItemCatalog.Original);
        var flow = new ScoreBattleFlow(S7Pictures.Fonts(), battle, ItemCatalog.Original, image.Globals.AllComputers,
            r => S7Pictures.Color(r.Account.Number), image.TeamName, () => null);
        var first = flow.Resume() ?? throw new InvalidOperationException("No status screen after loading.");
        return new Loaded(image, battle, flow, first);
    }

    /// <summary>The pixels a screen shows now.</summary>
    public static byte[] Pixels(IScreen screen)
    {
        var surface = new Surface();
        screen.Draw(surface);
        return surface.Pixels;
    }

    /// <summary>The 6-bit DAC of a status screen, statistics or dialog.</summary>
    public static byte[] Dac(IScreen screen) => screen switch
    {
        ScoreScreen s => s.Dac.ToArray(),
        ScoreTeamScreen t => t.Dac.ToArray(),
        StatisticScreen s => s.Dac.ToArray(),
        StatisticAddDialog d => d.Dac.ToArray(),
        _ => throw new InvalidOperationException(screen.GetType().Name),
    };

    /// <summary>A key press, followed by a frame without input (statistics close after the release).</summary>
    public static IScreen? Press(IScreen screen, ushort key)
    {
        var next = screen.Update(TimeSpan.FromMilliseconds(15), new ScreenInput(KeyPressed: true) { Keys = [key] });
        return next is StatisticScreen && screen is StatisticScreen ? next.Update(TimeSpan.FromMilliseconds(15), ScreenInput.None) : next;
    }

    /// <summary>A click of the left button at picture position (x, y): press, then release.</summary>
    public static IScreen? Click(IScreen screen, int x, int y)
    {
        var down = screen.Update(TimeSpan.FromMilliseconds(15),
            new ScreenInput(Mouse: MouseButtons.Left) { MouseX = 2 * x, MouseY = y });
        return down?.Update(TimeSpan.FromMilliseconds(15), new ScreenInput { MouseX = 2 * x, MouseY = y });
    }

    /// <summary>The picture compared with the screen (<see cref="S7Pictures.AssertMenu"/>: all pixels but the cursor).</summary>
    public static void Assert(string name, IScreen screen, (int X, int Y)? cursor, Xunit.Abstractions.ITestOutputHelper output) =>
        S7Pictures.AssertMenu(name, Pixels(screen), Dac(screen), cursor, output);
}
