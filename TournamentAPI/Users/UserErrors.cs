using TournamentAPI.Common;
using Error = TournamentAPI.Common.Error;

namespace TournamentAPI.Users;

public static class UserErrors
{
    public static Error UserNotFound(int userId) =>
        new(
            UserErrorCodes.UserNotFound,
            "The specified user was not found.",
            new Dictionary<string, object?>
            {
                ["UserId"] = userId
            });

    public static Error InvalidCredentials() =>
        new(
            UserErrorCodes.InvalidCredentials,
            "The provided credentials are invalid.");

    public static IError RegistrationFailed(string[] errors) =>
        ErrorBuilder.New()
            .SetMessage("User registration failed.")
            .SetCode(UserErrorCodes.RegistrationFailed)
            .SetExtension("Errors", errors)
            .Build();

    public static Error RefreshTokenExpired() =>
        new(
            UserErrorCodes.RefreshTokenExpired,
            "The refresh token has expired.");

    public static Error RefreshTokenInvalid() =>
        new(
            UserErrorCodes.RefreshTokenInvalid,
            "The refresh token is invalid.");

    public static Error RefreshTokenConflict() =>
        new(
            UserErrorCodes.RefreshTokenConflict,
            "The refresh token was already used to obtain a new token. Please try refreshing again.");

    public static Error RefreshTokenReused() =>
        new(
            UserErrorCodes.RefreshTokenReused,
            "This refresh token has already been used. All active sessions have been revoked as a precaution.");

    public static IError UnableToSetRefreshTokenCookie() =>
        ErrorBuilder.New()
            .SetMessage("Unable to set refresh token cookie.")
            .SetCode(UserErrorCodes.UnableToSetRefreshTokenCookie)
            .Build();

    public static IError HttpContextUnavailable() =>
        ErrorBuilder.New()
            .SetMessage("Unable to process the request because no HTTP context is available.")
            .SetCode(UserErrorCodes.HttpContextUnavailable)
            .Build();

    public static Error AccountLockedOut =>
        new(
            UserErrorCodes.AccountLockedOut,
            "The account is locked out due to multiple failed login attempts.");
}
