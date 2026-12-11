using TournamentAPI.Brackets;
using TournamentAPI.Data.Models;

namespace TournamentAPI.UnitTests.Validations;

public class BracketMutationValidationsTests
{
    [Fact]
    public void ValidateBracketExists_WhenBracketIsNull_Fails()
    {
        var result = BracketMutationValidations.ValidateBracketExists(null, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(BracketErrorCodes.BracketNotFound, result.Error.Code);
    }

    [Fact]
    public void ValidateBracketExists_WhenBracketExists_Succeeds()
    {
        var bracket = new Bracket { Id = 1 };

        var result = BracketMutationValidations.ValidateBracketExists(bracket, 1);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateTournamentIsClosed_WhenTournamentIsOpen_Fails()
    {
        var tournament = new Tournament { Id = 1, Status = TournamentStatus.Open };

        var result = BracketMutationValidations.ValidateTournamentIsClosed(tournament);

        Assert.True(result.IsFailure);
        Assert.Equal(BracketErrorCodes.BracketGenerationNotAllowed, result.Error.Code);
    }

    [Fact]
    public void ValidateTournamentIsClosed_WhenTournamentIsClosed_Succeeds()
    {
        var tournament = new Tournament { Id = 1, Status = TournamentStatus.Closed };

        var result = BracketMutationValidations.ValidateTournamentIsClosed(tournament);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateTournamentIsClosedForRoundUpdate_WhenTournamentIsOpen_Fails()
    {
        var tournament = new Tournament { Id = 1, Status = TournamentStatus.Open };

        var result = BracketMutationValidations.ValidateTournamentIsClosedForRoundUpdate(tournament);

        Assert.True(result.IsFailure);
        Assert.Equal(BracketErrorCodes.RoundUpdateNotAllowed, result.Error.Code);
    }

    [Fact]
    public void ValidateTournamentIsClosedForRoundUpdate_WhenTournamentIsClosed_Succeeds()
    {
        var tournament = new Tournament { Id = 1, Status = TournamentStatus.Closed };

        var result = BracketMutationValidations.ValidateTournamentIsClosedForRoundUpdate(tournament);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateBracketDoesNotExist_WhenBracketExists_Fails()
    {
        var tournament = new Tournament { Id = 1, Bracket = new Bracket() };

        var result = BracketMutationValidations.ValidateBracketDoesNotExist(tournament);

        Assert.True(result.IsFailure);
        Assert.Equal(BracketErrorCodes.BracketAlreadyExists, result.Error.Code);
    }

    [Fact]
    public void ValidateBracketDoesNotExist_WhenBracketDoesNotExist_Succeeds()
    {
        var tournament = new Tournament { Id = 1, Bracket = null };

        var result = BracketMutationValidations.ValidateBracketDoesNotExist(tournament);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ValidateEnoughParticipants_WhenCountIsLessThanTwo_Fails(int count)
    {
        var result = BracketMutationValidations.ValidateEnoughParticipants(count, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(BracketErrorCodes.NotEnoughParticipants, result.Error.Code);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(8)]
    public void ValidateEnoughParticipants_WhenCountIsAtLeastTwo_Succeeds(int count)
    {
        var result = BracketMutationValidations.ValidateEnoughParticipants(count, 1);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateNextRoundNotGenerated_WhenNextRoundExists_Fails()
    {
        var matches = new List<Match>
        {
            new() { Round = 1 },
            new() { Round = 2 }
        };

        var result = BracketMutationValidations.ValidateNextRoundNotGenerated(matches, 1, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(BracketErrorCodes.NextRoundAlreadyGenerated, result.Error.Code);
    }

    [Fact]
    public void ValidateNextRoundNotGenerated_WhenNextRoundDoesNotExist_Succeeds()
    {
        var matches = new List<Match>
        {
            new() { Round = 1 }
        };

        var result = BracketMutationValidations.ValidateNextRoundNotGenerated(matches, 1, 1);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateMatchesExistInRound_WhenNoMatchesInRound_Fails()
    {
        var result = BracketMutationValidations.ValidateMatchesExistInRound([], 1);

        Assert.True(result.IsFailure);
        Assert.Equal(BracketErrorCodes.NoMatchesInRound, result.Error.Code);
    }

    [Fact]
    public void ValidateMatchesExistInRound_WhenMatchesExist_Succeeds()
    {
        var matches = new List<Match> { new() { Round = 1 } };

        var result = BracketMutationValidations.ValidateMatchesExistInRound(matches, 1);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateAllMatchesCompleted_WhenSomeMatchesHaveNoWinner_Fails()
    {
        var matches = new List<Match>
        {
            new() { WinnerId = 1, Status = MatchStatus.Played },
            new() { WinnerId = null, Status = MatchStatus.Scheduled }
        };

        var result = BracketMutationValidations.ValidateAllMatchesCompleted(matches, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(BracketErrorCodes.NotAllMatchesPlayed, result.Error.Code);
    }

    [Fact]
    public void ValidateAllMatchesCompleted_WhenAllMatchesHaveWinner_Succeeds()
    {
        var matches = new List<Match>
        {
            new() { WinnerId = 1, Status = MatchStatus.Played },
            new() { WinnerId = 2, Status = MatchStatus.Played }
        };

        var result = BracketMutationValidations.ValidateAllMatchesCompleted(matches, 1);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateAllMatchesCompleted_WhenAMatchNeedsReplay_Fails()
    {
        var matches = new List<Match>
        {
            new() { WinnerId = 1, Status = MatchStatus.Played },
            new() { WinnerId = 2, Status = MatchStatus.NeedsReplay }
        };

        var result = BracketMutationValidations.ValidateAllMatchesCompleted(matches, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(BracketErrorCodes.NotAllMatchesPlayed, result.Error.Code);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ValidateNotFinalRound_WhenFewerThanTwoWinners_Fails(int winnerCount)
    {
        var winners = Enumerable.Range(1, winnerCount).ToList();

        var result = BracketMutationValidations.ValidateNotFinalRound(winners, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(BracketErrorCodes.BracketAlreadyHasWinner, result.Error.Code);
    }

    [Fact]
    public void ValidateNotFinalRound_WhenMultipleWinners_Succeeds()
    {
        var winners = new List<int> { 1, 2 };

        var result = BracketMutationValidations.ValidateNotFinalRound(winners, 1);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(TournamentFormat.SingleElimination)]
    [InlineData(TournamentFormat.RoundRobin)]
    public void ValidateEnoughParticipants_WhenFewerThanTwo_Fails_RegardlessOfFormat(TournamentFormat format)
    {
        var tournament = new Tournament { Id = 1, Format = format };

        var result = BracketMutationValidations.ValidateEnoughParticipants(1, tournament.Id);

        Assert.True(result.IsFailure);
        Assert.Equal(BracketErrorCodes.NotEnoughParticipants, result.Error.Code);
    }

    [Fact]
    public void ValidateFormatSupportsRoundAdvancement_WhenSingleElimination_Succeeds()
    {
        var tournament = new Tournament { Id = 1, Format = TournamentFormat.SingleElimination };

        var result = BracketMutationValidations.ValidateFormatSupportsRoundAdvancement(tournament);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateFormatSupportsRoundAdvancement_WhenRoundRobin_Fails()
    {
        var tournament = new Tournament { Id = 1, Format = TournamentFormat.RoundRobin };

        var result = BracketMutationValidations.ValidateFormatSupportsRoundAdvancement(tournament);

        Assert.True(result.IsFailure);
        Assert.Equal(BracketErrorCodes.RoundAdvancementNotSupportedForFormat, result.Error.Code);
    }
}
