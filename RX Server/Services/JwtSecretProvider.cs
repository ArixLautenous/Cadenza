using Microsoft.IdentityModel.Tokens;
using System.Security.Cryptography;
using System.Text;

namespace RX_Server.Services
{
    public sealed class JwtSecretProvider
    {
        private static readonly string[] PlaceholderTokens =
        {
            "your_",
            "replace-with",
            "change-me",
            "<"
        };

        public SymmetricSecurityKey SigningKey { get; }
        public bool IsEphemeralDevelopmentKey { get; }

        private JwtSecretProvider(SymmetricSecurityKey signingKey, bool isEphemeralDevelopmentKey)
        {
            SigningKey = signingKey;
            IsEphemeralDevelopmentKey = isEphemeralDevelopmentKey;
        }

        public static JwtSecretProvider Create(IConfiguration configuration, IHostEnvironment environment)
        {
            var envKey = Environment.GetEnvironmentVariable("JWT_KEY");
            var configKey = configuration["Jwt:Key"];
            var rawKey = !string.IsNullOrWhiteSpace(envKey) ? envKey : configKey;

            if (IsValidKey(rawKey))
            {
                return new JwtSecretProvider(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(rawKey!.Trim())),
                    isEphemeralDevelopmentKey: false);
            }

            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException(
                    "JWT_KEY (minimum 32 characters) must be configured via environment variables or .env in Production.");
            }

            // Generate an ephemeral cryptographically random key in memory for local Development only.
            var randomBytes = RandomNumberGenerator.GetBytes(48);
            var ephemeralSecret = Convert.ToBase64String(randomBytes);
            return new JwtSecretProvider(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(ephemeralSecret)),
                isEphemeralDevelopmentKey: true);
        }

        private static bool IsValidKey(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            var trimmed = value.Trim();
            if (Encoding.UTF8.GetByteCount(trimmed) < 32)
                return false;

            foreach (var token in PlaceholderTokens)
            {
                if (trimmed.Contains(token, StringComparison.OrdinalIgnoreCase))
                    return false;
            }

            return true;
        }
    }
}
