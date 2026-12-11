using BombRedone.UI.Text;

namespace BombRedone.UI.Screens;

/// <summary>
/// The Mass Kill query (Ctrl+M). [ORIGINAL] U431:0A6F (BOMB.EXE 0x0641F), opened by the any-time handler UC02:03F9
/// (BOMB.EXE 0x0DAB9: Ctrl and M, key table DS:452A + scan code). It saves the screen to DS:E5BC, draws the box, waits
/// for Y (Mass Kill, U431:0A04) or N and copies the saved screen back; text, fill and colour settings are restored.
/// </summary>
public static class PlayfieldMassKillQuery
{
    /// <summary>[ORIGINAL] Colour of the outlines (SetColor(13), UCC8:0031 with 13).</summary>
    public const byte FrameColor = 13;

    /// <summary>[ORIGINAL] Colour of the text (SetColor(15)).</summary>
    public const byte TextColor = 15;

    /// <summary>
    /// [ORIGINAL] U431:0ABC–0BA7: SetViewPort(0, 0, 319, 199, ClipOn); SetTextJustify(CenterText, CenterText);
    /// SetFillStyle(SolidFill, 0); Bar (85, 75)–(235, 125); outlines (85, 75)–(235, 125) and (87, 77)–(233, 123) in colour
    /// 13; in colour 15 centred at x 160 "! WARNING !" (y 84), "! MASS KILL SELECTED !" (y 100), "ARE YOU SURE (Y/N)"
    /// (y 116). The query sets no font: the text style of the round (DefaultFont, O4:44B4) stays; the middle line is wider
    /// than the box, its "!" stand outside (s5_51).
    /// </summary>
    public static void Draw(Surface s, GraphText text)
    {
        ArgumentNullException.ThrowIfNull(s);
        ArgumentNullException.ThrowIfNull(text);
        MenuGraphics.Bar(s, 85, 75, 235, 125, 0);
        MenuGraphics.Rectangle(s, 85, 75, 235, 125, FrameColor);
        MenuGraphics.Rectangle(s, 87, 77, 233, 123, FrameColor);
        text.Color = TextColor;
        text.SetTextJustify(HorizontalJustify.Center, VerticalJustify.Center);
        text.OutTextXY(s, 160, 84, "! WARNING !");
        text.OutTextXY(s, 160, 100, "! MASS KILL SELECTED !");
        text.OutTextXY(s, 160, 116, "ARE YOU SURE (Y/N)");
        text.SetTextJustify(HorizontalJustify.Left, VerticalJustify.Top);
    }
}
