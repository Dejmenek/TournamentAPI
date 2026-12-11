using TournamentAPI.Data.Models;
using TournamentAPI.Matches;

namespace TournamentAPI.UnitTests.Validations;

public class MatchValidationsTests
{
    [Fact]
    public void ValidateMatchExists_WhenMatchIsNull_Fails()
    {
        var result = MatchValidations.ValidateMatchExists(null, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(MatchErrorCodes.MatchNotFound, result.Error.Code);
    }

    [Fact]
    public void ValidateMatchExists_WhenMatchExists_Succeeds()
    {
        var match = new Match { Id = 1 };

        var result = MatchValidations.ValidateMatchExists(match, 1);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateTournamentIsClosed_WhenTournamentIsOpen_Fails()
    {
        var tournament = new Tournament { Id = 1, Status = TournamentStatus.Open };

        var result = MatchValidations.ValidateTournamentIsClosed(tournament);

        Assert.True(result.IsFailure);
        Assert.Equal(MatchErrorCodes.TournamentNotClosed, result.Error.Code);
    }

    [Fact]
    public void ValidateTournamentIsClosed_WhenTournamentIsClosed_Succeeds()
    {
        var tournament = new Tournament { Id = 1, Status = TournamentStatus.Closed };

        var result = MatchValidations.ValidateTournamentIsClosed(tournament);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateTournamentIsClosed_WhenTournamentIsCompleted_Succeeds()
    {
        var tournament = new Tournament { Id = 1, Status = TournamentStatus.Completed };

        var result = MatchValidations.ValidateTournamentIsClosed(tournament);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateMatchNotPlayed_WhenMatchIsPlayed_Fails()
    {
        var match = new Match { Id = 1, WinnerId = 5, Status = MatchStatus.Played };

        var result = MatchValidations.ValidateMatchNotPlayed(match);

        Assert.True(result.IsFailure);
        Assert.Equal(MatchErrorCodes.MatchAlreadyPlayed, result.Error.Code);
    }

    [Fact]
    public void ValidateMatchNotPlayed_WhenMatchIsScheduled_Succeeds()
    {
        var match = new Match { Id = 1, WinnerId = null, Status = MatchStatus.Scheduled };

        var result = MatchValidations.ValidateMatchNotPlayed(match);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateMatchNotPlayed_WhenMatchNeedsReplay_Succeeds()
    {
        var match = new Match { Id = 1, WinnerId = 5, Status = MatchStatus.NeedsReplay };

        var result = MatchValidations.ValidateMatchNotPlayed(match);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateMatchNotScheduled_WhenMatchIsScheduled_Fails()
    {
        var match = new Match { Id = 1, Status = MatchStatus.Scheduled };

        var result = MatchValidations.ValidateMatchNotScheduled(match);

        Assert.True(result.IsFailure);
        Assert.Equal(MatchErrorCodes.MatchNotYetPlayed, result.Error.Code);
    }

    [Fact]
    public void ValidateMatchNotScheduled_WhenMatchIsPlayed_Succeeds()
    {
        var match = new Match { Id = 1, Status = MatchStatus.Played };

        var result = MatchValidations.ValidateMatchNotScheduled(match);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateMatchNotScheduled_WhenMatchNeedsReplay_Succeeds()
    {
        var match = new Match { Id = 1, Status = MatchStatus.NeedsReplay };

        var result = MatchValidations.ValidateMatchNotScheduled(match);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateMatchNotNeedsReplay_WhenMatchNeedsReplay_Fails()
    {
        var match = new Match { Id = 1, Status = MatchStatus.NeedsReplay };

        var result = MatchValidations.ValidateMatchNotNeedsReplay(match);

        Assert.True(result.IsFailure);
        Assert.Equal(MatchErrorCodes.MatchNeedsReplay, result.Error.Code);
    }

    [Fact]
    public void ValidateMatchNotNeedsReplay_WhenMatchIsScheduled_Succeeds()
    {
        var match = new Match { Id = 1, Status = MatchStatus.Scheduled };

        var result = MatchValidations.ValidateMatchNotNeedsReplay(match);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateMatchNotNeedsReplay_WhenMatchIsPlayed_Succeeds()
    {
        var match = new Match { Id = 1, Status = MatchStatus.Played };

        var result = MatchValidations.ValidateMatchNotNeedsReplay(match);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateMatchNotPlayed_WhenMatchIsDrawn_Fails()
    {
        var match = new Match { Id = 1, WinnerId = null, Status = MatchStatus.Drawn };

        var result = MatchValidations.ValidateMatchNotPlayed(match);

        Assert.True(result.IsFailure);
        Assert.Equal(MatchErrorCodes.MatchAlreadyPlayed, result.Error.Code);
    }

    [Fact]
    public void ValidateMatchNotScheduled_WhenMatchIsDrawn_Succeeds()
    {
        var match = new Match { Id = 1, Status = MatchStatus.Drawn };

        var result = MatchValidations.ValidateMatchNotScheduled(match);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateDrawAllowedForFormat_WhenRoundRobinAndWinnerIsNull_Succeeds()
    {
        var tournament = new Tournament { Id = 1, Format = TournamentFormat.RoundRobin };

        var result = MatchValidations.ValidateDrawAllowedForFormat(tournament, matchId: 1, winnerId: null);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateDrawAllowedForFormat_WhenSingleEliminationAndWinnerIsNull_Fails()
    {
        var tournament = new Tournament { Id = 1, Format = TournamentFormat.SingleElimination };

        var result = MatchValidations.ValidateDrawAllowedForFormat(tournament, matchId: 1, winnerId: null);

        Assert.True(result.IsFailure);
        Assert.Equal(MatchErrorCodes.DrawNotAllowedForFormat, result.Error.Code);
    }

    [Fact]
    public void ValidateDrawAllowedForFormat_WhenWinnerIsSet_Succeeds()
    {
        var tournament = new Tournament { Id = 1, Format = TournamentFormat.SingleElimination };

        var result = MatchValidations.ValidateDrawAllowedForFormat(tournament, matchId: 1, winnerId: 5);

        Assert.True(result.IsSuccess);
    }
}
