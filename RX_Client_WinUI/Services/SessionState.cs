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

        public static void Clear()
        {
            Token = null;
            Profile = null;
            Playlists.Clear();
        }
    }
}
