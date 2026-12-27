using BombRedone.Formats;
using BombRedone.UI;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop.Tests;

/// <summary>The settings of the remake (E3) from one run to the next, without a window.</summary>
public sealed class RemakeSettingsTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("bomb-settings-").FullName;
    private readonly StringWriter _errors = new();

    private string Own => Path.Combine(_root, UserData.FolderName);

    private string SettingsFile => Path.Combine(Own, SettingsMemory.FileName);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>Options that all differ from the defaults of BOMBCFG.EXE.</summary>
    internal static readonly GameConfig Options = new()
    {
        SoundEffects = false, FlySound = true, Wind = WindSetting.Gale, CrumblePercent = 45, Wall = WallSetting.Warp,
        InvisibleShot = true, ShotTrail = false, GamesToPlay = 25, TanksFall = false, Background = 3, PaletteSpeed = 7,
        ComputersBuy = false, TeamPlay = true,
    };

    /// <summary>Settings of which none is the default.</summary>
    internal static readonly RemakeSettings Changed = new()
    {
        Volume = 35,
        Keys = KeyBindings.Of([(TurnKey.Fire, Keys.F), (TurnKey.TurretLeft, Keys.NumPad7)]),
        Gamepad = true,
        PadButtons = PadBindings.Original.With(PadAction.Fire, PadButtons.LeftShoulder),
        RememberOptions = true,
        Options = GameOptions.Of(Options),
    };

    private SettingsMemory Memory(bool replay = false) => new(Own, replay, _errors);

    private void Put(string text)
    {
        Directory.CreateDirectory(Own);
        File.WriteAllText(SettingsFile, text);
    }

    private void Save(RemakeSettings settings)
    {
        var memory = Memory();
        memory.Current = settings;
        memory.Save();
        Assert.Equal("", _errors.ToString());
    }

    private static void AssertSame(RemakeSettings expected, RemakeSettings actual) =>
        Assert.Equal(System.Text.Encoding.UTF8.GetString(expected.ToJson()), System.Text.Encoding.UTF8.GetString(actual.ToJson()));

    [Fact]
    public void The_next_run_gets_what_the_last_one_left()
    {
        Save(Changed);

        AssertSame(Changed, Memory().Current);
        Assert.Equal([SettingsFile], Directory.GetFiles(Own));
    }

    [Fact]
    public void Without_a_file_the_default_applies_and_none_is_written_unless_something_changes()
    {
        var memory = Memory();
        Assert.Same(RemakeSettings.Default, memory.Current);
        Assert.Equal(100, memory.Current.Volume);
        memory.Save();

        Assert.False(Directory.Exists(Own));
        Assert.Equal("", _errors.ToString());
    }

    /// <summary>A file of the version before the gamepad keeps its settings.</summary>
    [Fact]
    public void A_file_without_the_gamepad_is_read()
    {
        Put("""{ "version": 1, "volume": 35, "keys": { "Fire": "F" }, "rememberOptions": false, "options": null }""");
        var settings = Memory().Current;
        Assert.Equal((35, false, 1), (settings.Volume, settings.Gamepad, settings.Keys.Changed.Count()));
        Assert.Empty(settings.PadButtons.Changed);
        Assert.Equal("", _errors.ToString());
    }

    [Fact]
    public void Every_cut_off_file_gives_the_default()
    {
        Save(Changed);
        var text = File.ReadAllText(SettingsFile);
        for (var length = 0; length < text.Length; length++)
        {
            File.WriteAllText(SettingsFile, text[..length]);
            Assert.Same(RemakeSettings.Default, Memory().Current);
        }

        Assert.StartsWith("Einstellungen nicht gelesen: ", _errors.ToString());
    }

    [Fact]
    public void Every_changed_byte_gives_settings_or_the_default()
    {
        Save(Changed);
        var bytes = File.ReadAllBytes(SettingsFile);
        for (var i = 0; i < bytes.Length; i++)
        {
            foreach (var value in new byte[] { 0, (byte)'9', (byte)'-', (byte)'"', 0xFF })
            {
                var changed = (byte[])bytes.Clone();
                changed[i] = value;
                File.WriteAllBytes(SettingsFile, changed);
                Assert.InRange(Memory().Current.Volume, 0, 100);
            }
        }
    }

    [Theory]
    [InlineData("\"volume\": 35", "\"volume\": 101")]
    [InlineData("\"volume\": 35", "\"volume\": -1")]
    [InlineData("\"volume\": 35", "\"volume\": 3.5")]
    [InlineData("\"volume\": 35", "\"volume\": 99999999999")]
    [InlineData("\"volume\": 35", "\"volume\": \"35\"")]
    [InlineData("\"volume\"", "\"loudness\"")]
    [InlineData("\"Fire\": \"F\"", "\"Fire\": \"Escape\"")]
    [InlineData("\"Fire\": \"F\"", "\"Fire\": \"Tab\"")] // the key of the next weapon
    [InlineData("\"Fire\": \"F\"", "\"Fire\": \"NumPad7\"")]
    [InlineData("\"Fire\": \"F\"", "\"Fire\": \"70\"")]
    [InlineData("\"Fire\": \"F\"", "\"Fire\": 70")]
    [InlineData("\"Fire\": \"F\"", "\"8\": \"F\"")]
    [InlineData("\"Fire\": \"F\"", "\"Jump\": \"F\"")]
    [InlineData("\"TurretLeft\"", "\"Fire\"")]
    [InlineData("\"keys\"", "\"buttons\"")]
    [InlineData("\"games\": 25", "\"games\": 40000")]
    [InlineData("\"games\": 25", "\"games\": 2.5")]
    [InlineData("\"teamPlay\": true", "\"teamPlay\": 1")]
    [InlineData("\"wind\"", "\"storm\"")]
    [InlineData("\"rememberOptions\": true", "\"rememberOptions\": null")]
    [InlineData("\"gamepad\": true", "\"gamepad\": 1")]
    [InlineData("\"Fire\": \"LeftShoulder\"", "\"Fire\": \"X\"")] // the button of the direction
    [InlineData("\"Fire\": \"LeftShoulder\"", "\"Fire\": \"None\"")]
    [InlineData("\"Fire\": \"LeftShoulder\"", "\"Fire\": \"Directions\"")]
    [InlineData("\"version\": 1", "\"version\": 2")]
    public void Values_without_sense_give_the_default(string from, string to)
    {
        Save(Changed);
        var text = File.ReadAllText(SettingsFile);
        Assert.Contains(from, text);
        Put(text.Replace(from, to));

        Assert.Same(RemakeSettings.Default, Memory().Current);
    }

    [Theory]
    [InlineData("\0\0\0\0")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    public void A_damaged_file_gives_the_default_and_the_next_change_replaces_it(string text)
    {
        Put(text);
        var memory = Memory();
        Assert.Same(RemakeSettings.Default, memory.Current);
        memory.Current = Changed;
        memory.Save();

        AssertSame(Changed, Memory().Current);
    }

    [Fact]
    public void A_huge_file_is_not_read()
    {
        Save(Changed);
        File.AppendAllText(SettingsFile, new string(' ', 100_000));

        Assert.Same(RemakeSettings.Default, Memory().Current);
    }

    /// <summary>The folder is a file, the settings file is a folder, the name of the draft is taken by a folder.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Where_nothing_can_be_written_the_settings_hold_for_this_run(int what)
    {
        if (what == 0)
            File.WriteAllText(Own, "");
        else
            Directory.CreateDirectory(what == 1 ? Path.Combine(SettingsFile, "x") : $"{SettingsFile}.{Environment.ProcessId}.tmp");
        var memory = Memory();
        Assert.Same(RemakeSettings.Default, memory.Current);
        memory.Current = Changed;
        memory.Save();

        Assert.Same(Changed, memory.Current);
        Assert.Contains("Einstellungen nicht gespeichert: ", _errors.ToString());
        Assert.False(File.Exists(SettingsFile));
        if (what == 1)
            Assert.Empty(Directory.GetFiles(Own));
    }

    [Fact]
    public void Drafts_of_other_runs_are_not_touched_until_they_are_old()
    {
        Directory.CreateDirectory(Own);
        var other = SettingsFile + ".1.tmp";
        var old = SettingsFile + ".2.tmp";
        var window = Path.Combine(Own, WindowMemory.FileName);
        foreach (var file in new[] { other, old, window })
            File.WriteAllText(file, "{");
        foreach (var file in new[] { old, window })
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddDays(-2));

        Save(Changed);

        Assert.Equal(new[] { SettingsFile, other, window }.Order(StringComparer.Ordinal),
            Directory.GetFiles(Own).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void A_replay_reads_the_settings_and_writes_nothing()
    {
        Save(Changed);
        var before = File.ReadAllBytes(SettingsFile);
        var memory = Memory(replay: true);
        AssertSame(Changed, memory.Current);
        memory.Current = RemakeSettings.Default;
        memory.Save();

        Assert.Equal(before, File.ReadAllBytes(SettingsFile));
    }

    /// <summary>What an error report may repeat of a message holds no folder.</summary>
    [Fact]
    public void The_messages_in_an_error_report_name_no_folder()
    {
        Directory.CreateDirectory(Path.Combine(SettingsFile, "x"));
        var memory = Memory();
        memory.Current = Changed;
        memory.Save();
        var clean = new PrivateText([]);
        foreach (var line in _errors.ToString().Split(Environment.NewLine))
            Assert.DoesNotContain(Path.GetFileName(_root), clean.CleanLine(line));
    }

    /// <summary>The thirteen options replace those of BOMB.CFG, everything else stays.</summary>
    [Fact]
    public void Options_replace_only_themselves()
    {
        var over = GameOptions.Of(Options with { TurretSpeed = 99, MouseEnabled = false }).Over(GameConfig.BombCfgDefaults);

        Assert.Equal(Options with
        {
            UserBackgroundMask = 0xFFFF, MouseEnabled = true, DirectVideo = true, ExtendedKeyboard = true, PaletteRotation = true,
            CrudeVideo = true, TurretSpeed = 8, FallSpeed = 5, ExplosionSpeed = 8, ShotSpeed = 10, LaserSpeed = 5,
            PaletteUsesRetrace = true, BossScreenMemoryKiB = 63,
        }, over);
        Save(Changed);
        Assert.Equal(over, Memory().Current.Options!.Over(GameConfig.BombCfgDefaults));
    }

    [Fact]
    public void Options_not_to_be_remembered_are_not_stored()
    {
        Save(Changed with { RememberOptions = false });

        Assert.Null(Memory().Current.Options);
    }

    /// <summary>Switched off no gamepad is asked, so the choice of a button would wait for ever (review P3-1 of #489).</summary>
    [Fact]
    public void Without_the_gamepad_switched_on_no_button_can_be_chosen()
    {
        var memory = new SettingsMemory(null, false, _errors);
        var page = new SettingsPage(memory, null, () => { }, () => []);
        var screen = new SettingsScreen(BitmapFontSubstitute.Create(), new Surface(), page);
        void Type(params ushort[] keys) => screen.Update(ReplayRig.Frame, new ScreenInput(keys.Length > 0) { Keys = keys });
        Type();
        Type([.. Enumerable.Repeat(BiosKey.Down, 5), BiosKey.Enter]);
        Assert.Equal("Gamepad in a Turn", screen.Title);
        Type(BiosKey.Enter);
        Type();
        Assert.Equal("Switch the gamepad on first.", screen.BottomLine);
        // The choice is over: the next key moves on the page.
        Type(BiosKey.Down);
        Assert.Equal(1, screen.Selection);
        Assert.Empty(memory.Current.PadButtons.Changed);

        memory.Current = memory.Current with { Gamepad = true };
        Type(BiosKey.Enter);
        Type();
        Assert.Contains("Press the button", screen.BottomLine);
    }
}
