namespace BombRedone.UI.Screens;

/// <summary>A field for a name or number in which the gamepad changes the character under the cursor.</summary>
/// <param name="Characters">Characters Up and Down go through, in their order; the field takes each of them from the keyboard.</param>
/// <param name="Current">The character under the cursor.</param>
/// <param name="Cursor">Position of the cursor, from 1 on.</param>
/// <param name="Length">Longest text; the cursor stands one behind it when a text of that length is opened.</param>
public sealed record PadTextField(string Characters, char Current, int Cursor, int Length);

/// <summary>A screen that has a <see cref="PadTextField"/> at times.</summary>
public interface IPadTextScreen
{
    /// <summary>The field while it is open, otherwise null.</summary>
    PadTextField? PadText { get; }
}

/// <summary>A dialog in the turn of a gamepad player that has buttons of its own (<see cref="PadDialogs.Buttons"/>).</summary>
public enum PadDialog
{
    None,

    /// <summary>The target selection of the guidance.</summary>
    Target,

    /// <summary>The first page of the MIRV dialog.</summary>
    MirvPattern,

    /// <summary>The second page of the MIRV dialog, from which B goes back.</summary>
    MirvDetonation,
}

/// <summary>The buttons of the dialogs.</summary>
public static class PadDialogs
{
    /// <summary>
    /// The buttons a dialog has for itself. They are fixed, so a window the player has put on one of them must not open there:
    /// the dialog could not be ended.
    /// </summary>
    public static PadButtons Buttons(this PadDialog dialog) => dialog switch
    {
        PadDialog.None => PadButtons.None,
        PadDialog.Target => PadButtons.Directions | PadButtons.A,
        _ => PadButtons.Directions | PadButtons.A | PadButtons.B | PadButtons.X,
    };
}

/// <summary>A screen with the turn of a player.</summary>
public interface IPadTurnScreen
{
    /// <summary>The dialog of the turn that is open.</summary>
    PadDialog Dialog { get; }
}

/// <summary>
/// [APPROX] The gamepad outside the turns (E4, R9-D6 = B and D), only in the remake: which buttons count, and the keys they type
/// on the screen of the moment. Everything follows from the time and the buttons of the updates, so a replay does the same.
/// </summary>
public sealed class PadMenu
{
    /// <summary>A direction held down repeats: first after this time, then every <see cref="RepeatPitch"/>.</summary>
    public static readonly TimeSpan RepeatDelay = TimeSpan.FromMilliseconds(400);

    /// <inheritdoc cref="RepeatDelay"/>
    public static readonly TimeSpan RepeatPitch = TimeSpan.FromMilliseconds(80);

    /// <summary>Characters of the player and team names: those of the keyboard, 32 to 125.</summary>
    public const string NameCharacters = " ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" + "!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}";

    /// <summary>Characters of the names of saved games.</summary>
    public const string FileCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    /// <summary>Characters of a number.</summary>
    public const string Digits = "0123456789";

    private const ushort Delete = 0x5300, Backspace = 0x0E08;

    // What is down before the first update was pressed for something else.
    private PadButtons _down = PadButtons.All, _heldBack = PadButtons.All, _repeated;
    private TimeSpan _untilRepeat;
    private int _line;

    /// <summary>The buttons down, without those held back.</summary>
    public PadButtons Held { get; private set; }

    /// <summary>The buttons that went down in this update.</summary>
    public PadButtons Pressed { get; private set; }

    /// <summary>Takes the buttons of an update; called once in each.</summary>
    public void Take(TimeSpan elapsed, PadButtons buttons)
    {
        _heldBack &= buttons;
        Pressed = buttons & ~_down & ~_heldBack;
        Held = buttons & ~_heldBack;
        _down = buttons;

        var direction = Held & PadButtons.Directions;
        _repeated = PadButtons.None;
        if (direction == 0 || (Pressed & PadButtons.Directions) != 0)
        {
            _untilRepeat = RepeatDelay;
            return;
        }

        _untilRepeat -= elapsed;
        if (_untilRepeat > TimeSpan.Zero)
            return;
        // At most one repetition in an update, also after a stall.
        _untilRepeat = RepeatPitch;
        _repeated = direction;
    }

    /// <summary>The buttons down now count again once they are up: the screen has changed, they were meant for the last one.</summary>
    public void HoldBack()
    {
        _heldBack |= _down;
        Held = Pressed = _repeated = PadButtons.None;
    }

    /// <summary>The next screen begins; see <see cref="HoldBack"/>.</summary>
    public void Changed(IScreen from, IScreen to)
    {
        HoldBack();
        // The statistics lie over the status screen and return to it.
        if (from is not StatisticScreen && to is not StatisticScreen)
            _line = 0;
    }

