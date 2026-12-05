using HotChocolate.Authorization;
using HotChocolate.Resolvers;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TournamentAPI.Brackets;
using TournamentAPI.Data;
using TournamentAPI.Data.Models;
using TournamentAPI.Extensions;
using TournamentAPI.Metrics;
using TournamentAPI.Tournaments;
using TournamentAPI.Tracing;

namespace TournamentAPI.Matches;

[MutationType]
public static partial class MatchMutations
{
    [Authorize]
    public static async Task<bool?> Play(
        int matchId,
        int? winnerId,
        int player1Score,
        int player2Score,
        ClaimsPrincipal userClaims,
        IResolverContext resolverContext,
        ApplicationDbContext context,
        MatchCorrectionService matchCorrectionService,
        IEnumerable<IBracketCompletionStrategy> completionStrategies,
        MatchMetrics matchMetrics,
        CancellationToken token)
    {
        var userId = userClaims.GetUserId();

        var match = await context.Matches
            .Include(m => m.Bracket)
                .ThenInclude(b => b.Tournament)
            .FirstOrDefaultAsync(m => m.Id == matchId, token);

        if (resolverContext.TryReportError(MatchValidations.ValidateMatchExists(match, matchId)))
            return null;

        using var _ = resolverContext.PushEntityContext("Match", matchId);

        var tournament = match!.Bracket.Tournament;

        if (resolverContext.TryReportError(TournamentValidations.ValidateIsOwner(tournament.OwnerId, userId, tournament.Id)))
            return null;

        if (resolverContext.TryReportError(MatchValidations.ValidateTournamentIsClosed(tournament)))
            return null;

        if (resolverContext.TryReportError(MatchValidations.ValidateMatchNotPlayed(match)))
            return null;

        if (resolverContext.TryReportError(MatchValidations.ValidateDrawAllowedForFormat(tournament, match.Id, winnerId)))
            return null;

        var recorded = match.RecordResult(winnerId, player1Score, player2Score);

        if (resolverContext.TryReportError(recorded))
            return null;

        var previous = recorded.Value;

        var isReplay = previous.Status == MatchStatus.NeedsReplay;

        try
        {
            var frontierMatch = match;

            if (isReplay)
            {
                frontierMatch = await matchCorrectionService.ApplyCorrectionAsync(
                    context,
                    match,
                    previous,
                    userId,
                    Guid.NewGuid(),
                    allowCascade: tournament.Format == TournamentFormat.SingleElimination,
                    token);
            }

            var completionStrategy = completionStrategies.Single(s => s.Format == tournament.Format);
            await completionStrategy.SyncCompletionAsync(context, tournament, match.BracketId, frontierMatch.Round, token);

            await context.SaveChangesAsync(token);

            matchMetrics.MatchPlayed();

            return true;
        }
        catch (DbUpdateException)
        {
            resolverContext.ReportError(MatchErrors.MatchAlreadyPlayed(matchId));
            return null;
        }
    }

    [Authorize]
    public static async Task<bool?> CorrectMatchResult(
        int matchId,
        int? winnerId,
        int player1Score,
        int player2Score,
        string version,
        ClaimsPrincipal userClaims,
        IResolverContext resolverContext,
        ApplicationDbContext context,
        ILoggerFactory loggerFactory,
        MatchCorrectionService matchCorrectionService,
        IEnumerable<IBracketCompletionStrategy> completionStrategies,
        MatchMetrics matchMetrics,
        CancellationToken token)
    {
        using var activity = TournamentActivitySource.Instance.StartActivity("Match.CorrectMatchResult");
        activity?.SetTag("match.id", matchId);

        var logger = loggerFactory.CreateLogger(typeof(MatchMutations).FullName!);

        var userId = userClaims.GetUserId();

        var match = await context.Matches
            .Include(m => m.Bracket)
                .ThenInclude(b => b.Tournament)
            .FirstOrDefaultAsync(m => m.Id == matchId, token);

        if (resolverContext.TryReportError(MatchValidations.ValidateMatchExists(match, matchId)))
            return null;

        using var _ = resolverContext.PushEntityContext("Match", matchId);

        var tournament = match!.Bracket.Tournament;

        if (resolverContext.TryReportError(TournamentValidations.ValidateIsOwner(tournament.OwnerId, userId, tournament.Id)))
            return null;

        if (resolverContext.TryReportError(MatchValidations.ValidateTournamentIsClosed(tournament)))
            return null;

        if (resolverContext.TryReportError(MatchValidations.ValidateMatchNotScheduled(match)))
            return null;

        if (resolverContext.TryReportError(MatchValidations.ValidateMatchNotNeedsReplay(match)))
            return null;

        if (resolverContext.TryReportError(MatchValidations.ValidateDrawAllowedForFormat(tournament, match.Id, winnerId)))
            return null;

        if (!MatchVersionCodec.TryDecode(version, out var decodedRowVersion))
        {
            resolverContext.ReportError(MatchErrors.InvalidVersionToken(matchId));
            return null;
        }

        context.Entry(match).Property(m => m.RowVersion).OriginalValue = decodedRowVersion;

        var recorded = match.RecordResult(winnerId, player1Score, player2Score);

        if (resolverContext.TryReportError(recorded))
            return null;

        var previous = recorded.Value;

        try
        {
            var frontierMatch = await matchCorrectionService.ApplyCorrectionAsync(
                context,
                match,
                previous,
                userId,
                Guid.NewGuid(),
                allowCascade: tournament.Format == TournamentFormat.SingleElimination,
                token);

            var completionStrategy = completionStrategies.Single(s => s.Format == tournament.Format);
            await completionStrategy.SyncCompletionAsync(context, tournament, match.BracketId, frontierMatch.Round, token);

            await context.SaveChangesAsync(token);

            matchMetrics.MatchResultCorrected();

            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            context.ChangeTracker.Clear();

            var currentState = await context.Matches
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == matchId, token);

            if (currentState is not null
                && currentState.WinnerId == winnerId
                && currentState.Player1Score == player1Score
                && currentState.Player2Score == player2Score)
            {
                await matchCorrectionService.RecordIdempotentDuplicateAsync(context, currentState, userId, token);
                return true;
            }

            logger.LogWarning("Match {MatchId} correction rejected due to a version conflict", matchId);
            resolverContext.ReportError(MatchErrors.MatchVersionConflict(matchId));
            return null;
        }
        catch (DbUpdateException)
        {
            resolverContext.ReportError(MatchErrors.MatchCorrectionFailed(matchId));
            return null;
        }
    }
}
