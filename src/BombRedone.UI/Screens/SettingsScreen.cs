using System.Globalization;
using BombRedone.Formats;
using BombRedone.UI.Text;

namespace BombRedone.UI.Screens;

/// <summary>What <see cref="SettingsScreen"/> shows and changes; each change applies at once.</summary>
public interface ISettingsControl
{
    /// <summary>Volume in percent, 0 to 100.</summary>
    int Volume { get; set; }

    bool FullScreen { get; set; }

    /// <summary>The picture is stretched to 4:3.</summary>
    bool AspectCorrection { get; set; }

    /// <summary>Game Options, Sound Options and the number of games are remembered for the next start.</summary>
    bool RememberOptions { get; set; }

    /// <summary>Names of the keys of a turn that are not those of the original.</summary>
    IReadOnlyDictionary<TurnKey, string> ChangedKeys { get; }

    /// <summary>Gives the turn the keys of the original back.</summary>
    void RestoreKeys();

    /// <summary>The gamepad is used.</summary>
    bool Gamepad { get; set; }

    /// <summary>The buttons of a turn.</summary>
    PadBindings PadButtons { get; }

    /// <summary>Gives the turn the buttons it had at first.</summary>
    void RestorePadButtons();

    /// <summary>The next key or button that goes down is the one for <see cref="ChooseKey"/> or <see cref="ChoosePadButton"/>.</summary>
    void StartChoice();

    /// <summary>
    /// Asked in each update after <see cref="StartChoice"/>: null while no key has gone down; then the choice is over and the
    /// text says why the key was not taken, empty if it was or the player gave up with Esc.
    /// </summary>
    string? ChooseKey(TurnKey action);

    /// <summary>
    /// Like <see cref="ChooseKey"/> for a button of the gamepad; the text says which action has got the old button of
    /// <paramref name="action"/>.
    /// </summary>
    string? ChoosePadButton(PadAction action);

    void RestoreDefaults();
}

/// <summary>
/// [APPROX] The settings of the remake (E3, decisions R9-D2 and R9-D3), opened from the main menu; the original has no such
/// screen. English like the game, drawn over the picture of the menu, which stands still meanwhile.
/// </summary>
/// <remarks>
/// A page is a list of rows, each with its own effect; a new setting is a new row. Up and Down choose a row, Left and Right
/// (left and right mouse button) change its value, Enter and Space switch it or carry it out, Esc goes back.
/// </remarks>
public sealed class SettingsScreen : IScreen
{
    /// <summary>The panel, without its bevel.</summary>
    public const int PanelLeft = 24, PanelTop = 8, PanelRight = 295, PanelBottom = 191;

    /// <summary>Row n covers the lines from FirstRowTop + n · RowPitch on.</summary>
    public const int FirstRowTop = 32, RowPitch = 10;

    /// <summary>The same on the page of the gamepad buttons, which has more rows.</summary>
    public const int PadRowPitch = 9;

    private const int TitleY = 20, HintY = 183, VolumeStep = 10;

    private const byte TitleColor = 1, LabelColor = 0, ValueColor = 14, SelectedColor = 15;

    private const string Hint = "Arrows: change  Esc: back", KeysHint = "Enter: new key  Esc: back",
        KeyChoiceHint = "Press the new key.  Esc: cancel", PadHint = "Enter: new button  Esc: back",
        PadChoiceHint = "Press the button.  Esc: cancel";

    /// <summary>One line of a page.</summary>
    /// <param name="Value">Text at the right edge; null: none.</param>
    /// <param name="Change">Gets −1 for Left, 1 for Right and 0 for Enter or Space.</param>
    /// <param name="Arrows">Left and Right work too; otherwise only Enter, Space and a click.</param>
    private sealed record Row(string Label, Func<string>? Value, Action<int> Change, bool Arrows = true);

    private sealed record Page(string Title, string Hint, IReadOnlyList<Row> Rows, Action Back, int Pitch = RowPitch)
    {
        public int Selection { get; set; }
    }

