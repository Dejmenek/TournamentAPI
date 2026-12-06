using GreenDonut.Data;
using HotChocolate.Authorization;
using HotChocolate.Resolvers;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TournamentAPI.Brackets;
using TournamentAPI.Data;
using TournamentAPI.Data.Models;
using TournamentAPI.Extensions;
using TournamentAPI.Metrics;
using TournamentAPI.Payments;

namespace TournamentAPI.Tournaments;

[MutationType]
public static partial class TournamentMutations
{
    [Authorize]
    public static async Task<bool?> JoinTournament(
        int tournamentId,
        ClaimsPrincipal userClaims,
        ApplicationDbContext context,
        IResolverContext resolverContext,
        ParticipantMetrics participantMetrics,
        CancellationToken token)
    {
        using var _ = resolverContext.PushEntityContext("Tournament", tournamentId);

        var userId = userClaims.GetUserId();

        var tournament = await TournamentGuards.LoadAsync(
            context, resolverContext, tournamentId, token,
            q => q.Include(t => t.Participants));

        if (tournament is null)
            return null;

        if (resolverContext.TryReportError(PaymentValidations.ValidateTournamentDoesNotRequireCheckout(tournament.Id, tournament.EntryFeeAmount)))
        {
            participantMetrics.JoinAttempt("checkout_required");
            return null;
        }

        if (resolverContext.TryReportError(TournamentValidations.ValidateTournamentIsNotClosed(tournament, DateTime.UtcNow)))
        {
            participantMetrics.JoinAttempt("closed");
            return null;
        }

        if (resolverContext.TryReportError(TournamentValidations.ValidateTournamentNotFull(tournament)))
        {
            participantMetrics.JoinAttempt("full");
            return null;
        }

        if (resolverContext.TryReportError(TournamentValidations.ValidateUserNotAlreadyParticipant(tournament, userId)))
        {
            participantMetrics.JoinAttempt("already_joined");
            return null;
        }

        tournament.Enroll(userId);

        try
        {
            await context.SaveChangesAsync(token);
            participantMetrics.JoinAttempt("success");
            return true;
        }
        catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation(TournamentParticipant.SlotNumberUniqueIndexName))
        {
            participantMetrics.SlotContention();
            participantMetrics.JoinAttempt("full");
            resolverContext.ReportError(
                TournamentErrors.TournamentFull(tournamentId, tournament.MaxParticipants));
            return null;
        }
        catch (DbUpdateException)
        {
            participantMetrics.JoinAttempt("already_joined");
            resolverContext.ReportError(
                TournamentErrors.UserAlreadyParticipant(userId, tournamentId));
            return null;
        }
    }

    [UseFirstOrDefault]
    [Authorize]
    public static async Task<IQueryable<Tournament>?> CreateTournament(
        CreateTournamentInput input,
        QueryContext<Tournament> query,
        ClaimsPrincipal userClaims,
        ApplicationDbContext context,
        IResolverContext resolverContext,
        TournamentMetrics tournamentMetrics,
        CancellationToken token)
    {
        var userId = userClaims.GetUserId();

        if (resolverContext.TryReportError(TournamentValidations.ValidateTournamentNameNotEmpty(input.Name)))
            return null;

        if (resolverContext.TryReportError(TournamentValidations.ValidateMaxParticipantsAtLeastTwo(input.MaxParticipants)))
            return null;

        if (resolverContext.TryReportError(TournamentValidations.ValidateStartDateHasMinimumLeadTime(input.StartDate, DateTime.UtcNow)))
            return null;

        if (resolverContext.TryReportError(Tournament.EnsureNotSetToCompleted(input.Status)))
            return null;

        var format = input.Format ?? TournamentFormat.SingleElimination;
        var prizes = input.Prizes ?? [];

        if (resolverContext.TryReportError(TournamentValidations.ValidateEntryFeeNotNegative(input.EntryFeeAmount)))
            return null;

        if (resolverContext.TryReportError(TournamentValidations.ValidatePrizeAmountsArePositive(prizes)))
            return null;

        if (resolverContext.TryReportError(TournamentValidations.ValidatePrizePlacements(prizes, input.MaxParticipants)))
            return null;

        if (resolverContext.TryReportError(TournamentValidations.ValidatePrizePlacementsSupportedByFormat(prizes, format)))
            return null;

        var tournament = new Tournament
        {
            Name = input.Name,
            StartDate = input.StartDate,
            Status = input.Status,
            OwnerId = userId,
            MaxParticipants = input.MaxParticipants,
            Format = format,
            EntryFeeAmount = input.EntryFeeAmount,
            PrizePoolStatus = Tournament.PrizePoolStatusFor(prizes.Count),
            Prizes = prizes.Select(p => new TournamentPrize { Placement = p.Placement, Amount = p.Amount }).ToList()
        };

        if (input.Status == TournamentStatus.Open && resolverContext.TryReportError(tournament.EnsureCanOpen()))
            return null;

        if (input.Status == TournamentStatus.Open && input.EntryFeeAmount > 0)
        {
            var ownerPayoutStatus = await GetPayoutAccountStatusAsync(context, userId, token);

            if (resolverContext.TryReportError(PaymentValidations.ValidatePayoutAccountEnabledForPaidTournament(userId, input.EntryFeeAmount, ownerPayoutStatus)))
                return null;
        }

        context.Tournaments.Add(tournament);
        await context.SaveChangesAsync(token);

        using var _ = resolverContext.PushEntityContext("Tournament", tournament.Id);

        tournamentMetrics.IncrementTournamentsCreated();
        if (tournament.Status == TournamentStatus.Open)
            tournamentMetrics.TournamentOpened();

        return context.Tournaments.AsNoTracking().Where(t => t.Id == tournament.Id).With(query);
    }

    [UseFirstOrDefault]
    [Authorize]
    public static async Task<IQueryable<Tournament>?> UpdateTournament(
        UpdateTournamentInput input,
        QueryContext<Tournament> query,
        ClaimsPrincipal userClaims,
        ApplicationDbContext context,
        IResolverContext resolverContext,
        TournamentMetrics tournamentMetrics,
        CancellationToken token)
    {
        using var _ = resolverContext.PushEntityContext("Tournament", input.TournamentId);

        var userId = userClaims.GetUserId();

        var tournament = await TournamentGuards.LoadOwnedAsync(
            context, resolverContext, input.TournamentId, userId, token,
            q => q.Include(t => t.Prizes));

        if (tournament is null)
            return null;

        var termsChanged = input.EntryFeeAmount != null || input.Prizes != null;
        var previousStatus = tournament.Status;

        if (ApplyName(resolverContext, input, tournament)
            || ApplyStartDate(resolverContext, input, tournament)
            || await ApplyMaxParticipantsAsync(resolverContext, context, input, tournament, token)
            || await ApplyTermsAsync(resolverContext, context, input, tournament, termsChanged, token)
            || CheckPrizePlacements(resolverContext, input, tournament, termsChanged)
            || await ApplyStatusAsync(resolverContext, context, input, tournament, termsChanged, token))
        {
            return null;
        }

        if (input.Status != null)
            RecordStatusMetrics(tournamentMetrics, previousStatus, tournament.Status);

        if (!await SaveAsync(resolverContext, context, tournament.Id, termsChanged, token))
            return null;

        return context.Tournaments.AsNoTracking().Where(t => t.Id == tournament.Id).With(query);
    }

    private static bool ApplyName(IResolverContext resolverContext, UpdateTournamentInput input, Tournament tournament)
    {
        if (input.Name == null)
            return false;

        if (resolverContext.TryReportError(TournamentValidations.ValidateTournamentNameNotEmpty(input.Name)))
            return true;

        tournament.Name = input.Name;
        return false;
    }

    private static bool ApplyStartDate(IResolverContext resolverContext, UpdateTournamentInput input, Tournament tournament)
    {
        if (input.StartDate == null)
            return false;

        if (resolverContext.TryReportError(TournamentValidations.ValidateStartDateHasMinimumLeadTime(input.StartDate.Value, DateTime.UtcNow)))
            return true;

        tournament.StartDate = input.StartDate.Value;
        return false;
    }

    private static async Task<bool> ApplyMaxParticipantsAsync(
        IResolverContext resolverContext,
        ApplicationDbContext context,
        UpdateTournamentInput input,
        Tournament tournament,
        CancellationToken token)
    {
        if (input.MaxParticipants == null)
            return false;

        if (resolverContext.TryReportError(TournamentValidations.ValidateMaxParticipantsAtLeastTwo(input.MaxParticipants.Value)))
            return true;

        if (resolverContext.TryReportError(TournamentValidations.ValidateTournamentIsNotClosed(tournament, DateTime.UtcNow)))
            return true;

        var currentParticipantCount = await context.TournamentParticipants
            .CountAsync(tp => tp.TournamentId == tournament.Id, token);

        if (resolverContext.TryReportError(TournamentValidations.ValidateMaxParticipantsNotBelowParticipantCount(tournament.Id, currentParticipantCount, input.MaxParticipants.Value)))
            return true;

        tournament.MaxParticipants = input.MaxParticipants.Value;
        return false;
    }

    private static async Task<bool> ApplyTermsAsync(
        IResolverContext resolverContext,
        ApplicationDbContext context,
        UpdateTournamentInput input,
        Tournament tournament,
        bool termsChanged,
        CancellationToken token)
    {
        if (!termsChanged)
            return false;

        var entryCount = await context.TournamentParticipants
            .CountAsync(tp => tp.TournamentId == tournament.Id, token);

        if (resolverContext.TryReportError(TournamentValidations.ValidatePaidTermsCanChange(tournament.Id, tournament.PrizePoolStatus, entryCount)))
            return true;

        if (input.EntryFeeAmount != null)
        {
            if (resolverContext.TryReportError(TournamentValidations.ValidateEntryFeeNotNegative(input.EntryFeeAmount.Value)))
                return true;

            tournament.EntryFeeAmount = input.EntryFeeAmount.Value;
        }

        if (input.Prizes != null)
        {
            if (resolverContext.TryReportError(TournamentValidations.ValidatePrizeAmountsArePositive(input.Prizes)))
                return true;

            context.RemoveRange(tournament.ReplacePrizes(input.Prizes));
            tournament.PrizePoolStatus = Tournament.PrizePoolStatusFor(input.Prizes.Count);
        }

        return false;
    }

    private static bool CheckPrizePlacements(
        IResolverContext resolverContext,
        UpdateTournamentInput input,
        Tournament tournament,
        bool termsChanged)
    {
        if (!termsChanged && input.MaxParticipants == null)
            return false;

        IReadOnlyList<PrizeInput> currentPrizes = input.Prizes
            ?? tournament.Prizes.Select(p => new PrizeInput(p.Placement, p.Amount)).ToList();

        return resolverContext.TryReportError(TournamentValidations.ValidatePrizePlacements(currentPrizes, tournament.MaxParticipants))
            || resolverContext.TryReportError(TournamentValidations.ValidatePrizePlacementsSupportedByFormat(currentPrizes, tournament.Format));
    }

    private static async Task<bool> ApplyStatusAsync(
        IResolverContext resolverContext,
        ApplicationDbContext context,
        UpdateTournamentInput input,
        Tournament tournament,
        bool termsChanged,
        CancellationToken token)
    {
        if (input.Status != null)
        {
            await context.Entry(tournament).Reference(t => t.Bracket).LoadAsync(token);

            if (resolverContext.TryReportError(tournament.ChangeStatus(input.Status.Value, DateTime.UtcNow)))
                return true;
        }
        else if (termsChanged && tournament.Status == TournamentStatus.Open)
        {
            if (resolverContext.TryReportError(tournament.EnsureCanOpen()))
                return true;
        }

        if ((input.Status != null || termsChanged) && tournament.Status == TournamentStatus.Open)
        {
            var ownerPayoutStatus = await GetPayoutAccountStatusAsync(context, tournament.OwnerId, token);

            return resolverContext.TryReportError(PaymentValidations.ValidatePayoutAccountEnabledForPaidTournament(tournament.OwnerId, tournament.EntryFeeAmount, ownerPayoutStatus));
        }

        return false;
    }

    private static void RecordStatusMetrics(TournamentMetrics tournamentMetrics, TournamentStatus previousStatus, TournamentStatus status)
    {
        if (previousStatus != TournamentStatus.Open && status == TournamentStatus.Open)
            tournamentMetrics.TournamentOpened();
        else if (previousStatus == TournamentStatus.Open && status != TournamentStatus.Open)
        {
            tournamentMetrics.TournamentClosed();
            tournamentMetrics.IncrementTournamentsClosed("manual");
        }
    }

    private static async Task<bool> SaveAsync(
        IResolverContext resolverContext,
        ApplicationDbContext context,
        int tournamentId,
        bool termsChanged,
        CancellationToken token)
    {
        if (!termsChanged)
        {
            await context.SaveChangesAsync(token);
            return true;
        }

        await using var transaction = await context.Database.BeginTransactionAsync(token);

        if (!await HoldsNoFundingSessionAsync(context, tournamentId, token))
        {
            resolverContext.ReportError(TournamentErrors.PrizePoolFundingInProgress(tournamentId));
            return false;
        }

        await context.SaveChangesAsync(token);
        await transaction.CommitAsync(token);
        return true;
    }

    /// <summary>
    /// Takes the tournament row lock with an update that changes nothing, and reports whether no funding session is stored.
    /// Run inside the edit's transaction, it makes a concurrent session fill and the term edit commit one after the other,
    /// so the second one sees the first one's result.
    /// </summary>
    private static async Task<bool> HoldsNoFundingSessionAsync(ApplicationDbContext context, int tournamentId, CancellationToken token)
        => await context.Tournaments
            .Where(t => t.Id == tournamentId && t.FundingSessionId == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.FundingSessionId, t => t.FundingSessionId), token) > 0;

    private static Task<PayoutAccountStatus> GetPayoutAccountStatusAsync(ApplicationDbContext context, int userId, CancellationToken token)
        => context.Users
            .Where(u => u.Id == userId)
            .Select(u => u.PayoutAccountStatus)
            .FirstAsync(token);

    [Authorize]
    public static async Task<bool?> DeleteTournament(
        int tournamentId,
        ClaimsPrincipal userClaims,
        ApplicationDbContext context,
        IResolverContext resolverContext,
        TournamentMetrics tournamentMetrics,
        CancellationToken token)
    {
        using var _ = resolverContext.PushEntityContext("Tournament", tournamentId);

        var userId = userClaims.GetUserId();

        var tournament = await TournamentGuards.LoadOwnedAsync(
            context, resolverContext, tournamentId, userId, token,
            q => q
                .Include(t => t.Bracket)
                    .ThenInclude(b => b!.Matches)
                .Include(t => t.Participants));

        if (tournament is null)
            return null;

        if (resolverContext.TryReportError(TournamentValidations.ValidateTournamentCanBeDeleted(tournament)))
            return null;

        var wasOpen = tournament.Status == TournamentStatus.Open;

        context.Tournaments.Remove(tournament);

        await context.SaveChangesAsync(token);

        if (wasOpen)
            tournamentMetrics.TournamentClosed();

        tournamentMetrics.IncrementTournamentsDeleted();

        return true;
    }

    [Authorize]
    public static async Task<bool?> WithdrawParticipant(
        WithdrawParticipantInput input,
        ClaimsPrincipal userClaims,
        ApplicationDbContext context,
        IResolverContext resolverContext,
        BracketStrategyResolver strategyResolver,
        CancellationToken token)
    {
        using var _ = resolverContext.PushEntityContext("Tournament", input.TournamentId);

        var userId = userClaims.GetUserId();

        var tournament = await TournamentGuards.LoadAsync(
            context, resolverContext, input.TournamentId, token,
            q => q
                .Include(t => t.Bracket)
                    .ThenInclude(b => b!.Matches)
                .Include(t => t.Participants));

        if (tournament is null)
            return null;

        if (resolverContext.TryReportError(TournamentValidations.ValidateCanWithdrawParticipant(tournament.OwnerId, userId, input.ParticipantId, input.TournamentId)))
            return null;

        if (resolverContext.TryReportError(TournamentValidations.ValidateFormatSupportsWithdrawal(tournament)))
            return null;

        if (resolverContext.TryReportError(TournamentValidations.ValidateBracketGeneratedForWithdrawal(tournament.Bracket != null, input.TournamentId)))
            return null;

        var participant = tournament.Participants.FirstOrDefault(p => p.ParticipantId == input.ParticipantId);

        if (resolverContext.TryReportError(participant is null ? TournamentErrors.ParticipantNotFound(input.TournamentId, input.ParticipantId) : null))
            return null;

        var scheduledMatches = tournament.Bracket!.Matches
            .Where(m => m.Status == MatchStatus.Scheduled && (m.Player1Id == input.ParticipantId || m.Player2Id == input.ParticipantId));

        foreach (var match in scheduledMatches)
        {
            match.Forfeit(input.ParticipantId);
        }

        context.TournamentParticipants.Remove(participant!);

        var completionStrategy = strategyResolver.CompletionFor(tournament.Format);
        await completionStrategy.SyncCompletionAsync(context, tournament, tournament.Bracket!.Id, frontierRound: 0, token);

        await context.SaveChangesAsync(token);

        return true;
    }
}
