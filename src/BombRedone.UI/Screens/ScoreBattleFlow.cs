using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Graphics;

namespace BombRedone.UI.Screens;

/// <summary>
/// Screens of the game sequence between two rounds (O3:7847, docs/analyse/runde.md section 1): for every step of the
/// <see cref="BattleSequence"/> the status screen, the team status screen or the shop of a record; the round itself is
/// the <see cref="IBattleRound"/> of the sequence.
/// </summary>
/// <remarks>
/// Digits and clicks on a line open the statistics of a player (O3:2508) or of a team (O3:2C8B) over the status screen
/// (<see cref="StatisticScreen"/>, docs/analyse/statistik.md ST1–ST5); afterwards the status screen waits again.
/// "Add" opens the dialog "# TO ADD:" (O3:5717, <see cref="StatisticAddDialog"/>, ST6–ST10) and raises the games of the
/// battle. [APPROX] The wipe O3:79B2 is not animated.
/// "Save" on a status screen opens the dialog "SAVE GAME" after it ([ORIGINAL] O3:624A sets DS:4816, O3:7984/O3:799A,
/// docs/analyse/speichern.md SP7) when the sequence has <see cref="BattleSequence.Saving"/> and
/// <see cref="BattleSequence.Image"/>; without them Save continues like Continue.
/// </remarks>
public sealed class ScoreBattleFlow
{
    private readonly ShopFonts _fonts;
    private readonly BattleSequence _battle;
    private readonly ItemCatalog _catalog;
    private readonly bool _allComputers;
    private readonly Func<BattlePlayer, (int Red, int Green, int Blue)> _color;
    private readonly Func<int, string> _teamName;
    private readonly Func<IScreen?> _finished;
    private readonly Func<Func<int, IScreen?>, IScreen?>? _playRound;
    private readonly Func<VgaPalette?>? _roundPalette;
    private ScoreScreen? _rating;
    private bool _allComputersFlag;

    /// <param name="fonts">Fonts from BOMB.EXE.</param>
    /// <param name="battle">The sequence, not started yet.</param>
    /// <param name="catalog">Items of the shop.</param>
    /// <param name="allComputers">DS:4812: no buttons and no input on the status screens.</param>
    /// <param name="color">6-bit colour of a player (O10:01AC, from the record).</param>
    /// <param name="teamName">Name of a team number (team records DS:4838, Team Play only).</param>
    /// <param name="finished">Screen after the last game (end result O3[1]); null quits.</param>
    /// <param name="playRound">
    /// For a battle without round object (<see cref="BattleStepKind.Round"/>, spur runde): the screen of the round; it calls
    /// the given function with the winning team when the round is over.
    /// </param>
    /// <param name="roundPalette">
    /// The palette of the last round (null before the first): the status screen starts from the DAC the round left
    /// (<see cref="ScoreScreen"/>, #174). Without it the status screen starts from <see cref="MenuGraphics.DefaultColors"/>.
    /// </param>
    public ScoreBattleFlow(ShopFonts fonts, BattleSequence battle, ItemCatalog catalog, bool allComputers,
        Func<BattlePlayer, (int Red, int Green, int Blue)> color, Func<int, string> teamName, Func<IScreen?> finished,
        Func<Func<int, IScreen?>, IScreen?>? playRound = null, Func<VgaPalette?>? roundPalette = null)
    {
        ArgumentNullException.ThrowIfNull(fonts);
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(color);
        ArgumentNullException.ThrowIfNull(teamName);
        ArgumentNullException.ThrowIfNull(finished);
        _fonts = fonts;
        _battle = battle;
        _catalog = catalog;
        _allComputers = allComputers;
        _color = color;
        _teamName = teamName;
        _finished = finished;
        _playRound = playRound;
        _roundPalette = roundPalette;
    }

    /// <summary>
    /// DAC on the screen after the round: the 16 colours of the VGA BIOS (<see cref="MenuGraphics.DefaultColors"/>) with
    /// every entry the round set (<see cref="VgaPalette.IsDefined"/>); empty without a round palette.
    /// </summary>
    public static byte[] DacAfter(VgaPalette? palette)
    {
        if (palette is null)
            return [];
        var dac = new byte[3 * VgaPalette.Entries];
        MenuGraphics.DefaultColors.CopyTo(dac);
        for (var i = 0; i < VgaPalette.Entries; i++)
            if (palette.IsDefined(i))
                palette.Rgb.Slice(3 * i, 3).CopyTo(dac.AsSpan(3 * i));
        return dac;
    }

    /// <summary>Plays the first round and returns its status screen.</summary>
    public IScreen? Start() => ScreenFor(_battle.Start());

