using HotChocolate.Resolvers;
using Serilog.Context;
using TournamentAPI.Common;
using Error = TournamentAPI.Common.Error;

namespace TournamentAPI.Extensions;

public static class ResolverContextExtensions
{
    public static bool TryReportError(this IResolverContext resolverContext, IError? error)
    {
        if (error is null) return false;
        resolverContext.ReportError(error);
        return true;
    }

    public static bool TryReportError(this IResolverContext resolverContext, Result result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsSuccess) return false;

        foreach (var error in result.Error.ToGraphQLErrors())
        {
            resolverContext.ReportError(error);
        }

        return true;
    }

    public static IEnumerable<IError> ToGraphQLErrors(this Error error)
    {
        ArgumentNullException.ThrowIfNull(error);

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
