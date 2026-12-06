using TournamentAPI.Common;
using TournamentAPI.Data.Models;
using TournamentAPI.Matches;

namespace TournamentAPI.UnitTests.Data;

public class MatchTests
{
    private static Match NewMatch(MatchStatus status = MatchStatus.Scheduled) => new()
    {
        Id = 7,
        Player1Id = 2,
        Player2Id = 3,
        Status = status
    };

    [Fact]
    public void RecordResult_WhenWinnerIsPlayer1WithHigherScore_AppliesResultAndReturnsPreviousState()
    {
        var match = NewMatch();

        var result = match.RecordResult(2, 3, 1);

        Assert.True(result.IsSuccess);
        Assert.Equal(MatchStatus.Played, match.Status);
        Assert.Equal(2, match.WinnerId);
        Assert.Equal(3, match.Player1Score);
        Assert.Equal(1, match.Player2Score);
        Assert.Equal(new MatchSnapshot(MatchStatus.Scheduled, null, 2, 3, 0, 0), result.Value);
    }

    [Fact]
    public void RecordResult_WhenWinnerIsPlayer2WithHigherScore_Succeeds()
    {
        var match = NewMatch();

        var result = match.RecordResult(3, 1, 2);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, match.WinnerId);
    }

    [Fact]
    public void RecordResult_WhenCorrectingAPlayedMatch_ReturnsTheOldResultAsSnapshot()
    {
        var match = NewMatch(MatchStatus.Played);
        match.WinnerId = 2;
        match.Player1Score = 3;
        match.Player2Score = 1;

        var result = match.RecordResult(3, 0, 5);

        Assert.Equal(new MatchSnapshot(MatchStatus.Played, 2, 2, 3, 3, 1), result.Value);
        Assert.Equal(3, match.WinnerId);
    }

    [Fact]
    public void RecordResult_WhenWinnerIsNullAndScoresAreEqual_RecordsADraw()
    {
        var match = NewMatch();

        var result = match.RecordResult(null, 2, 2);

        Assert.True(result.IsSuccess);
        Assert.Equal(MatchStatus.Drawn, match.Status);
        Assert.Null(match.WinnerId);
    }

    [Fact]
    public void RecordResult_WhenWinnerIsNullAndScoresAreUnequal_ReturnsDrawRequiresEqualScores()
    {
        var match = NewMatch();

        var result = match.RecordResult(null, 2, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(MatchErrorCodes.DrawRequiresEqualScores, result.Error.Code);
        Assert.Equal(7, result.Error.Extensions["MatchId"]);
        Assert.Equal(2, result.Error.Extensions["Player1Score"]);
        Assert.Equal(1, result.Error.Extensions["Player2Score"]);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public void RecordResult_WhenAScoreIsNegative_ReturnsNegativeScore(int player1Score, int player2Score)
    {
        var match = NewMatch();

        var result = match.RecordResult(2, player1Score, player2Score);

        Assert.True(result.IsFailure);
        Assert.Equal(MatchErrorCodes.NegativeScore, result.Error.Code);
        Assert.Equal(player1Score, result.Error.Extensions["Player1Score"]);
        Assert.Equal(player2Score, result.Error.Extensions["Player2Score"]);
    }

    [Fact]
    public void RecordResult_WhenWinnerIsNotAParticipant_ReturnsInvalidMatchWinner()
    {
        var match = NewMatch();

        var result = match.RecordResult(99, 3, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(MatchErrorCodes.InvalidMatchWinner, result.Error.Code);
        Assert.Equal(7, result.Error.Extensions["MatchId"]);
        Assert.Equal(99, result.Error.Extensions["WinnerId"]);
    }

    [Theory]
    [InlineData(2, 1, 1)]
    [InlineData(2, 1, 2)]
    [InlineData(3, 2, 2)]
    [InlineData(3, 3, 2)]
    public void RecordResult_WhenWinnerDoesNotHaveTheHigherScore_ReturnsWinnerScoreMismatch(int winnerId, int player1Score, int player2Score)
    {
        var match = NewMatch();

        var result = match.RecordResult(winnerId, player1Score, player2Score);

        Assert.True(result.IsFailure);
        Assert.Equal(MatchErrorCodes.WinnerScoreMismatch, result.Error.Code);
        Assert.Equal(winnerId, result.Error.Extensions["WinnerId"]);
    }

    [Fact]
    public void RecordResult_WhenItFails_LeavesTheMatchUnchanged()
    {
        var match = NewMatch();

        match.RecordResult(99, 3, 1);

        Assert.Equal(MatchStatus.Scheduled, match.Status);
        Assert.Null(match.WinnerId);
        Assert.Equal(0, match.Player1Score);
        Assert.Equal(0, match.Player2Score);
    }

    [Fact]
    public void RecordResult_WhenSeveralRulesAreBroken_ReportsNegativeScoreFirst()
    {
        var match = NewMatch();

        var result = match.RecordResult(99, -1, -2);

        Assert.Equal(MatchErrorCodes.NegativeScore, result.Error.Code);
    }

    [Fact]
    public void Forfeit_WhenPlayer1Forfeits_MakesPlayer2TheWinnerWithScoresAtZero()
    {
        var match = NewMatch();

        match.Forfeit(2);

        Assert.Equal(3, match.WinnerId);
        Assert.Equal(MatchStatus.Played, match.Status);
        Assert.Equal(0, match.Player1Score);
        Assert.Equal(0, match.Player2Score);
    }

    [Fact]
    public void Forfeit_WhenPlayer2Forfeits_MakesPlayer1TheWinner()
    {
        var match = NewMatch();

        match.Forfeit(3);

        Assert.Equal(2, match.WinnerId);
        Assert.Equal(MatchStatus.Played, match.Status);
    }

    [Fact]
    public void Forfeit_WhenParticipantIsNotInTheMatch_ThrowsDomainExceptionAndLeavesMatchUnchanged()
    {
        var match = NewMatch();

        Assert.Throws<DomainException>(() => match.Forfeit(99));

        Assert.Equal(MatchStatus.Scheduled, match.Status);
        Assert.Null(match.WinnerId);
    }

    [Fact]
    public void Forfeit_WhenThereIsNoOpponent_ThrowsDomainExceptionAndLeavesMatchUnchanged()
    {
        var match = NewMatch();
        match.Player2Id = null;

        Assert.Throws<DomainException>(() => match.Forfeit(2));

        Assert.Equal(MatchStatus.Scheduled, match.Status);
        Assert.Null(match.WinnerId);
    }

    [Fact]
    public void ReplaceParticipant_WhenPreviousIsPlayer1_ReplacesPlayer1()
    {
        var match = NewMatch();

        match.ReplaceParticipant(9, 2);

        Assert.Equal(9, match.Player1Id);
        Assert.Equal(3, match.Player2Id);
    }

    [Fact]
    public void ReplaceParticipant_WhenPreviousIsPlayer2_ReplacesPlayer2()
    {
        var match = NewMatch();

        match.ReplaceParticipant(9, 3);

        Assert.Equal(2, match.Player1Id);
        Assert.Equal(9, match.Player2Id);
    }

    [Fact]
    public void ReplaceParticipant_WhenPreviousIsNotInTheMatch_ThrowsDomainExceptionAndLeavesMatchUnchanged()
    {
        var match = NewMatch();

        Assert.Throws<DomainException>(() => match.ReplaceParticipant(9, 99));

        Assert.Equal(2, match.Player1Id);
        Assert.Equal(3, match.Player2Id);
    }

    [Theory]
    [InlineData(null, 2)]
    [InlineData(9, null)]
    public void ReplaceParticipant_WhenNewOrPreviousParticipantIsMissing_ThrowsDomainExceptionAndLeavesMatchUnchanged(int? newId, int? previousId)
    {
        var match = NewMatch();

        Assert.Throws<DomainException>(() => match.ReplaceParticipant(newId, previousId));

        Assert.Equal(2, match.Player1Id);
        Assert.Equal(3, match.Player2Id);
    }

    [Theory]
    [InlineData(MatchStatus.Played)]
    [InlineData(MatchStatus.Drawn)]
    [InlineData(MatchStatus.NeedsReplay)]
    public void MarkNeedsReplay_WhenMatchHasAResult_SetsNeedsReplay(MatchStatus status)
    {
        var match = NewMatch(status);

        match.MarkNeedsReplay();

        Assert.Equal(MatchStatus.NeedsReplay, match.Status);
    }

    [Fact]
    public void MarkNeedsReplay_WhenMatchIsScheduled_ThrowsDomainExceptionAndLeavesMatchUnchanged()
    {
        var match = NewMatch();

        Assert.Throws<DomainException>(() => match.MarkNeedsReplay());

        Assert.Equal(MatchStatus.Scheduled, match.Status);
    }

    [Fact]
    public void AdvanceBye_WhenThereIsNoSecondParticipant_MakesPlayer1TheWinner()
    {
        var match = NewMatch();
        match.Player2Id = null;

        match.AdvanceBye();

        Assert.Equal(MatchStatus.Played, match.Status);
        Assert.Equal(2, match.WinnerId);
        Assert.Equal(0, match.Player1Score);
        Assert.Equal(0, match.Player2Score);
    }

    [Fact]
    public void AdvanceBye_WhenMatchHasTwoParticipants_ThrowsDomainExceptionAndLeavesMatchUnchanged()
    {
        var match = NewMatch();

        Assert.Throws<DomainException>(() => match.AdvanceBye());

        Assert.Equal(MatchStatus.Scheduled, match.Status);
        Assert.Null(match.WinnerId);
    }
}
