using BombRedone.Core.Computer;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Save;
using BombRedone.Core.Setup;

namespace BombRedone.Core.Battle;

/// <summary>
/// One round of the battle as the game sequence sees it: O4[0] = O4:44A7 (docs/analyse/runde.md section 2 and 5.9).
/// The round works on the records in their current order (alive +23h, score +13h, wins +6Ah, stock, ...).
/// </summary>
public interface IBattleRound
{
    /// <summary>Plays game <paramref name="game"/> of the battle.</summary>
    /// <returns>The winning team DS:47E0 (team word +66h), 0 if no team won.</returns>
    int Play(BattleRecords records, int game);
}

/// <summary>What the battle waits for: a screen of the game sequence.</summary>
public enum BattleStepKind
{
    /// <summary>Status screen O3:5AEF (records already sorted).</summary>
    Rating,

    /// <summary>Team status screen O3:6696 (Team Play only).</summary>
    TeamRating,

    /// <summary>Shop O3:0E1F of record <see cref="BattleStep.Record"/>.</summary>
    Shop,

    /// <summary>The screen is wiped from the middle to the sides (O3:79B2–79FB).</summary>
    Wipe,

    /// <summary>All games are played; the end result O3[1] follows when the program ends.</summary>
    Finished,

    /// <summary>
    /// The records are shuffled and the round O4[0] is due; the caller plays it (over many frames) and reports the winning
    /// team with <see cref="BattleSequence.CompleteRound"/>. Only without an <see cref="IBattleRound"/>.
    /// </summary>
    Round,

    /// <summary>
    /// Dialog "SAVE GAME" O3:46DE after the rating or the team rating that chose "Save" (DS:4816,
    /// <see cref="BattleSequence.RequestSaveDialog"/>); the caller runs it with <see cref="BattleSequence.Saving"/>.
    /// </summary>
    SaveDialog,
}

/// <summary>A step of the game sequence.</summary>
/// <param name="Kind">What is shown.</param>
/// <param name="Game">Game number DS:47E2.</param>
/// <param name="Record">Record number in the shop, otherwise 0.</param>
public readonly record struct BattleStep(BattleStepKind Kind, int Game, int Record = 0);

/// <summary>
/// The game sequence O3[0] = O3:7847 (BOMB.OVR 0x102D3, docs/analyse/runde.md section 1, S1) over the games 1..DS:E8A6,
/// driven step by step by the screens.
/// </summary>
/// <remarks>
/// [ORIGINAL] Per game: shuffle O3:2417, round O4[0], team bonus (DS:47E0 ≠ 0), rating O3:5AEF (sorts the records), team
/// rating O3:6696 with Team Play, shop O3:0E1F for records 1..N except after the last game, wipe, DS:47E2 + 1. The probe
/// (tools/reverse-engineering/folge.py, kind "battle") shows no Random call between two shuffles for human players.
/// Computer players shop by themselves (<see cref="ComputerShopping"/>, option <see cref="ComputersCanBuy"/>).
/// Saving (docs/analyse/speichern.md SP7, SP10–SP12) with <see cref="Saving"/> and <see cref="Image"/>: autosave after the
/// round and the team bonus, before the sort of the rating (O3:7970); the rating sets the energy of every record to 100
/// (O3:5DAC); "Save" in a rating opens the dialog after it (O3:7984, O3:799A); the end of the battle deletes the file of
/// the save name (O3:7A1E).
/// A loaded game (<see cref="FromSave"/>, <see cref="Resume"/>) enters at the rating of the saved game (SP4).
/// </remarks>
public sealed class BattleSequence
{
    private readonly TurboPascalRandom _random;
    private readonly IBattleRound? _round;
    private readonly ItemCatalog _catalog;

