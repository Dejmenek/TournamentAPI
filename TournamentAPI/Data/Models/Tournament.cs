using TournamentAPI.Common;
using TournamentAPI.Tournaments;

namespace TournamentAPI.Data.Models;

public class Tournament : ISoftDeletable
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    [IsProjected(true)]
    public DateTime StartDate { get; set; }
    [IsProjected(true)]
    public TournamentStatus Status { get; set; }
    public int OwnerId { get; set; }
    public int MaxParticipants { get; set; }
    public int? ChampionId { get; set; }
    public TournamentFormat Format { get; set; } = TournamentFormat.SingleElimination;

    [GraphQLName("entryFee")]
    public long EntryFeeAmount { get; set; }
    public PrizePoolStatus PrizePoolStatus { get; set; } = PrizePoolStatus.NotRequired;
    public ICollection<TournamentPrize> Prizes { get; set; } = new List<TournamentPrize>();

    [GraphQLIgnore]
    public string? FundingSessionId { get; set; }
    [GraphQLIgnore]
    public DateTime? FundingSessionExpiresAt { get; set; }
    [GraphQLIgnore]
    public string? FundingChargeId { get; set; }
    [GraphQLIgnore]
    public int FundingSessionAttempt { get; set; }

    [GraphQLIgnore]
    public bool IsDeleted { get; set; }

    [GraphQLIgnore]
    public Bracket? Bracket { get; set; }
    [GraphQLIgnore]
    public ApplicationUser Owner { get; set; } = null!;
    [GraphQLIgnore]
    public ApplicationUser? Champion { get; set; }
    [GraphQLIgnore]
    public ICollection<TournamentParticipant> Participants { get; set; } = new List<TournamentParticipant>();

    [GraphQLIgnore]
    public bool IsActive(DateTime utcNow) => Status == TournamentStatus.Open && StartDate > utcNow;

    [GraphQLIgnore]
    public Result EnsureOpenForEnrollment(DateTime now)
        => IsActive(now)
            ? Result.Success()
            : Result.Failure(TournamentErrors.TournamentClosed(Id));

    [GraphQLIgnore]
    public Result EnsureNotFull()
        => Participants.Count >= MaxParticipants
            ? Result.Failure(TournamentErrors.TournamentFull(Id, MaxParticipants))
            : Result.Success();

    [GraphQLIgnore]
    public Result EnsureNotParticipant(int userId)
        => Participants.Any(tp => tp.ParticipantId == userId)
            ? Result.Failure(TournamentErrors.UserAlreadyParticipant(userId, Id))
            : Result.Success();

    [GraphQLIgnore]
    public Result EnsureCanBeDeleted()
        => (Status == TournamentStatus.Closed || Status == TournamentStatus.Completed) && Bracket != null
            ? Result.Failure(TournamentErrors.CannotDeleteTournamentWithBracket(Id))
            : Result.Success();

    [GraphQLIgnore]
    public static Result EnsurePrizeAmountsArePositive(IEnumerable<PrizeInput> prizes)
    {
        var invalid = prizes.FirstOrDefault(p => p.Amount <= 0);
        return invalid is null
            ? Result.Success()
            : Result.Failure(TournamentErrors.InvalidPrizeAmount(invalid.Placement, invalid.Amount));
    }

    [GraphQLIgnore]
    public static Result EnsurePrizePlacements(IReadOnlyCollection<PrizeInput> prizes, int maxParticipants)
    {
        if (prizes.Count == 0)
            return Result.Success();

        var placements = prizes.Select(p => p.Placement).Order().ToList();
        var isContiguousFromOne = placements.Select((placement, index) => placement == index + 1).All(ok => ok);

        return isContiguousFromOne && placements.Count <= maxParticipants
            ? Result.Success()
            : Result.Failure(TournamentErrors.InvalidPrizePlacements(maxParticipants));
    }

    [GraphQLIgnore]
    public static Result EnsurePrizePlacementsSupportedByFormat(IReadOnlyCollection<PrizeInput> prizes, TournamentFormat format)
        => format == TournamentFormat.SingleElimination && prizes.Any(p => p.Placement > 2)
            ? Result.Failure(TournamentErrors.PrizePlacementNotSupportedForFormat(format))
            : Result.Success();

    [GraphQLIgnore]
    public void Enroll(int userId, DateTime now)
    {
        var failure = new[] { EnsureOpenForEnrollment(now), EnsureNotFull(), EnsureNotParticipant(userId) }
            .FirstOrDefault(r => r.IsFailure);

        if (failure is not null)
            throw new DomainException($"Tournament {Id} can't enroll participant {userId}: {failure.Error.Message}");

        Participants.Add(new()
        {
            TournamentId = Id,
            ParticipantId = userId,
            SlotNumber = Participants.Count + 1
        });
    }

    [GraphQLIgnore]
    public static PrizePoolStatus PrizePoolStatusFor(int prizeCount)
        => prizeCount > 0 ? PrizePoolStatus.Unfunded : PrizePoolStatus.NotRequired;

    [GraphQLIgnore]
    public IReadOnlyList<TournamentPrize> ReplacePrizes(IReadOnlyList<PrizeInput> prizes)
    {
        var removed = Prizes.Where(e => prizes.All(p => p.Placement != e.Placement)).ToList();

        foreach (var prize in prizes)
        {
            var existing = Prizes.FirstOrDefault(e => e.Placement == prize.Placement);
            if (existing is null)
                Prizes.Add(new TournamentPrize { Placement = prize.Placement, Amount = prize.Amount });
            else
                existing.Amount = prize.Amount;
        }

        return removed;
    }

    [GraphQLIgnore]
    public Result ChangeStatus(TournamentStatus target, DateTime now)
    {
        if (Status == TournamentStatus.Completed)
            return Result.Failure(TournamentErrors.CannotChangeCompletedTournamentStatus(Id));

        var notCompleted = EnsureNotSetToCompleted(target);
        if (notCompleted.IsFailure)
            return notCompleted;

        if (target == TournamentStatus.Open)
        {
            if (Bracket is not null)
                return Result.Failure(TournamentErrors.CannotReopenTournamentWithBracket(Id));

            if (StartDate <= now)
                return Result.Failure(TournamentErrors.CannotReopenTournamentAfterStartDate(Id));

            var gate = EnsureCanOpen();
            if (gate.IsFailure)
                return gate;
        }

        Status = target;
        return Result.Success();
    }

    [GraphQLIgnore]
    public static Result EnsureNotSetToCompleted(TournamentStatus target)
        => target == TournamentStatus.Completed
            ? Result.Failure(TournamentErrors.StatusCannotBeSetManually())
            : Result.Success();

    [GraphQLIgnore]
    public Result EnsureCanOpen()
        => PrizePoolStatus is PrizePoolStatus.NotRequired or PrizePoolStatus.Funded
            ? Result.Success()
            : Result.Failure(TournamentErrors.PrizePoolNotFunded(Id == 0 ? (int?)null : Id));
}
