using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Shot;
using BombRedone.Core.Sound;

namespace BombRedone.Core.Tests.Shot;

/// <summary>
/// #440: a picture of several parts of a MIRV in flight tells how many steps they made since the picture before, or since an
/// explosion in between: each gave its flight tone (O4:24C5), and the desktop spreads those over the picture.
/// </summary>
public sealed class MirvFlightTests
{
    [Theory]
    [InlineData(MirvPattern.Random)]
    [InlineData(MirvPattern.Horizontal)]
    [InlineData(MirvPattern.Vertical)]
    public void The_size_of_a_flight_picture_is_the_number_of_its_tones(MirvPattern pattern)
    {
        int several = 0, afterExplosion = 0;
        for (var seed = 1u; seed <= 10; seed++)
        {
            var recorder = new SoundRecorder();
            var random = new TurboPascalRandom(7919 * seed);
            var field = Core.Playfield.Playfield.Build(new PlayfieldOptions(2, Wind: 0), random);
            var shooter = field.Tanks[0];
            shooter.Aim(60, 300);
            shooter.Weapon = 7;
            shooter.Stock[7] = 1;
            var last = 0;
            var explosion = false;
            void Frame(ShotFrame frame)
            {
                if (frame.Kind == ShotFrameKind.Flight && frame.Size > 0)
                {
                    var tones = 0;
                    for (var i = recorder.Commands.Count - 1; i >= last && recorder.Commands[i].Kind == SoundCommandKind.Sound; i--)
                        tones++;
                    Assert.Equal(tones, frame.Size);
                    several++;
                    if (explosion)
                        afterExplosion++;
                }

                explosion = frame.Kind != ShotFrameKind.Flight;
                last = recorder.Commands.Count;
            }

            WeaponShot.Fire(field, shooter, new ShotSettings(10, 0, Sound: true, Frame: Frame, Crumble: 0, Output: recorder,
                FlySound: true), random, pattern, MirvDetonation.Impact);
        }

        Assert.True(several > 50 && afterExplosion > 3, $"{several} pictures, {afterExplosion} after an explosion");
    }
}
