using TournamentAPI.Common;
using Error = TournamentAPI.Common.Error;

namespace TournamentAPI.Brackets;

public static class BracketErrors
{
    public static Error BracketAlreadyExistsForTournament(int tournamentId) =>
        new(
            BracketErrorCodes.BracketAlreadyExists,
            "Bracket already exists for this tournament.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error NotEnoughParticipants(int participantCount) =>
        new(
            BracketErrorCodes.NotEnoughParticipants,
            "Not enough participants to create a bracket.",
            new Dictionary<string, object?> { ["ParticipantCount"] = participantCount });

    public static Error BracketNotFound(int bracketId) =>
        new(
            BracketErrorCodes.BracketNotFound,
            "Bracket doesn't exist.",
            new Dictionary<string, object?> { ["BracketId"] = bracketId });

    public static Error NoMatchesInRound(int roundNumber) =>
        new(
            BracketErrorCodes.NoMatchesInRound,
            "No matches found in the specified round.",
            new Dictionary<string, object?> { ["RoundNumber"] = roundNumber });

    public static Error NotAllMatchesPlayed(int roundNumber) =>
        new(
            BracketErrorCodes.NotAllMatchesPlayed,
            "Not all matches in the current round have been played.",
            new Dictionary<string, object?> { ["RoundNumber"] = roundNumber });

    public static Error BracketGenerationNotAllowed(int tournamentId) =>
        new(
            BracketErrorCodes.BracketGenerationNotAllowed,
            "Bracket can only be generated when the tournament is closed.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error BracketAlreadyHasWinner(int bracketId) =>
        new(
            BracketErrorCodes.BracketAlreadyHasWinner,
            "Bracket already has a winner.",
            new Dictionary<string, object?> { ["BracketId"] = bracketId });

    public static Error NextRoundAlreadyGenerated(int bracketId) =>
        new(
            BracketErrorCodes.NextRoundAlreadyGenerated,
            "Next round has already been generated.",
            new Dictionary<string, object?> { ["BracketId"] = bracketId });

    public static Error RoundUpdateNotAllowed(int tournamentId) =>
        new(
            BracketErrorCodes.RoundUpdateNotAllowed,
            "Round can only be updated when the tournament is closed.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error RoundDataChangedConcurrently(int bracketId) =>
        new(
            BracketErrorCodes.RoundDataChanged,
            "Round data changed since it was read. Please retry.",
            new Dictionary<string, object?> { ["BracketId"] = bracketId });

    public static Error RoundAdvancementNotSupportedForFormat(int tournamentId) =>
        new(
            BracketErrorCodes.RoundAdvancementNotSupportedForFormat,
            "Round advancement is not supported for this tournament's format.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });
}
