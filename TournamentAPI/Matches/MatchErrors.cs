using TournamentAPI.Common;
using Error = TournamentAPI.Common.Error;

namespace TournamentAPI.Matches;

public static class MatchErrors
{
    public static IError MatchNotFound(int matchId) =>
        ErrorBuilder.New()
            .SetMessage("Match was not found.")
            .SetCode(MatchErrorCodes.MatchNotFound)
            .SetExtension("MatchId", matchId)
            .Build();

    public static IError MatchAlreadyPlayed(int matchId) =>
        ErrorBuilder.New()
            .SetMessage("Match has already been played.")
            .SetCode(MatchErrorCodes.MatchAlreadyPlayed)
            .SetExtension("MatchId", matchId)
            .Build();

    public static Error InvalidMatchWinner(int matchId, int winnerId) =>
        new(
            MatchErrorCodes.InvalidMatchWinner,
            "Winner must be one of the match participants.",
            new Dictionary<string, object?>
            {
                ["MatchId"] = matchId,
                ["WinnerId"] = winnerId
            });

    public static IError TournamentNotClosed(int tournamentId) =>
        ErrorBuilder.New()
            .SetMessage("Matches can only be played when the tournament is closed.")
            .SetCode(MatchErrorCodes.TournamentNotClosed)
            .SetExtension("TournamentId", tournamentId)
            .Build();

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

    public static IError MatchNotYetPlayed(int matchId) =>
        ErrorBuilder.New()
            .SetMessage("Match has not been played yet. Use Play instead.")
            .SetCode(MatchErrorCodes.MatchNotYetPlayed)
            .SetExtension("MatchId", matchId)
            .Build();

    public static IError MatchNeedsReplay(int matchId) =>
        ErrorBuilder.New()
            .SetMessage("Match was invalidated by an upstream correction. Replay it via Play first.")
            .SetCode(MatchErrorCodes.MatchNeedsReplay)
            .SetExtension("MatchId", matchId)
            .Build();

    public static IError InvalidVersionToken(int matchId) =>
        ErrorBuilder.New()
            .SetMessage("The supplied version token is invalid.")
            .SetCode(MatchErrorCodes.InvalidVersionToken)
            .SetExtension("MatchId", matchId)
            .Build();

    public static IError MatchVersionConflict(int matchId) =>
        ErrorBuilder.New()
            .SetMessage("Match was modified since the supplied version was read.")
            .SetCode(MatchErrorCodes.MatchVersionConflict)
            .SetExtension("MatchId", matchId)
            .Build();

    public static IError MatchCorrectionFailed(int matchId) =>
        ErrorBuilder.New()
            .SetMessage("Match correction failed.")
            .SetCode(MatchErrorCodes.MatchCorrectionFailed)
            .SetExtension("MatchId", matchId)
            .Build();

    public static IError DrawNotAllowedForFormat(int matchId) =>
        ErrorBuilder.New()
            .SetMessage("A draw is not allowed for this tournament's format.")
            .SetCode(MatchErrorCodes.DrawNotAllowedForFormat)
            .SetExtension("MatchId", matchId)
            .Build();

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
