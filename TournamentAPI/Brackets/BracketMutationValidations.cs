using TournamentAPI.Common;
using TournamentAPI.Data.Models;

namespace TournamentAPI.Brackets;

public static class BracketMutationValidations
{
    public static Result ValidateBracketExists(Bracket? bracket, int bracketId)
        => bracket == null
            ? Result.Failure(BracketErrors.BracketNotFound(bracketId))
            : Result.Success();

    public static Result ValidateTournamentIsClosed(Tournament tournament)
        => tournament.Status != TournamentStatus.Closed
            ? Result.Failure(BracketErrors.BracketGenerationNotAllowed(tournament.Id))
            : Result.Success();

    public static Result ValidateTournamentIsClosedForRoundUpdate(Tournament tournament)
        => tournament.Status != TournamentStatus.Closed
            ? Result.Failure(BracketErrors.RoundUpdateNotAllowed(tournament.Id))
            : Result.Success();

    public static Result ValidateBracketDoesNotExist(Tournament tournament)
        => tournament.Bracket != null
            ? Result.Failure(BracketErrors.BracketAlreadyExistsForTournament(tournament.Id))
            : Result.Success();

    public static Result ValidateEnoughParticipants(int participantCount, int tournamentId)
        => participantCount < 2
            ? Result.Failure(BracketErrors.NotEnoughParticipants(participantCount))
            : Result.Success();

    public static Result ValidateNextRoundNotGenerated(ICollection<Match> matches, int roundNumber, int bracketId)
        => matches.Any(m => m.Round == roundNumber + 1)
            ? Result.Failure(BracketErrors.NextRoundAlreadyGenerated(bracketId))
            : Result.Success();

    public static Result ValidateMatchesExistInRound(ICollection<Match> matchesInRound, int roundNumber)
        => matchesInRound.Count == 0
            ? Result.Failure(BracketErrors.NoMatchesInRound(roundNumber))
            : Result.Success();

    public static Result ValidateAllMatchesCompleted(ICollection<Match> matchesInRound, int roundNumber)
        => matchesInRound.Any(m => m.Status != MatchStatus.Played)
            ? Result.Failure(BracketErrors.NotAllMatchesPlayed(roundNumber))
            : Result.Success();

    public static Result ValidateNotFinalRound(IList<int> winners, int bracketId)
        => winners.Count < 2
            ? Result.Failure(BracketErrors.BracketAlreadyHasWinner(bracketId))
            : Result.Success();

    public static Result ValidateFormatSupportsRoundAdvancement(Tournament tournament)
        => tournament.Format != TournamentFormat.SingleElimination
            ? Result.Failure(BracketErrors.RoundAdvancementNotSupportedForFormat(tournament.Id))
            : Result.Success();
}
