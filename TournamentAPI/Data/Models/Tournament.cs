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
    public void Enroll(int userId)
    {
        Participants.Add(new()
        {
            TournamentId = Id,
            ParticipantId = userId,
            SlotNumber = Participants.Count + 1
        });
    }
}
