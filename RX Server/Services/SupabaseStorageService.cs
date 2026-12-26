using Microsoft.EntityFrameworkCore;
using RX_Server.Data;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace RX_Server.Services
{
    public interface ISupabaseStorageService
    {
        bool IsConfigured { get; }
        bool IsOnline { get; }
        bool HasSupabaseUrl { get; }
        string CoversBucket { get; }
        string StemsBucket { get; }
        string AudioBucket { get; }

        Task<string?> UploadPublicAsync(string bucket, string objectPath, Stream data, string contentType, CancellationToken ct = default);
        Task<string?> UploadPublicFileAsync(string bucket, string objectPath, string localFilePath, string contentType, CancellationToken ct = default);
        Task<bool> UploadPrivateFileAsync(string bucket, string objectPath, string localFilePath, string contentType, CancellationToken ct = default);
        Task<string?> CreateSignedUrlAsync(string bucket, string objectPath, int expiresInSeconds = 600, CancellationToken ct = default);
        Task DeleteObjectsAsync(string bucket, IEnumerable<string> objectPaths, CancellationToken ct = default);
        Task<int> SyncLocalAssetsAsync(AppDbContext db, string webRootPath, CancellationToken ct = default);
    }

    public sealed class SupabaseStorageService : ISupabaseStorageService
    {
        private readonly HttpClient _http;
        private readonly ILogger<SupabaseStorageService> _logger;
        private readonly string _supabaseUrl;
        private readonly string _secretKey;
        private DateTime _offlineUntilUtc = DateTime.MinValue;

        public string CoversBucket { get; }
        public string StemsBucket { get; }
        public string AudioBucket { get; }

        public bool HasSupabaseUrl => !string.IsNullOrWhiteSpace(_supabaseUrl);
        public bool IsConfigured => HasSupabaseUrl && IsValidSecretKey(_secretKey);
        public bool IsOnline => IsConfigured && DateTime.UtcNow >= _offlineUntilUtc;

        public SupabaseStorageService(
            HttpClient http,
            IConfiguration configuration,
            ResolvedDatabaseConfig dbConfig,
            ILogger<SupabaseStorageService> logger)
        {
            _http = http;
            _http.Timeout = TimeSpan.FromSeconds(10);
            _logger = logger;

            if (dbConfig.IsFallback)
            {
                _offlineUntilUtc = DateTime.UtcNow.AddSeconds(60);
            }

            _supabaseUrl = FirstNonEmpty(
                Environment.GetEnvironmentVariable("SUPABASE_URL"),
                configuration["Supabase:Url"]).TrimEnd('/');

            _secretKey = FirstNonEmpty(
                Environment.GetEnvironmentVariable("SUPABASE_SECRET_KEY"),
                configuration["Supabase:SecretKey"]);

            CoversBucket = FirstNonEmpty(
                Environment.GetEnvironmentVariable("SUPABASE_STORAGE_COVERS_BUCKET"),
                configuration["Supabase:Storage:CoversBucket"],
                "cadenza-covers");

            StemsBucket = FirstNonEmpty(
                Environment.GetEnvironmentVariable("SUPABASE_STORAGE_STEMS_BUCKET"),
                configuration["Supabase:Storage:StemsBucket"],
                "cadenza-stems");

            AudioBucket = FirstNonEmpty(
                Environment.GetEnvironmentVariable("SUPABASE_STORAGE_AUDIO_BUCKET"),
                configuration["Supabase:Storage:AudioBucket"],
                "cadenza-audio");
        }

        public async Task<string?> UploadPublicAsync(
            string bucket,
            string objectPath,
            Stream data,
            string contentType,
            CancellationToken ct = default)
        {
            if (!IsOnline) return null;

            var normalizedPath = NormalizePath(objectPath);
            var escapedPath = EscapeObjectPath(normalizedPath);
            var url = $"{_supabaseUrl}/storage/v1/object/{Uri.EscapeDataString(bucket)}/{escapedPath}";

            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            AddAuthHeaders(req);
            req.Headers.Add("x-upsert", "true");

            using var content = new StreamContent(data);
            content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
            req.Content = content;

            try
            {
                using var res = await _http.SendAsync(req, ct);
                UpdateCircuitBreaker(res.StatusCode);
                if (!res.IsSuccessStatusCode)
                {
                    var body = await res.Content.ReadAsStringAsync(ct);
                    _logger.LogWarning("Supabase Storage public upload failed ({Status}) for {Bucket}/{Path}: {Body}",
                        (int)res.StatusCode, bucket, normalizedPath, body);
                    return null;
                }

                return $"{_supabaseUrl}/storage/v1/object/public/{Uri.EscapeDataString(bucket)}/{escapedPath}";
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TripCircuitBreaker(ex, "public upload", bucket, normalizedPath);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Supabase Storage public upload exception for {Bucket}/{Path}", bucket, normalizedPath);
                return null;
            }
        }

        public async Task<string?> UploadPublicFileAsync(
            string bucket,
            string objectPath,
            string localFilePath,
            string contentType,
            CancellationToken ct = default)
        {
            if (!IsConfigured || !File.Exists(localFilePath)) return null;
            await using var fs = new FileStream(localFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return await UploadPublicAsync(bucket, objectPath, fs, contentType, ct);
        }

        public async Task<bool> UploadPrivateFileAsync(
            string bucket,
            string objectPath,
            string localFilePath,
            string contentType,
            CancellationToken ct = default)
        {
            if (!IsOnline || !File.Exists(localFilePath)) return false;

            var normalizedPath = NormalizePath(objectPath);
            var escapedPath = EscapeObjectPath(normalizedPath);
            var url = $"{_supabaseUrl}/storage/v1/object/{Uri.EscapeDataString(bucket)}/{escapedPath}";

            try
            {
                await using var fs = new FileStream(localFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                using var req = new HttpRequestMessage(HttpMethod.Post, url);
                AddAuthHeaders(req);
                req.Headers.Add("x-upsert", "true");

                using var content = new StreamContent(fs);
                content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
                req.Content = content;

                using var res = await _http.SendAsync(req, ct);
                UpdateCircuitBreaker(res.StatusCode);
                if (!res.IsSuccessStatusCode)
                {
                    var body = await res.Content.ReadAsStringAsync(ct);
                    _logger.LogWarning("Supabase Storage private upload failed ({Status}) for {Bucket}/{Path}: {Body}",
                        (int)res.StatusCode, bucket, normalizedPath, body);
                    return false;
                }

                return true;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TripCircuitBreaker(ex, "private upload", bucket, normalizedPath);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Supabase Storage private upload exception for {Bucket}/{Path}", bucket, normalizedPath);
                return false;
            }
        }

        public async Task<string?> CreateSignedUrlAsync(
            string bucket,
            string objectPath,
            int expiresInSeconds = 600,
            CancellationToken ct = default)
        {
            if (!IsOnline) return null;

            var normalizedPath = NormalizePath(objectPath);
            var escapedPath = EscapeObjectPath(normalizedPath);
            var url = $"{_supabaseUrl}/storage/v1/object/sign/{Uri.EscapeDataString(bucket)}/{escapedPath}";

            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, url);
                AddAuthHeaders(req);
                req.Content = new StringContent(
                    JsonSerializer.Serialize(new { expiresIn = expiresInSeconds }),
                    Encoding.UTF8,
                    "application/json");

                using var res = await _http.SendAsync(req, ct);
                UpdateCircuitBreaker(res.StatusCode);
                if (res.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
                    return null;

                if (!res.IsSuccessStatusCode)
                {
                    var body = await res.Content.ReadAsStringAsync(ct);
                    _logger.LogWarning("Supabase Storage sign URL failed ({Status}) for {Bucket}/{Path}: {Body}",
                        (int)res.StatusCode, bucket, normalizedPath, body);
                    return null;
                }

                await using var stream = await res.Content.ReadAsStreamAsync(ct);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
                if (doc.RootElement.TryGetProperty("signedURL", out var prop))
                {
                    var signed = prop.GetString();
                    if (string.IsNullOrWhiteSpace(signed)) return null;
                    if (signed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                        || signed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                        return signed;
                    if (signed.StartsWith("/storage/v1", StringComparison.OrdinalIgnoreCase))
                        return $"{_supabaseUrl}{signed}";
                    return $"{_supabaseUrl}/storage/v1{(signed.StartsWith('/') ? signed : "/" + signed)}";
                }

                return null;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TripCircuitBreaker(ex, "sign URL", bucket, normalizedPath);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Supabase Storage sign URL exception for {Bucket}/{Path}", bucket, normalizedPath);
                return null;
            }
        }

        public async Task DeleteObjectsAsync(
            string bucket,
            IEnumerable<string> objectPaths,
            CancellationToken ct = default)
        {
            if (!IsOnline) return;

            var prefixes = objectPaths
                .Where(p => !string.IsNullOrWhiteSpace(p))
                .Select(NormalizePath)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (prefixes.Count == 0) return;

            var url = $"{_supabaseUrl}/storage/v1/object/{Uri.EscapeDataString(bucket)}";
            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Delete, url);
                AddAuthHeaders(req);
                req.Content = new StringContent(
                    JsonSerializer.Serialize(new { prefixes }),
                    Encoding.UTF8,
                    "application/json");

                using var res = await _http.SendAsync(req, ct);
                UpdateCircuitBreaker(res.StatusCode);
                if (!res.IsSuccessStatusCode && res.StatusCode != HttpStatusCode.NotFound)
                {
                    var body = await res.Content.ReadAsStringAsync(ct);
                    _logger.LogWarning("Supabase Storage delete failed ({Status}) in {Bucket}: {Body}",
                        (int)res.StatusCode, bucket, body);
                }
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                TripCircuitBreaker(ex, "delete", bucket, string.Join(",", prefixes.Take(3)));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Supabase Storage delete exception in {Bucket}", bucket);
            }
        }

        public async Task<int> SyncLocalAssetsAsync(AppDbContext db, string webRootPath, CancellationToken ct = default)
        {
            if (!IsConfigured) return 0;

            int synced = 0;
            var uploadedCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            var coversDir = Path.Combine(webRootPath, "Images", "covers");
            var avatarsDir = Path.Combine(webRootPath, "Images", "avatars");

            // Sync Albums
            var albums = await db.Albums.ToListAsync(ct);
            foreach (var album in albums)
            {
                if (IsAbsoluteHttpUrl(album.CoverImageUrl) || string.IsNullOrWhiteSpace(album.CoverImageUrl))
                    continue;

                var fileName = Path.GetFileName(album.CoverImageUrl.Replace("\\", "/"));
                var localPath = Path.Combine(coversDir, fileName);
                var objectKey = $"covers/{fileName}";
                var publicUrl = await UploadWithCacheAsync(CoversBucket, objectKey, localPath, uploadedCache, ct);
                if (publicUrl != null)
                {
                    album.CoverImageUrl = publicUrl;
                    synced++;
                }
            }

            // Sync Songs
            var songs = await db.Songs.ToListAsync(ct);
            foreach (var song in songs)
            {
                if (IsAbsoluteHttpUrl(song.CoverImageUrl) || string.IsNullOrWhiteSpace(song.CoverImageUrl))
                    continue;

                var fileName = Path.GetFileName(song.CoverImageUrl.Replace("\\", "/"));
                var localPath = Path.Combine(coversDir, fileName);
                var objectKey = $"covers/{fileName}";
                var publicUrl = await UploadWithCacheAsync(CoversBucket, objectKey, localPath, uploadedCache, ct);
                if (publicUrl != null)
                {
                    song.CoverImageUrl = publicUrl;
                    synced++;
                }
            }

            // Sync User Avatars
            var users = await db.Users.ToListAsync(ct);
            foreach (var user in users)
            {
                if (IsAbsoluteHttpUrl(user.ProfileImageUrl) || string.IsNullOrWhiteSpace(user.ProfileImageUrl))
                    continue;

                var fileName = Path.GetFileName(user.ProfileImageUrl.Replace("\\", "/"));
                var localPath = Path.Combine(avatarsDir, fileName);
                var objectKey = $"avatars/{fileName}";
                var publicUrl = await UploadWithCacheAsync(CoversBucket, objectKey, localPath, uploadedCache, ct);
                if (publicUrl != null)
                {
                    user.ProfileImageUrl = publicUrl;
                    synced++;
                }
            }

            if (synced > 0)
            {
                await db.SaveChangesAsync(ct);
            }

            return synced;
        }

        private async Task<string?> UploadWithCacheAsync(
            string bucket,
            string objectKey,
            string localPath,
            Dictionary<string, string> cache,
            CancellationToken ct)
        {
            if (cache.TryGetValue(objectKey, out var cached))
                return cached;

            if (!File.Exists(localPath))
                return null;

            var url = await UploadPublicFileAsync(bucket, objectKey, localPath, GuessContentType(localPath), ct);
            if (url != null)
                cache[objectKey] = url;
            return url;
        }

        private void UpdateCircuitBreaker(HttpStatusCode statusCode)
        {
            if ((int)statusCode >= 500)
            {
                _offlineUntilUtc = DateTime.UtcNow.AddSeconds(30);
            }
            else
            {
                _offlineUntilUtc = DateTime.MinValue;
            }
        }

        private void TripCircuitBreaker(Exception ex, string operation, string bucket, string path)
        {
            _offlineUntilUtc = DateTime.UtcNow.AddSeconds(30);
            _logger.LogWarning(
                "Supabase Storage unreachable during {Op} ({Bucket}/{Path}) — switching to local fallback for 30s: {Message}",
                operation, bucket, path, ex.Message);
        }

        private void AddAuthHeaders(HttpRequestMessage request)
        {
            request.Headers.Remove("apikey");
            request.Headers.Add("apikey", _secretKey);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _secretKey);
        }

        private static bool IsValidSecretKey(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return false;
            var trimmed = value.Trim();
            return !trimmed.Contains("your_", StringComparison.OrdinalIgnoreCase)
                && !trimmed.Contains("replace", StringComparison.OrdinalIgnoreCase)
                && !trimmed.Contains("<", StringComparison.Ordinal)
                && !trimmed.Contains("[YOUR", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsAbsoluteHttpUrl(string? value)
            => !string.IsNullOrWhiteSpace(value)
               && (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                   || value.StartsWith("https://", StringComparison.OrdinalIgnoreCase));

        private static string NormalizePath(string path)
            => path.Trim().Replace("\\", "/").TrimStart('/');

        private static string EscapeObjectPath(string normalizedPath)
            => string.Join("/", normalizedPath.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.EscapeDataString));

        private static string GuessContentType(string filePath)
            => Path.GetExtension(filePath).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".wav" => "audio/wav",
                ".flac" => "audio/flac",
                ".mp3" => "audio/mpeg",
                ".m4a" => "audio/mp4",
                ".aac" => "audio/aac",
                ".ogg" => "audio/ogg",
                ".opus" => "audio/opus",
                ".txt" or ".lrc" => "text/plain",
                _ => "application/octet-stream"
            };

        private static string FirstNonEmpty(params string?[] candidates)
        {
            foreach (var c in candidates)
            {
                if (!string.IsNullOrWhiteSpace(c))
                    return c.Trim();
            }
            return string.Empty;
        }
    }
}
