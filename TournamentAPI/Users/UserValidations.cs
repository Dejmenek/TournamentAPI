using TournamentAPI.Common;
using TournamentAPI.Data.Models;

namespace TournamentAPI.Users;

public static class UserValidations
{
    public static Result ValidateUserExists(ApplicationUser? user, int userId)
        => ValidateUserExists(user != null, userId);

    public static Result ValidateUserExists(bool exists, int userId)
        => exists
            ? Result.Success()
            : Result.Failure(UserErrors.UserNotFound(userId));
}
