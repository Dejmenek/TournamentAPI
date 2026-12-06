using GreenDonut.Data;
using HotChocolate.Authorization;
using HotChocolate.Resolvers;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TournamentAPI.Data;
using TournamentAPI.Data.Models;
using TournamentAPI.Extensions;
using TournamentAPI.Metrics;
using TournamentAPI.Payments;
using TournamentAPI.Tournaments;
using TournamentAPI.Users;

namespace TournamentAPI.Participants;

[MutationType]
public static partial class ParticipantMutations
{
    [UseFirstOrDefault]
    [Authorize]
    public static async Task<IQueryable<Tournament>?> AddParticipant(
        AddParticipantInput input,
        QueryContext<Tournament> query,
        ClaimsPrincipal userClaims,
        ApplicationDbContext context,
        IResolverContext resolverContext,
        ParticipantMetrics participantMetrics,
        CancellationToken token)
    {
        using var _ = resolverContext.PushEntityContext("Tournament", input.TournamentId);

        var userId = userClaims.GetUserId();

        var tournament = await TournamentGuards.LoadOwnedAsync(
            context, resolverContext, input.TournamentId, userId, token,
            q => q.Include(t => t.Participants)
        );

        if (tournament is null)
            return null;

        if (resolverContext.TryReportError(PaymentValidations.ValidateTournamentDoesNotRequireCheckout(tournament.Id, tournament.EntryFeeAmount)))
            return null;

        if (resolverContext.TryReportError(TournamentValidations.ValidateTournamentIsNotClosed(tournament, DateTime.UtcNow)))
            return null;

        if (resolverContext.TryReportError(TournamentValidations.ValidateTournamentNotFull(tournament)))
            return null;

        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == input.UserId, token);

        if (resolverContext.TryReportError(UserValidations.ValidateUserExists(user, input.UserId)))
            return null;

        if (resolverContext.TryReportError(TournamentValidations.ValidateUserNotAlreadyParticipant(tournament, input.UserId)))
            return null;

        tournament.Enroll(input.UserId);

        try
        {
            await context.SaveChangesAsync(token);
            return context.Tournaments.AsNoTracking().Where(t => t.Id == input.TournamentId).With(query);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation(TournamentParticipant.SlotNumberUniqueIndexName))
        {
            participantMetrics.SlotContention();
            resolverContext.ReportError(TournamentErrors.TournamentFull(input.TournamentId, tournament.MaxParticipants));
            return null;
        }
        catch (DbUpdateException)
        {
            resolverContext.ReportError(TournamentErrors.UserAlreadyParticipant(input.UserId, input.TournamentId));
            return null;
        }
    }
}
