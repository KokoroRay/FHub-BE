using System.Security.Cryptography;
using System.Text;
using Identity.Application.Interfaces;

namespace Identity.Infrastructure.Security;

public sealed class TotpTwoFactorService : ITwoFactorService
{
    private const int TimeStepSeconds = 30;
    private const int Digits = 6;
    private static readonly char[] Base32Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567".ToCharArray();

    public string GenerateSecret()
    {
        var bytes = RandomNumberGenerator.GetBytes(20);
        return ToBase32String(bytes);
    }

    public string GenerateEmailOtp()
    {
        var value = RandomNumberGenerator.GetInt32(100000, 1000000);
        return value.ToString("D6");
    }

    public (string PlainOtp, string OtpHash) GeneratePasswordResetOtp()
    {
        var otp = GenerateEmailOtp();
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(otp))).ToLowerInvariant();
        return (otp, hash);
    }

    public (string PlainToken, string TokenHash) GenerateChallengeToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(48);
        var plain = Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(plain))).ToLowerInvariant();
        return (plain, hash);
    }

    public bool ValidateTotpCode(string secret, string code)
    {
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(code))
            return false;

        code = code.Trim();
        if (code.Length != Digits || !int.TryParse(code, out _))
            return false;

        byte[] key;
        try
        {
            key = FromBase32String(secret);
        }
        catch
        {
            // If secret is not Base32, treat as UTF8 bytes
            key = Encoding.UTF8.GetBytes(secret);
        }

        var currentStep = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / TimeStepSeconds;

        // Check current step, -1 step, and +1 step for 30-second clock skew tolerance
        for (var step = currentStep - 1; step <= currentStep + 1; step++)
        {
            var expectedCode = ComputeTotpCode(key, step);
            if (CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(code),
                Encoding.UTF8.GetBytes(expectedCode)))
            {
                return true;
            }
        }

        return false;
    }

    private static string ComputeTotpCode(byte[] key, long step)
    {
        var stepBytes = BitConverter.GetBytes(step);
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(stepBytes);
        }

        using var hmac = new HMACSHA1(key);
        var hash = hmac.ComputeHash(stepBytes);

        var offset = hash[^1] & 0x0F;
        var binaryCode =
            ((hash[offset] & 0x7F) << 24) |
            ((hash[offset + 1] & 0xFF) << 16) |
            ((hash[offset + 2] & 0xFF) << 8) |
            (hash[offset + 3] & 0xFF);

        var otp = binaryCode % (int)Math.Pow(10, Digits);
        return otp.ToString(new string('0', Digits));
    }

    private static string ToBase32String(byte[] data)
    {
        var result = new StringBuilder((data.Length * 8 + 4) / 5);
        int buffer = 0, bitsLeft = 0;

        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bitsLeft += 8;
            while (bitsLeft >= 5)
            {
                bitsLeft -= 5;
                result.Append(Base32Chars[(buffer >> bitsLeft) & 0x1F]);
            }
        }

        if (bitsLeft > 0)
        {
            buffer <<= (5 - bitsLeft);
            result.Append(Base32Chars[buffer & 0x1F]);
        }

        return result.ToString();
    }

    private static byte[] FromBase32String(string base32)
    {
        var clean = base32.Trim().ToUpperInvariant().Replace("=", "");
        var output = new List<byte>();
        int buffer = 0, bitsLeft = 0;

        foreach (var c in clean)
        {
            var val = Array.IndexOf(Base32Chars, c);
            if (val < 0) continue;

            buffer = (buffer << 5) | val;
            bitsLeft += 5;

            if (bitsLeft >= 8)
            {
                bitsLeft -= 8;
                output.Add((byte)((buffer >> bitsLeft) & 0xFF));
            }
        }

        return output.ToArray();
    }
}
