using Microsoft.EntityFrameworkCore;
using TournamentAPI.Data;
using TournamentAPI.Data.Models;
using TournamentAPI.Tracing;

namespace TournamentAPI.Brackets;

public class SingleEliminationCompletionStrategy(ILogger<SingleEliminationCompletionStrategy> logger) : IBracketCompletionStrategy
{
    public TournamentFormat Format => TournamentFormat.SingleElimination;

    public bool CascadesWinnerChanges => true;

    public async Task SyncCompletionAsync(
        ApplicationDbContext context,
        Tournament tournament,
        int bracketId,
        int frontierRound,
        CancellationToken token)
    {
        using var activity = TournamentActivitySource.Instance.StartActivity("BracketCompletionService.SyncChampion");
        activity?.SetTag("bracket.id", bracketId);

        var hasLaterRound = await context.Matches
            .AnyAsync(m => m.BracketId == bracketId && m.Round > frontierRound, token);

        if (hasLaterRound)
            return;

        var finalRoundMatches = await context.Matches
            .Where(m => m.BracketId == bracketId && m.Round == frontierRound)
            .ToListAsync(token);

        if (finalRoundMatches.Count != 1)
            return;

        var finalMatch = finalRoundMatches[0];

        if (finalMatch.Status == MatchStatus.Played)
        {
            tournament.Status = TournamentStatus.Completed;
            tournament.ChampionId = finalMatch.WinnerId;

            logger.LogInformation(
                "Bracket {BracketId} marked complete for tournament {TournamentId}: champion is participant {ChampionId}",
                bracketId,
                tournament.Id,
                finalMatch.WinnerId);
        }
        else if (tournament.Status == TournamentStatus.Completed)
        {
            tournament.Status = TournamentStatus.Closed;
            tournament.ChampionId = null;
        }
    }
}
