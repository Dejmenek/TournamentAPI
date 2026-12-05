using HotChocolate;
using TournamentAPI.Data.Models;
using TournamentAPI.Matches;

namespace TournamentAPI.UnitTests.Validations;

public class MatchValidationsTests
{
    [Fact]
    public void ValidateMatchExists_WhenMatchIsNull_ReturnsError()
    {
        IError? error = MatchValidations.ValidateMatchExists(null, 1);

        Assert.NotNull(error);
        Assert.Equal(MatchErrorCodes.MatchNotFound, error.Code);
    }

    [Fact]
    public void ValidateMatchExists_WhenMatchExists_ReturnsNull()
    {
        var match = new Match { Id = 1 };

        IError? error = MatchValidations.ValidateMatchExists(match, 1);

        Assert.Null(error);
    }

    [Fact]
    public void ValidateTournamentIsClosed_WhenTournamentIsOpen_ReturnsError()
    {
        var tournament = new Tournament { Id = 1, Status = TournamentStatus.Open };

        IError? error = MatchValidations.ValidateTournamentIsClosed(tournament);

        Assert.NotNull(error);
        Assert.Equal(MatchErrorCodes.TournamentNotClosed, error.Code);
    }

    [Fact]
    public void ValidateTournamentIsClosed_WhenTournamentIsClosed_ReturnsNull()
    {
        var tournament = new Tournament { Id = 1, Status = TournamentStatus.Closed };

        IError? error = MatchValidations.ValidateTournamentIsClosed(tournament);

        Assert.Null(error);
    }

    [Fact]
    public void ValidateTournamentIsClosed_WhenTournamentIsCompleted_ReturnsNull()
    {
        var tournament = new Tournament { Id = 1, Status = TournamentStatus.Completed };

        IError? error = MatchValidations.ValidateTournamentIsClosed(tournament);

        Assert.Null(error);
    }

    [Fact]
    public void ValidateMatchNotPlayed_WhenMatchIsPlayed_ReturnsError()
    {
        var match = new Match { Id = 1, WinnerId = 5, Status = MatchStatus.Played };

        IError? error = MatchValidations.ValidateMatchNotPlayed(match);

        Assert.NotNull(error);
        Assert.Equal(MatchErrorCodes.MatchAlreadyPlayed, error.Code);
    }

    [Fact]
    public void ValidateMatchNotPlayed_WhenMatchIsScheduled_ReturnsNull()
    {
        var match = new Match { Id = 1, WinnerId = null, Status = MatchStatus.Scheduled };

        IError? error = MatchValidations.ValidateMatchNotPlayed(match);

        Assert.Null(error);
    }

    [Fact]
    public void ValidateMatchNotPlayed_WhenMatchNeedsReplay_ReturnsNull()
    {
        var match = new Match { Id = 1, WinnerId = 5, Status = MatchStatus.NeedsReplay };

        IError? error = MatchValidations.ValidateMatchNotPlayed(match);

        Assert.Null(error);
    }

    [Fact]
    public void ValidateMatchNotScheduled_WhenMatchIsScheduled_ReturnsError()
    {
        var match = new Match { Id = 1, Status = MatchStatus.Scheduled };

        IError? error = MatchValidations.ValidateMatchNotScheduled(match);

        Assert.NotNull(error);
        Assert.Equal(MatchErrorCodes.MatchNotYetPlayed, error.Code);
    }

    [Fact]
    public void ValidateMatchNotScheduled_WhenMatchIsPlayed_ReturnsNull()
    {
        var match = new Match { Id = 1, Status = MatchStatus.Played };

        IError? error = MatchValidations.ValidateMatchNotScheduled(match);

        Assert.Null(error);
    }

    [Fact]
    public void ValidateMatchNotScheduled_WhenMatchNeedsReplay_ReturnsNull()
    {
        var match = new Match { Id = 1, Status = MatchStatus.NeedsReplay };

        IError? error = MatchValidations.ValidateMatchNotScheduled(match);

        Assert.Null(error);
    }

    [Fact]
    public void ValidateMatchNotNeedsReplay_WhenMatchNeedsReplay_ReturnsError()
    {
        var match = new Match { Id = 1, Status = MatchStatus.NeedsReplay };

        IError? error = MatchValidations.ValidateMatchNotNeedsReplay(match);

        Assert.NotNull(error);
        Assert.Equal(MatchErrorCodes.MatchNeedsReplay, error.Code);
    }

    [Fact]
    public void ValidateMatchNotNeedsReplay_WhenMatchIsScheduled_ReturnsNull()
    {
        var match = new Match { Id = 1, Status = MatchStatus.Scheduled };

        IError? error = MatchValidations.ValidateMatchNotNeedsReplay(match);

        Assert.Null(error);
    }

    [Fact]
    public void ValidateMatchNotNeedsReplay_WhenMatchIsPlayed_ReturnsNull()
    {
        var match = new Match { Id = 1, Status = MatchStatus.Played };

        IError? error = MatchValidations.ValidateMatchNotNeedsReplay(match);

        Assert.Null(error);
    }

    [Fact]
    public void ValidateMatchNotPlayed_WhenMatchIsDrawn_ReturnsError()
    {
        var match = new Match { Id = 1, WinnerId = null, Status = MatchStatus.Drawn };

        IError? error = MatchValidations.ValidateMatchNotPlayed(match);

        Assert.NotNull(error);
        Assert.Equal(MatchErrorCodes.MatchAlreadyPlayed, error.Code);
    }

    [Fact]
    public void ValidateMatchNotScheduled_WhenMatchIsDrawn_ReturnsNull()
    {
        var match = new Match { Id = 1, Status = MatchStatus.Drawn };

        IError? error = MatchValidations.ValidateMatchNotScheduled(match);

        Assert.Null(error);
    }

    [Fact]
    public void ValidateDrawAllowedForFormat_WhenRoundRobinAndWinnerIsNull_ReturnsNull()
    {
        var tournament = new Tournament { Id = 1, Format = TournamentFormat.RoundRobin };

        IError? error = MatchValidations.ValidateDrawAllowedForFormat(tournament, matchId: 1, winnerId: null);

        Assert.Null(error);
    }

    [Fact]
    public void ValidateDrawAllowedForFormat_WhenSingleEliminationAndWinnerIsNull_ReturnsError()
    {
        var tournament = new Tournament { Id = 1, Format = TournamentFormat.SingleElimination };

        IError? error = MatchValidations.ValidateDrawAllowedForFormat(tournament, matchId: 1, winnerId: null);

        Assert.NotNull(error);
        Assert.Equal(MatchErrorCodes.DrawNotAllowedForFormat, error.Code);
    }

    [Fact]
    public void ValidateDrawAllowedForFormat_WhenWinnerIsSet_ReturnsNull()
    {
        var tournament = new Tournament { Id = 1, Format = TournamentFormat.SingleElimination };

        IError? error = MatchValidations.ValidateDrawAllowedForFormat(tournament, matchId: 1, winnerId: 5);

        Assert.Null(error);
    }
}