    /// <summary><paramref name="input"/> with the keys the gamepad types on <paramref name="screen"/> behind those of the keyboard.</summary>
    public ScreenInput Type(ScreenInput input, IScreen screen)
    {
        if ((Pressed | _repeated) == 0)
            return input;
        List<ushort> words = [.. input.Keys, .. Words(screen)];
        return words.Count == input.Keys.Count ? input : input with { KeyPressed = true, Keys = words };
    }

    private IEnumerable<ushort> Words(IScreen screen)
    {
        if (screen is IPadTextScreen { PadText: { } field })
            return TextWords(field);
        return screen switch
        {
            SaveDialog => Buttons(Pressed, (PadButtons.A, BiosKey.Char('S')), (PadButtons.B, BiosKey.Char('C')),
                (PadButtons.X, BiosKey.Char('N')), (PadButtons.Y, BiosKey.Char('A')), (PadButtons.Back, BiosKey.Char('Q'))),
            // Any other key would go on to the next screen, so only three buttons do.
            ScoreScreen score => [.. Lines(score.PadLines), .. Continue(),
                .. Buttons(Pressed, (PadButtons.LeftShoulder, BiosKey.Char('S')), (PadButtons.RightShoulder, BiosKey.Char('A')))],
            ScoreTeamScreen teams => [.. Lines(teams.PadLines), .. Continue(),
                .. Buttons(Pressed, (PadButtons.LeftShoulder, BiosKey.Char('S')))],
            StatisticScreen => Continue(),
            MenuScreen => [.. Standard(),
                .. Buttons(Pressed, (PadButtons.LeftShoulder, BiosKey.Char('L')), (PadButtons.RightShoulder, BiosKey.Char('S')))],
            PlayerSelectScreen { ChoosingOpponent: false } players => [.. Standard(),
                .. Buttons(Pressed, (PadButtons.LeftShoulder, players.ControlKey(-1)), (PadButtons.RightShoulder, players.ControlKey(1)),
                    (PadButtons.Start, BiosKey.Escape))],
            _ => Standard(),
        };
    }

    /// <summary>The keys of the buttons that mean the same on all other screens.</summary>
    private IEnumerable<ushort> Standard() =>
    [
        .. Buttons(Pressed | _repeated, (PadButtons.Up, BiosKey.Up), (PadButtons.Down, BiosKey.Down),
            (PadButtons.Left, BiosKey.Left), (PadButtons.Right, BiosKey.Right)),
        .. Continue(), .. Buttons(Pressed, (PadButtons.Y, BiosKey.Char('-'))),
    ];

    private IEnumerable<ushort> Continue() =>
        Buttons(Pressed, (PadButtons.A, BiosKey.Enter), (PadButtons.B, BiosKey.Escape), (PadButtons.X, BiosKey.Space));

    /// <summary>Down and Up open the statistics of the next or the previous line, which the keyboard does with its digit.</summary>
    private IEnumerable<ushort> Lines(int count)
    {
        var step = ((Pressed & PadButtons.Down) != 0 ? 1 : 0) - ((Pressed & PadButtons.Up) != 0 ? 1 : 0);
        if (step == 0 || count == 0)
            return [];
        _line = _line == 0 && step < 0 ? count : (_line - 1 + step + count) % count + 1;
        return [BiosKey.Char((char)('0' + _line % 10))];
    }

    /// <summary>
    /// Up and Down put another character under the cursor. The field moves the cursor on after a character, except in the last
    /// place, so Left takes it back. X clears the character under the cursor, on a blank the one before it.
    /// </summary>
    private IEnumerable<ushort> TextWords(PadTextField field)
    {
        var moves = Pressed | _repeated;
        var step = ((moves & PadButtons.Up) != 0 ? 1 : 0) - ((moves & PadButtons.Down) != 0 ? 1 : 0);
        if (step != 0)
        {
            // Behind a text of full length nothing can be typed; its last character is the first in reach.
            if (field.Cursor > field.Length)
                return [BiosKey.Left];
            var at = field.Characters.IndexOf(field.Current, StringComparison.Ordinal);
            var count = field.Characters.Length;
            var next = at < 0 ? step > 0 ? 0 : count - 1 : (at + step + count) % count;
            var word = field.Characters[next] == ' ' ? BiosKey.Space : BiosKey.Char(field.Characters[next]);
            return field.Cursor < field.Length ? [word, BiosKey.Left] : [word];
        }

        return
        [
            .. Buttons(moves, (PadButtons.Left, BiosKey.Left), (PadButtons.Right, BiosKey.Right)),
            .. Buttons(Pressed, (PadButtons.X, field.Current is ' ' or '\0' ? Backspace : Delete), (PadButtons.A, BiosKey.Enter),
                (PadButtons.B, BiosKey.Escape)),
        ];
    }

    private static IEnumerable<ushort> Buttons(PadButtons pressed, params (PadButtons Button, ushort Word)[] words) =>
        words.Where(w => (pressed & w.Button) != 0).Select(w => w.Word);
}
