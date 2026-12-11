using HotChocolate.Resolvers;
using Serilog.Context;
using TournamentAPI.Common;
using Error = TournamentAPI.Common.Error;

namespace TournamentAPI.Extensions;

public static class ResolverContextExtensions
{
    public static bool TryReportError(this IResolverContext resolverContext, Result result)
    {
        if (result.IsSuccess) return false;

        resolverContext.ReportError(result.Error);
        return true;
    }

    public static void ReportError(this IResolverContext resolverContext, Error error)
    {
        foreach (var graphQLError in error.ToGraphQLErrors())
        {
            resolverContext.ReportError(graphQLError);
        }
    }

    public static IEnumerable<IError> ToGraphQLErrors(this Error error)
    {
        var leaves = error is ValidationError validation ? validation.Flatten() : [error];

        foreach (var leaf in leaves)
        {
            var builder = ErrorBuilder.New().SetMessage(leaf.Message);

            foreach (var (key, value) in leaf.Extensions)
            {
                builder.SetExtension(key, value);
            }

            yield return builder.SetCode(leaf.Code).Build();
        }
    }

    public static IDisposable PushEntityContext(this IResolverContext resolverContext, string entityType, object entityId)
    {
        resolverContext.ContextData["EntityType"] = entityType;
        resolverContext.ContextData["EntityId"] = entityId;

        return LogContext.PushProperty(entityType + "Id", entityId);
    }
}
