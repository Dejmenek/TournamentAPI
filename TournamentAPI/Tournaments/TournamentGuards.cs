using HotChocolate.Resolvers;
using Microsoft.EntityFrameworkCore;
using TournamentAPI.Data;
using TournamentAPI.Data.Models;
using TournamentAPI.Extensions;

namespace TournamentAPI.Tournaments;

public static class TournamentGuards
{
    public static async Task<Tournament?> LoadAsync(
        ApplicationDbContext context,
        IResolverContext resolverContext,
        int tournamentId,
        CancellationToken token,
        Func<IQueryable<Tournament>, IQueryable<Tournament>>? shape = null)
    {
        var query = shape is null ? context.Tournaments : shape(context.Tournaments);
        var tournament = await query.FirstOrDefaultAsync(t => t.Id == tournamentId, token);

        if (resolverContext.TryReportError(TournamentValidations.ValidateTournamentExists(tournament, tournamentId)))
            return null;

        return tournament;
    }

    public static async Task<Tournament?> LoadOwnedAsync(
        ApplicationDbContext context,
        IResolverContext resolverContext,
        int tournamentId,
        int userId,
        CancellationToken token,
        Func<IQueryable<Tournament>, IQueryable<Tournament>>? shape = null)
    {
        var tournament = await LoadAsync(context, resolverContext, tournamentId, token, shape);

        if (tournament is null)
            return null;

        if (resolverContext.TryReportError(TournamentValidations.ValidateIsOwner(tournament.OwnerId, userId, tournamentId)))
            return null;

        return tournament;
    }
}
