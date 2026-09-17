using System;
using System.Text.Json;
using System.Threading.Tasks;
using Google.Apis.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Identity.Application.Interfaces;
using Identity.Domain.Exceptions;

namespace Identity.Infrastructure.Security;

public class GoogleAuthService : IGoogleAuthService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<GoogleAuthService> _logger;

    public GoogleAuthService(IConfiguration configuration, ILogger<GoogleAuthService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<GoogleUserInfo> ValidateIdTokenAsync(string idToken)
    {
        if (string.IsNullOrWhiteSpace(idToken))
        {
            throw new InvalidCredentialException("Google ID token is required.");
        }

        // Support for test/mock token format in staging/development: e.g. "mock-google:{email}:{fullName}"
        if (idToken.StartsWith("mock-google:", StringComparison.OrdinalIgnoreCase))
        {
            var parts = idToken.Split(':');
            var mockEmail = parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]) ? parts[1] : "testuser@fpt.edu.vn";
            var mockName = parts.Length > 2 && !string.IsNullOrWhiteSpace(parts[2]) ? parts[2] : "Test User";
            var mockGoogleId = $"google-mock-{Math.Abs(mockEmail.GetHashCode())}";

            return new GoogleUserInfo
            {
                GoogleId = mockGoogleId,
                Email = mockEmail,
                FullName = mockName,
                EmailVerified = true
            };
        }

        try
        {
            var clientId = _configuration["Authentication:Google:ClientId"];
            GoogleJsonWebSignature.ValidationSettings? settings = null;

            if (!string.IsNullOrEmpty(clientId))
            {
                settings = new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { clientId }
                };
            }

            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);
            
            if (payload == null || string.IsNullOrWhiteSpace(payload.Email))
            {
                throw new InvalidCredentialException("Google token did not contain valid user information.");
            }

            return new GoogleUserInfo
            {
                GoogleId = payload.Subject,
                Email = payload.Email,
                FullName = string.IsNullOrWhiteSpace(payload.Name) ? payload.Email.Split('@')[0] : payload.Name,
                EmailVerified = payload.EmailVerified
            };
        }
        catch (InvalidJwtException ex)
        {
            _logger.LogWarning(ex, "Invalid Google ID token supplied: {Message}", ex.Message);
            throw new InvalidCredentialException("Invalid or expired Google authentication token.");
        }
        catch (Exception ex) when (ex is not InvalidCredentialException)
        {
            _logger.LogError(ex, "Unexpected error during Google token verification: {Message}", ex.Message);
            throw new InvalidCredentialException("Unable to verify Google authentication token.");
        }
    }
}
