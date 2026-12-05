using HotChocolate;
using HotChocolate.Data;
using HotChocolate.Execution;
using HotChocolate.Types;
using Microsoft.Extensions.DependencyInjection;
using TournamentAPI.Configuration.Extensions;
using TournamentAPI.Data.Models;

namespace TournamentAPI.UnitTests.Schema;

public class ApplicationUserFilterSortSchemaTests
{
    private static readonly string[] AllowedUserFields = ["firstName", "id", "lastName"];

    private static async Task<ISchemaDefinition> BuildSchemaWithUserNavigationAsync()
    {
        var provider = new ServiceCollection()
            .AddGraphQLServer()
            .AddQueryType<UserNavigationQuery>()
            .AddApplicationFilteringAndSorting()
            .Services
            .BuildServiceProvider();

        var executor = await provider.GetRequiredService<IRequestExecutorManager>().GetExecutorAsync();

        return executor.Schema;
    }

    private static string[] FieldNames(ISchemaDefinition schema, string typeName) =>
        schema.Types.GetType<IInputObjectTypeDefinition>(typeName).Fields
            .Select(f => f.Name)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

    [Fact]
    public async Task ApplicationUserFilterInput_ExposesOnlyPublicFields()
    {
        var schema = await BuildSchemaWithUserNavigationAsync();

        var actual = FieldNames(schema, "ApplicationUserFilterInput");

        Assert.Equal(["and", "firstName", "id", "lastName", "or"], actual);
    }

    [Fact]
    public async Task ApplicationUserSortInput_ExposesOnlyPublicFields()
    {
        var schema = await BuildSchemaWithUserNavigationAsync();

        var actual = FieldNames(schema, "ApplicationUserSortInput");

        Assert.Equal(AllowedUserFields, actual);
    }

    public sealed class UserNavigationQuery
    {
        [UseFiltering]
        [UseSorting]
        public IQueryable<UserNavigationEntity> GetEntities() => Enumerable.Empty<UserNavigationEntity>().AsQueryable();
    }

    public sealed class UserNavigationEntity
    {
        public int Id { get; set; }

        public ApplicationUser User { get; set; } = null!;
    }
}
