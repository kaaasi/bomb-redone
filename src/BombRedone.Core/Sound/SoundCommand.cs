using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace BombRedone.Core.Sound;

/// <summary>Kind of a <see cref="SoundCommand"/>: the three routines of the Crt unit the original plays its tones with.</summary>
public enum SoundCommandKind
{
    /// <summary>[ORIGINAL] Crt.Sound(Hz) 11F8:02C7: the speaker sounds at <see cref="SoundCommand.Value"/> Hz until the next command.</summary>
    Sound,

    /// <summary>[ORIGINAL] Crt.NoSound 11F8:02F4: the speaker is off.</summary>
    NoSound,

    /// <summary>[ORIGINAL] Crt.Delay(ms) 11F8:029C: <see cref="SoundCommand.Value"/> milliseconds pass.</summary>
    Delay,
}

/// <summary>
/// One call of Crt.Sound, Crt.NoSound or Crt.Delay in the order of the original (docs/analyse/ton.md section 1). A tone is
/// no pair of frequency and length: it lasts from <c>Sound</c> to the next <c>Sound</c> or <c>NoSound</c>; the output works
/// the lengths out from the delays.
/// </summary>
/// <param name="Kind">The routine.</param>
/// <param name="Value">Hz (word argument, 0..65535) for <see cref="SoundCommandKind.Sound"/>, ms for <see cref="SoundCommandKind.Delay"/>, 0 else.</param>
public readonly record struct SoundCommand(SoundCommandKind Kind, int Value = 0)
{
    /// <summary>Crt.Sound(<paramref name="hz"/>); the argument is a word as in the original (taken modulo 65536).</summary>
    public static SoundCommand Sound(int hz) => new(SoundCommandKind.Sound, (ushort)hz);

    public static SoundCommand NoSound { get; } = new(SoundCommandKind.NoSound);

    /// <summary>Crt.Delay(<paramref name="ms"/>); the argument is a word as in the original.</summary>
    public static SoundCommand Delay(int ms) => new(SoundCommandKind.Delay, (ushort)ms);

    /// <summary>"S&lt;hz&gt;", "N" or "D&lt;ms&gt;" as the probe <c>ton.py</c> writes it.</summary>
    public override string ToString() => Kind switch
    {
        SoundCommandKind.Sound => "S" + Value.ToString(CultureInfo.InvariantCulture),
        SoundCommandKind.Delay => "D" + Value.ToString(CultureInfo.InvariantCulture),
        _ => "N",
    };
}

/// <summary>Receives the sound commands of the game in call order (the desktop plays them, tests record them).</summary>
public interface ISoundOutput
{
    void Play(SoundCommand command);

    /// <summary>
    /// The turn computes and draws for <paramref name="time"/> without Crt.Delay while the speaker is off (#444): no command of
    /// the original, only a pause between two of them. An output without time ignores it.
    /// </summary>
    void Pause(TimeSpan time)
    {
    }
}

/// <summary>
/// An <see cref="ISoundOutput"/> that also learns where the pictures of Core fall in the command stream (spur ton-zeit,
/// #400): Core computes a shot, its explosion and the deaths at once and reports the pictures through
/// <see cref="Round.RoundSettings.Frame"/>; the host shows them one after another for a hold each, and the output must let
/// the same time pass between the commands so that a tone sounds with its picture.
/// </summary>
/// <remarks>
/// [ORIGINAL] The original draws and sounds in one pass (Crt.Sound between the drawing calls, O6:0305 within the rings of
/// O6:0265–035C), so a tone sets in with the picture drawn around it; measured on the DOSBox recordings of session 11 the
/// explosion tone starts 9 to 19 ms before the first ring picture, within one picture of 14.3 ms
/// (docs/analyse/ton.md section 12).
/// </remarks>
public interface IFrameSoundOutput : ISoundOutput
{
    /// <summary>The turn is decided; what Core computes from here on is played back picture by picture.</summary>
    void BeginPlayback();

    /// <summary>A picture of <paramref name="kind"/> is shown from here on; the following commands sound while it stands.</summary>
    void Frame(Shot.ShotFrame kind);

    /// <summary>The playback ends with the next turn start or the round end; the last picture keeps its hold.</summary>
    void EndPlayback();
}

/// <summary>An <see cref="ISoundOutput"/> that keeps every command.</summary>
public sealed class SoundRecorder : ISoundOutput
{
    private readonly List<SoundCommand> _commands = [];

    public IReadOnlyList<SoundCommand> Commands => _commands;

    public void Play(SoundCommand command) => _commands.Add(command);

    public void Clear() => _commands.Clear();

    /// <summary>The commands joined by single spaces, the text format of the probe (<c>analyse/ton/folgen/&lt;nr&gt;.txt</c>).</summary>
    public string Text => string.Join(' ', _commands);

    /// <summary>SHA-256 (lower-case hex) of <see cref="Text"/> in UTF-8, the column <c>sha</c> of <c>folgen.tsv</c>.</summary>
    public string Sha256 => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Text)));
}

/// <summary>
/// The speed options of BOMB.CFG that go to Crt.Delay as milliseconds (docs/analyse/re-grundlagen.md section 5, H5);
/// defaults are those of the example configuration (docs/formate/konfiguration.md).
/// </summary>
/// <param name="Turret">TS, DS:E8C4: after every input poll of the turn.</param>
/// <param name="Fall">FS, DS:E8C8: per row of a falling tank.</param>
/// <param name="Explosion">ES, DS:E8C6: per step of the explosion pictures.</param>
/// <param name="Laser">LS, DS:E8CC: laser pictures.</param>
public sealed record SpeedOptions(int Turret = 8, int Fall = 5, int Explosion = 8, int Laser = 5);

/// <summary>Where a routine of Core sends its commands; a no-op without output.</summary>
internal readonly struct SoundOut(ISoundOutput? output)
{
    public bool Active => output is not null;

    public void Sound(int hz) => output?.Play(SoundCommand.Sound(hz));

    public void NoSound() => output?.Play(SoundCommand.NoSound);

    public void Delay(int ms) => output?.Play(SoundCommand.Delay(ms));

    /// <summary>Sound(<paramref name="hz"/>) followed by Delay(<paramref name="ms"/>), the pattern of the fixed tone sequences.</summary>
    public void Tone(int hz, int ms)
    {
        Sound(hz);
        Delay(ms);
    }
}
