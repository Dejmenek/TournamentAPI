using HotChocolate;
using HotChocolate.Types;

namespace TournamentAPI.UnitTests.Schema;

public class ApplicationUserSchemaTests
{
    [Fact]
    public async Task ApplicationUserType_ExposesExactlyAllowListedFields()
    {
        var schema = await SchemaTestHelper.BuildSchemaAsync();
        var type = schema.Types.GetType<IObjectTypeDefinition>("ApplicationUser");

        var fieldNames = type.Fields
            .Where(f => !f.IsIntrospectionField)
            .Select(f => f.Name)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        var expected = new[]
        {
            "email", "firstName", "id", "isEmailPublic", "lastName",
            "payoutAccountStatus", "playedTournaments", "wonMatches", "wonTournaments"
        }
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expected, fieldNames);
    }

    [Fact]
    public async Task ApplicationUserType_DoesNotExposeIdentityInternalFields()
    {
        var schema = await SchemaTestHelper.BuildSchemaAsync();
        var type = schema.Types.GetType<IObjectTypeDefinition>("ApplicationUser");

        var fieldNames = type.Fields.Select(f => f.Name).ToHashSet();

        var identityInternalFields = new[] { "userName", "passwordHash", "securityStamp", "phoneNumber", "stripeAccountId", "payoutAccountStatusChangedAt", "stripeAccountCreationAttempt" };

        foreach (var field in identityInternalFields)
        {
            Assert.DoesNotContain(field, fieldNames);
        }
    }
}
