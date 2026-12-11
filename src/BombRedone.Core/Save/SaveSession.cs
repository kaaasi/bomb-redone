namespace BombRedone.Core.Save;

/// <summary>
/// Where saved games live: the files <c>NAME.TWS</c> of the game folder. Core does not touch files itself
/// (AGENTS.md §4); the desktop passes the folder, tests a <see cref="MemorySaveStorage"/>.
/// </summary>
public interface ISaveStorage
{
    /// <summary>Names without ".TWS" in directory order (FindFirst/FindNext <c>*.TWS</c>).</summary>
    IReadOnlyList<string> Names();

    /// <summary>Whether <c>NAME.TWS</c> exists.</summary>
    bool Exists(string name);

    /// <summary>The bytes of <c>NAME.TWS</c>.</summary>
    byte[] Read(string name);

    /// <summary>Creates or replaces <c>NAME.TWS</c>.</summary>
    void Write(string name, byte[] data);

    /// <summary>Deletes <c>NAME.TWS</c>; a missing file is no error (DOS 41h only sets the carry flag).</summary>
    void Delete(string name);
}

/// <summary>Saved games in memory, names compared like DOS (case-insensitive); keeps the order of creation.</summary>
public sealed class MemorySaveStorage : ISaveStorage
{
    private readonly List<(string Name, byte[] Data)> _files = [];

    /// <summary>Every write and delete in order: "write:NAME", "delete:NAME".</summary>
    public List<string> Log { get; } = [];

    public IReadOnlyList<string> Names() => [.. _files.Select(f => f.Name)];

    public bool Exists(string name) => IndexOf(name) >= 0;

    public byte[] Read(string name)
    {
        var i = IndexOf(name);
        return i >= 0 ? _files[i].Data.ToArray() : throw new FileNotFoundException(name + ".TWS");
    }

    public void Write(string name, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var key = name.ToUpperInvariant();
        var i = IndexOf(key);
        if (i >= 0)
            _files[i] = (_files[i].Name, data.ToArray());
        else
            _files.Add((key, data.ToArray()));
        Log.Add("write:" + key);
    }

    public void Delete(string name)
    {
        var i = IndexOf(name);
        if (i >= 0)
            _files.RemoveAt(i);
        Log.Add("delete:" + name.ToUpperInvariant());
    }

