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

    public static Error RegistrationFailed(string[] errors) =>
        new(
            UserErrorCodes.RegistrationFailed,
            "User registration failed.",
            new Dictionary<string, object?> { ["Errors"] = errors });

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

    public static Error UnableToSetRefreshTokenCookie() =>
        new(
            UserErrorCodes.UnableToSetRefreshTokenCookie,
            "Unable to set refresh token cookie.");

    public static Error HttpContextUnavailable() =>
        new(
            UserErrorCodes.HttpContextUnavailable,
            "Unable to process the request because no HTTP context is available.");

    public static Error AccountLockedOut =>
        new(
            UserErrorCodes.AccountLockedOut,
            "The account is locked out due to multiple failed login attempts.");
}
