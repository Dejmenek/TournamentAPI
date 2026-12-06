using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TournamentAPI.Data;
using TournamentAPI.Data.Models;
using TournamentAPI.Metrics;
using TournamentAPI.Services;

namespace TournamentAPI.Users;

public class UserAuthService(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    JwtService jwtService,
    UserMetrics userMetrics,
    ILogger<UserAuthService> logger)
{
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

    public async Task<UserAuthOutcome<ApplicationUser>> CheckCredentialsAsync(string email, string password)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            userMetrics.LoginFailed();
            logger.LogWarning("Login failed: no account found for the given email");
            return UserAuthOutcome.Failure<ApplicationUser>(UserErrors.InvalidCredentials(), null);
        }

        var canSignIn = await signInManager.CheckPasswordSignInAsync(user, password, true);

        if (canSignIn.IsLockedOut)
        {
            userMetrics.LoginFailed();
            logger.LogWarning("Login failed: account {UserId} is locked out", user.Id);
            return UserAuthOutcome.Failure<ApplicationUser>(UserErrors.AccountLockedOut, user.Id);
        }

        if (!canSignIn.Succeeded)
        {
            userMetrics.LoginFailed();
            logger.LogWarning("Login failed: invalid credentials for account {UserId}", user.Id);
            return UserAuthOutcome.Failure<ApplicationUser>(UserErrors.InvalidCredentials(), user.Id);
        }

        return UserAuthOutcome.Success(user, user.Id);
    }

    public async Task<UserAuthTokens> IssueLoginTokensAsync(ApplicationUser user, CancellationToken token)
    {
        var accessToken = jwtService.CreateToken(user);
        var (refreshToken, rawRefreshToken) = CreateRefreshToken(user.Id);

        context.RefreshTokens.Add(refreshToken);
        await context.SaveChangesAsync(token);

        userMetrics.LoginSucceeded();

        return new UserAuthTokens(accessToken, rawRefreshToken, refreshToken.Expires);
    }

    public async Task<UserAuthOutcome<UserAuthTokens>> RefreshAsync(string? rawCookieToken, CancellationToken token)
    {
        var existingToken = await FindByRawTokenAsync(rawCookieToken, token);

        if (existingToken is null)
        {
            userMetrics.RefreshTokenFailed("not_found");
            return UserAuthOutcome.Failure<UserAuthTokens>(UserErrors.RefreshTokenInvalid(), null);
        }

        var userId = existingToken.UserId;

        if (!existingToken.IsActive)
        {
            if (existingToken.Revoked is not null)
            {
                await RevokeAllActiveTokensAsync(userId, token);
                userMetrics.RefreshTokenFailed("reused");
                logger.LogWarning(
                    "Refresh token theft detected for user {UserId}: a revoked token was reused, all active tokens have been revoked",
                    userId);
                return UserAuthOutcome.Failure<UserAuthTokens>(UserErrors.RefreshTokenReused(), userId);
            }

            userMetrics.RefreshTokenFailed("expired");
            return UserAuthOutcome.Failure<UserAuthTokens>(UserErrors.RefreshTokenExpired(), userId);
        }

        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, token);
        if (user is null)
        {
            userMetrics.RefreshTokenFailed("user_not_found");
            return UserAuthOutcome.Failure<UserAuthTokens>(UserErrors.UserNotFound(userId), userId);
        }

        var (newRefreshToken, rawRefreshToken) = CreateRefreshToken(user.Id);

        existingToken.Revoked = DateTime.UtcNow;
        existingToken.ReplacedByToken = newRefreshToken.Token;
        context.RefreshTokens.Add(newRefreshToken);

        try
        {
            await context.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException)
        {
            userMetrics.RefreshTokenFailed("conflict");
            return UserAuthOutcome.Failure<UserAuthTokens>(UserErrors.RefreshTokenConflict(), userId);
        }

        var accessToken = jwtService.CreateToken(user);

        return UserAuthOutcome.Success(
            new UserAuthTokens(accessToken, rawRefreshToken, newRefreshToken.Expires),
            userId);
    }

    public async Task<UserAuthOutcome<bool>> LogoutAsync(string? rawCookieToken, CancellationToken token)
    {
        var existingToken = await FindByRawTokenAsync(rawCookieToken, token);

        if (existingToken is null || !existingToken.IsActive)
        {
            return UserAuthOutcome.Failure<bool>(UserErrors.RefreshTokenInvalid(), null);
        }

        var userId = existingToken.UserId;

        existingToken.Revoked = DateTime.UtcNow;

        try
        {
            await context.SaveChangesAsync(token);
        }
        catch (DbUpdateConcurrencyException)
        {
            await context.Entry(existingToken).ReloadAsync(token);

            if (existingToken.IsActive)
            {
                return UserAuthOutcome.Failure<bool>(UserErrors.RefreshTokenConflict(), userId);
            }
        }

        return UserAuthOutcome.Success(true, userId);
    }

    private Task<RefreshToken?> FindByRawTokenAsync(string? rawCookieToken, CancellationToken token)
    {
        var hashedCookieToken = jwtService.HashRefreshToken(rawCookieToken ?? string.Empty);

        return context.RefreshTokens.FirstOrDefaultAsync(r => r.Token == hashedCookieToken, token);
    }

    private (RefreshToken Entity, string Raw) CreateRefreshToken(int userId)
    {
        var created = jwtService.CreateRefreshToken();
        var now = DateTime.UtcNow;

        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Token = created.Hashed,
            Created = now,
            Expires = now.Add(RefreshTokenLifetime)
        };

        return (refreshToken, created.Raw);
    }

    private async Task RevokeAllActiveTokensAsync(int userId, CancellationToken token)
    {
        var activeTokens = await context.RefreshTokens
            .Where(t => t.UserId == userId && t.Revoked == null)
            .ToListAsync(token);

        foreach (var activeToken in activeTokens)
        {
            activeToken.Revoked = DateTime.UtcNow;
        }

        await context.SaveChangesAsync(token);
    }
}
