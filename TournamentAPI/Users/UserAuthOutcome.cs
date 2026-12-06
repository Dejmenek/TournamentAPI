using Error = TournamentAPI.Common.Error;

namespace TournamentAPI.Users;

public sealed record UserAuthOutcome<T>(Common.Result<T> Result, int? UserId);

public static class UserAuthOutcome
{
    public static UserAuthOutcome<T> Success<T>(T value, int userId) =>
        new(Common.Result<T>.Success(value), userId);

    public static UserAuthOutcome<T> Failure<T>(Error error, int? userId) =>
        new(Common.Result<T>.Failure(error), userId);
}
