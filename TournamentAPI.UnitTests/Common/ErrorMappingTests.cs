using HotChocolate;
using TournamentAPI.Common;
using TournamentAPI.Extensions;
using Error = TournamentAPI.Common.Error;

namespace TournamentAPI.UnitTests.Common;

public class ErrorMappingTests
{
    [Fact]
    public void ToGraphQLErrors_CopiesCodeMessageAndExtensions()
    {
        var error = new Error("Match.InvalidWinner", "Winner must be one of the match participants.",
            new Dictionary<string, object?> { ["MatchId"] = 3, ["WinnerId"] = 9 });

        IError mapped = Assert.Single(error.ToGraphQLErrors());

        Assert.Equal("Match.InvalidWinner", mapped.Code);
        Assert.Equal("Winner must be one of the match participants.", mapped.Message);
        Assert.NotNull(mapped.Extensions);
        Assert.Equal(3, mapped.Extensions["MatchId"]);
        Assert.Equal(9, mapped.Extensions["WinnerId"]);
    }

    [Fact]
    public void ToGraphQLErrors_WithoutExtensions_AddsNoExtensionsBeyondCode()
    {
        IError mapped = Assert.Single(new Error("c", "m").ToGraphQLErrors());

        Assert.NotNull(mapped.Extensions);
        Assert.Equal(["code"], mapped.Extensions.Keys);
    }

    [Fact]
    public void ToGraphQLErrors_WithValidationError_ReturnsOneErrorPerInnerErrorInOrder()
    {
        var validation = new ValidationError(
        [
            new Error("a", "first", new Dictionary<string, object?> { ["X"] = 1 }),
            new ValidationError([new Error("b", "second"), new Error("c", "third")])
        ]);

        var mapped = validation.ToGraphQLErrors().ToList();

        Assert.Equal(["a", "b", "c"], mapped.Select(e => e.Code));
        Assert.Equal(1, mapped[0].Extensions!["X"]);
    }

    [Fact]
    public void ToGraphQLErrors_WithExtensionNamedCode_KeepsErrorCode()
    {
        var error = new Error("Real.Code", "m", new Dictionary<string, object?> { ["code"] = "Spoofed" });

        IError mapped = Assert.Single(error.ToGraphQLErrors());

        Assert.Equal("Real.Code", mapped.Code);
        Assert.Equal("Real.Code", mapped.Extensions!["code"]);
    }
}
