namespace BombRedone.UI.Tests.Screens;

/// <summary>What a click of the mouse player does in the recording.</summary>
internal enum S9ClickKind
{
    /// <summary>A click on the direction arrow (one change, the game waits for the release).</summary>
    Direction,

    /// <summary>A press on the angle or power number: the number changes once per poll while held (duration from the picture after it).</summary>
    Hold,

    /// <summary>The first click of the session: it only caught the mouse in DOSBox, the game never got it (README).</summary>
    CaughtByDosBox,
}

/// <summary>
/// A click of the README table "Züge der Menschen": the picture just before it (number), the hot spot as the README gives it
/// (top left white pixel of the pointer) and the buttons (1 left, 2 right).
/// </summary>
internal sealed record S9Click(int Picture, int X, int Y, int Buttons, S9ClickKind Kind)
{
    /// <summary>The hot spot of the mouse driver: the black pixel up left of the white tip (bildvergleich-s9.md §1).</summary>
    public (int X, int Y) Driver => (X - 1, Y - 1);
}

/// <summary>
/// Keys of the README in a row (<paramref name="Presses"/> times <paramref name="Scancode"/>) and how many steps they made: the
/// recording sent its keys with SendInput, and a press mostly lasted over two polls of the input routine, so it counted twice
/// (bildvergleich-s9.md §2); the steps follow from the header before the shot.
/// </summary>
internal sealed record S9Keys(int Scancode, int Presses, int Steps);

/// <summary>
/// A turn of a human in session 9: game, turn number of the README, player, the clicks (mouse) or the keys (keyboard), the
/// header values before the shot (keyboard), the picture before the shot (number, with the hot spot of the fire click for the
/// mouse) and the video of the shot.
/// </summary>
internal sealed record S9Turn(int Game, int Number, int Player, S9Click[] Clicks, S9Keys[] Keys, int Before,
    (int X, int Y)? FireAt, (int Angle, int Power, int Direction)? Aim, int Video)
{
    public override string ToString() => $"game {Game} turn {Number} Player {Player}";

    private static S9Click L(int picture, int x, int y, S9ClickKind kind = S9ClickKind.Hold) => new(picture, x, y, 1, kind);

    private static S9Click R(int picture, int x, int y) => new(picture, x, y, 2, S9ClickKind.Hold);

    private static S9Turn Mouse(int game, int number, int before, (int, int) fire, int video, params S9Click[] clicks) =>
        new(game, number, 2, clicks, [], before, fire, null, video);

    private static S9Turn Keyboard(int game, int number, int before, (int, int, int) aim, int video, params S9Keys[] keys) =>
        new(game, number, 1, [], keys, before, null, aim, video);

    private static S9Keys K(int scancode, int presses, int steps) => new(scancode, presses, steps);

    private const int Left = Core.Turn.Scancode.Left, Right = Core.Turn.Scancode.Right, Up = Core.Turn.Scancode.Up,
        Down = Core.Turn.Scancode.Down, PgUp = Core.Turn.Scancode.PageUp, PgDn = Core.Turn.Scancode.PageDown,
        I = Core.Turn.Scancode.I;

    private const S9ClickKind Arrow = S9ClickKind.Direction;

    /// <summary>The README table "Züge der Menschen" of session 9 (all 24 turns of the humans).</summary>
    public static readonly S9Turn[] All =
    [
        Mouse(1, 1, 8, (159, 109), 9, L(5, 161, 101, S9ClickKind.CaughtByDosBox), L(6, 297, 4, Arrow), L(7, 63, 4)),
        Keyboard(1, 2, 10, (51, 104, 1), 11, K(PgDn, 1, 2), K(Right, 3, 6), K(PgUp, 1, 2), K(Down, 10, 20), K(Down, 38, 76),
            K(Right, 17, 33)),
        Mouse(1, 3, 15, (159, 109), 16, L(12, 63, 15), L(13, 63, 15), L(14, 63, 15)),
        Keyboard(1, 4, 17, (51, 164, -1), 18, K(I, 1, 1), K(Up, 30, 60)),
        Mouse(1, 5, 23, (159, 110), 24, R(19, 64, 15), R(20, 64, 15), R(21, 64, 15), R(22, 64, 15)),
        Keyboard(2, 1, 29, (48, 140, -1), 30, K(I, 1, 0), K(Right, 22, 42), K(Down, 30, 60), K(I, 1, 1)),
        Keyboard(3, 1, 35, (46, 100, 1), 36, K(Right, 22, 44), K(Down, 50, 100)),
        Mouse(3, 2, 43, (160, 110), 44, L(37, 63, 5), L(38, 63, 5), L(39, 63, 14), L(40, 63, 14), L(41, 63, 14),
            L(42, 297, 4, Arrow)),
        Keyboard(3, 3, 45, (60, 154, -1), 46, K(I, 1, 1), K(Left, 7, 14), K(Up, 27, 54), K(Right, 14, 28)),
        Mouse(3, 4, 48, (159, 109), 49, R(47, 64, 14)),
        Keyboard(3, 5, 50, (44, 186, -1), 51, K(Left, 8, 16), K(Up, 16, 32)),
        Mouse(3, 6, 62, (160, 109), 63, L(52, 296, 5, Arrow), L(53, 63, 4), L(54, 63, 13), L(55, 63, 13), L(56, 63, 13),
            L(57, 63, 13), L(58, 296, 5, Arrow), L(59, 297, 4, Arrow), L(60, 62, 4), L(61, 62, 4)),
        Keyboard(3, 7, 64, (44, 150, -1), 65, K(Down, 18, 36)),
        Mouse(3, 8, 69, (159, 109), 70, L(66, 297, 4, Arrow), R(67, 65, 14), R(68, 65, 14)),
        Keyboard(3, 9, 71, (44, 170, -1), 72, K(Up, 10, 20)),
        Mouse(3, 10, 75, (160, 110), 76, L(73, 62, 5), R(74, 64, 14)),
        Keyboard(3, 11, 77, (66, 170, -1), 78, K(Right, 11, 22)),
        Mouse(3, 12, 80, (160, 110), 81, R(79, 64, 14)),
        Keyboard(3, 13, 82, (66, 186, -1), 83, K(Up, 8, 16)),
        Mouse(3, 14, 89, (160, 109), 90, L(84, 62, 4), R(85, 64, 14), R(86, 64, 14), R(87, 64, 14), R(88, 64, 14)),
        Keyboard(3, 15, 91, (78, 236, -1), 92, K(Right, 6, 12), K(Up, 25, 50)),
        Mouse(3, 16, 94, (160, 109), 95, R(93, 63, 5)),
        Keyboard(3, 17, 96, (67, 190, -1), 97, K(Left, 6, 11), K(Down, 23, 46)),
        Mouse(3, 18, 100, (159, 110), 101, L(98, 64, 14), L(99, 64, 14)),
    ];

    /// <summary>The file of picture or video <paramref name="number"/> of session 9 (s9_NN_…).</summary>
    public static string File(int number)
    {
        var folder = Path.GetDirectoryName(PlayfieldSession.PicturePath("s9_01_hauptmenue-players5-games3.png"))!;
        var prefix = $"s9_{number:00}_";
        return Path.GetFileName(Directory.GetFiles(folder, prefix + "*").Single());
    }
}
