using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using OAuth.Contracts.Dto;

namespace OAuth.Client;

internal static class OAuthServerMapFactory
{
    internal static OAuthMapDto Create(
        OpenIdConnectConfiguration configuration
        )
    {
        ArgumentNullException.ThrowIfNull(configuration);

        return new OAuthMapDto(
            configuration.Issuer,
            configuration.AuthorizationEndpoint,
            configuration.TokenEndpoint,
            configuration.RevocationEndpoint
            );
    }
}
