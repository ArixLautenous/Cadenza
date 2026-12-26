using RX_Server.Entities;
using Shared.DTOs;

namespace RX_Server.Services
{
    public static class MediaUrlHelper
    {
        private static string? _webRootPath;
        private static Func<bool>? _isCloudStorageOnline;

        public static void Configure(string webRootPath, Func<bool> isCloudStorageOnline)
        {
            _webRootPath = webRootPath;
            _isCloudStorageOnline = isCloudStorageOnline;
        }

        public static string? TryMapSupabaseUrlToLocalRelativePath(string url)
        {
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

            if (objectPath.StartsWith("covers/", StringComparison.OrdinalIgnoreCase))
                return "Images/covers/" + objectPath["covers/".Length..];

            if (objectPath.StartsWith("avatars/", StringComparison.OrdinalIgnoreCase))
                return "Images/avatars/" + objectPath["avatars/".Length..];

            if (bucket.EndsWith("stems", StringComparison.OrdinalIgnoreCase))
                return "Audio/separated/" + objectPath;

            return null;
        }

        public static string GetBaseUrl(HttpRequest request)
            => $"{request.Scheme}://{request.Host}";

        public static string ResolveAssetUrl(HttpRequest request, string? pathOrUrl, string defaultFolder)
        {
            if (string.IsNullOrWhiteSpace(pathOrUrl)) return string.Empty;
            var trimmed = pathOrUrl.Trim().Replace("\\", "/");
            if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                if (_isCloudStorageOnline != null && !_isCloudStorageOnline() && !string.IsNullOrEmpty(_webRootPath))
                {
                    var relLocal = TryMapSupabaseUrlToLocalRelativePath(trimmed);
                    if (!string.IsNullOrEmpty(relLocal))
                    {
                        var diskPath = Path.Combine(_webRootPath, relLocal.Replace('/', Path.DirectorySeparatorChar));
                        if (File.Exists(diskPath))
                        {
                            return $"{GetBaseUrl(request)}/{relLocal}";
                        }
                    }
                }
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