    /// <summary>
    /// A loaded battle (<see cref="BattleSequence.FromSave"/>): the status screen of the saved game first
    /// (<see cref="BattleSequence.Resume"/>, docs/analyse/speichern.md SP4).
    /// </summary>
    public IScreen? Resume() => ScreenFor(_battle.Resume());

    private IScreen? Next() => ScreenFor(_battle.Continue());

    private IScreen? ScreenFor(BattleStep step)
    {
        var records = _battle.Records;
        switch (step.Kind)
        {
            case BattleStepKind.Rating:
                // [ORIGINAL] O3:5AF6–5B06: the status screen keeps DS:4812 and clears it after the last game; only "Add"
                // sets it back (O3:6349, statistik.md ST11), so the team status screen then has its buttons.
                _allComputersFlag = _allComputers && _battle.Game != _battle.Games;
                // [ORIGINAL] O3:5AFD: after the last game the status screen always has its buttons.
                _rating = new ScoreScreen(_fonts, [.. records.InOrder.Select(r => new ScoreLine(r.Account, _color(r)))],
                    _battle.Game, _battle.Games, !_allComputers || _battle.Game == _battle.Games, Choose,
                    DacAfter(_roundPalette?.Invoke()));
                return _rating;
            case BattleStepKind.TeamRating:
                var teams = records.InOrder.GroupBy(r => r.Team)
                    .Select(g => new Team(g.Key, _teamName(g.Key), [.. g.Select(r => r.Account)]));
                return new ScoreTeamScreen(_fonts, Rating.Background, Rating.Dac, teams, _battle.Game, _battle.Games,
                    !_allComputersFlag, ChooseTeam);
            case BattleStepKind.Shop:
                var record = records[step.Record];
                // A gamepad player shops like one of the keyboard: the gamepad types its keys (PadMenu).
                return new ShopScreen(_fonts, Rating.Background, Rating.Dac, new Shop(record.Account, _catalog),
                    record.Control == Core.Setup.PlayerControl.Gamepad ? ShopControl.Keyboard : (ShopControl)record.Control,
                    _color(record), Next, step.Record);
            case BattleStepKind.Wipe:
                return Next();
            case BattleStepKind.SaveDialog:
                return new SaveDialog(_fonts, Rating.Background, Rating.Dac, _battle.Saving!, _battle.Image!,
                    result => result == SaveDialogResult.Quit ? null : Next());
            case BattleStepKind.Finished:
                return _finished();
            case BattleStepKind.Round when _playRound is not null:
                return _playRound(winner => ScreenFor(_battle.CompleteRound(winner)));
            default:
                throw new InvalidOperationException(step.Kind.ToString());
        }
    }

    private ScoreScreen Rating => _rating ?? throw new InvalidOperationException("No status screen yet.");

    private IScreen? Choose(ScoreChoice choice, int line, ScoreScreen screen) => choice switch
    {
        ScoreChoice.Statistics => PlayerStatistic(_fonts, screen, _battle.Records.InOrder, line, _battle.Game,
            _battle.TeamPlay ? _teamName : null, _color, () => screen),
        ScoreChoice.Add => AddDialog(_fonts, screen, count =>
        {
            _battle.AddGames(count);
            _allComputersFlag = _allComputers;
            return _battle.Games;
        }, () => screen),
        _ => Choose(choice, (IScreen)screen),
    };

    /// <summary>
    /// The dialog "# TO ADD:" over a status screen. [ORIGINAL] O3:626A–6355: mouse off, O3:5717 adds the number to
    /// DS:E8A6, the status screen draws its title with the new total (<see cref="ScoreScreen.ShowGames"/>) and waits again.
    /// </summary>
    /// <param name="fonts">Fonts from BOMB.EXE.</param>
    /// <param name="rating">The status screen; the dialog draws into its video memory.</param>
    /// <param name="add">Adds the number to the games of the battle and returns the new total.</param>
    /// <param name="close">Screen after the dialog.</param>
    public static StatisticAddDialog AddDialog(ShopFonts fonts, ScoreScreen rating, Func<int, int> add,
        Func<IScreen?> close)
    {
        ArgumentNullException.ThrowIfNull(rating);
        ArgumentNullException.ThrowIfNull(add);
        ArgumentNullException.ThrowIfNull(close);
        return new StatisticAddDialog(fonts, rating.Screen, rating.Background, rating.Dac, count =>
        {
            rating.ShowGames(add(count));
            return close();
        });
    }

    private IScreen? ChooseTeam(ScoreChoice choice, int position, ScoreTeamScreen screen) =>
        choice == ScoreChoice.Statistics
            ? TeamStatistic(_fonts, screen, Rating.Background, _battle.Records.InOrder, position, _battle.Game, _teamName,
                _color, () => screen)
            : Choose(choice, screen);

