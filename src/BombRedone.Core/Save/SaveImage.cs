using System.Buffers.Binary;
using System.Text;
using BombRedone.Core.Battle;
using BombRedone.Core.Computer;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Formats;

namespace BombRedone.Core.Save;

/// <summary>
/// Fields of a player record the battle does not keep between two games: the remains of the last round (tank, barrel,
/// energy, shots) and the colour divisors. Saving writes them as they are; the next round sets them anew
/// (docs/analyse/runde.md §3.6 P11–P13).
/// </summary>
/// <param name="TankX">+0Fh: x of the middle of the tank's bottom row.</param>
/// <param name="TankY">+11h: y of the tank's bottom row.</param>
/// <param name="Power">+1Bh: power.</param>
/// <param name="TurretAngle">+1Dh: barrel angle.</param>
/// <param name="TurretDirection">+1Fh: direction factor (±1).</param>
/// <param name="Energy">+21h: energy in percent.</param>
/// <param name="ShotsThisRound">+5Eh: shots in the round.</param>
public readonly record struct SaveRoundFields(int TankX, int TankY, int Power, int TurretAngle, int TurretDirection,
    int Energy, int ShotsThisRound);

/// <summary>
/// A saved game as the battle holds it: global values, the records in their order with control and intelligence, the
/// team table and, per record, the 116 bytes it was loaded from. Loading builds the records of the battle
/// (<see cref="Load"/>); saving writes the records of the battle over those bytes (<see cref="ToBytes"/>), so a game saved
/// right after loading is the same file (docs/analyse/speichern.md SP1, abnahme speichern (2)).
/// </summary>
/// <remarks>
/// <para>[ORIGINAL] The original saves straight from its variables (O3:3B54, T2): the records DS:402E + 74h·i keep every
/// field, also the ones nothing reads any more (unrelated memory in the team table and in DS:47E6/47E8 of the session 3
/// saves, spielstand.md "Beobachtungen"). The remake keeps those bytes per record and in <see cref="Globals"/> and
/// <see cref="TeamTable"/>.</para>
/// <para>Fields the battle models (score, spent, stock, wins, team, alive, weapon, guidance, counters) come from the
/// <see cref="BattlePlayer"/> at saving time; the remains of the round from <see cref="SetRoundFields"/> or the loaded
/// bytes.</para>
/// </remarks>
public sealed class SaveImage
{
    /// <summary>Size of the team table DS:4838 (11 × 53 bytes).</summary>
    public const int TeamTableSize = 11 * 53;

    private readonly Dictionary<BattlePlayer, byte[]> _records = new(ReferenceEqualityComparer.Instance);

    private SaveImage(BattleRecords records, SaveGlobals globals, byte[] teamTable, byte[]? rawGlobals)
    {
        Records = records;
        Globals = globals;
        TeamTable = teamTable;
        RawGlobals = rawGlobals;
    }

    /// <summary>The records of the battle in their current order (the battle reorders them; saving writes that order).</summary>
    public BattleRecords Records { get; }

    /// <summary>The global values to write.</summary>
    public SaveGlobals Globals { get; set; }

    /// <summary>The 41 bytes of the global values as loaded (keeps Boolean bytes other than 0/1), null for a new battle.</summary>
    public byte[]? RawGlobals { get; }

    /// <summary>Team table DS:4838, 583 bytes (Name String[13], +0Eh all computers, +0Fh members per team 0..10).</summary>
    public byte[] TeamTable { get; }

    /// <summary>
    /// Loads a saved game into new records. [ORIGINAL] O3:3FE4 (BOMB.OVR 0x0CA70): every variable from the file; per
    /// computer record the constructor of the stored kind (its init draws Random(4) + 1 until the decision lies in the set
    /// of the kind, T5c) and then U129:0135, which overwrites +0Bh, the decision and the player number (T3e). Probe:
    /// docs/analyse/speichern.md SP2, SP3.
    /// </summary>
    /// <param name="game">The saved game.</param>
    /// <param name="random">The random generator of the game (RandSeed); the loader uses it like the original.</param>
    public static SaveImage Load(SavedGame game, TurboPascalRandom random)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(random);
        var players = new List<(BattlePlayer Player, byte[] Raw)>(game.Players.Count);
        foreach (var p in game.Players)
        {
            var r = p.Record;
            var account = new PlayerAccount(NumberOf(r, p.Index), r.Name) { Score = r.Score, Spent = r.Spent, Wins = r.GamesWon };
            for (var k = 0; k < SavedGamePlayerRecord.WeaponCount; k++)
                account.SetStock(ItemKind.Weapon, k, r.Weapon(k));
            for (var k = 0; k < SavedGamePlayerRecord.GuidanceCount; k++)
                account.SetStock(ItemKind.Guidance, k, r.Guidance(k));
            for (var k = 0; k < SavedGamePlayerRecord.DefenseCount; k++)
                account.SetStock(ItemKind.Defense, k, r.Defense(k));

            Intelligence? computer = null;
            int? kind = null;
            if (p.Intelligence is { } stored && stored.Kind is >= 1 and <= 7)
            {
                kind = stored.Kind;
                computer = Intelligence.Create((ComputerKind)stored.Kind, p.Index, random);
                computer.Field0B = stored.Unknown0B;
                computer.Decision = stored.Choice;
                computer.Player = stored.PlayerNumber;
            }

            // [APPROX] A computer with a kind outside 1..7 keeps a nil pointer in the original and U129:0135 writes through
            // it (T3e); the game cannot save such a file, here the record stays without intelligence.
            var player = new BattlePlayer(account, (PlayerControl)p.Control, kind, r.Team)
            {
                Computer = computer,
                Alive = r.TakesTurns != 0,
                RoundsStarted = r.RoundsStarted,
                Weapon = r.SelectedWeapon,
                Guidance = r.GuidanceMode,
                GuidanceTarget = r.GuidanceTarget,
                Hits = r.Hits,
                Kills = r.Kills,
                RoundSum = r.RoundSum,
                Turns = r.Turns,
            };
            players.Add((player, r.Raw.ToArray()));
        }

