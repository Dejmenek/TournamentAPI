using HotChocolate.Authorization;
using HotChocolate.Resolvers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TournamentAPI.Data;
using TournamentAPI.Data.Models;
using TournamentAPI.Extensions;
using TournamentAPI.Metrics;

namespace TournamentAPI.Users;

[MutationType]
public static partial class UserMutations
{
    [Authorize]
    public static async Task<ApplicationUser?> UpdateEmailVisibility(
        UpdateEmailVisibilityInput input,
        ClaimsPrincipal userClaims,
        ApplicationDbContext context,
        IResolverContext resolverContext,
        CancellationToken token)
    {
        var userId = userClaims.GetUserId();

        using var _ = resolverContext.PushEntityContext("User", userId);

        var user = await context.Users.FirstOrDefaultAsync(u => u.Id == userId, token);

        if (resolverContext.TryReportError(UserValidations.ValidateUserExists(user, userId)))
            return null;

        user!.IsEmailPublic = input.IsEmailPublic;

        await context.SaveChangesAsync(token);

        return user;
    }

    public static async Task<bool?> RegisterUser(
        RegisterUserInput input,
        UserManager<ApplicationUser> userManager,
        IResolverContext resolverContext,
        UserMetrics userMetrics)
    {
        var user = new ApplicationUser
        {
            UserName = input.UserName,
            Email = input.Email
        };

        var result = await userManager.CreateAsync(user, input.Password);
        if (!result.Succeeded)
        {
            resolverContext.ReportError(UserErrors.RegistrationFailed(result.Errors.Select(e => e.Description).ToArray()));
            return null;
        }

        using var _ = resolverContext.PushEntityContext("User", user.Id);
        userMetrics.UserRegistered();

        return true;
    }

    [Authorize]
    public static async Task<bool?> LogoutUser(
        SignInManager<ApplicationUser> signInManager,
        IResolverContext resolverContext,
        IHttpContextAccessor httpContextAccessor,
        UserAuthService userAuthService,
        CancellationToken token)
    {
        await signInManager.SignOutAsync();
        if (httpContextAccessor.HttpContext == null)
        {
            resolverContext.ReportError(UserErrors.HttpContextUnavailable());
            return null;
        }

        var rawCookieToken = httpContextAccessor.HttpContext.Request.Cookies["refreshToken"];
        var outcome = await userAuthService.LogoutAsync(rawCookieToken, token);

        using var _ = PushUserContext(resolverContext, outcome.UserId);

        if (resolverContext.TryReportError(outcome.Result))
            return null;

        httpContextAccessor.HttpContext.Response.ClearRefreshTokenCookie();

        return true;
    }

    public static async Task<string?> LoginUser(
        LoginUserInput input,
        IHttpContextAccessor httpContextAccessor,
        IResolverContext resolverContext,
        UserAuthService userAuthService,
        CancellationToken token)
    {
        var outcome = await userAuthService.CheckCredentialsAsync(input.Email, input.Password);

        using var _ = PushUserContext(resolverContext, outcome.UserId);

        if (resolverContext.TryReportError(outcome.Result))
            return null;

        if (httpContextAccessor.HttpContext == null)
        {
            resolverContext.ReportError(UserErrors.UnableToSetRefreshTokenCookie());
            return null;
        }

        var tokens = await userAuthService.IssueLoginTokensAsync(outcome.Result.Value, token);

        httpContextAccessor.HttpContext.Response.AppendRefreshTokenCookie(tokens.RawRefreshToken, tokens.RefreshTokenExpires);

        return tokens.AccessToken;
    }

    public static async Task<string?> RefreshToken(
        IResolverContext resolverContext,
        IHttpContextAccessor httpContextAccessor,
        UserAuthService userAuthService,
        UserMetrics userMetrics,
        CancellationToken token)
    {
        if (httpContextAccessor.HttpContext == null)
        {
            userMetrics.RefreshTokenFailed("missing_cookie");
            resolverContext.ReportError(UserErrors.UnableToSetRefreshTokenCookie());
            return null;
        }

        var rawCookieToken = httpContextAccessor.HttpContext.Request.Cookies["refreshToken"];
        var outcome = await userAuthService.RefreshAsync(rawCookieToken, token);

        using var _ = PushUserContext(resolverContext, outcome.UserId);

        if (resolverContext.TryReportError(outcome.Result))
            return null;

        var tokens = outcome.Result.Value;
        httpContextAccessor.HttpContext.Response.AppendRefreshTokenCookie(tokens.RawRefreshToken, tokens.RefreshTokenExpires);

        return tokens.AccessToken;
    }

    private static IDisposable? PushUserContext(IResolverContext resolverContext, int? userId)
        => userId is int id ? resolverContext.PushEntityContext("User", id) : null;
}