    /// <param name="records">Records 1..N of the battle.</param>
    /// <param name="games">Games to play (DS:E8A6, option "Number of Games").</param>
    /// <param name="teamPlay">Team Play (DS:E8BC).</param>
    /// <param name="random">The one random generator of the game (RandSeed).</param>
    /// <param name="round">The round O4[0]; null: the caller plays it at <see cref="BattleStepKind.Round"/>.</param>
    /// <param name="catalog">Items of the shop (for <see cref="BattleRecords.ShopVisits"/>).</param>
    /// <param name="computersCanBuy">Option "Computers Can Buy" (DS:E8BA).</param>
    public BattleSequence(BattleRecords records, int games, bool teamPlay, TurboPascalRandom random, IBattleRound? round,
        ItemCatalog catalog, bool computersCanBuy = false)
    {
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentOutOfRangeException.ThrowIfLessThan(games, 1);
        Records = records;
        Games = games;
        TeamPlay = teamPlay;
        _random = random;
        _round = round;
        _catalog = catalog;
        ComputersCanBuy = computersCanBuy;
        Game = 1;
    }

    /// <summary>Option "Computers Can Buy" (DS:E8BA).</summary>
    public bool ComputersCanBuy { get; }

    /// <summary>Save name and autosave of the program run (DS:4822, DS:4818); null: the battle never saves.</summary>
    public SaveSession? Saving { get; init; }

    /// <summary>
    /// What a save writes (records = <see cref="Records"/>); the sequence keeps game number and games up to date, the round
    /// its values (wind, wall, tanks). Null: the battle never saves.
    /// </summary>
    public SaveImage? Image { get; init; }

    private bool _dialogRequested;
    private BattleStepKind _dialogAfter;

    /// <summary>
    /// "Save" on the rating or the team rating: the dialog "SAVE GAME" follows the screen. [ORIGINAL] O3:624A (rating) sets
    /// DS:4816; the dialog clears it again (O3:4D43), so after the team rating it comes only if chosen there again (SP7).
    /// </summary>
    public void RequestSaveDialog()
    {
        if (Current.Kind is not (BattleStepKind.Rating or BattleStepKind.TeamRating))
            throw new InvalidOperationException("Save is chosen on a rating.");
        _dialogRequested = true;
    }

    public BattleRecords Records { get; }

    /// <summary>Games of the battle (DS:E8A6); "Add" on the status screen raises it.</summary>
    public int Games { get; private set; }

    /// <summary>Current game (DS:47E2); one more than the games played once the battle is finished.</summary>
    public int Game { get; private set; }

    public bool TeamPlay { get; }

    /// <summary>Winning team of the last round (DS:47E0).</summary>
    public int WinnerTeam { get; private set; }

    /// <summary>The step the screens show now.</summary>
    public BattleStep Current { get; private set; }

    /// <summary>
    /// "Add" with a number on the status screen (dialog "# TO ADD:" O3:5717): more games. [ORIGINAL] The sequence
    /// compares DS:47E2 with DS:E8A6 again before the shop and after the wipe (O3:79A5, O3:7A01).
    /// </summary>
    public void AddGames(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        Games += count;
    }

    /// <summary>Whether <see cref="Start"/> was called.</summary>
    public bool Started { get; private set; }

    /// <summary>Plays game 1 up to its status screen.</summary>
    public BattleStep Start()
    {
        if (Started)
            throw new InvalidOperationException("The battle has started.");
        Started = true;
        Current = PlayGame();
        return Current;
    }

    /// <summary>
    /// The battle of a loaded saved game: games, Team Play and "Computers Can Buy" from the saved values, records and save
    /// state from <paramref name="image"/> and <paramref name="saving"/>.
    /// </summary>
    public static BattleSequence FromSave(SaveImage image, SaveSession saving, TurboPascalRandom random, IBattleRound? round,
        ItemCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(saving);
        return new BattleSequence(image.Records, Math.Max(1, image.Globals.GamesToPlay), image.Globals.TeamPlay, random, round,
            catalog, image.Globals.ComputersBuy) { Saving = saving, Image = image };
    }

    /// <summary>
    /// Start of a loaded battle at game DS:47E2 of <see cref="Image"/>. [ORIGINAL] O3:7847 with DS:4817 ≠ 0 jumps to
    /// O3:796B (docs/analyse/speichern.md SP4): no shuffle, no round, no team bonus; autosave, rating of the saved game,
    /// dialog, team rating, shop (not after the last game), wipe, then the next game as usual.
    /// </summary>
    public BattleStep Resume()
    {
        if (Started)
            throw new InvalidOperationException("The battle has started.");
        if (Image is null)
            throw new InvalidOperationException("A loaded battle needs its save image.");
        Started = true;
        Game = Math.Max(1, Image.Globals.Game);
        Current = Rating();
        return Current;
    }

