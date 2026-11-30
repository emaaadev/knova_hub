using Google.Apis.Auth;
using KnovaHub.ApplicationLayer.Contract;
using KnovaHub.DomainLayer.Exceptions;

namespace KnovaHub.API.Services;

public class GoogleTokenValidator : IGoogleTokenValidator
{
    private readonly IConfiguration _configuration;

    public GoogleTokenValidator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<string> ValidateAsync(string idToken)
    {
        var clientId = _configuration["Google:ClientId"];

        if (string.IsNullOrWhiteSpace(clientId))
        {
            throw new InvalidOperationException(
                "No se ha configurado el Client ID de Google.");
        }

        if (string.IsNullOrWhiteSpace(idToken))
            throw new InvalidCredentialsException();

        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings
            {
                Audience = new[] { clientId }
            };

            var payload = await GoogleJsonWebSignature
                .ValidateAsync(idToken, settings);

            if (!payload.EmailVerified ||
                string.IsNullOrWhiteSpace(payload.Email))
            {
                throw new InvalidCredentialsException();
            }

            return payload.Email.Trim().ToLowerInvariant();
        }
        catch (InvalidJwtException)
        {
            throw new InvalidCredentialsException();
        }
    }
}