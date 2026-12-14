using BombRedone.Core.Battle;
using BombRedone.UI.Text;

namespace BombRedone.UI.Screens;

/// <summary>A name box of a statistics screen: the team of a player or a member of a team, in colour 19 + record.</summary>
/// <param name="Text">Name in the box.</param>
/// <param name="Record">Record number (1-based); the text has colour 19 + record.</param>
public sealed record StatisticBox(string Text, int Record);

/// <summary>
/// Statistics of a player (O3:2508, BOMB.OVR 0x0AF94) or of a team (O3:2C8B, BOMB.OVR 0x0B717) over the status screen;
/// docs/analyse/statistik.md ST2–ST5. Like the original it draws into the video memory of the status screen and restores
/// it when it closes; the status screen then continues.
/// </summary>
public sealed class StatisticScreen : IScreen
{
    private const byte Face = MenuGraphics.FrameFace, Light = 15, Dark = MenuGraphics.FrameDark;
    private const byte LabelColor = 0, ValueColor = 14, FatalityColor = 4, TeamTitleColor = 10;

    /// <summary>[ORIGINAL] O3:2533 / O3:2CB6: the window saved with GetImage (78, 28)–(242, 172).</summary>
    private const int SavedLeft = 78, SavedTop = 28, SavedRight = 242, SavedBottom = 172;

    private readonly Surface _screen;
    private readonly Surface _background;
    private readonly Surface _saved = new();
    private readonly byte[] _dac;
    private readonly bool _team;
    private readonly IReadOnlyList<StatisticBox> _boxes;
    private readonly Func<IScreen?> _close;
    private bool _waitingForRelease;

    private StatisticScreen(ShopFonts fonts, Surface screen, Surface background, ReadOnlySpan<byte> dac, bool team,
        string title, int titleRecord, IReadOnlyList<string> values, IReadOnlyList<StatisticBox> boxes,
        IReadOnlyList<(int Record, (int Red, int Green, int Blue) Color)> colors, Func<IScreen?> close)
    {
        ArgumentNullException.ThrowIfNull(fonts);
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(background);
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(close);
        if (values.Count != StatisticValues.PlayerLabels.Count)
            throw new ArgumentException("A statistics screen has twelve values.", nameof(values));
        _screen = screen;
        _background = background;
        _team = team;
        _boxes = boxes;
        _close = close;
        _dac = dac.ToArray();
        if (_dac.Length != 768)
            throw new ArgumentException("The DAC has 256 × 3 entries.", nameof(dac));
        // [ORIGINAL] O3:254F / O3:2D4D: O10[5](record, 100) sets DAC 19 + record to the full colour of the player.
        foreach (var (record, color) in colors)
            MenuGraphics.SetRgb(_dac, ShopScreen.PlayerColorBase + record, color.Red, color.Green, color.Blue);

        MenuGraphics.CopyRect(_screen, _saved, SavedLeft, SavedTop, SavedRight, SavedBottom);
        Draw(fonts, title, titleRecord, values);
    }

    /// <summary>
    /// Statistics of a player.
    /// </summary>
    /// <param name="fonts">Fonts from BOMB.EXE.</param>
    /// <param name="screen">Video memory of the status screen; drawn into and restored on closing.</param>
    /// <param name="background">The background of the status screen (buffer DS:E5BC).</param>
    /// <param name="dac">DAC of the status screen.</param>
    /// <param name="name">Name of the player.</param>
    /// <param name="record">Record number (line of the status screen).</param>
    /// <param name="color">6-bit colour of the player at full energy.</param>
    /// <param name="values">Values of <see cref="StatisticValues.ForPlayer"/>.</param>
    /// <param name="team">With Team Play the name of the player's team (box at the bottom left), otherwise null.</param>
    /// <param name="close">Next screen after closing (the status screen).</param>
    public static StatisticScreen ForPlayer(ShopFonts fonts, Surface screen, Surface background, ReadOnlySpan<byte> dac,
        string name, int record, (int Red, int Green, int Blue) color, IReadOnlyList<string> values, string? team,
        Func<IScreen?> close) =>
        new(fonts, screen, background, dac, false, name, record, values,
            team is null ? [] : [new StatisticBox(team, record)], [(record, color)], close);

    /// <summary>Statistics of a team.</summary>
    /// <param name="fonts">Fonts from BOMB.EXE.</param>
    /// <param name="screen">Video memory of the team status screen; drawn into and restored on closing.</param>
    /// <param name="background">The background of the single status screen (buffer DS:E5BC).</param>
    /// <param name="dac">DAC of the team status screen.</param>
    /// <param name="name">Name of the team.</param>
    /// <param name="members">Names and record numbers of the members in record order, with their colours.</param>
    /// <param name="values">Values of <see cref="StatisticValues.ForTeam"/>.</param>
    /// <param name="close">Next screen after closing (the team status screen).</param>
    public static StatisticScreen ForTeam(ShopFonts fonts, Surface screen, Surface background, ReadOnlySpan<byte> dac,
        string name, IReadOnlyList<(StatisticBox Box, (int Red, int Green, int Blue) Color)> members,
        IReadOnlyList<string> values, Func<IScreen?> close)
    {
        ArgumentNullException.ThrowIfNull(members);
        return new(fonts, screen, background, dac, true, name, 0, values, [.. members.Select(m => m.Box)],
            [.. members.Select(m => (m.Box.Record, m.Color))], close);
    }

