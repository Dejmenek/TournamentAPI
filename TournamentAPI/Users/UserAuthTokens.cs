namespace TournamentAPI.Users;

public sealed record UserAuthTokens(string AccessToken, string RawRefreshToken, DateTime RefreshTokenExpires);
