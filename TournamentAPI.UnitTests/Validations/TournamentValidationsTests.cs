using TournamentAPI.Data.Models;
using TournamentAPI.Tournaments;

namespace TournamentAPI.UnitTests.Validations;

public class TournamentValidationsTests
{
    [Fact]
    public void ValidateTournamentExists_WhenTournamentIsNull_Fails()
    {
        var result = TournamentValidations.ValidateTournamentExists(null, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.TournamentNotFound, result.Error.Code);
    }

    [Fact]
    public void ValidateTournamentExists_WhenTournamentExists_Succeeds()
    {
        var tournament = new Tournament { Id = 1 };

        var result = TournamentValidations.ValidateTournamentExists(tournament, 1);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateParticipantExists_WhenParticipantIsNull_FailsWithRequestedIds()
    {
        var result = TournamentValidations.ValidateParticipantExists(null, tournamentId: 3, participantId: 9);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.ParticipantNotFound, result.Error.Code);
        Assert.Equal(3, result.Error.Extensions["TournamentId"]);
        Assert.Equal(9, result.Error.Extensions["ParticipantId"]);
    }

    [Fact]
    public void ValidateParticipantExists_WhenParticipantExists_Succeeds()
    {
        var result = TournamentValidations.ValidateParticipantExists(new TournamentParticipant { ParticipantId = 9 }, tournamentId: 3, participantId: 9);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateIsOwner_WhenUserIsNotOwner_Fails()
    {
        var result = TournamentValidations.ValidateIsOwner(ownerId: 1, userId: 2, tournamentId: 10);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.TournamentNotOwner, result.Error.Code);
    }

    [Fact]
    public void ValidateIsOwner_WhenUserIsOwner_Succeeds()
    {
        var result = TournamentValidations.ValidateIsOwner(ownerId: 1, userId: 1, tournamentId: 10);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateTournamentNameNotEmpty_WhenNameIsNullOrWhitespace_Fails(string? name)
    {
        var result = TournamentValidations.ValidateTournamentNameNotEmpty(name);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.TournamentNameEmpty, result.Error.Code);
    }

    [Fact]
    public void ValidateTournamentNameNotEmpty_WhenNameIsValid_Succeeds()
    {
        var result = TournamentValidations.ValidateTournamentNameNotEmpty("Spring Open");

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ValidateMaxParticipantsAtLeastTwo_WhenLessThanTwo_Fails(int maxParticipants)
    {
        var result = TournamentValidations.ValidateMaxParticipantsAtLeastTwo(maxParticipants);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.InvalidMaxParticipants, result.Error.Code);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(8)]
    public void ValidateMaxParticipantsAtLeastTwo_WhenAtLeastTwo_Succeeds(int maxParticipants)
    {
        var result = TournamentValidations.ValidateMaxParticipantsAtLeastTwo(maxParticipants);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateMaxParticipantsNotBelowParticipantCount_WhenBelowCurrentCount_Fails()
    {
        var result = TournamentValidations.ValidateMaxParticipantsNotBelowParticipantCount(tournamentId: 1, currentParticipantCount: 3, maxParticipants: 2);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.MaxParticipantsBelowParticipantCount, result.Error.Code);
    }

    [Fact]
    public void ValidateMaxParticipantsNotBelowParticipantCount_WhenEqualToCurrentCount_Succeeds()
    {
        var result = TournamentValidations.ValidateMaxParticipantsNotBelowParticipantCount(tournamentId: 1, currentParticipantCount: 3, maxParticipants: 3);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateMaxParticipantsNotBelowParticipantCount_WhenAboveCurrentCount_Succeeds()
    {
        var result = TournamentValidations.ValidateMaxParticipantsNotBelowParticipantCount(tournamentId: 1, currentParticipantCount: 3, maxParticipants: 5);

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData(-1440)] // a day in the past
    [InlineData(0)]     // exactly now
    [InlineData(29)]    // one minute short of the minimum lead time
    public void ValidateStartDateHasMinimumLeadTime_WhenLeadTimeIsInsufficient_Fails(double minutesFromNow)
    {
        var now = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);
        var startDate = now.AddMinutes(minutesFromNow);

        var result = TournamentValidations.ValidateStartDateHasMinimumLeadTime(startDate, now);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.StartDateTooSoon, result.Error.Code);
    }

    [Theory]
    [InlineData(30)]    // exactly at the minimum lead time boundary
    [InlineData(10080)] // a week in the future
    public void ValidateStartDateHasMinimumLeadTime_WhenLeadTimeIsSufficient_Succeeds(double minutesFromNow)
    {
        var now = new DateTime(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);
        var startDate = now.AddMinutes(minutesFromNow);

        var result = TournamentValidations.ValidateStartDateHasMinimumLeadTime(startDate, now);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateCanWithdrawParticipant_WhenCallerIsOwner_Succeeds()
    {
        var result = TournamentValidations.ValidateCanWithdrawParticipant(ownerId: 1, callerId: 1, participantId: 2, tournamentId: 10);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateCanWithdrawParticipant_WhenCallerIsTheParticipantBeingWithdrawn_Succeeds()
    {
        var result = TournamentValidations.ValidateCanWithdrawParticipant(ownerId: 1, callerId: 2, participantId: 2, tournamentId: 10);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateCanWithdrawParticipant_WhenCallerIsUnrelatedThirdUser_Fails()
    {
        var result = TournamentValidations.ValidateCanWithdrawParticipant(ownerId: 1, callerId: 3, participantId: 2, tournamentId: 10);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.NotAuthorizedForWithdrawal, result.Error.Code);
    }

    [Fact]
    public void ValidateFormatSupportsWithdrawal_WhenRoundRobin_Succeeds()
    {
        var tournament = new Tournament { Id = 1, Format = TournamentFormat.RoundRobin };

        var result = TournamentValidations.ValidateFormatSupportsWithdrawal(tournament);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateFormatSupportsWithdrawal_WhenSingleElimination_Fails()
    {
        var tournament = new Tournament { Id = 1, Format = TournamentFormat.SingleElimination };

        var result = TournamentValidations.ValidateFormatSupportsWithdrawal(tournament);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.WithdrawalNotSupportedForFormat, result.Error.Code);
    }

    [Fact]
    public void ValidateBracketGeneratedForWithdrawal_WhenBracketExists_Succeeds()
    {
        var result = TournamentValidations.ValidateBracketGeneratedForWithdrawal(bracketExists: true, tournamentId: 1);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateBracketGeneratedForWithdrawal_WhenBracketDoesNotExist_Fails()
    {
        var result = TournamentValidations.ValidateBracketGeneratedForWithdrawal(bracketExists: false, tournamentId: 1);

        Assert.True(result.IsFailure);
        Assert.Equal(TournamentErrorCodes.WithdrawalRequiresBracket, result.Error.Code);
    }
}
