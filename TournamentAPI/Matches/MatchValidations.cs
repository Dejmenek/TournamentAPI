using TournamentAPI.Common;
using TournamentAPI.Data.Models;

namespace TournamentAPI.Matches;

public static class MatchValidations
{
    public static Result ValidateMatchExists(Match? match, int matchId)
        => match == null
            ? Result.Failure(MatchErrors.MatchNotFound(matchId))
            : Result.Success();

    public static Result ValidateTournamentIsClosed(Tournament tournament)
        => tournament.Status is TournamentStatus.Closed or TournamentStatus.Completed
            ? Result.Success()
            : Result.Failure(MatchErrors.TournamentNotClosed(tournament.Id));

    public static Result ValidateMatchNotPlayed(Match match)
        => match.Status is MatchStatus.Played or MatchStatus.Drawn
            ? Result.Failure(MatchErrors.MatchAlreadyPlayed(match.Id))
            : Result.Success();

    public static Result ValidateMatchNotScheduled(Match match)
        => match.Status == MatchStatus.Scheduled
            ? Result.Failure(MatchErrors.MatchNotYetPlayed(match.Id))
            : Result.Success();

    public static Result ValidateMatchNotNeedsReplay(Match match)
        => match.Status == MatchStatus.NeedsReplay
            ? Result.Failure(MatchErrors.MatchNeedsReplay(match.Id))
            : Result.Success();

    public static Result ValidateDrawAllowedForFormat(Tournament tournament, int matchId, int? winnerId)
        => winnerId is null && tournament.Format != TournamentFormat.RoundRobin
            ? Result.Failure(MatchErrors.DrawNotAllowedForFormat(matchId))
            : Result.Success();
}
