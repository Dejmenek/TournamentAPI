using Microsoft.EntityFrameworkCore;
using TournamentAPI.Brackets;
using TournamentAPI.Common;
using TournamentAPI.Data;
using TournamentAPI.Data.Models;
using TournamentAPI.Metrics;
using TournamentAPI.Tracing;

namespace TournamentAPI.Matches;

public class MatchCorrectionService(
    ILogger<MatchCorrectionService> logger,
    MatchCascadePositionCalculator cascadePositionCalculator,
    MatchMetrics matchMetrics)
{
    public Task SyncCompletionAsync(
        ApplicationDbContext context,
        Tournament tournament,
        Match match,
        IBracketCompletionStrategy completionStrategy,
        CancellationToken token)
        => completionStrategy.SyncCompletionAsync(context, tournament, match.BracketId, match.Round, token);

    public async Task ApplyCorrectionAndSyncCompletionAsync(
        ApplicationDbContext context,
        Tournament tournament,
        Match match,
        MatchSnapshot previous,
        IBracketCompletionStrategy completionStrategy,
        int performedByUserId,
        CancellationToken token)
    {
        var frontierMatch = await ApplyCorrectionAsync(
            context,
            match,
            previous,
            performedByUserId,
            Guid.NewGuid(),
            allowCascade: completionStrategy.CascadesWinnerChanges,
            token);

        await completionStrategy.SyncCompletionAsync(context, tournament, match.BracketId, frontierMatch.Round, token);
    }

    private async Task<Match> ApplyCorrectionAsync(
        ApplicationDbContext context,
        Match match,
        MatchSnapshot previous,
        int performedByUserId,
        Guid correlationId,
        bool allowCascade,
        CancellationToken token)
    {
        using var activity = TournamentActivitySource.Instance.StartActivity("MatchCorrectionService.ApplyCorrection");
        activity?.SetTag("match.id", match.Id);
        activity?.SetTag("correlation.id", correlationId.ToString());

        context.MatchCorrectionAudits.Add(BuildAuditRow(
            match,
            previous,
            correlationId, triggeredByMatchId: null, performedByUserId, notes: null));

        if (!allowCascade || previous.WinnerId == match.WinnerId)
            return match;

        logger.LogInformation(
            "Match {MatchId} result corrected: winner {PreviousWinnerId} -> {NewWinnerId}, score {PreviousPlayer1Score}-{PreviousPlayer2Score} -> {NewPlayer1Score}-{NewPlayer2Score}",
            match.Id,
            previous.WinnerId,
            match.WinnerId,
            previous.Player1Score,
            previous.Player2Score,
            match.Player1Score,
            match.Player2Score);

        return await PropagateAsync(context, match, previous.WinnerId, performedByUserId, correlationId, token);
    }

    public async Task RecordIdempotentDuplicateAsync(
        ApplicationDbContext context,
        Match currentCommittedState,
        int performedByUserId,
        CancellationToken token)
    {
        context.MatchCorrectionAudits.Add(BuildAuditRow(
            currentCommittedState,
            MatchSnapshot.From(currentCommittedState),
            correlationId: Guid.NewGuid(),
            triggeredByMatchId: null,
            performedByUserId,
            notes: "Idempotent duplicate: retried request matched already-committed state."));

        logger.LogInformation(
            "Idempotent duplicate correction detected for match {MatchId}: retried request matched already-committed state",
            currentCommittedState.Id);

        await context.SaveChangesAsync(token);
    }

    private async Task<Match> PropagateAsync(
        ApplicationDbContext context,
        Match sourceMatch,
        int? sourceMatchPreviousWinnerId,
        int performedByUserId,
        Guid correlationId,
        CancellationToken token)
    {
        var upstreamMatch = sourceMatch;
        var upstreamPreviousWinnerId = sourceMatchPreviousWinnerId;

        while (true)
        {
            using var stepActivity = TournamentActivitySource.Instance.StartActivity("MatchCorrectionService.Propagate.Step");
            stepActivity?.SetTag("match.id", upstreamMatch.Id);
            stepActivity?.SetTag("round", upstreamMatch.Round);

            var currentRoundMatchIds = await context.Matches
                .Where(m => m.BracketId == upstreamMatch.BracketId && m.Round == upstreamMatch.Round)
                .OrderBy(m => m.Id)
                .Select(m => m.Id)
                .ToListAsync(token);

            var nextRoundMatches = await context.Matches
                .Where(m => m.BracketId == upstreamMatch.BracketId && m.Round == upstreamMatch.Round + 1)
                .OrderBy(m => m.Id)
                .ToListAsync(token);

            var nextRoundMatchIds = nextRoundMatches.Select(m => m.Id).ToList();

            var downstreamMatchId = cascadePositionCalculator.GetDownstreamMatchId(
                currentRoundMatchIds, nextRoundMatchIds, upstreamMatch.Id);

            if (downstreamMatchId is null)
                return upstreamMatch;

            stepActivity?.SetTag("downstream_match.id", downstreamMatchId);

            var downstream = nextRoundMatches.Single(m => m.Id == downstreamMatchId);

            var previousDownstream = MatchSnapshot.From(downstream);

            if (upstreamMatch.WinnerId is not { } newParticipantId)
                throw new DomainException($"Match {upstreamMatch.Id} has no winner, so its result can't be cascaded to match {downstream.Id}.");

            if (downstream.Player1Id == upstreamPreviousWinnerId)
                downstream.Player1Id = newParticipantId;
            else if (downstream.Player2Id == upstreamPreviousWinnerId)
                downstream.Player2Id = newParticipantId;

            if (downstream.Player2Id is null)
            {
                downstream.WinnerId = downstream.Player1Id;
                downstream.Status = MatchStatus.Played;

                context.MatchCorrectionAudits.Add(BuildAuditRow(
                    downstream,
                    previousDownstream,
                    correlationId, upstreamMatch.Id, performedByUserId,
                    notes: "Auto-advanced bye after upstream correction."));

                upstreamMatch = downstream;
                upstreamPreviousWinnerId = previousDownstream.WinnerId;
                continue;
            }

            if (downstream.Status == MatchStatus.Scheduled)
            {
                context.MatchCorrectionAudits.Add(BuildAuditRow(
                    downstream,
                    previousDownstream,
                    correlationId, upstreamMatch.Id, performedByUserId,
                    notes: "Participant swapped after upstream correction; match not yet played."));

                return downstream;
            }

            downstream.Status = MatchStatus.NeedsReplay;
            matchMetrics.MatchNeedsReplay();

            context.MatchCorrectionAudits.Add(BuildAuditRow(
                downstream,
                previousDownstream,
                correlationId, upstreamMatch.Id, performedByUserId,
                notes: "Invalidated by upstream correction."));

            return downstream;
        }
    }

    private static MatchCorrectionAudit BuildAuditRow(
        Match match,
        MatchSnapshot previous,
        Guid correlationId,
        int? triggeredByMatchId,
        int performedByUserId,
        string? notes)
        => new()
        {
            Id = Guid.NewGuid(),
            MatchId = match.Id,
            CorrelationId = correlationId,
            TriggeredByMatchId = triggeredByMatchId,
            PreviousStatus = previous.Status,
            NewStatus = match.Status,
            PreviousWinnerId = previous.WinnerId,
            NewWinnerId = match.WinnerId,
            PreviousPlayer1Id = previous.Player1Id,
            NewPlayer1Id = match.Player1Id,
            PreviousPlayer2Id = previous.Player2Id,
            NewPlayer2Id = match.Player2Id,
            PreviousPlayer1Score = previous.Player1Score,
            NewPlayer1Score = match.Player1Score,
            PreviousPlayer2Score = previous.Player2Score,
            NewPlayer2Score = match.Player2Score,
            PerformedByUserId = performedByUserId,
            PerformedAtUtc = DateTime.UtcNow,
            Notes = notes
        };
}
