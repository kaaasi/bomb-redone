namespace BombRedone.Formats;

/// <summary>One player of a saved game: record, control word and, for computers, the intelligence.</summary>
public sealed class SavedGamePlayer
{
    /// <summary>Size of the control word DS:E5A6 + 2i. [ORIGINAL] T2c.</summary>
    public const int ControlSize = 2;

    /// <summary>Control word of a computer player; only then the intelligence follows. [ORIGINAL] T2c (BOMB.OVR 0x0C971).</summary>
    public const short ComputerControl = 3;

    private readonly byte[] _control;

    internal SavedGamePlayer(int index, SavedGamePlayerRecord record, byte[] control, SavedGameIntelligence? intelligence)
    {
        Index = index;
        Record = record;
        _control = control;
        Intelligence = intelligence;
    }

    /// <summary>Position in the file, 1..player count (index i of DS:402E + 74h·i and DS:E5A6 + 2i).</summary>
    public int Index { get; }

    /// <summary>Player record DS:402E + 74h·i.</summary>
    public SavedGamePlayerRecord Record { get; }

    /// <summary>
    /// Control DS:E5A6 + 2i: 1 keyboard, 2 mouse, 3 computer (as <c>Core/Setup/PlayerControl</c>; spielerauswahl.md); only
    /// the remake writes 4, gamepad (decision R9-D5 = C).
    /// Other values are kept as read.
    /// </summary>
    public short Control => SavedGame.Int16(_control, 0);

    /// <summary>The two bytes of the control word as stored.</summary>
    public ReadOnlyMemory<byte> RawControl => _control;

    /// <summary>True if <see cref="Control"/> is 3; then <see cref="Intelligence"/> is set.</summary>
    public bool IsComputer => Control == ComputerControl;

    /// <summary>The stored fields of the computer intelligence, or null for a human player.</summary>
    public SavedGameIntelligence? Intelligence { get; }
}

/// <summary>
/// Player record of 0x74 bytes (DS:402E + 74h·i). Typed properties only for fields with known meaning
/// (<c>docs/formate/spielstand.md</c>, "Spielersatz"); all others through <see cref="Raw"/>.
/// </summary>
/// <remarks>
/// [ORIGINAL] Field widths as accessed by the code: score and spent money LongInt (status screen O3:5AEF, shop O3:0F65),
/// stock Word[2], Word[18], LongInt[3] (O3:2195, 0x21D6, 0x221B), see <c>Core/Economy/PlayerAccount</c>.
/// </remarks>
public sealed class SavedGamePlayerRecord
{
    /// <summary>Record size. [ORIGINAL] index arithmetic <c>mul 74h</c> (T7f) and BlockWrite size (T2b).</summary>
    public const int Size = 0x74;

    /// <summary>Capacity of the name (String[13]). [ORIGINAL] spielerauswahl.md §1 (O2:0078).</summary>
    public const int NameCapacity = 13;

    /// <summary>Number of guidance entries at +2Ah (ItemCatalog.GuidanceTable).</summary>
    public const int GuidanceCount = 2;

    /// <summary>Number of weapon entries at +2Eh (ItemCatalog.WeaponTable).</summary>
    public const int WeaponCount = 18;

    /// <summary>Number of defense entries at +52h (ItemCatalog.DefenseTable).</summary>
    public const int DefenseCount = 3;

    private readonly byte[] _raw;

    internal SavedGamePlayerRecord(byte[] raw) => _raw = raw;

    /// <summary>The 116 bytes as stored.</summary>
    public ReadOnlyMemory<byte> Raw => _raw;

    /// <summary>+00h, byte: player number. spielerauswahl.md §1 (O2:0216).</summary>
    public byte Number => _raw[0x00];

    /// <summary>+01h, String[13]: name; for computers also the name of the intelligence. spielerauswahl.md §1, T5d.</summary>
    public string Name => SavedGame.PascalString(_raw, 0x01, NameCapacity);

    /// <summary>+13h, LongInt: score. wertung-einkauf.md §2.</summary>
    public int Score => SavedGame.Int32(_raw, 0x13);

    /// <summary>+17h, LongInt: money spent in the shop. wertung-einkauf.md §2.</summary>
    public int Spent => SavedGame.Int32(_raw, 0x17);

    /// <summary>Money = score − spent, 32 bit wrapping as in the shop (O3:0F65).</summary>
    public int Money => unchecked(Score - Spent);

    /// <summary>
    /// +0Fh, Word: x of the middle of the tank's bottom row. [ORIGINAL] playfield set-up O8:0984 (BOMB.OVR 0x1CA44),
    /// analyse/runde.md §3.6 P11; trajectory start §5.2.
    /// </summary>
    public short TankX => SavedGame.Int16(_raw, 0x0F);

