using RX_Server.Entities;
using Shared.DTOs;

namespace RX_Server.Services
{
    public static class MediaUrlHelper
    {
        public static string GetBaseUrl(HttpRequest request)
            => $"{request.Scheme}://{request.Host}";

        public static string ResolveAssetUrl(HttpRequest request, string? pathOrUrl, string defaultFolder)
        {
            if (string.IsNullOrWhiteSpace(pathOrUrl)) return string.Empty;
            var trimmed = pathOrUrl.Trim().Replace("\\", "/");
            if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed;
            }

            var baseUrl = GetBaseUrl(request);
            if (trimmed.Contains("wwwroot/", StringComparison.OrdinalIgnoreCase))
            {
                var idx = trimmed.IndexOf("wwwroot/", StringComparison.OrdinalIgnoreCase);
                trimmed = trimmed[(idx + 8)..];
            }

            if (trimmed.Contains('/'))
            {
                return $"{baseUrl}/{trimmed.TrimStart('/')}";
            }

            return $"{baseUrl}/{defaultFolder.Trim('/')}/{trimmed}";
        }

        public static SongDto ToSongDto(this Song s, HttpRequest request)
        {
            var cover = !string.IsNullOrWhiteSpace(s.CoverImageUrl)
                ? ResolveAssetUrl(request, s.CoverImageUrl, "Images/covers")
                : $"{GetBaseUrl(request)}/Images/covers/{s.Id}.jpg";

            return new SongDto
            {
                Id = s.Id,
                Title = s.Title,
                ArtistName = s.ArtistName,
                AlbumId = s.AlbumId,
                AlbumName = s.Album?.Title ?? "Single",
                GenreId = s.GenreId,
                GenreName = s.Genre?.Name ?? string.Empty,
                Duration = s.Duration,
                ThumbnailUrl = cover,
                IsExclusive = s.IsExclusive,
                ListenCount = s.ListenCount,
                UploadedById = s.UploadedById,
                UploadedDate = s.UploadedDate,
                Lyrics = s.Lyrics,
                InstrumentalUrl = ResolveAssetUrl(request, s.InstrumentUrl, "Audio/separated"),
                VocalUrl = ResolveAssetUrl(request, s.VocalUrl, "Audio/separated")
            };
        }
    }
}
