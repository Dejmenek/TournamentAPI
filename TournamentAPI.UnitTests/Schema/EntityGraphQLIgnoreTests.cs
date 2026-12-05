using System.Reflection;
using System.Runtime.CompilerServices;
using HotChocolate;
using TournamentAPI.Data.Models;

namespace TournamentAPI.UnitTests.Schema;

public class EntityGraphQLIgnoreTests
{
    private const BindingFlags PublicMethods =
        BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static IEnumerable<Type> EntityTypes() =>
        typeof(Match).Assembly
            .GetTypes()
            .Where(t => t.Namespace == typeof(Match).Namespace
                && t.IsClass
                && t.GetCustomAttribute<CompilerGeneratedAttribute>() is null);

    private static IEnumerable<MethodInfo> UnignoredPublicMethods(IEnumerable<Type> types) =>
        types
            .SelectMany(t => t.GetMethods(PublicMethods))
            .Where(m => !m.IsSpecialName)
            .Where(m => m.GetCustomAttribute<GraphQLIgnoreAttribute>() is null);

    [Fact]
    public void EveryPublicEntityMethod_IsMarkedGraphQLIgnore()
    {
        var missing = UnignoredPublicMethods(EntityTypes())
            .Select(m => $"{m.DeclaringType!.Name}.{m.Name}")
            .ToList();

        Assert.True(
            missing.Count == 0,
            $"Public entity methods without [GraphQLIgnore] would be exposed as GraphQL fields: {string.Join(", ", missing)}");
    }

    [Fact]
    public void EntityTypes_IncludesTheDomainEntities()
    {
        var names = EntityTypes().Select(t => t.Name).ToHashSet();

        Assert.Contains(nameof(Match), names);
        Assert.Contains(nameof(Tournament), names);
        Assert.Contains(nameof(Bracket), names);
    }

    [Fact]
    public void Check_FailsForAnEntityMethodWithoutTheAttribute()
    {
        var missing = UnignoredPublicMethods([typeof(UnmarkedSample)]).Select(m => m.Name).ToList();

        Assert.Equal([nameof(UnmarkedSample.Forfeit)], missing);
    }

    private sealed class UnmarkedSample
    {
        public int Score { get; set; }

        public void Forfeit() { }

        [GraphQLIgnore]
        public void Hidden() { }
    }
}
