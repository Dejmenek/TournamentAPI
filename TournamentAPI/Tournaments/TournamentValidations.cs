using TournamentAPI.Common;
using TournamentAPI.Data.Models;

namespace TournamentAPI.Tournaments;

public static class TournamentValidations
{
    public static readonly TimeSpan MinimumStartDateLeadTime = TimeSpan.FromMinutes(30);

    public static Result ValidateTournamentExists(Tournament? tournament, int tournamentId)
        => tournament == null
            ? Result.Failure(TournamentErrors.TournamentNotFound(tournamentId))
            : Result.Success();

    public static Result ValidateParticipantExists(TournamentParticipant? participant, int tournamentId, int participantId)
        => participant == null
            ? Result.Failure(TournamentErrors.ParticipantNotFound(tournamentId, participantId))
            : Result.Success();

    public static Result ValidateIsOwner(int ownerId, int userId, int tournamentId)
        => ownerId != userId
            ? Result.Failure(TournamentErrors.TournamentNotOwner(userId, tournamentId))
            : Result.Success();

    public static Result ValidateTournamentNameNotEmpty(string? name)
        => string.IsNullOrWhiteSpace(name)
            ? Result.Failure(TournamentErrors.TournamentNameEmpty())
            : Result.Success();

    public static Result ValidateMaxParticipantsAtLeastTwo(int maxParticipants)
        => maxParticipants < 2
            ? Result.Failure(TournamentErrors.InvalidMaxParticipants(maxParticipants))
            : Result.Success();

    public static Result ValidateMaxParticipantsNotBelowParticipantCount(int tournamentId, int currentParticipantCount, int maxParticipants)
        => maxParticipants < currentParticipantCount
            ? Result.Failure(TournamentErrors.MaxParticipantsBelowParticipantCount(tournamentId, maxParticipants, currentParticipantCount))
            : Result.Success();

    public static Result ValidateStartDateHasMinimumLeadTime(DateTime startDate, DateTime now)
        => startDate < now.Add(MinimumStartDateLeadTime)
            ? Result.Failure(TournamentErrors.StartDateTooSoon(startDate))
            : Result.Success();

    public static Result ValidateCanWithdrawParticipant(int ownerId, int callerId, int participantId, int tournamentId)
        => callerId == ownerId || callerId == participantId
            ? Result.Success()
            : Result.Failure(TournamentErrors.NotAuthorizedForWithdrawal(callerId, tournamentId, participantId));

    public static Result ValidateFormatSupportsWithdrawal(Tournament tournament)
        => tournament.Format != TournamentFormat.RoundRobin
            ? Result.Failure(TournamentErrors.WithdrawalNotSupportedForFormat(tournament.Id))
            : Result.Success();

    public static Result ValidateBracketGeneratedForWithdrawal(bool bracketExists, int tournamentId)
        => bracketExists
            ? Result.Success()
            : Result.Failure(TournamentErrors.WithdrawalRequiresBracket(tournamentId));

    public static Result ValidateEntryFeeNotNegative(long entryFeeAmount)
        => entryFeeAmount < 0
            ? Result.Failure(TournamentErrors.InvalidEntryFee(entryFeeAmount))
            : Result.Success();

    public static Result ValidatePaidTermsCanChange(int tournamentId, PrizePoolStatus prizePoolStatus, int entryCount)
        => (prizePoolStatus is PrizePoolStatus.NotRequired or PrizePoolStatus.Unfunded) && entryCount == 0
            ? Result.Success()
            : Result.Failure(TournamentErrors.PaidTermsLocked(tournamentId));
}
