using NSubstitute;
using TournamentAPI.Brackets;
using TournamentAPI.Data.Models;

namespace TournamentAPI.UnitTests.Services;

public class BracketStrategyResolverTests
{
    [Theory]
    [InlineData(TournamentFormat.SingleElimination)]
    [InlineData(TournamentFormat.RoundRobin)]
    public void CompletionFor_ReturnsStrategyMatchingFormat(TournamentFormat format)
    {
        var strategies = AllFormats().Select(CompletionStrategy).ToList();
        var sut = new BracketStrategyResolver(strategies, [], []);

        var result = sut.CompletionFor(format);

        Assert.Equal(format, result.Format);
    }

    [Theory]
    [InlineData(TournamentFormat.SingleElimination)]
    [InlineData(TournamentFormat.RoundRobin)]
    public void GenerationFor_ReturnsStrategyMatchingFormat(TournamentFormat format)
    {
        var strategies = AllFormats().Select(GenerationStrategy).ToList();
        var sut = new BracketStrategyResolver([], strategies, []);

        var result = sut.GenerationFor(format);

        Assert.Equal(format, result.Format);
    }

    [Fact]
    public void CompletionFor_FormatNotRegistered_Throws()
    {
        var sut = new BracketStrategyResolver([CompletionStrategy(TournamentFormat.RoundRobin)], [], []);

        Assert.Throws<InvalidOperationException>(() => sut.CompletionFor(TournamentFormat.SingleElimination));
    }

    [Fact]
    public void GenerationFor_FormatNotRegistered_Throws()
    {
        var sut = new BracketStrategyResolver([], [GenerationStrategy(TournamentFormat.RoundRobin)], []);

        Assert.Throws<InvalidOperationException>(() => sut.GenerationFor(TournamentFormat.SingleElimination));
    }

    [Fact]
    public void CompletionFor_FormatRegisteredTwice_Throws()
    {
        var sut = new BracketStrategyResolver(
            [CompletionStrategy(TournamentFormat.RoundRobin), CompletionStrategy(TournamentFormat.RoundRobin)],
            [],
            []);

        Assert.Throws<InvalidOperationException>(() => sut.CompletionFor(TournamentFormat.RoundRobin));
    }

    [Fact]
    public void GenerationFor_FormatRegisteredTwice_Throws()
    {
        var sut = new BracketStrategyResolver(
            [],
            [GenerationStrategy(TournamentFormat.RoundRobin), GenerationStrategy(TournamentFormat.RoundRobin)],
            []);

        Assert.Throws<InvalidOperationException>(() => sut.GenerationFor(TournamentFormat.RoundRobin));
    }

    [Fact]
    public void AdvancementFor_ReturnsStrategyMatchingFormat()
    {
        var sut = new BracketStrategyResolver([], [], [AdvancementStrategy(TournamentFormat.SingleElimination)]);

        var result = sut.AdvancementFor(TournamentFormat.SingleElimination);

        Assert.Equal(TournamentFormat.SingleElimination, result.Format);
    }

    [Fact]
    public void AdvancementFor_FormatNotRegistered_Throws()
    {
        var sut = new BracketStrategyResolver([], [], [AdvancementStrategy(TournamentFormat.SingleElimination)]);

        Assert.Throws<InvalidOperationException>(() => sut.AdvancementFor(TournamentFormat.RoundRobin));
    }

    private static IEnumerable<TournamentFormat> AllFormats() => Enum.GetValues<TournamentFormat>();

    private static IBracketCompletionStrategy CompletionStrategy(TournamentFormat format)
    {
        var strategy = Substitute.For<IBracketCompletionStrategy>();
        strategy.Format.Returns(format);
        return strategy;
    }

    private static IBracketGenerationStrategy GenerationStrategy(TournamentFormat format)
    {
        var strategy = Substitute.For<IBracketGenerationStrategy>();
        strategy.Format.Returns(format);
        return strategy;
    }

    private static IRoundAdvancementStrategy AdvancementStrategy(TournamentFormat format)
    {
        var strategy = Substitute.For<IRoundAdvancementStrategy>();
        strategy.Format.Returns(format);
        return strategy;
    }
}