    /// <summary>
    /// Statistics of line <paramref name="line"/> of a status screen. [ORIGINAL] O3:6230 / O3:6402: O3:2508 with the
    /// record number; the status screen sorted the records, so record n is line n (docs/analyse/statistik.md ST1).
    /// </summary>
    /// <param name="fonts">Fonts from BOMB.EXE.</param>
    /// <param name="rating">The status screen; the statistics draw into its video memory and return to it.</param>
    /// <param name="records">Records in the order of the status screen (<see cref="BattleRecords.InOrder"/>).</param>
    /// <param name="line">Line 1..records.</param>
    /// <param name="game">Number of the game (DS:47E2).</param>
    /// <param name="teamName">With Team Play the name of a team number (box at the bottom left), otherwise null.</param>
    /// <param name="color">6-bit colour of a record at full energy.</param>
    /// <param name="close">Screen after the statistics.</param>
    public static StatisticScreen PlayerStatistic(ShopFonts fonts, ScoreScreen rating, IReadOnlyList<BattlePlayer> records,
        int line, int game, Func<int, string>? teamName, Func<BattlePlayer, (int Red, int Green, int Blue)> color,
        Func<IScreen?> close)
    {
        ArgumentNullException.ThrowIfNull(rating);
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(color);
        var record = records[line - 1];
        return StatisticScreen.ForPlayer(fonts, rating.Screen, rating.Background, rating.Dac, record.Name, line,
            color(record), StatisticValues.ForPlayer(record, game), teamName?.Invoke(record.Team), close);
    }

    /// <summary>
    /// Statistics of position <paramref name="position"/> of a team status screen. [ORIGINAL] O3:7288–7467: O3:2C8B with
    /// the team number of the sorted slot, also of an empty slot (the empty slots follow in ascending number,
    /// docs/analyse/statistik.md ST1, ST4); the members are the records of that team in record order.
    /// </summary>
    /// <param name="fonts">Fonts from BOMB.EXE.</param>
    /// <param name="screen">The team status screen; the statistics draw into its video memory and return to it.</param>
    /// <param name="background">Background of the single status screen (buffer DS:E5BC).</param>
    /// <param name="records">Records in record order.</param>
    /// <param name="position">Position 1..10 in <see cref="TeamRanking.Order"/>.</param>
    /// <param name="game">Number of the game (DS:47E2).</param>
    /// <param name="teamName">Name of a team number (team records DS:4838).</param>
    /// <param name="color">6-bit colour of a record at full energy.</param>
    /// <param name="close">Screen after the statistics.</param>
    public static StatisticScreen TeamStatistic(ShopFonts fonts, ScoreTeamScreen screen, Surface background,
        IReadOnlyList<BattlePlayer> records, int position, int game, Func<int, string> teamName,
        Func<BattlePlayer, (int Red, int Green, int Blue)> color, Func<IScreen?> close)
    {
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(records);
        ArgumentNullException.ThrowIfNull(teamName);
        ArgumentNullException.ThrowIfNull(color);
        var number = TeamNumberAt(screen.Ranking, position);
        var members = records.Select((r, i) => (Record: r, Number: i + 1)).Where(m => m.Record.Team == number).ToList();
        var values = StatisticValues.ForTeam(StatisticValues.TeamSums(members.Select(m => m.Record)), members.Count,
            members.All(m => m.Record.Control == Core.Setup.PlayerControl.Computer), game);
        return StatisticScreen.ForTeam(fonts, screen.Screen, background, screen.Dac, teamName(number),
            [.. members.Select(m => (new StatisticBox(m.Record.Name, m.Number), color(m.Record)))], values, close);
    }

    /// <summary>
    /// Team number of a sorted slot: the team of the slot, or for an empty slot the next unused number in ascending order
    /// ([ORIGINAL] O3:6A86: the sort by member count keeps the empty slots in index order).
    /// </summary>
    public static int TeamNumberAt(TeamRanking ranking, int position)
    {
        ArgumentNullException.ThrowIfNull(ranking);
        if (ranking.Order[position - 1] is { } team)
            return team.Number;
        var used = ranking.Order.Where(t => t is not null).Select(t => t!.Number).ToHashSet();
        var empty = ranking.Order.Take(position).Count(t => t is null);
        return Enumerable.Range(1, TeamStandings.Slots).Where(n => !used.Contains(n)).ElementAt(empty - 1);
    }

    private IScreen? Choose(ScoreChoice choice, IScreen screen)
    {
        if (choice == ScoreChoice.Save && _battle.Saving is not null && _battle.Image is not null)
            _battle.RequestSaveDialog();
        return choice is ScoreChoice.Continue or ScoreChoice.Save ? Next() : screen;
    }
}
