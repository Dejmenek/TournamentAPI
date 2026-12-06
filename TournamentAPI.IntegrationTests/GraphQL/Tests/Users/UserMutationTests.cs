using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TournamentAPI.Data.Models;
using TournamentAPI.Shared.Extensions;
using TournamentAPI.Shared.Models;
using TournamentAPI.Users;

namespace TournamentAPI.IntegrationTests.GraphQL.Tests.Users;
public class UserMutationTests : BaseIntegrationTest
{
    public UserMutationTests(IntegrationTestWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task RegisterUser_CreatesNewUser()
    {
        // Arrange
        var email = "test@example.com";
        var userName = "TestUser";
        var password = "Password123!";

        // Act
        using var client = CreateClient();

        var response = await client.ExecuteMutationAsync<RegisterResponse>(
            Shared.MutationExamples.Mutations.Users.RegisterUser,
            new
            {
                input = new
                {
                    email = email,
                    password = password,
                    userName = userName
                }
            });

        // Assert
        Assert.NotNull(response.Data);
        Assert.True(response.Data.RegisterUser.Boolean);

        var user = await DbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email);
        Assert.NotNull(user);
        Assert.Equal(userName, user.UserName);
    }

    [Fact]
    public async Task RegisterUser_ReturnsEmailError_WhenEmailAlreadyExists()
    {
        // Arrange
        var email = "alice@example.com";
        var userName = "TestUser";
        var password = "Password123!";

        // Act
        using var client = CreateClient();

        var emailAlreadyExistsResponse = await client.ExecuteMutationAsync<RegisterResponse>(
            Shared.MutationExamples.Mutations.Users.RegisterUser,
            new
            {
                input = new
                {
                    email = email,
                    password = password,
                    userName = userName
                }
            });

        // Assert
        Assert.True(emailAlreadyExistsResponse.HasErrors);
        Assert.NotNull(emailAlreadyExistsResponse.Data);
        Assert.NotNull(emailAlreadyExistsResponse.Data.RegisterUser);
        Assert.Null(emailAlreadyExistsResponse.Data.RegisterUser.Boolean);
        Assert.NotNull(emailAlreadyExistsResponse.Errors);

        var error = emailAlreadyExistsResponse.Errors.First();
        Assert.NotNull(error);
        Assert.NotNull(error.Extensions);
        Assert.True(error.Extensions.ContainsKey("code"));
        Assert.NotNull(error.Message);

        var expectedError = UserErrors.RegistrationFailed(["Email 'alice@example.com' is already taken."]);
        Assert.Equal(expectedError.Code, error.Extensions["code"]?.ToString());
        Assert.Equal(expectedError.Message, error.Message);
        Assert.NotNull(error.Extensions["Errors"]);

        var errorsArray = error.GetErrorsArray();
        Assert.Contains("Email 'alice@example.com' is already taken.", errorsArray);
    }

    [Fact]
    public async Task RegisterUser_ReturnsPasswordError_WhenPasswordIsWeak()
    {
        // Arrange
        var email = "alice@example.com";
        var userName = "TestUser";
        var password = "weak";

        // Act
        using var client = CreateClient();

        var weakPasswordResponse = await client.ExecuteMutationAsync<RegisterResponse>(
            Shared.MutationExamples.Mutations.Users.RegisterUser,
            new
            {
                input = new
                {
                    email = email,
                    password = password,
                    userName = userName
                }
            });

        // Assert
        Assert.True(weakPasswordResponse.HasErrors);
        Assert.NotNull(weakPasswordResponse.Data);
        Assert.NotNull(weakPasswordResponse.Data.RegisterUser);
        Assert.Null(weakPasswordResponse.Data.RegisterUser.Boolean);
        Assert.NotNull(weakPasswordResponse.Errors);

        var error = weakPasswordResponse.Errors.First();
        Assert.NotNull(error);
        Assert.NotNull(error.Extensions);
        Assert.True(error.Extensions.ContainsKey("code"));
        Assert.NotNull(error.Message);

        var expectedError = UserErrors.RegistrationFailed([
            "Passwords must be at least 6 characters.",
            "Passwords must have at least one non alphanumeric character.",
            "Passwords must have at least one digit ('0'-'9').",
            "Passwords must have at least one uppercase ('A'-'Z')."
        ]);
        Assert.Equal(expectedError.Code, error.Extensions["code"]?.ToString());
        Assert.Equal(expectedError.Message, error.Message);
        Assert.NotNull(error.Extensions["Errors"]);

        var errorsArray = error.GetErrorsArray();
        Assert.Contains("Passwords must be at least 6 characters.", errorsArray);
        Assert.Contains("Passwords must have at least one non alphanumeric character.", errorsArray);
        Assert.Contains("Passwords must have at least one digit ('0'-'9').", errorsArray);
        Assert.Contains("Passwords must have at least one uppercase ('A'-'Z').", errorsArray);
    }

