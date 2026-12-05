using HotChocolate.Execution.Configuration;
using TournamentAPI.Data;
using TournamentAPI.Data.Models;
using TournamentAPI.EventListeners;
using TournamentAPI.Metrics;
using TournamentAPI.Users;

namespace TournamentAPI.Configuration.Extensions;

internal static class GraphQLExtensions
{
    internal static IServiceCollection AddApplicationGraphQL(this IServiceCollection services, bool isDevelopment)
    {
        services.AddHttpContextAccessor();
        services.AddTournamentApiDataLoaders();

        services
            .AddGraphQLServer()
            .AddHttpResponseFormatter<CustomHttpResponseFormatter>()
            .AddTournamentApiTypes()
            .ModifyRequestOptions(options =>
            {
                options.ExecutionTimeout = TimeSpan.FromSeconds(30);
            })
            .DisableIntrospection(!isDevelopment)
            .AddApplicationService<ILogger<HttpRequestInterceptor>>()
            .AddHttpRequestInterceptor<HttpRequestInterceptor>()
            .AddApplicationService<ILogger<ExecutionEventListener>>()
            .AddApplicationService<GraphQLMetrics>()
            .AddDiagnosticEventListener<ExecutionEventListener>()
            .AddApplicationService<ILogger<UnhandledExceptionErrorFilter>>()
            .AddErrorFilter<UnhandledExceptionErrorFilter>()
            .AddAuthorization()
            .RegisterDbContextFactory<ApplicationDbContext>()
            .AddMutationConventions()
            .AddQueryConventions()
            .AddPagingArguments()
            .AddApplicationFilteringAndSorting()
            .AddMaxExecutionDepthRule(10)
            .ModifyCostOptions(options =>
            {
                options.MaxFieldCost = 3_000;
            })
            .AddInstrumentation();

        return services;
    }

    internal static IRequestExecutorBuilder AddApplicationFilteringAndSorting(this IRequestExecutorBuilder builder)
    {
        return builder
            .AddFiltering(x => x
                .AddDefaults()
                .BindRuntimeType<ApplicationUser, ApplicationUserFilterInputType>()
                .MaxAllowedFilterOperations(32))
            .AddSorting(x => x
                .AddDefaults()
                .BindRuntimeType<ApplicationUser, ApplicationUserSortInputType>());
    }
}