    /// <summary>6-bit DAC of the screen.</summary>
    public ReadOnlySpan<byte> Dac => _dac;

    /// <summary>
    /// [ORIGINAL] O3:2B62–2BB6 / O3:3403–3452: a key (left unread, the BIOS buffer is emptied) or a mouse button ends the
    /// statistics after both buttons are released.
    /// </summary>
    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        var held = input.MouseHolds(MouseButtons.Left) || input.MouseHolds(MouseButtons.Right);
        if (!_waitingForRelease)
        {
            if (input.Keys.Count == 0 && !held)
                return this;
            _waitingForRelease = true;
        }

        if (held)
            return this;
        Restore();
        return _close();
    }

    public void Draw(Surface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (surface.Width != _screen.Width || surface.Height != _screen.Height)
            throw new ArgumentException("The statistics draw into a 320 x 200 surface only.", nameof(surface));
        _screen.Pixels.CopyTo(surface.Pixels, 0);
        MenuGraphics.ApplyDac(_dac, surface);
    }

    /// <summary>Position of name box k of a team (0-based). [ORIGINAL] O3:2D52–2D7D: x = 64k + 32, y = 3; from k = 5 one row lower.</summary>
    public static (int X, int Y) MemberBox(int k) => k > 4 ? (64 * k + 32 - 320, 181) : (64 * k + 32, 3);

    private void Draw(ShopFonts fonts, string title, int titleRecord, IReadOnlyList<string> values)
    {
        var text = new GraphText(fonts.Default);
        text.SetTextStyle(fonts.Small, TextDirection.Horizontal, 1);
        text.SetUserCharSize(1, 1, 1, 1);
        text.SetTextJustify(HorizontalJustify.Center, VerticalJustify.Top);
        if (_team)
        {
            // [ORIGINAL] O3:2CF2–2E06: a box per member with the name shortened until it is narrower than 60.
            for (var k = 0; k < _boxes.Count; k++)
            {
                var (x, y) = MemberBox(k);
                var name = _boxes[k].Text;
                while (name.Length > 0 && text.TextWidth(name) >= 60)
                    name = name[..^1];
                text.Color = (byte)(ShopScreen.PlayerColorBase + _boxes[k].Record);
                MenuGraphics.Frame(_screen, x - 29, y, x + 29, y + 15, Face, Light, Dark);
                text.OutTextXY(_screen, x, y + 1, name);
            }
        }
        else if (_boxes.Count != 0)
        {
            // [ORIGINAL] O3:2554–25DC: with Team Play the team of the player at the bottom left.
            text.Color = (byte)(ShopScreen.PlayerColorBase + _boxes[0].Record);
            MenuGraphics.Frame(_screen, 2, 180, 84, 195, Face, Light, Dark);
            text.OutTextXY(_screen, 42, 181, _boxes[0].Text);
        }

        // [ORIGINAL] O3:25E1–2672 / O3:2E13–2E9D: window, title, line in colour 0.
        MenuGraphics.Frame(_screen, 80, 30, 240, 170, Face, Light, Dark);
        text.Color = _team ? TeamTitleColor : (byte)(ShopScreen.PlayerColorBase + titleRecord);
        text.OutTextXY(_screen, 160, 33, title);
        MenuGraphics.Line(_screen, 80, 47, 240, 47, 0);

        // [ORIGINAL] O3:2673–27DE / O3:2EA2–3011: labels in colour 0, left at x 84, y 46 + 10k.
        var labels = _team ? StatisticValues.TeamLabels : StatisticValues.PlayerLabels;
        text.Color = LabelColor;
        text.SetTextJustify(HorizontalJustify.Left, VerticalJustify.Top);
        for (var k = 0; k < labels.Count; k++)
            text.OutTextXY(_screen, 84, 46 + 10 * k, labels[k]);

        // [ORIGINAL] O3:27E3–2B5D / O3:3012–33FE: values right-aligned at x 236, colour 14, the last two in colour 4.
        text.SetTextJustify(HorizontalJustify.Right, VerticalJustify.Top);
        for (var k = 0; k < values.Count; k++)
        {
            text.Color = k >= 10 ? FatalityColor : ValueColor;
            text.OutTextXY(_screen, 236, 46 + 10 * k, values[k]);
        }
    }

    /// <summary>
    /// [ORIGINAL] O3:2BBB–2BE7: the area (0, 178)–(86, 197) from the background of the status screen – always, also
    /// without Team Play (with ten players it takes the lower edge of "Add", statistik.md ST5) – then the window;
    /// O3:3457–3513: for a team each member box (x − 32, y − 2)–(x + 32, y + 17) from the background, then the window.
    /// </summary>
    private void Restore()
    {
        if (_team)
        {
            for (var k = 0; k < _boxes.Count; k++)
            {
                var (x, y) = MemberBox(k);
                MenuGraphics.CopyRect(_background, _screen, x - 32, y - 2, x + 32, y + 17);
            }
        }
        else
            MenuGraphics.CopyRect(_background, _screen, 0, 178, 86, 197);

        MenuGraphics.CopyRect(_saved, _screen, SavedLeft, SavedTop, SavedRight, SavedBottom);
    }
}
