using TournamentAPI.Data.Models;
using TournamentAPI.Extensions;

namespace TournamentAPI.Users;

public static class UserValidations
{
    public static IError? ValidateUserExists(ApplicationUser? user, int userId)
       => user == null ? UserErrors.UserNotFound(userId).ToGraphQLErrors().Single() : null;
}
