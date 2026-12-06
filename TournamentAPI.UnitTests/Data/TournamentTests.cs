using TournamentAPI.Common;
using TournamentAPI.Data.Models;
using TournamentAPI.Tournaments;

namespace TournamentAPI.UnitTests.Data;

public class TournamentTests
{
    private static readonly DateTime Now = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

    private static Tournament NewTournament(
        TournamentStatus status = TournamentStatus.Closed,
        PrizePoolStatus prizePoolStatus = PrizePoolStatus.NotRequired,
        DateTime? startDate = null,
        Bracket? bracket = null) => new()
    {
        Id = 1,
        Status = status,
        PrizePoolStatus = prizePoolStatus,
        StartDate = startDate ?? Now.AddDays(1),
        Bracket = bracket
    };

    [Fact]
    public void ChangeStatus_WhenClosingOpenTournament_SetsStatusAndSucceeds()
    {
        var tournament = NewTournament(TournamentStatus.Open);

        var result = tournament.ChangeStatus(TournamentStatus.Closed, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(TournamentStatus.Closed, tournament.Status);
    }

    [Fact]
    public void ChangeStatus_WhenReopeningClosedTournamentWithoutBracketBeforeStart_SetsStatusAndSucceeds()
    {
        var tournament = NewTournament(TournamentStatus.Closed);

        var result = tournament.ChangeStatus(TournamentStatus.Open, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(TournamentStatus.Open, tournament.Status);
    }

    [Fact]
    public void ChangeStatus_WhenTargetIsCompleted_FailsAndLeavesStatusUnchanged()
    {
        var tournament = NewTournament(TournamentStatus.Open);

        var result = tournament.ChangeStatus(TournamentStatus.Completed, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.StatusCannotBeSetManually, result.Error.Code);
        Assert.Equal(TournamentStatus.Open, tournament.Status);
    }

    [Theory]
    [InlineData(TournamentStatus.Open)]
    [InlineData(TournamentStatus.Closed)]
    [InlineData(TournamentStatus.Completed)]
    public void ChangeStatus_WhenCurrentStatusIsCompleted_FailsForAnyTarget(TournamentStatus target)
    {
        var tournament = NewTournament(TournamentStatus.Completed);

        var result = tournament.ChangeStatus(target, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.CannotChangeCompletedStatus, result.Error.Code);
        Assert.Equal(TournamentStatus.Completed, tournament.Status);
    }

    [Fact]
    public void ChangeStatus_WhenReopeningTournamentWithBracket_FailsAndLeavesStatusUnchanged()
    {
        var tournament = NewTournament(TournamentStatus.Closed, bracket: new Bracket { Id = 1 });

        var result = tournament.ChangeStatus(TournamentStatus.Open, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.CannotReopenTournamentWithBracket, result.Error.Code);
        Assert.Equal(TournamentStatus.Closed, tournament.Status);
    }

    [Fact]
    public void ChangeStatus_WhenClosingTournamentWithBracket_Succeeds()
    {
        var tournament = NewTournament(TournamentStatus.Open, bracket: new Bracket { Id = 1 });

        var result = tournament.ChangeStatus(TournamentStatus.Closed, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(TournamentStatus.Closed, tournament.Status);
    }

    [Fact]
    public void ChangeStatus_WhenReopeningAfterStartDateHasPassed_FailsAndLeavesStatusUnchanged()
    {
        var tournament = NewTournament(TournamentStatus.Closed, startDate: Now.AddMinutes(-1));

        var result = tournament.ChangeStatus(TournamentStatus.Open, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.CannotReopenTournamentAfterStartDate, result.Error.Code);
        Assert.Equal(TournamentStatus.Closed, tournament.Status);
    }

    [Fact]
    public void ChangeStatus_WhenOpeningWithUnfundedPrizePool_FailsAndLeavesStatusUnchanged()
    {
        var tournament = NewTournament(TournamentStatus.Closed, PrizePoolStatus.Unfunded);

        var result = tournament.ChangeStatus(TournamentStatus.Open, Now);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.PrizePoolNotFunded, result.Error.Code);
        Assert.Equal(TournamentStatus.Closed, tournament.Status);
    }

    [Fact]
    public void ChangeStatus_WhenOpeningWithFundedPrizePool_Succeeds()
    {
        var tournament = NewTournament(TournamentStatus.Closed, PrizePoolStatus.Funded);

        var result = tournament.ChangeStatus(TournamentStatus.Open, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(TournamentStatus.Open, tournament.Status);
    }

    [Fact]
    public void ChangeStatus_WhenClosingWithUnfundedPrizePool_Succeeds()
    {
        var tournament = NewTournament(TournamentStatus.Open, PrizePoolStatus.Unfunded);

        var result = tournament.ChangeStatus(TournamentStatus.Closed, Now);

        Assert.True(result.IsSuccess);
        Assert.Equal(TournamentStatus.Closed, tournament.Status);
    }

    [Theory]
    [InlineData(PrizePoolStatus.NotRequired)]
    [InlineData(PrizePoolStatus.Funded)]
    public void EnsureCanOpen_WhenPrizePoolAllowsOpening_Succeeds(PrizePoolStatus prizePoolStatus)
    {
        var tournament = NewTournament(prizePoolStatus: prizePoolStatus);

        var result = tournament.EnsureCanOpen();

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(PrizePoolStatus.Unfunded)]
    [InlineData(PrizePoolStatus.PaidOut)]
    [InlineData(PrizePoolStatus.Refunded)]
    public void EnsureCanOpen_WhenPrizePoolDoesNotAllowOpening_Fails(PrizePoolStatus prizePoolStatus)
    {
        var tournament = NewTournament(prizePoolStatus: prizePoolStatus);

        var result = tournament.EnsureCanOpen();

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.PrizePoolNotFunded, result.Error.Code);
    }

    [Fact]
    public void EnsureCanOpen_WhenTournamentIsNotSavedYet_ReportsNoTournamentId()
    {
        var tournament = NewTournament(prizePoolStatus: PrizePoolStatus.Unfunded);
        tournament.Id = 0;

        var result = tournament.EnsureCanOpen();

        Assert.True(result.IsFailure);
        Assert.False(result.Error.Extensions.ContainsKey("TournamentId"));
    }

    [Theory]
    [InlineData(0, PrizePoolStatus.NotRequired)]
    [InlineData(1, PrizePoolStatus.Unfunded)]
    [InlineData(3, PrizePoolStatus.Unfunded)]
    public void PrizePoolStatusFor_ReturnsStatusForPrizeCount(int prizeCount, PrizePoolStatus expected)
    {
        Assert.Equal(expected, Tournament.PrizePoolStatusFor(prizeCount));
    }

    [Fact]
    public void ReplacePrizes_UpdatesKeptAddsNewAndReturnsDropped()
    {
        var tournament = NewTournament();
        tournament.Prizes.Add(new TournamentPrize { Placement = 1, Amount = 100 });
        tournament.Prizes.Add(new TournamentPrize { Placement = 2, Amount = 50 });

        var removed = tournament.ReplacePrizes([new PrizeInput(1, 200), new PrizeInput(3, 25)]);

        Assert.Equal([2], removed.Select(p => p.Placement));
        Assert.Equal(200, tournament.Prizes.Single(p => p.Placement == 1).Amount);
        Assert.Equal(25, tournament.Prizes.Single(p => p.Placement == 3).Amount);
    }

    [Fact]
    public void ReplacePrizes_WhenGivenEmptyList_ReturnsAllExistingPrizes()
    {
        var tournament = NewTournament();
        tournament.Prizes.Add(new TournamentPrize { Placement = 1, Amount = 100 });
        tournament.Prizes.Add(new TournamentPrize { Placement = 2, Amount = 50 });

        var removed = tournament.ReplacePrizes([]);

        Assert.Equal([1, 2], removed.Select(p => p.Placement).Order());
    }
}
