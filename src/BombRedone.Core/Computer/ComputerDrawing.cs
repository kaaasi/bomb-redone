using BombRedone.Core.Graphics;

namespace BombRedone.Core.Computer;

/// <summary>Kind of a drawing call of a computer player while it plans (docs/analyse/computer.md section 9).</summary>
public enum ComputerDrawingKind
{
    /// <summary>Move(A000:0000, DS:E5BC^, 64000): the screen into the save buffer.</summary>
    SaveScreen,

    /// <summary>Move(DS:E5BC^, A000:0000, 64000): the save buffer back onto the screen.</summary>
    RestoreScreen,

    /// <summary>Graph SetColor (0E26:1DC2).</summary>
    SetColor,

    /// <summary>Graph Circle(X1, Y1, X2) (0E26:11EA) in the current colour.</summary>
    Circle,

    /// <summary>Graph Line(X1, Y1, X2, Y2) (0E26:1C86) in the current colour.</summary>
    Line,

    /// <summary>UCC8:017D(X1, Y1, X2 = radius x, Y2 = radius y, Color): ellipse in screen coordinates, not clipped.</summary>
    Ellipse,

    /// <summary>UCC8:0687(X1, Y1, X2 = radius x, Y2 = radius y, DS:E5BC^): the ellipse copied back from the save buffer.</summary>
    CopyEllipse,
}

/// <summary>One drawing call; the meaning of the numbers follows <see cref="Kind"/>.</summary>
public readonly record struct ComputerDrawing(ComputerDrawingKind Kind, int X1 = 0, int Y1 = 0, int X2 = 0, int Y2 = 0,
    int Color = 0)
{
    public static ComputerDrawing SaveScreen() => new(ComputerDrawingKind.SaveScreen);

    public static ComputerDrawing RestoreScreen() => new(ComputerDrawingKind.RestoreScreen);

    public static ComputerDrawing SetColor(int color) => new(ComputerDrawingKind.SetColor, Color: color);

    public static ComputerDrawing Circle(int x, int y, int radius) => new(ComputerDrawingKind.Circle, x, y, radius);

    public static ComputerDrawing Line(int x1, int y1, int x2, int y2) => new(ComputerDrawingKind.Line, x1, y1, x2, y2);

    public static ComputerDrawing Ellipse(int x, int y, int rx, int ry, int color) =>
        new(ComputerDrawingKind.Ellipse, x, y, rx, ry, color);

    public static ComputerDrawing CopyEllipse(int x, int y, int rx, int ry) => new(ComputerDrawingKind.CopyEllipse, x, y, rx, ry);
}

/// <summary>
/// Replays <see cref="ComputerDrawing"/> calls on a 320 × 200 screen and the save buffer DS:E5BC with the graphics state
/// of the playfield.
/// </summary>
public sealed class ComputerCanvas
{
    /// <param name="screen">Video memory, 64000 bytes.</param>
    /// <param name="buffer">The save buffer DS:E5BC, 64000 bytes.</param>
    public ComputerCanvas(byte[] screen, byte[] buffer)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(buffer);
        if (screen.Length != IndexBuffer.Size || buffer.Length != IndexBuffer.Size)
            throw new ArgumentException("Screen and buffer hold 64000 bytes each.");
        Screen = screen;
        Buffer = buffer;
    }

    public byte[] Screen { get; }

    public byte[] Buffer { get; }

    /// <summary>Graph colour (SetColor).</summary>
    public byte Color { get; private set; }

    /// <summary>
    /// Graph viewport during a turn, also the copy UCC8:0006 (DS:E8FA–E902) that UCC8:0687 uses. [ORIGINAL] probe
    /// computer_wurf.py plan, column viewport: (0, 0, 319, 199) with clipping in every case.
    /// </summary>
    public Viewport Viewport { get; init; } = Viewport.FullScreen;

    /// <summary>Aspect ratio of Graph Circle: 1 : 1 on the playfield (SetAspectRatio in O8:09F7, docs/analyse/feld.md 8.2).</summary>
    public (int X, int Y) Aspect { get; init; } = (1, 1);

    /// <summary>
    /// [ORIGINAL] UCC8:017D (BOMB.EXE 0x0E49D): the midpoint ellipse of UCC8:0351 without the viewport offset and without
    /// clipping (address x + 320 y in VideoSeg, four points per step, docs/analyse/computer.md section 9.3); its products
    /// with ry are UCC8:0025, its four points per step UCC8:02F5 (no check against the viewport).
    /// </summary>
    private static readonly Viewport Unclipped = new(0, 0, IndexBuffer.Width - 1, IndexBuffer.Height - 1, false);

    public void Apply(ComputerDrawing drawing)
    {
        switch (drawing.Kind)
        {
            case ComputerDrawingKind.SaveScreen:
                Screen.CopyTo(Buffer, 0);
                break;
            case ComputerDrawingKind.RestoreScreen:
                Buffer.CopyTo(Screen, 0);
                break;
            case ComputerDrawingKind.SetColor:
                Color = (byte)drawing.Color;
                break;
            case ComputerDrawingKind.Circle:
                BgiDraw.Circle(Screen, IndexBuffer.Width, IndexBuffer.Height, Viewport, drawing.X1, drawing.Y1, drawing.X2,
                    Color, Aspect.X, Aspect.Y);
                break;
            case ComputerDrawingKind.Line:
                BgiDraw.Line(Screen, IndexBuffer.Width, IndexBuffer.Height, drawing.X1, drawing.Y1, drawing.X2, drawing.Y2,
                    Color);
                break;
            case ComputerDrawingKind.Ellipse:
                VgaDraw.Ellipse(Screen, Unclipped, drawing.X1, drawing.Y1, drawing.X2, drawing.Y2, (byte)drawing.Color);
                break;
            case ComputerDrawingKind.CopyEllipse:
                VgaDraw.CopyEllipse(Buffer, Screen, Viewport, drawing.X1, drawing.Y1, drawing.X2, drawing.Y2);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(drawing), drawing.Kind, "Unknown drawing call.");
        }
    }
}
