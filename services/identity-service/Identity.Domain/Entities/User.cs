using System;
using System.Collections.Generic;

namespace Identity.Domain.Entities;

public class User
{
    public long UserId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string NormalizedEmail { get; set; } = string.Empty;
    public string? PasswordHash { get; set; }
    public string? StudentCode { get; set; }
    public DateTime? EmailVerifiedAt { get; set; }
    public string AcademicStatus { get; set; } = "STUDYING";
    public string VerificationStatus { get; set; } = "UNVERIFIED";
    public string? VerificationMethod { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public bool TwoFactorEnabled { get; set; } = false;
    public string? TwoFactorMethod { get; set; }
    public string? TwoFactorSecretEncrypted { get; set; }
    public int FailedLoginCount { get; set; } = 0;
    public DateTime? LockedUntil { get; set; }
    public string AccountStatus { get; set; } = "PENDING";

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public string UserType { get; set; } = "STUDENT";
    public int TokenVersion { get; set; } = 0;
    public DateTime? PasswordChangedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<ExternalLogin> ExternalLogins { get; set; } = new List<ExternalLogin>();
    public virtual ICollection<AccountDevice> AccountDevices { get; set; } = new List<AccountDevice>();
    public virtual ICollection<AccountSession> AccountSessions { get; set; } = new List<AccountSession>();
    public virtual ICollection<AuthToken> AuthTokens { get; set; } = new List<AuthToken>();
    public virtual ICollection<LoginAttempt> LoginAttempts { get; set; } = new List<LoginAttempt>();
    public virtual ICollection<AccountStatusHistory> AccountStatusHistories { get; set; } = new List<AccountStatusHistory>();

    // Backward compatibility aliases
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual ICollection<AccountDevice> UserDevices => AccountDevices;

    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public virtual ICollection<AccountSession> UserSessions => AccountSessions;

    public bool IsLockedOut() => LockedUntil.HasValue && LockedUntil.Value > DateTime.UtcNow;

    public void RecordFailedLogin(int maxFailedAttempts = 5, int lockoutMinutes = 15)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= maxFailedAttempts)
        {
            LockedUntil = DateTime.UtcNow.AddMinutes(lockoutMinutes);
        }
        UpdatedAt = DateTime.UtcNow;
    }

    public void ResetFailedLogin()
    {
        FailedLoginCount = 0;
        LockedUntil = null;
        UpdatedAt = DateTime.UtcNow;
    }

    public bool IsActive() => AccountStatus == Constants.AccountStatusConstants.Active && DeletedAt == null;

    public bool IsAlumni() => string.Equals(UserType, "ALUMNI", StringComparison.OrdinalIgnoreCase);

    public void DetermineAlumniStatus(int graduatedCohortThreshold = 15)
    {
        var code = StudentCode;
        if (string.IsNullOrWhiteSpace(code) && !string.IsNullOrWhiteSpace(Email))
        {
            var prefix = Email.Split('@')[0];
            code = prefix;
        }

        if (!string.IsNullOrWhiteSpace(code))
        {
            // Match standard FPT student code pattern (e.g., HE163421, SE140001)
            var match = System.Text.RegularExpressions.Regex.Match(code, @"^[A-Za-z]{2}(\d{2})\d+$");
            if (!match.Success)
            {
                // Fallback for email prefixes containing student codes (e.g., anhntkhe140001)
                match = System.Text.RegularExpressions.Regex.Match(code, @"[A-Za-z]+(1[0-9]|2[0-9])\d{4}");
            }

            if (match.Success && int.TryParse(match.Groups[1].Value, out var cohort))
            {
                if (cohort >= 10 && cohort <= graduatedCohortThreshold)
                {
                    UserType = "ALUMNI";
                    return;
                }
                else
                {
                    UserType = "STUDENT";
                    return;
                }
            }
        }

        UserType = "STUDENT";
    }
}
