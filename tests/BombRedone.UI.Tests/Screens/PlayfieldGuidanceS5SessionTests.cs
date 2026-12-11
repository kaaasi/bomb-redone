using BombRedone.Core.Turn;
using BombRedone.Tests.Support;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// D11 guidance of DOSBox session 5, blocks C and D (s5_91..s5_97; spur bilder-s5, docs/analyse/bildvergleich-s5.md
/// section 6): game A, round 3, after shots that were not recorded (README: bomb_088..094), so the field and Men of the
/// pictures cannot be reached. Compared is what does not depend on them: the target bar O9:09FC (rows 0..28, its colours).
/// Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldGuidanceS5SessionTests
{
    /// <summary>
    /// s5_92: Player 1 with Herb (guidance type 1), target Player 2; s5_94: Player 2 with Vick (type 2), target Player 1;
    /// s5_96: Player 1 with Herb and Vick (type 3; Herb is still on from its shot, V adds Vick – as s5_97 shows, the
    /// guidance stays on after a shot). The bar shows name, guidance type and target in the player colours.
    /// </summary>
    [GameDataFact]
    public void Target_bars_match_s5_92_s5_94_and_s5_96()
    {
        var session = new S5Session(PlayfieldWeaponsS5SessionTests.RoundA3());
        session.FireGuided(new S4Shot(1, 60, 1, 299, 1), [Scancode.H],
            () => AssertBar("s5_92_d11-zielwahl-herb.png", session));
        session.FireGuided(new S4Shot(2, 75, -1, 199, 1), [Scancode.V],
            () => AssertBar("s5_94_d11-zielwahl-vick.png", session));
        session.FireGuided(new S4Shot(1, 60, 1, 299, 1), [Scancode.V],
            () => AssertBar("s5_96_d11-zielwahl-beide.png", session));
    }

    private static void AssertBar(string name, S5Session session)
    {
        var (pixels, palette) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name));
        var ours = session.Picture();
        var diff = Enumerable.Range(0, 320 * 29).Where(i => pixels[i] != ours[i]).Select(i => $"({i % 320},{i / 320}) {pixels[i]}/{ours[i]}");
        Assert.True(!diff.Any(), name + " " + string.Join(" ", diff.Take(12)) + " n=" + diff.Count());
        foreach (var c in pixels.Take(320 * 29).Select(p => (int)p).Distinct())
        {
            var theirs = palette.AsSpan(3 * c, 3).ToArray();
            if (c is 20 or 21)
            {
                var (r, g, b) = session.Players[c - 20].Tank.ColorDivisors;
                Assert.Contains(Enumerable.Range(1, 100), men =>
                {
                    var v = 63 * men / 100;
                    return theirs.SequenceEqual(PlayfieldSession.Rgb8([(byte)(v / r), (byte)(v / g), (byte)(v / b)]));
                });
            }
            else
            {
                Assert.Equal(theirs, PlayfieldSession.Rgb8(session.Screen.Dac.Slice(3 * c, 3)));
            }
        }
    }
}
