using TournamentAPI.Common;

namespace TournamentAPI.UnitTests.Common;

public class ValidationErrorTests
{
    [Fact]
    public void Constructor_ExposesErrorsInOrder()
    {
        var first = new Error("a", "first");
        var second = new Error("b", "second");

        var validation = new ValidationError([first, second]);

        Assert.Equal([first, second], validation.Errors);
    }

    [Fact]
    public void Constructor_HasValidationCodeAndMessage()
    {
        var validation = new ValidationError([new Error("a", "first")]);

        Assert.Equal(ValidationError.ErrorCode, validation.Code);
        Assert.Equal("Validation.Failed", validation.Code);
        Assert.False(string.IsNullOrWhiteSpace(validation.Message));
    }

    [Fact]
    public void Constructor_WithNoErrors_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ValidationError([]));
    }

    [Fact]
    public void Constructor_WithNullList_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new ValidationError(null!));
    }

    [Fact]
    public void Constructor_WithNullElement_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ValidationError([new Error("a", "m"), null!]));
    }

    [Fact]
    public void Constructor_CopiesErrors()
    {
        var errors = new List<Error> { new("a", "m") };

        var validation = new ValidationError(errors);
        errors.Add(new Error("b", "m"));

        Assert.Single(validation.Errors);
    }

    [Fact]
    public void Equals_WithSameErrors_ReturnsTrue()
    {
        var first = new ValidationError([new Error("a", "m"), new Error("b", "m")]);
        var second = new ValidationError([new Error("a", "m"), new Error("b", "m")]);

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }

    [Fact]
    public void Equals_WithDifferentOrder_ReturnsFalse()
    {
        var first = new ValidationError([new Error("a", "m"), new Error("b", "m")]);
        var second = new ValidationError([new Error("b", "m"), new Error("a", "m")]);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Equals_WithDifferentErrors_ReturnsFalse()
    {
        var first = new ValidationError([new Error("a", "m")]);
        var second = new ValidationError([new Error("b", "m")]);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Flatten_WithNestedValidationError_ReturnsLeafErrorsInOrder()
    {
        var a = new Error("a", "m");
        var b = new Error("b", "m");
        var c = new Error("c", "m");
        var validation = new ValidationError([a, new ValidationError([b, c])]);

        Assert.Equal([a, b, c], validation.Flatten());
    }
}
