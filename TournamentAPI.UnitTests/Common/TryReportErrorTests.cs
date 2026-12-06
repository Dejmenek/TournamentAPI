using HotChocolate;
using HotChocolate.Resolvers;
using NSubstitute;
using TournamentAPI.Common;
using TournamentAPI.Extensions;
using Error = TournamentAPI.Common.Error;

namespace TournamentAPI.UnitTests.Common;

public class TryReportErrorTests
{
    private readonly IResolverContext _context = Substitute.For<IResolverContext>();

    [Fact]
    public void TryReportError_WithSuccessfulResult_ReturnsFalseAndReportsNothing()
    {
        bool reported = _context.TryReportError(Result.Success());

        Assert.False(reported);
        _context.DidNotReceiveWithAnyArgs().ReportError(default(IError)!);
    }

    [Fact]
    public void TryReportError_WithSuccessfulGenericResult_ReturnsFalseAndReportsNothing()
    {
        bool reported = _context.TryReportError(Result<int>.Success(1));

        Assert.False(reported);
        _context.DidNotReceiveWithAnyArgs().ReportError(default(IError)!);
    }

    [Fact]
    public void TryReportError_WithFailedResult_ReturnsTrueAndReportsMappedErrorOnce()
    {
        var error = new Error("Match.InvalidWinner", "Winner must be one of the match participants.",
            new Dictionary<string, object?> { ["MatchId"] = 3 });

        bool reported = _context.TryReportError(Result.Failure(error));

        Assert.True(reported);
        _context.Received(1).ReportError(Arg.Is<IError>(e =>
            e.Code == "Match.InvalidWinner"
            && e.Message == "Winner must be one of the match participants."
            && (int)e.Extensions!["MatchId"]! == 3));
    }

    [Fact]
    public void TryReportError_WithFailedGenericResult_ReturnsTrueAndReportsError()
    {
        bool reported = _context.TryReportError(Result<string>.Failure(new Error("a", "m")));

        Assert.True(reported);
        _context.Received(1).ReportError(Arg.Is<IError>(e => e.Code == "a"));
    }

    [Fact]
    public void TryReportError_WithValidationError_ReportsEachInnerErrorInOrder()
    {
        var validation = new ValidationError([new Error("a", "first"), new Error("b", "second")]);

        bool reported = _context.TryReportError(Result.Failure(validation));

        Assert.True(reported);
        var codes = _context.ReceivedCalls()
            .Where(call => call.GetMethodInfo().Name == nameof(IResolverContext.ReportError))
            .Select(call => ((IError)call.GetArguments()[0]!).Code)
            .ToList();
        Assert.Equal(["a", "b"], codes);
    }

    [Fact]
    public void TryReportError_WithNullResult_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => _context.TryReportError((Result)null!));
    }

    [Fact]
    public void TryReportError_WithIError_StillReportsIt()
    {
        IError error = ErrorBuilder.New().SetMessage("m").SetCode("c").Build();

        bool reported = _context.TryReportError(error);

        Assert.True(reported);
        _context.Received(1).ReportError(error);
    }

    [Fact]
    public void TryReportError_WithNullIError_ReturnsFalse()
    {
        bool reported = _context.TryReportError((IError?)null);

        Assert.False(reported);
        _context.DidNotReceiveWithAnyArgs().ReportError(default(IError)!);
    }
}
