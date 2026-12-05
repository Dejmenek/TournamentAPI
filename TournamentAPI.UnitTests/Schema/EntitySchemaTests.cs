using HotChocolate;
using HotChocolate.Types;

namespace TournamentAPI.UnitTests.Schema;

public class EntitySchemaTests
{
    public static TheoryData<string, string[]> ExposedFields => new()
    {
        {
            "Tournament",
            [
                "bracket", "champion", "championId", "entryFee", "format", "id", "isActive", "maxParticipants",
                "name", "owner", "ownerId", "participants", "prizePoolStatus", "prizes", "startDate", "status"
            ]
        },
        {
            "Match",
            [
                "bracketId", "id", "player1", "player1Id", "player1Score", "player2", "player2Id", "player2Score",
                "round", "status", "version", "winner", "winnerId"
            ]
        },
        { "Bracket", ["id", "matchesByBracket", "standings", "tournamentId"] },
        {
            "TournamentParticipant",
            ["entryStatus", "participant", "participantId", "slotNumber", "tournament", "tournamentId"]
        },
        { "TournamentPrize", ["amount", "placement", "tournamentId"] }
    };

    [Theory]
    [MemberData(nameof(ExposedFields))]
    public async Task EntityType_ExposesExactlyAllowListedFields(string typeName, string[] expected)
    {
        var schema = await SchemaTestHelper.BuildSchemaAsync();
        var type = schema.Types.GetType<IObjectTypeDefinition>(typeName);

        var actual = type.Fields
            .Where(f => !f.IsIntrospectionField)
            .Select(f => f.Name)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expected.OrderBy(n => n, StringComparer.Ordinal).ToArray(), actual);
    }

    [Theory]
    [MemberData(nameof(ExposedFields))]
    public async Task EntityType_DoesNotExposeInternalFields(string typeName, string[] _)
    {
        var schema = await SchemaTestHelper.BuildSchemaAsync();
        var type = schema.Types.GetType<IObjectTypeDefinition>(typeName);

        var fieldNames = type.Fields.Select(f => f.Name).ToHashSet();

        string[] internalFields =
        [
            "isDeleted", "rowVersion", "fundingSessionId", "fundingSessionExpiresAt",
            "fundingChargeId", "fundingSessionAttempt"
        ];

        foreach (var field in internalFields)
        {
            Assert.DoesNotContain(field, fieldNames);
        }
    }
}