    [Fact]
    public async Task LoginUser_ReturnsToken_WhenCredentialsAreValid()
    {
        // Arrange
        var email = "alice@example.com";
        var password = "Password123!";

        // Act
        using var client = CreateClient();

        var response = await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new
            {
                input = new
                {
                    email = email,
                    password = password
                }
            });

        // Assert
        Assert.False(response.HasErrors);
        Assert.NotNull(response.Data);
        Assert.False(string.IsNullOrEmpty(response.Data.LoginUser.String));
    }

    [Fact]
    public async Task LoginUser_ReturnsError_WhenCredentialsAreInvalid()
    {
        // Arrange
        var email = "alice@example.com";
        var password = "WrongPassword!";

        // Act
        using var client = CreateClient();

        var response = await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new
            {
                input = new
                {
                    email = email,
                    password = password
                }
            });

        // Assert
        Assert.True(response.HasErrors);
        Assert.NotNull(response.Data);
        Assert.NotNull(response.Data.LoginUser);
        Assert.Null(response.Data.LoginUser.String);
        Assert.NotNull(response.Errors);

        var error = response.Errors.First();
        Assert.NotNull(error);
        Assert.NotNull(error.Extensions);
        Assert.True(error.Extensions.ContainsKey("code"));
        Assert.NotNull(error.Message);

        var expectedError = UserErrors.InvalidCredentials();
        Assert.Equal(expectedError.Code, error.Extensions["code"]?.ToString());
        Assert.Equal(expectedError.Message, error.Message);
    }

    [Fact]
    public async Task LoginUser_ReturnsInvalidCredentials_WhenEmailIsUnknown()
    {
        // Arrange
        var email = "nobody@example.com";
        var password = "Password123!";

        // Act
        using var client = CreateClient();

        var response = await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new
            {
                input = new
                {
                    email = email,
                    password = password
                }
            });

        // Assert
        Assert.True(response.HasErrors);
        Assert.NotNull(response.Data);
        Assert.NotNull(response.Data.LoginUser);
        Assert.Null(response.Data.LoginUser.String);
        Assert.NotNull(response.Errors);

        var error = Assert.Single(response.Errors);
        Assert.NotNull(error.Extensions);

        var expectedError = UserErrors.InvalidCredentials();
        Assert.Equal(expectedError.Code, error.Extensions["code"]?.ToString());
        Assert.Equal(expectedError.Message, error.Message);

        var refreshTokenCount = await DbContext.RefreshTokens.AsNoTracking().CountAsync();
        Assert.Equal(0, refreshTokenCount);
    }

    [Fact]
    public async Task LoginUser_ReturnsInvalidCredentials_ForFailedAttemptsBelowLockoutThreshold()
    {
        // Arrange
        var email = "alice@example.com";
        var maxFailedAccessAttempts = GetMaxFailedAccessAttempts();

        using var client = CreateClient();

        // Act
        for (var attempt = 1; attempt < maxFailedAccessAttempts; attempt++)
        {
            var response = await client.ExecuteMutationAsync<LoginResponse>(
                Shared.MutationExamples.Mutations.Users.LoginUser,
                new { input = new { email, password = "WrongPassword!" } });

            // Assert
            Assert.True(response.HasErrors);
            var error = response.Errors!.First();
            var expectedError = UserErrors.InvalidCredentials();
            Assert.Equal(expectedError.Code, error.Extensions!["code"]?.ToString());
        }

        var alice = await DbContext.Users.AsNoTracking().FirstAsync(u => u.Email == email);
        Assert.Equal(maxFailedAccessAttempts - 1, alice.AccessFailedCount);
        Assert.True(alice.LockoutEnd is null || alice.LockoutEnd <= DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task LoginUser_LocksOutAccount_WhenMaxFailedAttemptsReached()
    {
        // Arrange
        var email = "alice@example.com";
        var maxFailedAccessAttempts = GetMaxFailedAccessAttempts();

        using var client = CreateClient();

        // Act
        var lastResponse = await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email, password = "WrongPassword!" } });
        for (var attempt = 2; attempt <= maxFailedAccessAttempts; attempt++)
        {
            lastResponse = await client.ExecuteMutationAsync<LoginResponse>(
                Shared.MutationExamples.Mutations.Users.LoginUser,
                new { input = new { email, password = "WrongPassword!" } });
        }

        // Assert - the attempt that reaches the threshold locks the account immediately
        Assert.True(lastResponse.HasErrors);
        Assert.Null(lastResponse.Data?.LoginUser.String);

        var error = lastResponse.Errors!.First();
        var expectedError = UserErrors.AccountLockedOut;
        Assert.Equal(expectedError.Code, error.Extensions!["code"]?.ToString());
        Assert.Equal(expectedError.Message, error.Message);

        var alice = await DbContext.Users.AsNoTracking().FirstAsync(u => u.Email == email);
        Assert.NotNull(alice.LockoutEnd);
        Assert.True(alice.LockoutEnd > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task LoginUser_ReturnsLockedOutError_WhenAccountIsLockedOut_EvenWithCorrectPassword()
    {
        // Arrange
        var email = "alice@example.com";
        var correctPassword = "Password123!";
        var maxFailedAccessAttempts = GetMaxFailedAccessAttempts();

        using var client = CreateClient();

        for (var attempt = 0; attempt < maxFailedAccessAttempts; attempt++)
        {
            await client.ExecuteMutationAsync<LoginResponse>(
                Shared.MutationExamples.Mutations.Users.LoginUser,
                new { input = new { email, password = "WrongPassword!" } });
        }

        // Act
        var response = await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email, password = correctPassword } });

        // Assert
        Assert.True(response.HasErrors);
        Assert.Null(response.Data?.LoginUser.String);

        var error = response.Errors!.First();
        var expectedError = UserErrors.AccountLockedOut;
        Assert.Equal(expectedError.Code, error.Extensions!["code"]?.ToString());
        Assert.Equal(expectedError.Message, error.Message);
    }

    [Fact]
    public async Task LoginUser_ResetsFailedAccessCount_AfterSuccessfulLogin()
    {
        // Arrange
        var email = "alice@example.com";
        var correctPassword = "Password123!";

        using var client = CreateClient();

        await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email, password = "WrongPassword!" } });
        await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email, password = "WrongPassword!" } });

        var aliceAfterFailures = await DbContext.Users.AsNoTracking().FirstAsync(u => u.Email == email);
        Assert.Equal(2, aliceAfterFailures.AccessFailedCount);

        // Act
        var response = await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email, password = correctPassword } });

        // Assert
        Assert.False(response.HasErrors);
        Assert.False(string.IsNullOrEmpty(response.Data?.LoginUser.String));

        var aliceAfterSuccess = await DbContext.Users.AsNoTracking().FirstAsync(u => u.Email == email);
        Assert.Equal(0, aliceAfterSuccess.AccessFailedCount);
    }

    private int GetMaxFailedAccessAttempts()
        => Factory.Services.GetRequiredService<IOptions<IdentityOptions>>().Value.Lockout.MaxFailedAccessAttempts;

    [Fact]
    public async Task LoginUser_SetsRefreshTokenCookie()
    {
        using var client = CreateClient();

        await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email = "alice@example.com", password = "Password123!" } });

        var cookie = client.GetRefreshTokenCookie();
        Assert.NotNull(cookie);
        Assert.NotEmpty(cookie);
    }

    [Fact]
    public async Task RefreshToken_ReturnsNewAccessToken_WhenCookieIsValid()
    {
        using var client = CreateClient();

        await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email = "alice@example.com", password = "Password123!" } });

        var refreshToken = client.GetRefreshTokenCookie();
        Assert.NotNull(refreshToken);
        client.SetRefreshTokenCookie(refreshToken);

        var response = await client.ExecuteMutationAsync<RefreshTokenResponse>(
            Shared.MutationExamples.Mutations.Users.RefreshToken,
            new { });

        Assert.False(response.HasErrors);
        Assert.NotNull(response.Data?.RefreshToken?.String);
    }

    [Fact]
    public async Task RefreshToken_RotatesToken()
    {
        using var client = CreateClient();

        await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email = "alice@example.com", password = "Password123!" } });

        var originalToken = client.GetRefreshTokenCookie();
        Assert.NotNull(originalToken);
        client.SetRefreshTokenCookie(originalToken);

        await client.ExecuteMutationAsync<RefreshTokenResponse>(
            Shared.MutationExamples.Mutations.Users.RefreshToken,
            new { });

        var rotatedToken = client.GetRefreshTokenCookie();
        Assert.NotNull(rotatedToken);
        Assert.NotEqual(originalToken, rotatedToken);
    }

    [Fact]
    public async Task RefreshToken_ReturnsInvalidError_WhenCookieIsMissing()
    {
        using var client = CreateClient();

        var response = await client.ExecuteMutationAsync<RefreshTokenResponse>(
            Shared.MutationExamples.Mutations.Users.RefreshToken,
            new { });

        Assert.True(response.HasErrors);
        var error = response.Errors!.First();
        var expectedError = UserErrors.RefreshTokenInvalid();
        Assert.Equal(expectedError.Code, error.Extensions!["code"]?.ToString());
        Assert.Equal(expectedError.Message, error.Message);
    }

    [Fact]
    public async Task RefreshToken_ReturnsExpiredError_WhenTokenIsExpired()
    {
        var alice = await DbContext.Users.FirstAsync(u => u.Email == "alice@example.com");
        var rawToken = "expired-token-value";
        var hashedToken = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();
        var expiredToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = alice.Id,
            Token = hashedToken,
            Expires = DateTime.UtcNow.AddDays(-1)
        };
        DbContext.RefreshTokens.Add(expiredToken);
        await DbContext.SaveChangesAsync();

        using var client = CreateClient();
        client.SetRefreshTokenCookie(rawToken);

        var response = await client.ExecuteMutationAsync<RefreshTokenResponse>(
            Shared.MutationExamples.Mutations.Users.RefreshToken,
            new { });

        Assert.True(response.HasErrors);
        var error = response.Errors!.First();
        var expectedError = UserErrors.RefreshTokenExpired();
        Assert.Equal(expectedError.Code, error.Extensions!["code"]?.ToString());
        Assert.Equal(expectedError.Message, error.Message);
    }

    [Fact]
    public async Task RefreshToken_ReturnsConflictError_WhenRotationRaces()
    {
        using var client1 = CreateClient();
        using var client2 = CreateClient();

        await client1.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email = "alice@example.com", password = "Password123!" } });

        var sharedRefreshToken = client1.GetRefreshTokenCookie();
        Assert.NotNull(sharedRefreshToken);
        client1.SetRefreshTokenCookie(sharedRefreshToken);
        client2.SetRefreshTokenCookie(sharedRefreshToken);

        var task1 = client1.ExecuteMutationAsync<RefreshTokenResponse>(
            Shared.MutationExamples.Mutations.Users.RefreshToken, new { });
        var task2 = client2.ExecuteMutationAsync<RefreshTokenResponse>(
            Shared.MutationExamples.Mutations.Users.RefreshToken, new { });

        var results = await Task.WhenAll(task1, task2);

        var successResponse = results.FirstOrDefault(r => !r.HasErrors);
        var failureResponse = results.FirstOrDefault(r => r.HasErrors);

        Assert.NotNull(successResponse);
        Assert.NotNull(successResponse.Data?.RefreshToken?.String);
        Assert.NotNull(failureResponse);
        Assert.NotNull(failureResponse.Errors);

        var error = failureResponse.Errors!.First();
        var expectedError = UserErrors.RefreshTokenConflict();
        Assert.Equal(expectedError.Code, error.Extensions!["code"]?.ToString());
        Assert.Equal(expectedError.Message, error.Message);

        var alice = await DbContext.Users.FirstAsync(u => u.Email == "alice@example.com");
        var activeTokenCount = await DbContext.RefreshTokens
            .AsNoTracking()
            .CountAsync(r => r.UserId == alice.Id && r.Revoked == null);
        Assert.Equal(1, activeTokenCount);
    }

    [Fact]
    public async Task RefreshToken_RevokesAllActiveSessions_WhenRevokedTokenIsReused()
    {
        var alice = await DbContext.Users.FirstAsync(u => u.Email == "alice@example.com");

        var reusedRawToken = "already-rotated-token-value";
        var reusedHashedToken = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(reusedRawToken))).ToLowerInvariant();
        var revokedToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = alice.Id,
            Token = reusedHashedToken,
            Created = DateTime.UtcNow.AddMinutes(-10),
            Expires = DateTime.UtcNow.AddDays(6),
            Revoked = DateTime.UtcNow.AddMinutes(-5)
        };

        var otherActiveToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = alice.Id,
            Token = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("legit-active-session"))).ToLowerInvariant(),
            Created = DateTime.UtcNow.AddMinutes(-5),
            Expires = DateTime.UtcNow.AddDays(7)
        };

        DbContext.RefreshTokens.AddRange(revokedToken, otherActiveToken);
        await DbContext.SaveChangesAsync();

        using var client = CreateClient();
        client.SetRefreshTokenCookie(reusedRawToken);

        var response = await client.ExecuteMutationAsync<RefreshTokenResponse>(
            Shared.MutationExamples.Mutations.Users.RefreshToken, new { });

        Assert.True(response.HasErrors);
        var error = response.Errors!.First();
        var expectedError = UserErrors.RefreshTokenReused();
        Assert.Equal(expectedError.Code, error.Extensions!["code"]?.ToString());
        Assert.Equal(expectedError.Message, error.Message);

        var activeTokenCount = await DbContext.RefreshTokens
            .AsNoTracking()
            .CountAsync(r => r.UserId == alice.Id && r.Revoked == null);
        Assert.Equal(0, activeTokenCount);
    }

    [Fact]
    public async Task LoginUser_KeepsOtherSessions_OnReLogin()
    {
        using var client = CreateClient();
        var loginVars = new { input = new { email = "alice@example.com", password = "Password123!" } };

        await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser, loginVars);

        await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser, loginVars);

        var alice = await DbContext.Users.FirstAsync(u => u.Email == "alice@example.com");
        var activeTokenCount = await DbContext.RefreshTokens
            .AsNoTracking()
            .CountAsync(r => r.UserId == alice.Id && r.Revoked == null);
        Assert.Equal(2, activeTokenCount);
    }

    [Fact]
    public async Task LogoutUser_RevokesTokenAndClearsCookie_WhenAuthenticated()
    {
        using var client = CreateClient();

        var loginResponse = await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email = "alice@example.com", password = "Password123!" } });
        client.SetAuthToken(loginResponse.Data!.LoginUser!.String!);

        var rawRefreshToken = client.GetRefreshTokenCookie();
        Assert.NotNull(rawRefreshToken);
        client.SetRefreshTokenCookie(rawRefreshToken);

        var response = await client.ExecuteMutationAsync<LogoutResponse>(
            Shared.MutationExamples.Mutations.Users.LogoutUser, new { });

        Assert.False(response.HasErrors);
        Assert.True(response.Data?.LogoutUser?.Boolean);

        var alice = await DbContext.Users.FirstAsync(u => u.Email == "alice@example.com");
        var storedToken = await DbContext.RefreshTokens
            .AsNoTracking()
            .SingleAsync(r => r.UserId == alice.Id);
        Assert.NotNull(storedToken.Revoked);
        Assert.False(storedToken.IsActive);

        var cookieAfterLogout = client.GetRefreshTokenCookie();
        Assert.NotNull(cookieAfterLogout);
        Assert.NotEqual(rawRefreshToken, cookieAfterLogout);
    }

    [Fact]
    public async Task LogoutUser_ReturnsInvalidError_WhenCookieIsMissing()
    {
        using var client = CreateClient();

        var loginResponse = await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email = "alice@example.com", password = "Password123!" } });
        client.SetAuthToken(loginResponse.Data!.LoginUser!.String!);

        var response = await client.ExecuteMutationAsync<LogoutResponse>(
            Shared.MutationExamples.Mutations.Users.LogoutUser, new { });

        Assert.True(response.HasErrors);
        var error = response.Errors!.First();
        var expectedError = UserErrors.RefreshTokenInvalid();
        Assert.Equal(expectedError.Code, error.Extensions!["code"]?.ToString());
        Assert.Equal(expectedError.Message, error.Message);
    }

    [Fact]
    public async Task LogoutUser_ReturnsInvalidError_WhenTokenAlreadyRevoked()
    {
        var alice = await DbContext.Users.FirstAsync(u => u.Email == "alice@example.com");

        var rawToken = "already-revoked-token-value";
        var hashedToken = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken))).ToLowerInvariant();
        var revokedToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = alice.Id,
            Token = hashedToken,
            Created = DateTime.UtcNow.AddMinutes(-10),
            Expires = DateTime.UtcNow.AddDays(6),
            Revoked = DateTime.UtcNow.AddMinutes(-5)
        };
        DbContext.RefreshTokens.Add(revokedToken);
        await DbContext.SaveChangesAsync();

        using var client = CreateClient();
        var loginResponse = await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email = "alice@example.com", password = "Password123!" } });
        client.SetAuthToken(loginResponse.Data!.LoginUser!.String!);
        client.SetRefreshTokenCookie(rawToken);

        var response = await client.ExecuteMutationAsync<LogoutResponse>(
            Shared.MutationExamples.Mutations.Users.LogoutUser, new { });

        Assert.True(response.HasErrors);
        var error = response.Errors!.First();
        var expectedError = UserErrors.RefreshTokenInvalid();
        Assert.Equal(expectedError.Code, error.Extensions!["code"]?.ToString());
        Assert.Equal(expectedError.Message, error.Message);
    }

    [Fact]
    public async Task LogoutUser_ReturnsError_WhenNotAuthenticated()
    {
        using var client = CreateClient();

        var response = await client.ExecuteMutationAsync<LogoutResponse>(
            Shared.MutationExamples.Mutations.Users.LogoutUser, new { });

        Assert.True(response.HasErrors);
        Assert.Null(response.Data?.LogoutUser);
    }

    [Fact]
    public async Task LogoutUser_ConcurrentRevoke_LeavesNoActiveTokens()
    {
        using var client1 = CreateClient();
        using var client2 = CreateClient();

        var loginResponse = await client1.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email = "alice@example.com", password = "Password123!" } });
        var authToken = loginResponse.Data!.LoginUser!.String!;
        client1.SetAuthToken(authToken);
        client2.SetAuthToken(authToken);

        var sharedRefreshToken = client1.GetRefreshTokenCookie();
        Assert.NotNull(sharedRefreshToken);
        client1.SetRefreshTokenCookie(sharedRefreshToken);
        client2.SetRefreshTokenCookie(sharedRefreshToken);

        var task1 = client1.ExecuteMutationAsync<LogoutResponse>(
            Shared.MutationExamples.Mutations.Users.LogoutUser, new { });
        var task2 = client2.ExecuteMutationAsync<LogoutResponse>(
            Shared.MutationExamples.Mutations.Users.LogoutUser, new { });

        var results = await Task.WhenAll(task1, task2);

        var successes = results.Where(r => !r.HasErrors).ToList();
        Assert.NotEmpty(successes);
        Assert.All(successes, r => Assert.True(r.Data?.LogoutUser?.Boolean));

        var allowedCodes = new[]
        {
            UserErrors.RefreshTokenInvalid().Code,
            UserErrors.RefreshTokenConflict().Code
        };
        Assert.All(results.Where(r => r.HasErrors), r =>
            Assert.Contains(r.Errors!.First().Extensions!["code"]?.ToString(), allowedCodes));

        var alice = await DbContext.Users.FirstAsync(u => u.Email == "alice@example.com");
        var activeTokenCount = await DbContext.RefreshTokens
            .AsNoTracking()
            .CountAsync(r => r.UserId == alice.Id && r.Revoked == null);
        Assert.Equal(0, activeTokenCount);
    }

    [Fact]
    public async Task UpdateEmailVisibility_UpdatesFlag_WhenAuthenticated()
    {
        using var client = CreateClient();

        var token = await client.ExecuteMutationAsync<LoginResponse>(
            Shared.MutationExamples.Mutations.Users.LoginUser,
            new { input = new { email = "alice@example.com", password = "Password123!" } });
        client.SetAuthToken(token.Data!.LoginUser!.String!);

        var response = await client.ExecuteMutationAsync<UpdateEmailVisibilityResponse>(
            Shared.MutationExamples.Mutations.Users.UpdateEmailVisibility,
            new { input = new { isEmailPublic = false } });

        Assert.False(response.HasErrors);
        Assert.NotNull(response.Data?.UpdateEmailVisibility?.ApplicationUser);
        Assert.False(response.Data.UpdateEmailVisibility.ApplicationUser.IsEmailPublic);

        var alice = await DbContext.Users.AsNoTracking().FirstAsync(u => u.Email == "alice@example.com");
        Assert.False(alice.IsEmailPublic);
    }

    [Fact]
    public async Task UpdateEmailVisibility_ReturnsError_WhenNotAuthenticated()
    {
        using var client = CreateClient();

        var response = await client.ExecuteMutationAsync<UpdateEmailVisibilityResponse>(
            Shared.MutationExamples.Mutations.Users.UpdateEmailVisibility,
            new { input = new { isEmailPublic = false } });

        Assert.True(response.HasErrors);
        Assert.Null(response.Data?.UpdateEmailVisibility);
    }
}
