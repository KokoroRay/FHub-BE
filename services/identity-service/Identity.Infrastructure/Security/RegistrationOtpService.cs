using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Identity.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace Identity.Infrastructure.Security;

public sealed class InMemoryRegistrationOtpService : IRegistrationOtpService
{
    private readonly ConcurrentDictionary<string, RegistrationOtpEntry> _store = new(StringComparer.OrdinalIgnoreCase);
    private readonly ILogger<InMemoryRegistrationOtpService> _logger;

    public InMemoryRegistrationOtpService(ILogger<InMemoryRegistrationOtpService> logger)
    {
        _logger = logger;
    }

    public void StoreOtp(string email, string plainOtp, string otpHash, TimeSpan? expiry = null)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();
        var expiresAt = DateTime.UtcNow.Add(expiry ?? TimeSpan.FromMinutes(10));

        var entry = new RegistrationOtpEntry
        {
            Email = normalizedEmail,
            PlainOtp = plainOtp,
            OtpHash = otpHash,
            ExpiresAt = expiresAt,
            FailedAttempts = 0
        };

        _store[normalizedEmail] = entry;
        _logger.LogInformation("[RegistrationOtp] Stored registration OTP for email: {Email}, expires at {ExpiresAt}", normalizedEmail, expiresAt);
    }

    public bool ValidateAndConsumeOtp(string email, string otpCode)
    {
        if (string.IsNullOrWhiteSpace(otpCode)) return false;

        var normalizedEmail = email.Trim().ToUpperInvariant();
        if (!_store.TryGetValue(normalizedEmail, out var entry))
        {
            _logger.LogWarning("[RegistrationOtp] No active OTP found for {Email}", normalizedEmail);
            return false;
        }

        if (DateTime.UtcNow > entry.ExpiresAt)
        {
            _store.TryRemove(normalizedEmail, out _);
            _logger.LogWarning("[RegistrationOtp] OTP for {Email} expired at {ExpiresAt}", normalizedEmail, entry.ExpiresAt);
            return false;
        }

        if (entry.FailedAttempts >= 5)
        {
            _store.TryRemove(normalizedEmail, out _);
            _logger.LogWarning("[RegistrationOtp] Max failed attempts exceeded for {Email}. OTP invalidated.", normalizedEmail);
            return false;
        }

        var incomingHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(otpCode.Trim()))).ToLowerInvariant();
        var isValid = string.Equals(entry.PlainOtp, otpCode.Trim(), StringComparison.Ordinal)
            || string.Equals(entry.OtpHash, incomingHash, StringComparison.OrdinalIgnoreCase);

        if (isValid)
        {
            _store.TryRemove(normalizedEmail, out _);
            _logger.LogInformation("[RegistrationOtp] OTP validated and consumed successfully for {Email}", normalizedEmail);
            return true;
        }

        entry.FailedAttempts++;
        _logger.LogWarning("[RegistrationOtp] Invalid OTP attempt {Attempts}/5 for {Email}", entry.FailedAttempts, normalizedEmail);
        return false;
    }

    public bool HasActiveOtp(string email)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();
        if (_store.TryGetValue(normalizedEmail, out var entry))
        {
            if (DateTime.UtcNow <= entry.ExpiresAt)
            {
                return true;
            }
            _store.TryRemove(normalizedEmail, out _);
        }
        return false;
    }

    private sealed class RegistrationOtpEntry
    {
        public string Email { get; init; } = string.Empty;
        public string PlainOtp { get; init; } = string.Empty;
        public string OtpHash { get; init; } = string.Empty;
        public DateTime ExpiresAt { get; init; }
        public int FailedAttempts { get; set; }
    }
}
