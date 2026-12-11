using TournamentAPI.Data.Models;
using TournamentAPI.Users;

namespace TournamentAPI.UnitTests.Validations;

public class UserValidationsTests
{
    [Fact]
    public void ValidateUserExists_WhenUserIsNull_Fails()
    {
        var result = UserValidations.ValidateUserExists(null, 1);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrorCodes.UserNotFound, result.Error.Code);
    }

    [Fact]
    public void ValidateUserExists_WhenUserExists_Succeeds()
    {
        var user = new ApplicationUser { Id = 1 };

        var result = UserValidations.ValidateUserExists(user, 1);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void ValidateUserExists_WhenExistsFlagIsFalse_FailsWithRequestedUserId()
    {
        var result = UserValidations.ValidateUserExists(false, 7);

        Assert.True(result.IsFailure);
        Assert.Equal(UserErrorCodes.UserNotFound, result.Error.Code);
        Assert.Equal(7, result.Error.Extensions["UserId"]);
    }

    [Fact]
    public void ValidateUserExists_WhenExistsFlagIsTrue_Succeeds()
    {
        var result = UserValidations.ValidateUserExists(true, 7);

        Assert.True(result.IsSuccess);
    }
}
