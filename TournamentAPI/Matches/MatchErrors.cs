using TournamentAPI.Common;
using Error = TournamentAPI.Common.Error;

namespace TournamentAPI.Matches;

public static class MatchErrors
{
    public static Error MatchNotFound(int matchId) =>
        new(
            MatchErrorCodes.MatchNotFound,
            "Match was not found.",
            new Dictionary<string, object?> { ["MatchId"] = matchId });

    public static Error MatchAlreadyPlayed(int matchId) =>
        new(
            MatchErrorCodes.MatchAlreadyPlayed,
            "Match has already been played.",
            new Dictionary<string, object?> { ["MatchId"] = matchId });

    public static Error InvalidMatchWinner(int matchId, int winnerId) =>
        new(
            MatchErrorCodes.InvalidMatchWinner,
            "Winner must be one of the match participants.",
            new Dictionary<string, object?>
            {
                ["MatchId"] = matchId,
                ["WinnerId"] = winnerId
            });

    public static Error TournamentNotClosed(int tournamentId) =>
        new(
            MatchErrorCodes.TournamentNotClosed,
            "Matches can only be played when the tournament is closed.",
            new Dictionary<string, object?> { ["TournamentId"] = tournamentId });

    public static Error NegativeScore(int matchId, int player1Score, int player2Score) =>
        new(
            MatchErrorCodes.NegativeScore,
            "Match scores cannot be negative.",
            new Dictionary<string, object?>
            {
                ["MatchId"] = matchId,
                ["Player1Score"] = player1Score,
                ["Player2Score"] = player2Score
            });

    public static Error WinnerScoreMismatch(int matchId, int winnerId) =>
        new(
            MatchErrorCodes.WinnerScoreMismatch,
            "The declared winner's score must be strictly greater than the opponent's score.",
            new Dictionary<string, object?>
            {
                ["MatchId"] = matchId,
                ["WinnerId"] = winnerId
            });

    public static Error MatchNotYetPlayed(int matchId) =>
        new(
            MatchErrorCodes.MatchNotYetPlayed,
            "Match has not been played yet. Use Play instead.",
            new Dictionary<string, object?> { ["MatchId"] = matchId });

    public static Error MatchNeedsReplay(int matchId) =>
        new(
            MatchErrorCodes.MatchNeedsReplay,
            "Match was invalidated by an upstream correction. Replay it via Play first.",
            new Dictionary<string, object?> { ["MatchId"] = matchId });

    public static Error InvalidVersionToken(int matchId) =>
        new(
            MatchErrorCodes.InvalidVersionToken,
            "The supplied version token is invalid.",
            new Dictionary<string, object?> { ["MatchId"] = matchId });

    public static Error MatchVersionConflict(int matchId) =>
        new(
            MatchErrorCodes.MatchVersionConflict,
            "Match was modified since the supplied version was read.",
            new Dictionary<string, object?> { ["MatchId"] = matchId });

    public static Error MatchCorrectionFailed(int matchId) =>
        new(
            MatchErrorCodes.MatchCorrectionFailed,
            "Match correction failed.",
            new Dictionary<string, object?> { ["MatchId"] = matchId });

    public static Error DrawNotAllowedForFormat(int matchId) =>
        new(
            MatchErrorCodes.DrawNotAllowedForFormat,
            "A draw is not allowed for this tournament's format.",
            new Dictionary<string, object?> { ["MatchId"] = matchId });

    public static Error DrawRequiresEqualScores(int matchId, int player1Score, int player2Score) =>
        new(
            MatchErrorCodes.DrawRequiresEqualScores,
            "A draw requires both players to have equal scores.",
            new Dictionary<string, object?>
            {
                ["MatchId"] = matchId,
                ["Player1Score"] = player1Score,
                ["Player2Score"] = player2Score
            });
}