    /// <summary>
    /// +11h, Word: y of the tank's bottom row (32 at the set-up, then the tank falls). [ORIGINAL] analyse/runde.md §3.6
    /// P12, P13 (O8:0984, BOMB.OVR 0x1CA44).
    /// </summary>
    public short TankY => SavedGame.Int16(_raw, 0x11);

    /// <summary>
    /// +1Bh, Word: power of the barrel (200 at the set-up, at most 10 · energy at the turn start, stored in the shot log).
    /// [ORIGINAL] analyse/runde.md §3.6 P12, §6.1 Z1 (O4:479A, BOMB.OVR 0x1549F), shot log O4:4A0B (BOMB.OVR 0x15710).
    /// </summary>
    public short Power => SavedGame.Int16(_raw, 0x1B);

    /// <summary>+1Dh, Word: turret angle used to draw the tank. spielerauswahl.md §7.</summary>
    /// <remarks>[APPROX] Read signed; the sign handling of the field is not traced.</remarks>
    public short TurretAngle => SavedGame.Int16(_raw, 0x1D);

    /// <summary>+1Fh, Word: direction factor used to draw the tank. spielerauswahl.md §7.</summary>
    /// <remarks>[APPROX] Read signed; the sign handling of the field is not traced.</remarks>
    public short TurretDirection => SavedGame.Int16(_raw, 0x1F);

    /// <summary>
    /// +21h, Word: energy in percent ("Men" in the header; 100 at the set-up, reduced by damage).
    /// [ORIGINAL] O10:0171 (BOMB.OVR 0x1F294) sets it, analyse/runde.md §3.6 P12, §5.5, §6.1 (header).
    /// </summary>
    public short Energy => SavedGame.Int16(_raw, 0x21);

    /// <summary>+23h, byte: ≠ 0 while the player takes turns in the game. [ORIGINAL] T7c.</summary>
    public byte TakesTurns => _raw[0x23];

    /// <summary>
    /// +24h, Word: weapon chosen for the next shot, index into ItemCatalog.WeaponTable (1 for a new record).
    /// [ORIGINAL] analyse/runde.md §5 (O4:01B7, BOMB.OVR 0x10EBC); the record set-up writes a word
    /// (O2:02AB <c>mov word [es:di+0x24],0x1</c>, BOMB.OVR 0x00893; #266).
    /// </summary>
    public short SelectedWeapon => SavedGame.Int16(_raw, 0x24);

    /// <summary>
    /// +26h, Word: guidance of the shot, bit 0 Herb, bit 1 Vick (0 none … 3 both). [ORIGINAL] analyse/runde.md §5, §5.12,
    /// O7:069C–07C7 (toggles only with stock).
    /// </summary>
    public short GuidanceMode => SavedGame.Int16(_raw, 0x26);

    /// <summary>+28h, Word: number of another player (copied to DS:47E6). [ORIGINAL] T7f. Same field as <see cref="GuidanceTarget"/>.</summary>
    public short OtherPlayer => SavedGame.Int16(_raw, 0x28);

    /// <summary>
    /// +28h, Word: target player of the guidance, chosen after firing. [ORIGINAL] analyse/runde.md §5, §6.4 I2 (O9:092E).
    /// </summary>
    public short GuidanceTarget => SavedGame.Int16(_raw, 0x28);

    /// <summary>+2Ah + 2k: guidance stock k (signed 16 bit as in <c>PlayerAccount</c>).</summary>
    public short Guidance(int index) => SavedGame.Int16(_raw, 0x2A + 2 * Check(index, GuidanceCount));

    /// <summary>+2Eh + 2k: weapon stock k (signed 16 bit as in <c>PlayerAccount</c>).</summary>
    public short Weapon(int index) => SavedGame.Int16(_raw, 0x2E + 2 * Check(index, WeaponCount));

    /// <summary>+52h + 4k: defense stock k (LongInt).</summary>
    public int Defense(int index) => SavedGame.Int32(_raw, 0x52 + 4 * Check(index, DefenseCount));

    /// <summary>+60h + 2k, k = 0..2: divisors of the player colour. spielerauswahl.md §1–2.</summary>
    /// <remarks>[APPROX] Read signed; the sign handling of the field is not traced.</remarks>
    public short ColorDivisor(int index) => SavedGame.Int16(_raw, 0x60 + 2 * Check(index, 3));

    /// <summary>
    /// +5Eh, Word: shots of the player in the current round (0 at the set-up, + 1 at each turn start; index into the shot
    /// log DS:4A80). [ORIGINAL] analyse/runde.md §3.6 P12, §6.1 Z1 (O4:479A, BOMB.OVR 0x1549F), §5.9 (O4:4A0B,
    /// BOMB.OVR 0x15710). The Lobber may set its own back to 1 (U129, analyse/runde.md §6.5).
    /// </summary>
    public short ShotsThisRound => SavedGame.Int16(_raw, 0x5E);

    /// <summary>+66h, Word: team. spielerauswahl.md §6.</summary>
    public short Team => SavedGame.Int16(_raw, 0x66);

