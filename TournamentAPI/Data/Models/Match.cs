using System.ComponentModel.DataAnnotations;
using TournamentAPI.Common;
using TournamentAPI.Matches;
using RecordedResult = TournamentAPI.Common.Result<TournamentAPI.Matches.MatchSnapshot>;

namespace TournamentAPI.Data.Models;

public class Match : ISoftDeletable
{
    public int Id { get; set; }
    public int Round { get; set; }
    public int BracketId { get; set; }
    public int Player1Id { get; set; }
    public int? Player2Id { get; set; }
    public int? WinnerId { get; set; }
    public int Player1Score { get; set; }
    public int Player2Score { get; set; }
    public MatchStatus Status { get; set; }

    [GraphQLIgnore]
    public bool IsDeleted { get; set; }

    [GraphQLIgnore]
    public ApplicationUser Player1 { get; set; } = null!;

    [GraphQLIgnore]
    public ApplicationUser? Player2 { get; set; }

    [GraphQLIgnore]
    public ApplicationUser? Winner { get; set; }

    [GraphQLIgnore]
    public Bracket Bracket { get; set; } = null!;

    [Timestamp]
    [GraphQLIgnore]
    [IsProjected(true)]
    public byte[] RowVersion { get; set; } = null!;

    [GraphQLIgnore]
    public RecordedResult RecordResult(int? winnerId, int player1Score, int player2Score)
    {
        if (player1Score < 0 || player2Score < 0)
            return RecordedResult.Failure(MatchErrors.NegativeScore(Id, player1Score, player2Score));

        if (winnerId is null && player1Score != player2Score)
            return RecordedResult.Failure(MatchErrors.DrawRequiresEqualScores(Id, player1Score, player2Score));

        if (winnerId is not null)
        {
            if (winnerId != Player1Id && winnerId != Player2Id)
                return RecordedResult.Failure(MatchErrors.InvalidMatchWinner(Id, winnerId.Value));

            var isPlayer1Winner = winnerId == Player1Id;
            var winnerScore = isPlayer1Winner ? player1Score : player2Score;
            var opponentScore = isPlayer1Winner ? player2Score : player1Score;

            if (winnerScore <= opponentScore)
                return RecordedResult.Failure(MatchErrors.WinnerScoreMismatch(Id, winnerId.Value));
        }

        var previous = MatchSnapshot.From(this);

        WinnerId = winnerId;
        Player1Score = player1Score;
        Player2Score = player2Score;
        Status = winnerId is null ? MatchStatus.Drawn : MatchStatus.Played;

        return previous;
    }

    [GraphQLIgnore]
    public void Forfeit(int participantId)
    {
        if (participantId != Player1Id && participantId != Player2Id)
            throw new DomainException($"Participant {participantId} is not part of match {Id}.");

        var opponentId = (participantId == Player1Id ? Player2Id : Player1Id) ?? throw new DomainException($"Match {Id} has no opponent for participant {participantId} to forfeit to.");
        WinnerId = opponentId;
        Status = MatchStatus.Played;
    }

    [GraphQLIgnore]
    public void ReplaceParticipant(int? newParticipantId, int? previousParticipantId)
    {
        if (newParticipantId is null)
            throw new DomainException($"Match {Id} can't take a new participant, because the upstream match has no winner.");

        if (previousParticipantId is null)
            throw new DomainException($"Match {Id} can't replace a participant, because the upstream match had no previous winner.");

        if (Player1Id == previousParticipantId)
            Player1Id = newParticipantId.Value;
        else if (Player2Id == previousParticipantId)
            Player2Id = newParticipantId.Value;
        else
            throw new DomainException($"Participant {previousParticipantId} is not part of match {Id}, so it can't be replaced.");
    }

    [GraphQLIgnore]
    public void MarkNeedsReplay()
    {
        if (Status == MatchStatus.Scheduled)
            throw new DomainException($"Match {Id} is scheduled and has not yet been played, so it can't be marked as needing a replay.");
        Status = MatchStatus.NeedsReplay;
    }

    [GraphQLIgnore]
    public void AdvanceBye()
    {
        if (Player2Id is not null)
            throw new DomainException($"Match {Id} has two participants, so it can't be auto-advanced.");
        WinnerId = Player1Id;
        Status = MatchStatus.Played;
    }
}
