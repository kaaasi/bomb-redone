using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Save;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The first screen after loading (pictures "Nr. 8" of sessions 5 and 6, README bilder/runde-1): the status screen of the
/// saved game (docs/analyse/speichern.md SP4), built by <see cref="ScoreBattleFlow.Resume"/> from the saved game. Only the
/// mouse pointer may differ. Saved games and pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class LoadResumePictureTests
{
    internal static string StandPath(string name)
    {
        var gamedata = new DirectoryInfo(TestGameData.Load().RootDirectory);
        var resolved = gamedata.ResolveLinkTarget(returnFinalTarget: true) as DirectoryInfo ?? gamedata;
        var candidates = new[]
        {
            Environment.GetEnvironmentVariable("BOMB_SPIELSTAENDE"),
            resolved.Parent is { } parent ? Path.Combine(parent.FullName, "spielstaende") : null,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "referenz", "original", "spielstaende"),
        };
        foreach (var dir in candidates.Where(d => !string.IsNullOrEmpty(d)))
        {
            var path = Path.Combine(dir!, name);
            if (File.Exists(path))
                return path;
        }

        throw new FileNotFoundException($"{name} not found (BOMB_SPIELSTAENDE, spielstaende next to gamedata, " +
            "~/referenz/original/spielstaende). Load it with tools/claude/fetch-reference.sh (without arguments).");
    }

    /// <summary>The status screen right after loading <paramref name="stand"/>.</summary>
    internal static ScoreScreen Resume(string stand)
    {
        var files = new MemorySaveStorage();
        files.Write("GAME", File.ReadAllBytes(StandPath(stand + ".TWS")));
        var session = new SaveSession(files);
        var random = new TurboPascalRandom(0x12345678);
        var image = session.Load("GAME", random);
        var battle = BattleSequence.FromSave(image, session, random, null, ItemCatalog.Original);
        var flow = new ScoreBattleFlow(SaveDialogPictureTests.Fonts(), battle, ItemCatalog.Original,
            image.Globals.AllComputers, _ => (63, 0, 0), t => image.TeamName(t), () => null);
        return Assert.IsType<ScoreScreen>(flow.Resume());
    }

    [GameDataTheory]
    [InlineData("s5-1-grundfall", "s5_04_laden-1-status.png")]
    [InlineData("s5-2-dialog", "s5_09_laden-2-status.png")]
    [InlineData("s5-7-boss", "s5_14_laden-7-boss-status.png")]
    [InlineData("s5-6-optionen", "s5_15_laden-6-status.png")]
    [InlineData("s5-5-einkauf", "s5_21_laden-5-status.png")]
    [InlineData("s5-3-computer", "s5_25_laden-3-status.png")]
    [InlineData("s5-4-teams", "s5_32_laden-4-status.png")]
    [InlineData("s6-3-computer", "s6_08_laden-3-status.png")]
    [InlineData("s6-4-teams", "s6_21_laden-4-status.png")]
    public void First_screen_after_loading_is_the_status_screen_of_the_picture(string stand, string pictureName)
    {
        var (pixels, _) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(pictureName));
        var screen = Resume(stand).Screen;
        // The mouse pointer stands at (160, 100) in every one of these pictures.
        var differences = SaveDialogPictureTests.Differences(pixels, screen, (160, 100));
        Assert.True(differences.Count == 0, $"{differences.Count} pixels differ, first: " +
            string.Join(" ", differences.Take(20).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Screen}")));
    }
}
