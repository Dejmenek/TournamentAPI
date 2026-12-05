using TournamentAPI.Common;

namespace TournamentAPI.UnitTests.Common;

public class ResultTests
{
    private static readonly Error SomeError = new("Some.Error", "Something failed.");

    private sealed class TestResult(bool isSuccess, Error error) : Result(isSuccess, error);

    [Fact]
    public void Success_IsSuccessWithNoError()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
        Assert.Equal(Error.None, result.Error);
    }

    [Fact]
    public void Failure_IsFailureWithError()
    {
        var result = Result.Failure(SomeError);

        Assert.False(result.IsSuccess);
        Assert.True(result.IsFailure);
        Assert.Equal(SomeError, result.Error);
    }

    [Fact]
    public void Failure_WithNoneError_Throws()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure(Error.None));
    }

    [Fact]
    public void Failure_WithNullError_Throws()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure(null!));
    }

    [Fact]
    public void Constructor_SuccessWithError_Throws()
    {
        Assert.Throws<ArgumentException>(() => new TestResult(true, SomeError));
    }

    [Fact]
    public void Constructor_FailureWithoutError_Throws()
    {
        Assert.Throws<ArgumentException>(() => new TestResult(false, Error.None));
    }

    [Fact]
    public void GenericSuccess_ExposesValue()
    {
        var result = Result<int>.Success(7);

        Assert.True(result.IsSuccess);
        Assert.Equal(Error.None, result.Error);
        Assert.Equal(7, result.Value);
    }

    [Fact]
    public void GenericSuccess_WithNullValue_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => Result<string>.Success(null!));
    }

    [Fact]
    public void GenericFailure_ExposesError()
    {
        var result = Result<string>.Failure(SomeError);

        Assert.True(result.IsFailure);
        Assert.Equal(SomeError, result.Error);
    }

    [Fact]
    public void GenericFailure_ReadingValue_Throws()
    {
        var result = Result<string>.Failure(SomeError);

        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void GenericFailure_WithNoneError_Throws()
    {
        Assert.Throws<ArgumentException>(() => Result<string>.Failure(Error.None));
    }

    [Fact]
    public void ImplicitConversion_FromValue_IsSuccess()
    {
        Result<string> result = "value";

        Assert.True(result.IsSuccess);
        Assert.Equal("value", result.Value);
    }

    [Fact]
    public void ImplicitConversion_FromNull_IsNullValueFailure()
    {
        string? nothing = null;

        Result<string> result = nothing;

        Assert.True(result.IsFailure);
        Assert.Equal(Error.NullValue, result.Error);
    }

    [Fact]
    public void GenericResult_IsAResult()
    {
        Result result = Result<int>.Success(1);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Failure_WithValidationError_KeepsValidationError()
    {
        var validation = new ValidationError([SomeError]);

        var result = Result<int>.Failure(validation);

        Assert.Same(validation, result.Error);
    }
}
