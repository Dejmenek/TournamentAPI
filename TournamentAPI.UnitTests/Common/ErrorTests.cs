using TournamentAPI.Common;

namespace TournamentAPI.UnitTests.Common;

public class ErrorTests
{
    [Fact]
    public void None_HasEmptyCodeAndMessage()
    {
        Assert.Equal(string.Empty, Error.None.Code);
        Assert.Equal(string.Empty, Error.None.Message);
    }

    [Fact]
    public void NullValue_HasCodeAndMessage()
    {
        Assert.Equal("Error.NullValue", Error.NullValue.Code);
        Assert.False(string.IsNullOrWhiteSpace(Error.NullValue.Message));
    }

    [Fact]
    public void Constructor_WithoutExtensions_ExposesEmptyExtensions()
    {
        var error = new Error("Match.NotFound", "Match was not found.");

        Assert.NotNull(error.Extensions);
        Assert.Empty(error.Extensions);
    }

    [Fact]
    public void Constructor_CopiesExtensions()
    {
        var source = new Dictionary<string, object?> { ["MatchId"] = 5 };

        var error = new Error("Match.NotFound", "Match was not found.", source);
        source["MatchId"] = 99;

        Assert.Equal(5, error.Extensions["MatchId"]);
    }

    [Fact]
    public void Constructor_WithNullCode_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Error(null!, "message"));
    }

    [Fact]
    public void Constructor_WithNullMessage_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Error("code", null!));
    }

    [Fact]
    public void Equals_WithSameCodeMessageAndExtensions_ReturnsTrue()
    {
        var first = new Error("c", "m", new Dictionary<string, object?> { ["A"] = 1, ["B"] = "x" });
        var second = new Error("c", "m", new Dictionary<string, object?> { ["B"] = "x", ["A"] = 1 });

        Assert.Equal(first, second);
        Assert.True(first == second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Equals_WithDifferentExtensionValue_ReturnsFalse()
    {
        var first = new Error("c", "m", new Dictionary<string, object?> { ["A"] = 1 });
        var second = new Error("c", "m", new Dictionary<string, object?> { ["A"] = 2 });

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Equals_WithDifferentExtensionKeys_ReturnsFalse()
    {
        var first = new Error("c", "m", new Dictionary<string, object?> { ["A"] = 1 });
        var second = new Error("c", "m", new Dictionary<string, object?> { ["B"] = 1 });

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Equals_WithDifferentCode_ReturnsFalse()
    {
        Assert.NotEqual(new Error("a", "m"), new Error("b", "m"));
    }

    [Fact]
    public void Equals_WithDifferentMessage_ReturnsFalse()
    {
        Assert.NotEqual(new Error("c", "a"), new Error("c", "b"));
    }

    [Fact]
    public void Equals_WithNull_ReturnsFalse()
    {
        Assert.False(new Error("c", "m").Equals(null));
    }

    [Fact]
    public void Equals_ErrorAndValidationErrorWithSameCode_ReturnsFalse()
    {
        var inner = new Error("c", "m");
        var validation = new ValidationError([inner]);

        Assert.False(new Error(validation.Code, validation.Message).Equals(validation));
    }
}
