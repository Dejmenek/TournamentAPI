using TournamentAPI.Data.Models;

namespace TournamentAPI.Matches;

public sealed record MatchSnapshot(
    MatchStatus Status,
    int? WinnerId,
    int Player1Id,
    int? Player2Id,
    int Player1Score,
    int Player2Score)
{
    public static MatchSnapshot From(Match match) => new(
        match.Status,
        match.WinnerId,
        match.Player1Id,
        match.Player2Id,
        match.Player1Score,
        match.Player2Score);
}
