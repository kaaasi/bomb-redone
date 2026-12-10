using BombRedone.Formats;
using BombRedone.Tests.Support;

namespace BombRedone.Formats.Tests;

/// <summary>
/// Reader of saved games against the files of DOSBox sessions 5 and 6 (reference repository, <c>original/spielstaende/</c>,
/// never in this repository; spur <c>tws-abgleich</c>, round 4). Settings and course of each recording: README of that
/// folder and <c>bilder/runde-1/README.md</c>. Numbers 1–7 refer to the list "Benötigte Originalstände" in
/// <c>docs/formate/spielstand.md</c>.
/// </summary>
public class SavedGameSessionTests
{
    /// <summary>
    /// File, players, computers and team play as noted in the README of the recording: s5-1 (no. 1), s5-2 autosave and
    /// dialog (no. 2), s5-3 and its replacement s6-3 (no. 3, 2 humans and 8 computers), s5-4 and its replacement s6-4
    /// (no. 4, 3 humans and 3 computers, team play), s5-5 (no. 5, against Mr. Stupid), s5-6 (no. 6), s5-7 (no. 7, BOSS.TWS).
    /// </summary>
    public static TheoryData<string, int, int, bool> Files() => new()
    {
        { "s5-1-grundfall.TWS", 2, 0, false },
        { "s5-2-autosave.TWS", 2, 0, false },
        { "s5-2-dialog.TWS", 2, 0, false },
        { "s5-3-computer.TWS", 10, 8, false },
        { "s5-4-teams.TWS", 6, 3, true },
        { "s5-5-einkauf.TWS", 2, 1, false },
        { "s5-6-optionen.TWS", 2, 0, false },
        { "s5-7-boss.TWS", 2, 0, false },
        { "s6-3-computer.TWS", 10, 8, false },
        { "s6-4-teams.TWS", 6, 3, true },
    };

    internal static string PathOf(string name) => SavedGameOriginalTests.PathOf(name);

    /// <summary>
    /// Part 1 of the spur: every file has the length of the formula (no bytes after the team table), reads with the
    /// noted player and computer count and writes back byte for byte. Humans have control 1 (keyboard, the recordings
    /// use no mouse), computers 3 with an intelligence block.
    /// </summary>
    [GameDataTheory]
    [MemberData(nameof(Files))]
    public void ReadsAndRoundTrips(string name, int players, int computers, bool teamPlay)
    {
        var bytes = File.ReadAllBytes(PathOf(name));

        var game = SavedGame.Read(bytes);

        Assert.Equal(SavedGame.SizeFor(players, computers), bytes.Length);
        Assert.Equal(players, game.Globals.PlayerCount);
        Assert.Equal(players, game.Players.Count);
        Assert.Equal(computers, game.Players.Count(p => p.IsComputer));
        Assert.All(game.Players, p => Assert.Equal(p.IsComputer ? SavedGamePlayer.ComputerControl : 1, p.Control));
        Assert.All(game.Players, p => Assert.Equal(p.IsComputer, p.Intelligence is not null));
        Assert.Equal(teamPlay, game.Globals.TeamPlay);
        Assert.True(game.TrailingBytes.IsEmpty);
        Assert.Equal(bytes, game.ToBytes());
    }
}