        var image = new SaveImage(new BattleRecords(players.Select(x => x.Player)), SaveGlobals.From(game.Globals),
            game.Teams.Raw.ToArray(), game.Globals.Raw.ToArray());
        foreach (var (player, raw) in players)
            image._records[player] = raw;

        return image;
    }

    /// <summary>
    /// A new battle (no saved game behind it): records as the player selection made them, the team table of the team set-up.
    /// The record bytes the battle does not model start as a new record of O2:0216 (<see cref="NewRecord"/>).
    /// </summary>
    public static SaveImage ForBattle(BattleRecords records, SaveGlobals globals, ReadOnlySpan<byte> teamTable)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(globals);
        if (teamTable.Length != TeamTableSize)
            throw new ArgumentException("The team table has 583 bytes.", nameof(teamTable));
        var image = new SaveImage(records, globals, teamTable.ToArray(), null);
        foreach (var player in records.InOrder)
            image._records[player] = NewRecord(player.Account.Number);
        return image;
    }

    /// <summary>Name of team <paramref name="team"/> (0..10) in <see cref="TeamTable"/>: String[13] at +0.</summary>
    public string TeamName(int team)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(team);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(team, SavedGameTeamTable.Count - 1);
        var at = team * SavedGameTeam.Size;
        var length = Math.Min((int)TeamTable[at], 13);
        return Encoding.Latin1.GetString(TeamTable, at + 1, length);
    }

    /// <summary>
    /// The team table DS:4838 after the team set-up of a new battle: per team of <paramref name="setup"/> the name
    /// (String[13] at +0), +0Eh "all computers" and the member count at +0Fh (fields as TeamRecord, O2:35CF).
    /// [APPROX] The other bytes of an entry and the entries of teams without members are 0; the original keeps whatever
    /// its memory held there (spielstand.md "Beobachtungen"), nothing reads them.
    /// </summary>
    public static byte[] TeamTableFor(GameSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);
        var table = new byte[TeamTableSize];
        foreach (var team in setup.Teams)
        {
            if (team.Number is < 0 or >= SavedGameTeamTable.Count)
                throw new ArgumentException($"Team {team.Number} lies outside the table.", nameof(setup));
            var at = team.Number * SavedGameTeam.Size;
            var name = Encoding.Latin1.GetBytes(team.Name.Length > 13 ? team.Name[..13] : team.Name);
            table[at] = (byte)name.Length;
            name.CopyTo(table, at + 1);
            var computers = team.Members.All(m => setup.Players.Any(p => p.Number == m && p.Control == PlayerControl.Computer));
            table[at + 0x0E] = computers ? (byte)1 : (byte)0;
            BinaryPrimitives.WriteInt16LittleEndian(table.AsSpan(at + 0x0F), (short)team.Members.Count);
        }

        return table;
    }

    /// <summary>The remains of the round of <paramref name="player"/> as they will be saved.</summary>
    public SaveRoundFields RoundFields(BattlePlayer player)
    {
        var raw = RecordOf(player);
        return new SaveRoundFields(I16(raw, 0x0F), I16(raw, 0x11), I16(raw, 0x1B), I16(raw, 0x1D), I16(raw, 0x1F),
            I16(raw, 0x21), I16(raw, 0x5E));
    }

    /// <summary>Sets the remains of the round of <paramref name="player"/> (the round writes them into the record).</summary>
    public void SetRoundFields(BattlePlayer player, SaveRoundFields fields)
    {
        var raw = RecordOf(player);
        W16(raw, 0x0F, fields.TankX);
        W16(raw, 0x11, fields.TankY);
        W16(raw, 0x1B, fields.Power);
        W16(raw, 0x1D, fields.TurretAngle);
        W16(raw, 0x1F, fields.TurretDirection);
        W16(raw, 0x21, fields.Energy);
        W16(raw, 0x5E, fields.ShotsThisRound);
    }

    /// <summary>
    /// Takes the remains of <paramref name="game"/> as the original's records and globals hold them when the round ends or
    /// the boss key interrupts it: per tank position, power, barrel, energy and +5Eh, and the wind and wall of the round.
    /// Tank i of the round belongs to record i of <see cref="Records"/> (the order of the game after the shuffle).
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] In the original record and tank are one (DS:402E + 74h · n) and the round keeps wind and wall in the
    /// globals (docs/formate/spielstand.md T7a, T7b); a save writes them as they are at that moment. [APPROX] The impact
    /// size DS:47D8, the pass counter DS:47EA and the player on turn DS:47EE are not kept by the round of the remake; they
    /// keep their loaded or new values.
    /// </remarks>
    public void TakeRound(RoundGame game)
    {
        ArgumentNullException.ThrowIfNull(game);
        if (game.Players.Count != Records.Count)
            throw new ArgumentException("The round has another number of players than the records.", nameof(game));
        for (var i = 0; i < Records.Count; i++)
        {
            var tank = game.Players[i].Tank;
            SetRoundFields(Records.InOrder[i], new SaveRoundFields(tank.X, tank.Y, tank.Power, tank.Angle, tank.Direction,
                tank.Energy, tank.Field5E));
        }

        Globals = Globals with
        {
            RoundWind = game.Wind.Level,
            WindValue = game.Wind.Value,
            RoundWall = (int)game.Field.Wall,
            RoundWallStopsOrBounces = game.Field.WallBounces,
            RoundWallWarps = game.Field.WallWarps,
        };
    }

    /// <summary>Energy +21h of every record (the rating sets 100, docs/analyse/speichern.md SP12).</summary>
    public void SetEnergy(int energy)
    {
        foreach (var player in Records.InOrder)
            W16(RecordOf(player), 0x21, energy);
    }

    /// <summary>
    /// The saved game file. [ORIGINAL] O3:3B54 (T2): header, globals with the player count, per record i = 1..N the record
    /// (+00h = i, as O3:0000 keeps it), the control word and for control 3 the intelligence (U129:00C6: kind, +0Bh, decision,
    /// player), then the team table.
    /// </summary>
    public byte[] ToBytes()
    {
        var n = Records.Count;
        var computers = Records.InOrder.Count(p => p.Control == PlayerControl.Computer);
        var data = new byte[SavedGame.SizeFor(n, computers)];
        SavedGame.Header.CopyTo(data);
        var at = SavedGame.HeaderSize;
        Globals.Write(data.AsSpan(at, SavedGameGlobals.Size), n, RawGlobals);
        at += SavedGameGlobals.Size;
        for (var i = 1; i <= n; i++)
        {
            var player = Records[i];
            var record = RecordBytes(player, i);
            record.CopyTo(data, at);
            at += SavedGamePlayerRecord.Size;
            W16(data, at, (int)player.Control);
            at += SavedGamePlayer.ControlSize;
            if (player.Control != PlayerControl.Computer)
                continue;
            // [APPROX] Control 3 without an intelligence: the original would write through a nil pointer (memory at
            // 0000:0000); the remake writes kind 0 and zeros.
            var c = player.Computer;
            W16(data, at, c is null ? 0 : (int)c.Kind);
            data[at + 2] = c is null ? (byte)0 : unchecked((byte)c.Field0B);
            W16(data, at + 3, c?.Decision ?? 0);
            W16(data, at + 5, c?.Player ?? 0);
            at += SavedGameIntelligence.Size;
        }

        TeamTable.CopyTo(data, at);
        return data;
    }

    /// <summary>The saved game as the reader of Formats sees it.</summary>
    public SavedGame ToSavedGame() => SavedGame.Read(ToBytes());

    /// <summary>
    /// The 116 bytes of <paramref name="player"/> at record <paramref name="number"/>: the stored bytes with the fields of
    /// the battle written over them.
    /// </summary>
    public byte[] RecordBytes(BattlePlayer player, int number)
    {
        ArgumentNullException.ThrowIfNull(player);
        var raw = RecordOf(player).ToArray();
        raw[0x00] = unchecked((byte)number);
        WriteName(raw, player.Account.Name);
        W32(raw, 0x13, player.Account.Score);
        W32(raw, 0x17, player.Account.Spent);
        // [ORIGINAL] +23h is a Boolean the round sets; keep a stored non-zero value other than 1 if the meaning is unchanged.
        if (raw[0x23] != 0 != player.Alive)
            raw[0x23] = player.Alive ? (byte)1 : (byte)0;
        W16(raw, 0x24, player.Weapon);
        W16(raw, 0x26, player.Guidance);
        W16(raw, 0x28, player.GuidanceTarget);
        for (var k = 0; k < SavedGamePlayerRecord.GuidanceCount; k++)
            W16(raw, 0x2A + 2 * k, player.Account.Stock(ItemKind.Guidance, k));
        for (var k = 0; k < SavedGamePlayerRecord.WeaponCount; k++)
            W16(raw, 0x2E + 2 * k, player.Account.Stock(ItemKind.Weapon, k));
        for (var k = 0; k < SavedGamePlayerRecord.DefenseCount; k++)
            W32(raw, 0x52 + 4 * k, player.Account.Stock(ItemKind.Defense, k));
        W16(raw, 0x66, player.Team);
        W16(raw, 0x68, player.RoundSum);
        W16(raw, 0x6A, player.Account.Wins);
        W16(raw, 0x6C, player.Hits);
        W16(raw, 0x6E, player.Kills);
        W16(raw, 0x70, player.Turns);
        W16(raw, 0x72, player.RoundsStarted);
        return raw;
    }

    /// <summary>
    /// A record as O2:0216 sets it up for player <paramref name="number"/> at the program start: number, name "Player n",
    /// colour divisors of the player, energy 100.
    /// </summary>
    /// <remarks>
    /// [APPROX] Only the fields with evidence (spielerauswahl.md §1–2: number, name, colour divisors +60h..+64h; energy 100
    /// O2:030C) are set; power, barrel and tank stay 0 until a round has been played (the round sets them, runde.md §3.6),
    /// the bytes behind the name 0. A record of the original also carries whatever earlier battles of the program run left
    /// in it; a new battle of the remake has no such history.
    /// </remarks>
    public static byte[] NewRecord(int number)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(number, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(number, GameLimits.MaxPlayers);
        var raw = new byte[SavedGamePlayerRecord.Size];
        raw[0x00] = unchecked((byte)number);
        WriteName(raw, PlayerSlot.DefaultName(number));
        W16(raw, 0x21, 100);
        W16(raw, 0x24, 1);
        var (r, g, b) = Playfield.Playfield.ColorDivisors[number - 1];
        W16(raw, 0x60, r);
        W16(raw, 0x62, g);
        W16(raw, 0x64, b);
        return raw;
    }

    private byte[] RecordOf(BattlePlayer player)
    {
        ArgumentNullException.ThrowIfNull(player);
        if (!_records.TryGetValue(player, out var raw))
        {
            raw = NewRecord(player.Account.Number);
            _records[player] = raw;
        }

        return raw;
    }

    /// <summary>
    /// Player number of a loaded record (identifies the colour, <see cref="PlayerAccount.Number"/>): the colour divisors
    /// +60h..+64h follow the player through every swap (O3:0000 moves the whole record), so they name the number O2:0216
    /// gave it. [APPROX] Divisors of no player (cannot be saved by the game): the position in the file.
    /// </summary>
    private static int NumberOf(SavedGamePlayerRecord record, int position)
    {
        var divisors = (record.ColorDivisor(0), record.ColorDivisor(1), record.ColorDivisor(2));
        for (var n = 0; n < Playfield.Playfield.ColorDivisors.Count; n++)
        {
            var (r, g, b) = Playfield.Playfield.ColorDivisors[n];
            if (divisors == (r, g, b))
                return n + 1;
        }

        return position;
    }

    /// <summary>
    /// Name String[13] at +01h. Keeps the bytes behind the name as they are (the original copies only length + characters).
    /// [APPROX] Characters outside Latin-1 become '?'.
    /// </summary>
    private static void WriteName(byte[] raw, string name)
    {
        var bytes = Encoding.Latin1.GetBytes(name.Length > SavedGamePlayerRecord.NameCapacity
            ? name[..SavedGamePlayerRecord.NameCapacity]
            : name);
        var stored = Encoding.Latin1.GetString(raw, 0x02, Math.Min((int)raw[0x01], SavedGamePlayerRecord.NameCapacity));
        if (stored == Encoding.Latin1.GetString(bytes))
            return;
        raw[0x01] = (byte)bytes.Length;
        bytes.CopyTo(raw, 0x02);
    }

    private static int I16(byte[] raw, int at) => BinaryPrimitives.ReadInt16LittleEndian(raw.AsSpan(at));

    private static void W16(byte[] raw, int at, int value) =>
        BinaryPrimitives.WriteInt16LittleEndian(raw.AsSpan(at), unchecked((short)value));

    private static void W32(byte[] raw, int at, int value) => BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(at), value);
}
