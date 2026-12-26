using Shared.DTOs;
using Shared.Enums;

namespace RX_Client_WinUI.Services
{
    public static class SessionState
    {
        public static string BaseUrl { get; set; } = "http://localhost:5158";
        public static string? Token { get; set; }
        public static UserProfileDto? Profile { get; set; }
        public static List<SongDto> Songs { get; set; } = new();
        public static List<GenreDto> Genres { get; set; } = new();
        public static List<AlbumDto> Albums { get; set; } = new();
        public static List<PlaylistDto> Playlists { get; set; } = new();
        public static List<SubscriptionPlanDto> Plans { get; set; } = new();

        public static bool AmbientGlowEnabled { get; private set; } = true;
        public static event Action? AmbientGlowChanged;

        public static void SetAmbientGlow(bool enabled)
        {
            if (AmbientGlowEnabled == enabled) return;
            AmbientGlowEnabled = enabled;
            AmbientGlowChanged?.Invoke();
        }

        public static void ToggleAmbientGlow()
        {
            AmbientGlowEnabled = !AmbientGlowEnabled;
            AmbientGlowChanged?.Invoke();
        }

        public static bool IsLoggedIn => !string.IsNullOrEmpty(Token) && Profile != null;
        public static bool IsArtist => Profile != null && (Profile.IsArtist || Profile.Role != UserRole.Listener);

        public static string BuildStreamUrl(int songId)
        {
            var encoded = Uri.EscapeDataString(Token ?? string.Empty);
            return $"{BaseUrl.TrimEnd('/')}/api/songs/{songId}/stream?access_token={encoded}";
        }

        public static string? ToLocalFallbackAssetUrl(string? url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            const string marker = "/storage/v1/object/public/";
            var idx = url.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return null;

            var tail = url[(idx + marker.Length)..];
            var qIdx = tail.IndexOf('?');
            if (qIdx >= 0) tail = tail[..qIdx];

            var slashIdx = tail.IndexOf('/');
            if (slashIdx <= 0 || slashIdx >= tail.Length - 1) return null;

            var bucket = tail[..slashIdx];
            var objectPath = tail[(slashIdx + 1)..].TrimStart('/');
            var root = BaseUrl.TrimEnd('/');

            if (objectPath.StartsWith("covers/", StringComparison.OrdinalIgnoreCase))
                return $"{root}/Images/covers/{objectPath["covers/".Length..]}";

            if (objectPath.StartsWith("avatars/", StringComparison.OrdinalIgnoreCase))
                return $"{root}/Images/avatars/{objectPath["avatars/".Length..]}";

            if (bucket.Contains("stems", StringComparison.OrdinalIgnoreCase))
                return $"{root}/Audio/separated/{objectPath}";

            return null;
        }

        public static void Clear()
        {
            Token = null;
            Profile = null;
            Playlists.Clear();
        }
    }
}