    /// <summary>The current screen is done; the sequence runs to the next screen.</summary>
    public BattleStep Continue()
    {
        if (!Started)
            throw new InvalidOperationException("Start the battle first.");
        Current = Current.Kind switch
        {
            BattleStepKind.Rating or BattleStepKind.TeamRating when _dialogRequested => SaveDialog(Current.Kind),
            BattleStepKind.SaveDialog when _dialogAfter == BattleStepKind.Rating && TeamPlay =>
                new BattleStep(BattleStepKind.TeamRating, Game),
            BattleStepKind.SaveDialog => ShopAfter(0),
            BattleStepKind.Rating when TeamPlay => new BattleStep(BattleStepKind.TeamRating, Game),
            BattleStepKind.Rating or BattleStepKind.TeamRating => ShopAfter(0),
            BattleStepKind.Shop => ShopAfter(Current.Record),
            BattleStepKind.Wipe => NextGame(),
            BattleStepKind.Finished => throw new InvalidOperationException("The battle is finished."),
            BattleStepKind.Round => throw new InvalidOperationException("Complete the round first."),
            _ => throw new InvalidOperationException(),
        };
        return Current;
    }

    /// <summary>The winning team of the round played at <see cref="BattleStepKind.Round"/> (0: nobody left).</summary>
    public BattleStep CompleteRound(int winnerTeam)
    {
        if (Current.Kind != BattleStepKind.Round)
            throw new InvalidOperationException("No round is due.");
        Current = AfterRound(winnerTeam);
        return Current;
    }

    private BattleStep PlayGame()
    {
        Records.Shuffle(_random);
        return _round is null ? new BattleStep(BattleStepKind.Round, Game) : AfterRound(_round.Play(Records, Game));
    }

    private BattleStep AfterRound(int winnerTeam)
    {
        WinnerTeam = winnerTeam;
        Records.AddTeamBonus(WinnerTeam);
        return Rating();
    }

    /// <summary>[ORIGINAL] O3:796B–7984: autosave, then the rating sorts the records and sets the energy.</summary>
    private BattleStep Rating()
    {
        UpdateImage();
        if (Image is not null)
            Saving?.AfterGame(Image);
        Records.SortForRating();
        // [ORIGINAL] O3:5DAC: the rating sets the energy of records 1..N to 100 (O10:0171), SP12.
        Image?.SetEnergy(100);
        return new BattleStep(BattleStepKind.Rating, Game);
    }

    private BattleStep SaveDialog(BattleStepKind after)
    {
        _dialogRequested = false;
        _dialogAfter = after;
        UpdateImage();
        return new BattleStep(BattleStepKind.SaveDialog, Game);
    }

    private void UpdateImage()
    {
        if (Image is not null)
            Image.Globals = Image.Globals with { Game = Game, GamesToPlay = Games };
    }

    /// <summary>
    /// [ORIGINAL] O3:79A5: no shop after the last game; O3:0F1C: records after <paramref name="record"/>. A computer shops
    /// here at once without a step of its own (Core/Computer/ComputerShopping; the original draws the shop screen for it
    /// without waiting).
    /// [APPROX] After the last record O3:23E2–2411 brings the saved screen DS:E5BC back from the edge inwards, frames
    /// (i, i)–(319 − i, 199 − i) for i = 0..120 with UCC8:011A (four lines copied from the buffer); not animated here.
    /// </summary>
    private BattleStep ShopAfter(int record)
    {
        if (Game != Games)
        {
            foreach (var next in Records.ShopVisits(_catalog, ComputersCanBuy).Where(n => n > record))
            {
                var player = Records[next];
                if (player.Control != PlayerControl.Computer)
                    return new BattleStep(BattleStepKind.Shop, Game, next);
                ComputerShopping.Visit(new Shop(player.Account, _catalog), player.Computer!.Decision);
            }
        }

        return new BattleStep(BattleStepKind.Wipe, Game);
    }

    private BattleStep NextGame()
    {
        Game++;
        if (Game <= Games)
            return PlayGame();
        Saving?.EndOfBattle();
        return new BattleStep(BattleStepKind.Finished, Game);
    }
}
