using TournamentAPI.Data.Models;

namespace TournamentAPI.Brackets;

public interface IRoundAdvancementStrategy
{
    TournamentFormat Format { get; }

    IList<Match> CreateNextRoundMatches(int bracketId, int roundNumber, IList<int> winners);
}