    /// <summary>
    /// +68h, Word: sum over the rounds of 100 − energy at the round end (100 for energy outside 0..100); the team standings
    /// divide it by the member count. [ORIGINAL] O4:4E6B–4EEA (BOMB.OVR 0x15B70), analyse/runde.md §5.9;
    /// <c>Core/Economy/TeamStandings</c> (O3:6713).
    /// </summary>
    public short RoundSum => SavedGame.Int16(_raw, 0x68);

    /// <summary>+6Ah, Word: games won. <c>Core/Economy/PlayerAccount.Wins</c> (status screen O3:5B9D).</summary>
    public short GamesWon => SavedGame.Int16(_raw, 0x6A);

    /// <summary>
    /// +6Ch, Word: hits of the player's shots on tanks of other teams. [ORIGINAL] analyse/runde.md §5.4 Q8 (O4:01B7,
    /// BOMB.OVR 0x10EBC), §5.10 (laser O4:3426).
    /// </summary>
    public short Hits => SavedGame.Int16(_raw, 0x6C);

    /// <summary>
    /// +6Eh, Word: tanks of other teams killed by the player (with +1500 points). [ORIGINAL] analyse/runde.md §5.9 K11
    /// (O4:4CEF, BOMB.OVR 0x159F4).
    /// </summary>
    public short Kills => SavedGame.Int16(_raw, 0x6E);

    /// <summary>
    /// +70h, Word: turns taken in the battle (+ 1 at each turn start, not reset per round). [ORIGINAL] analyse/runde.md
    /// §6.1 Z1 (O4:479A, BOMB.OVR 0x1549F).
    /// </summary>
    public short Turns => SavedGame.Int16(_raw, 0x70);

    /// <summary>
    /// +72h, Word: rounds the player started (start player chosen among the records with the smallest value, then + 1).
    /// [ORIGINAL] analyse/runde.md §2 R4 (O4:44A7, BOMB.OVR 0x151AC).
    /// </summary>
    public short RoundsStarted => SavedGame.Int16(_raw, 0x72);

    private static int Check(int index, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, count);
        return index;
    }
}

/// <summary>
/// The 7 stored bytes of a computer intelligence (object of unit U129, pointer DS:3BE8 + 4i).
/// </summary>
/// <remarks>
/// [ORIGINAL] U129:00C6 (BOMB.EXE 0x029F6) writes Self+00h (2 bytes), +0Bh (1), +0Eh (2), +10h (2); the loader reads the
/// kind into a local variable, calls the constructor of that kind and then U129:0135 (BOMB.EXE 0x02A65), which
/// overwrites the other three fields (T3b, T3e, T5a). Loading therefore consumes <c>Random</c> (Init draws
/// <see cref="Choice"/> anew before it is overwritten, T5c); this reader does not model it.
/// </remarks>
public sealed class SavedGameIntelligence
{
    /// <summary>Stored size. [ORIGINAL] T5a.</summary>
    public const int Size = 7;

    /// <summary>
    /// Names of the kinds 1..7 (index 0 = kind 1). [ORIGINAL] T5d: Pascal strings DS:007C + 256k, compared by O2:0078
    /// (BOMB.OVR 0x00660).
    /// </summary>
    public static IReadOnlyList<string> KindNames { get; } =
        ["Mr. Stupid", "Lobber", "Rifleman", "Lob & Shoot", "Windless Wit", "Twanger", "Wind Master"];

    private readonly byte[] _raw;

    internal SavedGameIntelligence(byte[] raw) => _raw = raw;

    /// <summary>The 7 bytes as stored.</summary>
    public ReadOnlyMemory<byte> Raw => _raw;

    /// <summary>Self+00h: kind 1..7 (<see cref="KindNames"/>). Other values: the original leaves the pointer nil (T3e).</summary>
    public short Kind => SavedGame.Int16(_raw, 0);

    /// <summary>Name of <see cref="Kind"/>, or null outside 1..7.</summary>
    public string? KindName => Kind is >= 1 and <= 7 ? KindNames[Kind - 1] : null;

    /// <summary>Self+0Bh: meaning not traced (Init sets 0). Raw value.</summary>
    public byte Unknown0B => _raw[2];

    /// <summary>
    /// Self+0Eh: decision for the shop, drawn on creation as Random(4)+1 until it is in the set of the kind (kinds 3 and 6:
    /// 1..4, others 1, 2, 4). [ORIGINAL] T5c; U129:018D hands it to the shop of the computers O3:0E1F (analyse/computer.md,
    /// <c>Core/Computer/Intelligence.Decision</c>).
    /// </summary>
    public short Choice => SavedGame.Int16(_raw, 3);

    /// <summary>Self+10h: player number, index of the record the intelligence reads. [ORIGINAL] T5b.</summary>
    public short PlayerNumber => SavedGame.Int16(_raw, 5);
}
