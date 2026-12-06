using HotChocolate;
using HotChocolate.Execution;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TournamentAPI.Brackets;
using TournamentAPI.Configuration.Extensions;
using TournamentAPI.Matches;
using TournamentAPI.Participants;
using TournamentAPI.Services;
using TournamentAPI.Standings;
using TournamentAPI.Tournaments;
using TournamentAPI.Users;

namespace TournamentAPI.UnitTests.Schema;

internal static class SchemaTestHelper
{
    private static readonly Lazy<Task<ISchemaDefinition>> Schema = new(BuildSchemaCoreAsync);

    public static Task<ISchemaDefinition> BuildSchemaAsync() => Schema.Value;

    private static async Task<ISchemaDefinition> BuildSchemaCoreAsync()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "unit-test-signing-key-unit-test-signing-key",
                ["Jwt:Issuer"] = "unit-test-issuer",
                ["Jwt:Audience"] = "unit-test-audience",
                ["ConnectionStrings:DefaultConnection"] = "Server=.;Database=schema-test;TrustServerCertificate=True;",
                ["HealthCheck:ApiKey"] = "unit-test-health-check-key"
            })
            .Build();

        var services = new ServiceCollection();

        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        services.AddMetrics();
        services.AddScoped<MatchService>();
        services.AddScoped<ApplicationUserService>();
        services.AddScoped<BracketLookupService>();
        services.AddScoped<SingleEliminationBracketStrategy>();
        services.AddScoped<SingleEliminationCompletionStrategy>();
        services.AddScoped<IBracketGenerationStrategy, SingleEliminationBracketStrategy>();
        services.AddScoped<IBracketCompletionStrategy, SingleEliminationCompletionStrategy>();
        services.AddScoped<IRoundAdvancementStrategy, SingleEliminationBracketStrategy>();
        services.AddScoped<IBracketGenerationStrategy, RoundRobinBracketStrategy>();
        services.AddScoped<BracketStrategyResolver>();
        services.AddScoped<StandingsService>();
        services.AddScoped<StandingsLookupService>();
        services.AddScoped<IBracketCompletionStrategy, RoundRobinCompletionStrategy>();
        services.AddScoped<MatchCascadePositionCalculator>();
        services.AddScoped<MatchCorrectionService>();
        services.AddScoped<ParticipantsService>();
        services.AddScoped<TournamentLookupService>();
        services.AddScoped<UserTournamentsService>();
        services.AddScoped<UserAuthService>();
        services.AddScoped<JwtService>();
        services.AddApplicationOptions();
        services.AddApplicationDatabase();
        services.AddApplicationAuthentication();
        services.AddApplicationAuthorization();
        services.AddApplicationMetrics();
        services.AddApplicationPayments();
        services.AddApplicationGraphQL(isDevelopment: true);

        var provider = services.BuildServiceProvider();
        var manager = provider.GetRequiredService<IRequestExecutorManager>();
        var executor = await manager.GetExecutorAsync();

        return executor.Schema;
    }
}
