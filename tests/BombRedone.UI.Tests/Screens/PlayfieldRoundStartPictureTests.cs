using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Tests.Support;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Round start of DOSBox session 4, point 3 (s4_30 with 2, s4_31 with 10 players, background None, walls NO; spur
/// bilder-s4-feld, docs/analyse/feld.md section 12, runde.md section 7 no. 3). RandSeed before O8:0984 was found once by
/// trying all 2^32 values against the margin height Random(150), the first tank and the whole field; here it is checked.
/// </summary>
public sealed class PlayfieldRoundStartPictureTests
{
    [GameDataTheory]
    [InlineData("s4_30_runde-2-spieler.png", 2, 0xF5A3FB9Eu, 75, 60)]
    [InlineData("s4_31_runde-10-spieler.png", 10, 0xB8101667u, 15, 4)]
    public void The_round_start_is_pixel_equal_with_its_seed(string name, int players, uint seed, int height, int margin)
    {
        var (pixels, _) = PlayfieldBackgroundPictureTests.Read(name);
        var options = new PlayfieldOptions(players, 0, 0, 0xFFFF, 2);

        Assert.True(new PlayfieldPrefilter(Background: 0, MarginHeight: height).Passes(seed, options, 2));
        var field = Playfield.Build(options, new TurboPascalRandom(seed));
        Assert.Equal(players, field.Tanks.Count);
        Assert.Empty(PlayfieldBackgroundPictureTests.Differences(pixels, field));

        // [ORIGINAL] O8:0BEC: margin 60 − (N − 2) · 7 columns at the left and right stay at the height Random(150).
        Assert.Equal(60 - (players - 2) * 7, margin);
        for (var x = 11; x < 11 + margin; x++)
        {
            Assert.Equal(2, pixels[(190 - height) * 320 + x]);
            Assert.NotEqual(2, pixels[(189 - height) * 320 + x]);
        }
    }
}