    private int IndexOf(string name) =>
        _files.FindIndex(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// The save state of a program run: the name DS:4822 (String[20]) and autosave DS:4818. One name serves the autosave, the
/// dialog "SAVE GAME" and the load; at the end of a battle the file of that name is deleted.
/// </summary>
/// <remarks>
/// [ORIGINAL] docs/analyse/speichern.md: the name starts as <see cref="NoName"/> and autosave off with every main menu
/// (O2:3DBA, O2:3DD2); the dialog proposes GAMEn (SP5); the load sets the name (SP9); the autosave writes before the
/// rating (SP10); O3:7A1E deletes the file at the end of the battle (SP11).
/// </remarks>
public sealed class SaveSession
{
    /// <summary>The name for "no file yet" (typed constant O2:3D35, compared at O3:4734 and O3:7A1E).</summary>
    public const string NoName = "QWERTYUI";

    /// <summary>Longest name the name editor O3:37FF accepts.</summary>
    public const int MaxNameLength = 8;

    public SaveSession(ISaveStorage storage)
    {
        ArgumentNullException.ThrowIfNull(storage);
        Storage = storage;
    }

    public ISaveStorage Storage { get; }

    /// <summary>DS:4822.</summary>
    public string Name { get; set; } = NoName;

    /// <summary>DS:4818.</summary>
    public bool Autosave { get; set; }

    /// <summary>
    /// What the dialog shows on opening. [ORIGINAL] O3:472F–47B9 (SP5): with <see cref="NoName"/> the first GAMEn
    /// (n = 1, 2, …) without a file becomes the name – already on opening, also if the dialog is cancelled.
    /// </summary>
    public string OpenDialog()
    {
        if (Name == NoName)
        {
            var n = 1;
            while (Storage.Exists("GAME" + n.ToString(System.Globalization.CultureInfo.InvariantCulture)))
                n++;
            Name = "GAME" + n.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return Name;
    }

    /// <summary>"S" (and "Q" before the program ends): saves under <see cref="Name"/>.</summary>
    public void Save(SaveImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        Storage.Write(Name, image.ToBytes());
    }

    /// <summary>Name of the emergency save of the boss key (BOSS.TWS in the game folder).</summary>
    public const string BossName = "BOSS";

    /// <summary>
    /// Boss key F10, then Esc (or the emergency save when the screen could not be kept): saves as BOSS without
    /// touching <see cref="Name"/>. [ORIGINAL] 0C02:00BC (BOMB.EXE 0x0D77C) calls O3:3B54 with the remembered directory +
    /// "\BOSS" (docs/analyse/speichern.md SP13, SP14); DS:4822 stays.
    /// </summary>
    public void SaveBoss(SaveImage image)
    {
        ArgumentNullException.ThrowIfNull(image);
        Storage.Write(BossName, image.ToBytes());
    }

    /// <summary>"A": autosave on/off. [ORIGINAL] O3:4C0D.</summary>
    public void ToggleAutosave() => Autosave = !Autosave;

    /// <summary>
    /// "N": the name as the name editor O3:37FF leaves it. [ORIGINAL] The editor takes letters and digits (set O3:37BC) in
    /// upper case (UpCase O3:39CD), at most 8 characters; Backspace and Del leave blanks inside the name; at the end the
    /// trailing blanks and NULs are dropped (set O3:37DF). An empty name stays empty (the file is then ".TWS").
    /// </summary>
    /// <exception cref="ArgumentException">A character the editor does not accept.</exception>
    public void Rename(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var clean = name.ToUpperInvariant().TrimEnd(' ', '\0');
        if (clean.Any(c => !IsNameChar(c)))
            throw new ArgumentException("The name editor takes letters, digits and blanks only.", nameof(name));
        Name = clean.Length > MaxNameLength ? clean[..MaxNameLength] : clean;
    }

    /// <summary>The autosave after a game. [ORIGINAL] O3:7970–797D: only with <see cref="Autosave"/>, under <see cref="Name"/>.</summary>
    public void AfterGame(SaveImage image)
    {
        if (Autosave)
            Save(image);
    }

    /// <summary>
    /// End of the battle. [ORIGINAL] O3:7A1E–7A74 (SP11): a name other than <see cref="NoName"/> → DOS 41h deletes
    /// NAME.tws, whatever the autosave says.
    /// </summary>
    public void EndOfBattle()
    {
        if (Name != NoName)
            Storage.Delete(Name);
    }

    /// <summary>
    /// The names the load dialog offers. [ORIGINAL] O3:4D97 (SP8): FindFirst/FindNext <c>*.TWS</c>, the names without
    /// extension sorted (Pascal string compare, O3:4EA1–4F3F), the first one marked; empty: "No Save Files Found".
    /// </summary>
    public IReadOnlyList<string> LoadChoices() =>
        [.. Storage.Names().Select(n => n.ToUpperInvariant()).OrderBy(n => n, StringComparer.Ordinal)];

    /// <summary>
    /// Loads <paramref name="name"/>: the name becomes the save name (O3:5428, SP9), then the file is read
    /// (<see cref="SaveImage.Load"/>, which uses <paramref name="random"/> like O3:3FE4).
    /// </summary>
    /// <exception cref="Formats.SavedGameException">Header differs: the original shows "Save File is not valid!" and ends.</exception>
    /// <exception cref="SaveReadException">
    /// The file cannot be read (gone or locked, SP15); [APPROX] decision R4-B4, see <see cref="SaveReadException"/>.
    /// </exception>
    public SaveImage Load(string name, Numerics.TurboPascalRandom random)
    {
        ArgumentNullException.ThrowIfNull(name);
        Name = name.ToUpperInvariant();
        byte[] data;
        try
        {
            data = Storage.Read(name);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw new SaveReadException(Name, e);
        }

        return SaveImage.Load(Formats.SavedGame.Read(data), random);
    }

    /// <summary>A new main menu: name and autosave as at the program start (O2:3DBA–3DD2).</summary>
    public void Reset()
    {
        Name = NoName;
        Autosave = false;
    }

    private static bool IsNameChar(char c) => c is (>= 'A' and <= 'Z') or (>= '0' and <= '9') or ' ';
}
