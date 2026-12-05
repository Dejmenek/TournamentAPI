using TournamentAPI.Data.Models;

namespace TournamentAPI.Brackets;

public class BracketStrategyResolver(
    IEnumerable<IBracketCompletionStrategy> completionStrategies,
    IEnumerable<IBracketGenerationStrategy> generationStrategies)
{
    public IBracketCompletionStrategy CompletionFor(TournamentFormat format)
        => completionStrategies.Single(s => s.Format == format);

    public IBracketGenerationStrategy GenerationFor(TournamentFormat format)
        => generationStrategies.Single(s => s.Format == format);
}
