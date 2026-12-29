using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>Message of the start check (R7-D3 = A): text, drawing and "any key quits".</summary>
public sealed class MissingOriginalsScreenTests : IDisposable
{
    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("bomb-missing-");

    public void Dispose() => _dir.Delete(recursive: true);

    private static readonly GameDataCheckResult NoFolder =
        new(null, [new GameDataProblem(GameDataProblemKind.FolderMissing, GameData.FolderName)]);

    private GameDataCheckResult WithProblems(params GameDataProblem[] problems) => new(new GameData(_dir.FullName), problems);

    private static MissingOriginalsScreen Create(GameDataCheckResult result, bool waitForRelease = false) =>
        new(BitmapFontSubstitute.Create(), "0.9.0", result, "/games/bomb/gamedata", waitForRelease);

    [Fact]
    public void Without_a_folder_the_message_names_the_folder_and_the_files()
    {
        var text = Create(NoFolder).PlainText;

        Assert.StartsWith("Bomb Redone 0.9.0", text);
        Assert.Contains("Tank Wars 3.2", text);
        Assert.Contains("No folder \"gamedata\" with BOMB.EXE", text);
        Assert.Contains("Expected folder:" + Environment.NewLine + " /games/bomb/gamedata" + Environment.NewLine, text);
        Assert.Contains("BOMB.EXE, BOMB.OVR, BOMB1.RAW and", text);
        Assert.Contains("Press any key to quit.", text);
    }

    [Fact]
    public void Each_problem_names_its_file()
    {
        var screen = Create(WithProblems(new GameDataProblem(GameDataProblemKind.FileMissing, "BOMB.OVR"),
            new GameDataProblem(GameDataProblemKind.ChecksumMismatch, "BOMB1.RAW"),
            new GameDataProblem(GameDataProblemKind.Unreadable, "BOMB2.RAW")));

        var lines = screen.Lines.Select(l => l.Text).ToList();
        Assert.Contains(" BOMB.OVR   missing", lines);
        Assert.Contains(" BOMB1.RAW  not Tank Wars 3.2", lines);
        Assert.Contains(" BOMB2.RAW  cannot be read", lines);
        Assert.DoesNotContain(lines, l => l.Contains("BOMB.EXE  "));
    }

    [Fact]
    public void Lines_are_printable_ascii_and_fit_the_screen()
    {
        var deep = Path.Combine(_dir.FullName, "Spiele", "Tänk Wärs", new string('x', 200));
        Directory.CreateDirectory(deep);
        var screen = Create(new GameDataCheckResult(new GameData(deep),
            [new GameDataProblem(GameDataProblemKind.FileMissing, "BOMB.EXE")]));

        Assert.All(screen.Lines, l =>
        {
            Assert.True(l.Text.Length <= MissingOriginalsScreen.Columns, l.Text);
            Assert.All(l.Text, c => Assert.InRange(c, ' ', '~'));
        });
        Assert.True(screen.Lines.Count * BitmapFont.CellSize <= Surface.OriginalHeight);
        Assert.Contains(screen.Lines, l => l.Text.StartsWith(" ...", StringComparison.Ordinal));
        Assert.Contains(screen.Lines, l => l.Text.EndsWith("xxxx", StringComparison.Ordinal));
    }

    /// <summary>#500: a long path keeps its end, and the whole message fits the screen.</summary>
    [Theory]
    [InlineData(39)]
    [InlineData(40)]
    [InlineData(156)]
    [InlineData(157)]
    [InlineData(400)]
    public void The_expected_folder_fits_the_screen_whatever_its_length(int length)
    {
        const string end = "\\Tänk Wärs\\gamedata";
        var folder = "C:\\" + new string('x', length - 3 - end.Length) + end;

        var screen = new MissingOriginalsScreen(BitmapFontSubstitute.Create(), "0.9.0", NoFolder, folder);

        Assert.All(screen.Lines, l =>
        {
            Assert.True(l.Text.Length <= MissingOriginalsScreen.Columns, l.Text);
            Assert.All(l.Text, c => Assert.InRange(c, ' ', '~'));
        });
        Assert.True(screen.Lines.Count * BitmapFont.CellSize <= Surface.OriginalHeight);
        var shown = string.Concat(screen.Lines.Where(l => l.Color == MissingOriginalsScreen.FileColor).Select(l => l.Text[1..]));
        Assert.EndsWith("\\T?nk W?rs\\gamedata", shown);
        Assert.StartsWith(length <= 156 ? "C:\\xx" : "...x", shown);
    }

    [Fact]
    public void Draw_shows_the_text_and_changes_nothing()
    {
        var screen = Create(NoFolder);
        var first = new Surface();
        var second = new Surface();

        screen.Draw(first);
        screen.Draw(second);

        Assert.Equal(first.Pixels, second.Pixels);
        Assert.Equal(first.Palette, second.Palette);
        var used = first.Pixels.Distinct().Order().ToArray();
        Assert.Equal([0, MissingOriginalsScreen.TitleColor, MissingOriginalsScreen.TextColor, MissingOriginalsScreen.FileColor], used);
        Assert.Equal(0xFF000000u, first.Palette[0]);
        Assert.Equal(0xFFFFFFFFu, first.Palette[MissingOriginalsScreen.TitleColor]);
        Assert.True(first.Pixels.Count(p => p != 0) > 1000);
    }

    [Fact]
    public void Draw_shows_the_files_in_their_colour()
    {
        var surface = new Surface();
        Create(WithProblems(new GameDataProblem(GameDataProblemKind.FileMissing, "BOMB.OVR"))).Draw(surface);

        Assert.Contains(MissingOriginalsScreen.FileColor, surface.Pixels);
    }

    [Fact]
    public void Nothing_pressed_keeps_the_screen()
    {
        var screen = Create(NoFolder);
        Assert.Same(screen, screen.Update(TimeSpan.FromSeconds(10), ScreenInput.None));
    }

    [Theory]
    [InlineData(BiosKey.Enter)]
    [InlineData(BiosKey.Escape)]
    [InlineData(BiosKey.Space)]
    [InlineData((ushort)'q')]
    public void Any_key_quits(ushort key)
    {
        var screen = Create(NoFolder);
        Assert.Null(screen.Update(TimeSpan.FromMilliseconds(16), new ScreenInput(KeyPressed: true) { Keys = [key] }));
    }

    [Fact]
    public void A_key_without_a_key_word_quits()
    {
        var screen = Create(NoFolder);
        Assert.Null(screen.Update(TimeSpan.FromMilliseconds(16), new ScreenInput(KeyPressed: true)));
    }

    [Fact]
    public void A_mouse_button_quits()
    {
        var screen = Create(NoFolder);
        Assert.Null(screen.Update(TimeSpan.FromMilliseconds(16), new ScreenInput(Mouse: MouseButtons.Left)));
    }

    [Fact]
    public void Waiting_for_release_ignores_a_key_held_at_start()
    {
        var screen = Create(NoFolder, waitForRelease: true);
        var key = new ScreenInput(KeyPressed: true) { Keys = [BiosKey.Enter] };

        Assert.Same(screen, screen.Update(TimeSpan.Zero, key));
        Assert.Same(screen, screen.Update(TimeSpan.Zero, ScreenInput.None));
        Assert.Null(screen.Update(TimeSpan.Zero, key));
    }

    [Fact]
    public void A_result_without_problems_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => Create(new GameDataCheckResult(new GameData(_dir.FullName), [])));
    }
}
