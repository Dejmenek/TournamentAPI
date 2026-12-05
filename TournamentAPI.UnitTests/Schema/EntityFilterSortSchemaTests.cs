using HotChocolate;
using HotChocolate.Types;

namespace TournamentAPI.UnitTests.Schema;

public class EntityFilterSortSchemaTests
{
    public static TheoryData<string, string[]> AllowedInputFields => new()
    {
        {
            "TournamentFilterInput",
            [
                "and", "championId", "entryFee", "format", "id", "maxParticipants", "name", "or",
                "ownerId", "prizePoolStatus", "prizes", "startDate", "status"
            ]
        },
        {
            "TournamentSortInput",
            [
                "championId", "entryFee", "format", "id", "maxParticipants", "name", "ownerId",
                "prizePoolStatus", "startDate", "status"
            ]
        },
        {
            "MatchFilterInput",
            [
                "and", "bracketId", "id", "or", "player1Id", "player1Score", "player2Id", "player2Score",
                "round", "status", "winnerId"
            ]
        },
        {
            "MatchSortInput",
            [
                "bracketId", "id", "player1Id", "player1Score", "player2Id", "player2Score", "round",
                "status", "winnerId"
            ]
        },
        {
            "TournamentParticipantFilterInput",
            ["and", "entryStatus", "or", "participantId", "slotNumber", "tournamentId"]
        },
        {
            "TournamentParticipantSortInput",
            ["entryStatus", "participantId", "slotNumber", "tournamentId"]
        },
        { "TournamentPrizeFilterInput", ["amount", "and", "or", "placement", "tournamentId"] },
        { "ApplicationUserFilterInput", ["and", "firstName", "id", "lastName", "or"] },
        { "ApplicationUserSortInput", ["firstName", "id", "lastName"] }
    };

    private static bool IsEntityFilterOrSortInput(string name) =>
        (name.EndsWith("FilterInput", StringComparison.Ordinal) || name.EndsWith("SortInput", StringComparison.Ordinal))
        && !name.EndsWith("OperationFilterInput", StringComparison.Ordinal)
        && !name.StartsWith("ListFilterInputTypeOf", StringComparison.Ordinal);

    [Theory]
    [MemberData(nameof(AllowedInputFields))]
    public async Task EntityFilterOrSortInput_ExposesExactlyAllowListedFields(string typeName, string[] expected)
    {
        var schema = await SchemaTestHelper.BuildSchemaAsync();
        var type = schema.Types.GetType<IInputObjectTypeDefinition>(typeName);

        var actual = type.Fields
            .Select(f => f.Name)
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expected.OrderBy(n => n, StringComparer.Ordinal).ToArray(), actual);
    }

    [Fact]
    public async Task EveryEntityFilterOrSortInput_IsAllowListed()
    {
        var schema = await SchemaTestHelper.BuildSchemaAsync();
        var allowListed = AllowedInputFields.Select(row => (string)row[0]).ToHashSet();

        var unlisted = schema.Types
            .OfType<IInputObjectTypeDefinition>()
            .Select(t => t.Name)
            .Where(IsEntityFilterOrSortInput)
            .Where(name => !allowListed.Contains(name))
            .OrderBy(n => n, StringComparer.Ordinal)
            .ToList();

        Assert.True(
            unlisted.Count == 0,
            $"Filter or sort inputs missing from the allow-list: {string.Join(", ", unlisted)}");
    }
}
