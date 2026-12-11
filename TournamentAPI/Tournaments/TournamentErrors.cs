using TournamentAPI.Common;
using TournamentAPI.Data.Models;
using Error = TournamentAPI.Common.Error;

namespace TournamentAPI.Tournaments;

public static class TournamentErrors
{
    public static Error TournamentNotFound(int tournamentId) =>
        new(
            TournamentErrorCodes.TournamentNotFound,
            "Tournament doesn't exist.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error TournamentClosed(int tournamentId) =>
        new(
            TournamentErrorCodes.TournamentClosed,
            "Tournament is closed.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error UserAlreadyParticipant(int userId, int tournamentId) =>
        new(
            TournamentErrorCodes.UserAlreadyParticipant,
            "User already participates in the tournament.",
            new Dictionary<string, object?> { ["UserId"] = userId, ["TournamentId"] = tournamentId });

    public static Error TournamentNameEmpty() =>
        new(
            TournamentErrorCodes.TournamentNameEmpty,
            "Tournament name cannot be empty.");

    public static Error TournamentNotOwner(int userId, int tournamentId) =>
        new(
            TournamentErrorCodes.TournamentNotOwner,
            "User is not the owner of the tournament.",
            new Dictionary<string, object?> { ["UserId"] = userId, ["TournamentId"] = tournamentId });

    public static Error TournamentFull(int tournamentId, int maxParticipants) =>
        new(
            TournamentErrorCodes.TournamentFull,
            "Tournament has reached its maximum number of participants.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId, ["MaxParticipants"] = maxParticipants });

    public static Error InvalidMaxParticipants(int maxParticipants) =>
        new(
            TournamentErrorCodes.InvalidMaxParticipants,
            "MaxParticipants must be at least 2.",
            new Dictionary<string, object?> { ["MaxParticipants"] = maxParticipants });

    public static Error MaxParticipantsBelowParticipantCount(int tournamentId, int maxParticipants, int currentParticipantCount) =>
        new(
            TournamentErrorCodes.MaxParticipantsBelowParticipantCount,
            "MaxParticipants cannot be lower than the current number of participants.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId, ["MaxParticipants"] = maxParticipants, ["CurrentParticipantCount"] = currentParticipantCount });

    public static Error StartDateTooSoon(DateTime startDate) =>
        new(
            TournamentErrorCodes.StartDateTooSoon,
            $"StartDate must be at least {TournamentValidations.MinimumStartDateLeadTime.TotalMinutes} minutes from now.",
            new Dictionary<string, object?> { ["StartDate"] = startDate });

    public static Error CannotReopenTournamentWithBracket(int tournamentId) =>
        new(
            TournamentErrorCodes.CannotReopenTournamentWithBracket,
            "Tournament cannot be reopened because a bracket already exists.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error CannotReopenTournamentAfterStartDate(int tournamentId) =>
        new(
            TournamentErrorCodes.CannotReopenTournamentAfterStartDate,
            "Tournament cannot be reopened because its StartDate has already passed.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error CannotDeleteTournamentWithBracket(int tournamentId) =>
        new(
            TournamentErrorCodes.CannotDeleteTournamentWithBracket,
            "Tournament cannot be deleted because it is closed and already has a bracket in play.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error StatusCannotBeSetManually() =>
        new(
            TournamentErrorCodes.StatusCannotBeSetManually,
            "Tournament status cannot be manually set to Completed; it is set automatically once the final match is decided.");

    public static Error CannotChangeCompletedTournamentStatus(int tournamentId) =>
        new(
            TournamentErrorCodes.CannotChangeCompletedStatus,
            "Tournament status cannot be changed once the tournament is Completed.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error NotAuthorizedForWithdrawal(int userId, int tournamentId, int participantId) =>
        new(
            TournamentErrorCodes.NotAuthorizedForWithdrawal,
            "Only the tournament owner or the participant being withdrawn may perform this action.",
            new Dictionary<string, object?> { ["UserId"] = userId, ["TournamentId"] = tournamentId, ["ParticipantId"] = participantId });

    public static Error WithdrawalNotSupportedForFormat(int tournamentId) =>
        new(
            TournamentErrorCodes.WithdrawalNotSupportedForFormat,
            "Participant withdrawal is only supported for Round Robin tournaments.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error WithdrawalRequiresBracket(int tournamentId) =>
        new(
            TournamentErrorCodes.WithdrawalRequiresBracket,
            "Participant withdrawal requires the tournament's bracket to already be generated.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error ParticipantNotFound(int tournamentId, int participantId) =>
        new(
            TournamentErrorCodes.ParticipantNotFound,
            "Participant was not found in this tournament.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId, ["ParticipantId"] = participantId });

    public static Error InvalidEntryFee(long entryFeeAmount) =>
        new(
            TournamentErrorCodes.InvalidEntryFee,
            "Entry fee cannot be negative.",
            new Dictionary<string, object?> { ["EntryFeeAmount"] = entryFeeAmount });

    public static Error InvalidPrizeAmount(int placement, long amount) =>
        new(
            TournamentErrorCodes.InvalidPrizeAmount,
            "Prize amounts must be positive.",
            new Dictionary<string, object?> { ["Placement"] = placement, ["Amount"] = amount });

    public static Error InvalidPrizePlacements(int maxParticipants) =>
        new(
            TournamentErrorCodes.InvalidPrizePlacements,
            "Prize placements must be unique, start at 1, be contiguous, and not exceed MaxParticipants.",
            new Dictionary<string, object?> { ["MaxParticipants"] = maxParticipants });

    public static Error PrizePlacementNotSupportedForFormat(TournamentFormat format) =>
        new(
            TournamentErrorCodes.PrizePlacementNotSupportedForFormat,
            "Single elimination tournaments only support prizes for placements 1 and 2.",
            new Dictionary<string, object?> { ["Format"] = format.ToString() });

    public static Error PaidTermsLocked(int tournamentId) =>
        new(
            TournamentErrorCodes.PaidTermsLocked,
            "Entry fee and prizes can only change while the prize pool is unfunded and the tournament has no entries.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error PrizePoolFundingInProgress(int tournamentId) =>
        new(
            TournamentErrorCodes.PrizePoolFundingInProgress,
            "Entry fee and prizes cannot change while a prize pool payment session is open. Wait for it to expire.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error PrizePoolNotFunded(int? tournamentId) =>
        new(
            TournamentErrorCodes.PrizePoolNotFunded,
            "Tournament cannot be opened until its prize pool is funded.",
            tournamentId is null ? null : new Dictionary<string, object?> { ["TournamentId"] = tournamentId.Value });
}
