using Caas.Domain.Entities;

namespace Caas.Abstractions.Auth;

public interface IAccessTokenGenerator
{
    AccessToken Generate(ApplicationUser user);
}

public sealed record AccessToken(string Value, DateTime ExpiresAt);