    private readonly ISettingsControl _control;
    private readonly Surface _background = new();
    private readonly GraphText _text;
    private readonly Page _main;
    private readonly Page _keys;
    private readonly Page _padButtons;
    private Page _page;

    /// <summary>While a new key or button is to be pressed: asks for it, and the hint.</summary>
    private (Func<string?> Ask, string Hint)? _choosing;

    /// <summary>Shown instead of the hint until the next key or click.</summary>
    private string _message = "";

    private bool _closed;

    /// <summary>A mouse button pressed on this screen or before it is still down.</summary>
    private bool _buttonDown = true;

    /// <param name="font">8 x 8 DefaultFont.</param>
    /// <param name="background">The picture of the menu (palette indices and palette); copied, not changed.</param>
    public SettingsScreen(BitmapFont font, Surface background, ISettingsControl control)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(background);
        ArgumentNullException.ThrowIfNull(control);
        _control = control;
        _text = new GraphText(font);
        background.Pixels.CopyTo(_background.Pixels, 0);
        background.Palette.CopyTo(_background.Palette, 0);
        _main = _page = new Page("Settings", Hint,
        [
            new Row("Volume", () => _control.Volume.ToString(CultureInfo.InvariantCulture) + " %", ChangeVolume),
            Switch("Full Screen (F11)", () => _control.FullScreen, value => _control.FullScreen = value),
            Switch("4:3 Picture (F12)", () => _control.AspectCorrection, value => _control.AspectCorrection = value),
            Command("Keys", () => Open(_keys!)),
            Switch("Gamepad", () => _control.Gamepad, value => _control.Gamepad = value),
            Command("Gamepad Buttons", () => Open(_padButtons!)),
            Switch("Remember Game Options", () => _control.RememberOptions, value => _control.RememberOptions = value),
            Command("Restore Defaults", _control.RestoreDefaults),
            Command("Done", Close),
        ], Close);
        _keys = new Page("Keys in a Turn", KeysHint,
        [
            .. TurnKeys.All.Select(KeyRow),
            Command("Original Keys", _control.RestoreKeys),
            Command("Back", BackToMain),
        ], BackToMain);
        _padButtons = new Page("Gamepad in a Turn", PadHint,
        [
            .. PadBindings.Actions.Select(a => ChoiceRow(PadBindings.Label(a), () => _control.PadButtons.Name(a),
                () => _control.ChoosePadButton(a), PadChoiceHint)),
            Command("Original Buttons", _control.RestorePadButtons),
            Command("Back", BackToMain),
        ], BackToMain, PadRowPitch);
    }

    /// <summary>Title of the page shown.</summary>
    public string Title => _page.Title;

    /// <summary>The rows of the page shown.</summary>
    public IReadOnlyList<(string Label, string Value)> Rows => [.. _page.Rows.Select(r => (r.Label, r.Value?.Invoke() ?? ""))];

    /// <summary>The chosen row.</summary>
    public int Selection => _page.Selection;

    /// <summary>The line below the rows.</summary>
    public string BottomLine => _choosing is { } choice ? choice.Hint : _message.Length > 0 ? _message : _page.Hint;

    /// <returns>null once the player leaves the settings.</returns>
    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        var button = input.Mouse != MouseButtons.None;
        if (_choosing is { } choice)
        {
            // The new key itself moves nothing on this screen; a click gives up.
            var result = choice.Ask();
            _message = result ?? "";
            if (result is not null || (button && !_buttonDown))
                _choosing = null;
            _buttonDown = button;
            return this;
        }

        foreach (var key in input.Keys)
        {
            Type(key);
            if (_closed)
                return null;
            if (_choosing is not null)
                break;
        }

        if (button && !_buttonDown)
            Click(input);
        _buttonDown = button;
        return _closed ? null : this;
    }

    public void Draw(Surface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (surface.Width != Surface.OriginalWidth || surface.Height != Surface.OriginalHeight)
            throw new ArgumentException("The settings draw into a 320 x 200 surface only.", nameof(surface));
        _background.Pixels.CopyTo(surface.Pixels, 0);
        _background.Palette.CopyTo(surface.Palette, 0);
        MenuGraphics.Frame(surface, PanelLeft, PanelTop, PanelRight, PanelBottom, MenuGraphics.FrameFace, 15, MenuGraphics.FrameDark);
        Write(surface, HorizontalJustify.Center, 160, TitleY, TitleColor, _page.Title);
        for (var i = 0; i < _page.Rows.Count; i++)
        {
            var row = _page.Rows[i];
            var top = FirstRowTop + i * _page.Pitch;
            var y = top + _page.Pitch / 2;
            var selected = i == _page.Selection;
            if (selected)
                MenuGraphics.Bar(surface, PanelLeft + 4, top, PanelRight - 4, top + _page.Pitch - 1, MenuGraphics.FrameDark);
            Write(surface, HorizontalJustify.Left, PanelLeft + 8, y, selected ? SelectedColor : LabelColor, row.Label);
            if (row.Value is { } value)
                Write(surface, HorizontalJustify.Right, PanelRight - 7, y, ValueColor, value());
        }

        Write(surface, HorizontalJustify.Center, 160, HintY, LabelColor, BottomLine);
    }

    private void Write(Surface surface, HorizontalJustify justify, int x, int y, byte color, string text)
    {
        _text.SetTextJustify(justify, VerticalJustify.Center);
        _text.Color = color;
        _text.OutTextXY(surface, x, y, text);
    }

    private void Type(ushort key)
    {
        _message = "";
        switch (key)
        {
            case BiosKey.Up:
                _page.Selection = Math.Max(0, _page.Selection - 1);
                break;
            case BiosKey.Down:
                _page.Selection = Math.Min(_page.Rows.Count - 1, _page.Selection + 1);
                break;
            case BiosKey.Left or BiosKey.Right when _page.Rows[_page.Selection].Arrows:
                Change(key == BiosKey.Left ? -1 : 1);
                break;
            case BiosKey.Enter or BiosKey.Space:
                Change(0);
                break;
            case BiosKey.Escape:
                _page.Back();
                break;
        }
    }

    /// <summary>A click on a row chooses it and acts like Left or Right; one beside the rows does nothing.</summary>
    private void Click(ScreenInput input)
    {
        _message = "";
        var x = input.MouseX / 2;
        var row = (input.MouseY - FirstRowTop) / _page.Pitch;
        if (x < PanelLeft || x > PanelRight || input.MouseY < FirstRowTop || row >= _page.Rows.Count)
            return;
        _page.Selection = row;
        Change(input.MouseHolds(MouseButtons.Right) ? 1 : -1);
    }

    private void Change(int direction) => _page.Rows[_page.Selection].Change(direction);

    private void Open(Page page)
    {
        _page = page;
        page.Selection = 0;
    }

    private void BackToMain() => _page = _main;

    private Row KeyRow(TurnKey key) =>
        ChoiceRow(TurnKeys.Label(key), () => KeyText(key), () => _control.ChooseKey(key), KeyChoiceHint);

    private Row ChoiceRow(string label, Func<string> value, Func<string?> ask, string hint) => new(label, value, _ =>
    {
        _choosing = (ask, hint);
        _control.StartChoice();
    }, Arrows: false);

    /// <summary>Enter always fires.</summary>
    private string KeyText(TurnKey key) =>
        TurnKeys.Name(key, _control.ChangedKeys) + (key == TurnKey.Fire ? "/Enter" : "");

    private void Close() => _closed = true;

    /// <summary>Enter goes on from 100 % to 0, like the numbers of the main menu.</summary>
    private void ChangeVolume(int direction)
    {
        var volume = _control.Volume + (direction < 0 ? -VolumeStep : VolumeStep);
        _control.Volume = direction == 0 && _control.Volume >= 100 ? 0 : Math.Clamp(volume, 0, 100);
    }

    private static Row Switch(string label, Func<bool> get, Action<bool> set) =>
        new(label, () => OptionsSettings.YesNo(get()), _ => set(!get()));

    private static Row Command(string label, Action carryOut) => new(label, null, _ => carryOut(), Arrows: false);
}
