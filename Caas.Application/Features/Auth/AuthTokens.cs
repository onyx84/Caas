namespace Caas.Application.Features.Auth;

public sealed record AuthTokens(
    string AccessToken,
    DateTime AccessTokenExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt)
{
    public string TokenType => "Bearer";
}
