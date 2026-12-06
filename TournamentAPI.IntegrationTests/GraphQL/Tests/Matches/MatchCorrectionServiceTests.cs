using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TournamentAPI.Brackets;
using TournamentAPI.Common;
using TournamentAPI.Data.Models;
using TournamentAPI.Matches;

namespace TournamentAPI.IntegrationTests.GraphQL.Tests.Matches;

public class MatchCorrectionServiceTests : BaseIntegrationTest
{
    public MatchCorrectionServiceTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task ApplyCorrectionAndSyncCompletionAsync_WhenCorrectedMatchHasNoWinner_ThrowsDomainException_AndWritesNothing()
    {
        // Arrange
        var matchId = 2; // tournament 3, round 1: carol vs david, winner david; downstream match 5
        using var scope = Factory.Services.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<MatchCorrectionService>();
        var strategyResolver = scope.ServiceProvider.GetRequiredService<BracketStrategyResolver>();

        var match = await DbContext.Matches
            .Include(m => m.Bracket)
                .ThenInclude(b => b.Tournament)
            .FirstAsync(m => m.Id == matchId);
        var tournament = match.Bracket.Tournament;
        var previous = MatchSnapshot.From(match);
        var downstreamBefore = await DbContext.Matches.AsNoTracking().FirstAsync(m => m.Id == 5);

        match.WinnerId = null;

        var completionStrategy = strategyResolver.CompletionFor(tournament.Format);

        // Act
        var exception = await Assert.ThrowsAsync<DomainException>(() => service.ApplyCorrectionAndSyncCompletionAsync(
            DbContext,
            tournament,
            match,
            previous,
            completionStrategy,
            performedByUserId: 1,
            CancellationToken.None));

        // Assert
        Assert.Contains("Match 5 can't take a new participant", exception.Message);

        var downstreamAfter = await DbContext.Matches.AsNoTracking().FirstAsync(m => m.Id == 5);
        Assert.Equal(downstreamBefore.Player1Id, downstreamAfter.Player1Id);
        Assert.Equal(downstreamBefore.Player2Id, downstreamAfter.Player2Id);
        Assert.Equal(downstreamBefore.WinnerId, downstreamAfter.WinnerId);
        Assert.Equal(downstreamBefore.Status, downstreamAfter.Status);
    }
}
