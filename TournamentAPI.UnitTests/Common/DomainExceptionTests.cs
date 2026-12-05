using HotChocolate;
using Microsoft.Extensions.Logging.Abstractions;
using TournamentAPI.Common;
using TournamentAPI.EventListeners;

namespace TournamentAPI.UnitTests.Common;

public class DomainExceptionTests
{
    [Fact]
    public void Constructor_KeepsMessage()
    {
        var exception = new DomainException("Participant 4 is not part of match 7.");

        Assert.Equal("Participant 4 is not part of match 7.", exception.Message);
        Assert.Null(exception.InnerException);
    }

    [Fact]
    public void Constructor_WithInnerException_KeepsBoth()
    {
        var inner = new InvalidOperationException("inner");

        var exception = new DomainException("outer", inner);

        Assert.Equal("outer", exception.Message);
        Assert.Same(inner, exception.InnerException);
    }

    [Fact]
    public void UnhandledExceptionErrorFilter_ReportsItAsUnhandledException()
    {
        var filter = new UnhandledExceptionErrorFilter(NullLogger<UnhandledExceptionErrorFilter>.Instance);
        var error = ErrorBuilder.New()
            .SetMessage("boom")
            .SetException(new DomainException("Participant 4 is not part of match 7."))
            .Build();

        var result = filter.OnError(error);

        Assert.Equal("UNHANDLED_EXCEPTION", result.Code);
    }
}
