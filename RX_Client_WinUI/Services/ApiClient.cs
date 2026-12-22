using Shared.DTOs;
using Shared.DTOs.Auth;
using Shared.DTOs.Subscription;
using Shared.Enums;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace RX_Client_WinUI.Services
{
    public sealed class HealthResponse
    {
        public string Status { get; set; } = string.Empty;
        public string Service { get; set; } = string.Empty;
        public string Database { get; set; } = string.Empty;
        public int Songs { get; set; }
    }

    public class ApiClient
    {
        private readonly HttpClient _http;
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public ApiClient()
        {
            _http = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(45)
            };
        }

        private HttpRequestMessage CreateRequest(HttpMethod method, string path, HttpContent? content = null)
        {
            var url = $"{SessionState.BaseUrl.TrimEnd('/')}{path}";
            var req = new HttpRequestMessage(method, url);
            if (!string.IsNullOrEmpty(SessionState.Token))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", SessionState.Token);
            }
            if (content != null) req.Content = content;
            return req;
        }

        private static StringContent ToJson(object body) =>
            new(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        private async Task<T> SendJsonAsync<T>(HttpMethod method, string path, object? body = null)
        {
            using var req = CreateRequest(method, path, body != null ? ToJson(body) : null);
            using var resp = await _http.SendAsync(req);
            var text = await resp.Content.ReadAsStringAsync();

            if (!resp.IsSuccessStatusCode)
            {
                string msg = $"Lỗi HTTP {(int)resp.StatusCode}";
                try
                {
                    var apiErr = JsonSerializer.Deserialize<ApiMessageResponse>(text, JsonOptions);
                    if (!string.IsNullOrWhiteSpace(apiErr?.Message)) msg = apiErr.Message;
                    else if (!string.IsNullOrWhiteSpace(text)) msg = text;
                }
                catch
                {
                    if (!string.IsNullOrWhiteSpace(text)) msg = text;
                }
                throw new InvalidOperationException(msg);
            }

            if (typeof(T) == typeof(string))
                return (T)(object)text;

            return JsonSerializer.Deserialize<T>(text, JsonOptions)
                ?? throw new InvalidOperationException("Dữ liệu trả về từ server không hợp lệ.");
        }

        // Health
        public async Task<HealthResponse?> CheckHealthAsync()
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
                using var req = CreateRequest(HttpMethod.Get, "/api/health");
                using var resp = await _http.SendAsync(req, cts.Token);
                if (!resp.IsSuccessStatusCode) return null;
                var text = await resp.Content.ReadAsStringAsync(cts.Token);
                return JsonSerializer.Deserialize<HealthResponse>(text, JsonOptions);
            }
            catch
            {
                return null;
            }
        }

        // Auth
        public Task<LoginResponse> LoginAsync(string username, string password) =>
            SendJsonAsync<LoginResponse>(HttpMethod.Post, "/api/auth/login",
                new LoginRequest1 { Username = username, Password = password });

        public Task<ApiMessageResponse> RegisterAsync(string username, string email, string password, string confirm, UserRole role) =>
            SendJsonAsync<ApiMessageResponse>(HttpMethod.Post, "/api/auth/register",
                new RegisterRequest1 { Username = username, Email = email, Password = password, ConfirmPassword = confirm, Role = role });

        public Task<ApiMessageResponse> ForgotPasswordAsync(string email) =>
            SendJsonAsync<ApiMessageResponse>(HttpMethod.Post, "/api/auth/forgot-password", new ForgotPasswordDto { Email = email });

        public Task<ApiMessageResponse> ResetPasswordAsync(string email, string code, string newPassword) =>
            SendJsonAsync<ApiMessageResponse>(HttpMethod.Post, "/api/auth/reset-password",
                new ResetPasswordDto { Email = email, Code = code, NewPassword = newPassword });

        // Catalog
        public Task<List<SongDto>> GetSongsAsync() => SendJsonAsync<List<SongDto>>(HttpMethod.Get, "/api/songs");
        public Task<SongDto> GetSongAsync(int id) => SendJsonAsync<SongDto>(HttpMethod.Get, $"/api/songs/{id}");
        public Task<List<SongDto>> SearchSongsAsync(string query) =>
            SendJsonAsync<List<SongDto>>(HttpMethod.Get, $"/api/songs/search?query={Uri.EscapeDataString(query)}");
        public Task<List<GenreDto>> GetGenresAsync() => SendJsonAsync<List<GenreDto>>(HttpMethod.Get, "/api/genres");
        public Task<List<AlbumDto>> GetAlbumsAsync() => SendJsonAsync<List<AlbumDto>>(HttpMethod.Get, "/api/albums");
        public Task<List<SubscriptionPlanDto>> GetSubscriptionsAsync() =>
            SendJsonAsync<List<SubscriptionPlanDto>>(HttpMethod.Get, "/api/subscriptions");

        // Playlists
        public Task<List<PlaylistDto>> GetPlaylistsAsync() => SendJsonAsync<List<PlaylistDto>>(HttpMethod.Get, "/api/playlists");
        public Task<PlaylistDetailDto> GetPlaylistAsync(int id) => SendJsonAsync<PlaylistDetailDto>(HttpMethod.Get, $"/api/playlists/{id}");
        public Task<PlaylistDto> CreatePlaylistAsync(string name, bool isPublic = true) =>
            SendJsonAsync<PlaylistDto>(HttpMethod.Post, "/api/playlists", new CreatePlaylistRequest { Name = name, IsPublic = isPublic });
        public Task<ApiMessageResponse> DeletePlaylistAsync(int id) =>
            SendJsonAsync<ApiMessageResponse>(HttpMethod.Delete, $"/api/playlists/{id}");
        public Task<ApiMessageResponse> AddSongToPlaylistAsync(int playlistId, int songId) =>
            SendJsonAsync<ApiMessageResponse>(HttpMethod.Post, $"/api/playlists/{playlistId}/songs", new AddPlaylistSongRequest { SongId = songId });
        public Task<ApiMessageResponse> RemoveSongFromPlaylistAsync(int playlistId, int songId) =>
            SendJsonAsync<ApiMessageResponse>(HttpMethod.Delete, $"/api/playlists/{playlistId}/songs/{songId}");

        // Profile & Settings
        public Task<UserProfileDto> GetProfileAsync() => SendJsonAsync<UserProfileDto>(HttpMethod.Get, "/api/users/profile");
        public Task<ApiMessageResponse> UpdateBioAsync(string bio) =>
            SendJsonAsync<ApiMessageResponse>(HttpMethod.Put, "/api/users/bio", new UpdateBioRequest { Bio = bio });
        public Task<ApiMessageResponse> ChangeUsernameAsync(string newUsername) =>
            SendJsonAsync<ApiMessageResponse>(HttpMethod.Put, "/api/users/change-username", new UpdateUsernameRequest { NewUsername = newUsername });
        public Task<ApiMessageResponse> UpdateEmailAsync(string email) =>
            SendJsonAsync<ApiMessageResponse>(HttpMethod.Put, "/api/users/update-email", new UpdateEmailRequest { Email = email });
        public Task<ApiMessageResponse> ChangePasswordAsync(string oldPass, string newPass) =>
            SendJsonAsync<ApiMessageResponse>(HttpMethod.Put, "/api/users/change-password", new ChangePasswordDto { OldPassword = oldPass, NewPassword = newPass });
        public Task<ApiMessageResponse> UpgradePlanAsync(int planId, string method) =>
            SendJsonAsync<ApiMessageResponse>(HttpMethod.Post, "/api/payment/upgrade", new UpgradeRequest1 { PlanId = planId, PaymentMethod = method });

        public async Task<ApiMessageResponse> UploadAvatarAsync(string filePath)
        {
            using var form = new MultipartFormDataContent();
            await using var fs = File.OpenRead(filePath);
            using var fileContent = new StreamContent(fs);
            form.Add(fileContent, "image", Path.GetFileName(filePath));
            using var req = CreateRequest(HttpMethod.Post, "/api/users/avatar", form);
            using var resp = await _http.SendAsync(req);
            var text = await resp.Content.ReadAsStringAsync();
            if (!resp.IsSuccessStatusCode) throw new InvalidOperationException(text);
            return JsonSerializer.Deserialize<ApiMessageResponse>(text, JsonOptions) ?? new ApiMessageResponse { Message = "OK" };
        }

        // Artist Studio
        public async Task UploadSongAsync(string title, int genreId, int? albumId, bool isExclusive, string? lyrics, string audioPath, string? coverPath)
        {
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(title), "Title");
            form.Add(new StringContent(genreId.ToString()), "GenreId");
            if (albumId.HasValue && albumId.Value > 0)
                form.Add(new StringContent(albumId.Value.ToString()), "AlbumId");
            form.Add(new StringContent(isExclusive.ToString()), "IsExclusive");
            if (!string.IsNullOrWhiteSpace(lyrics))
                form.Add(new StringContent(lyrics), "Lyrics");

            await using var audioFs = File.OpenRead(audioPath);
            form.Add(new StreamContent(audioFs), "AudioFile", Path.GetFileName(audioPath));

            FileStream? coverFs = null;
            try
            {
                if (!string.IsNullOrEmpty(coverPath) && File.Exists(coverPath))
                {
                    coverFs = File.OpenRead(coverPath);
                    form.Add(new StreamContent(coverFs), "ImageFile", Path.GetFileName(coverPath));
                }

                using var req = CreateRequest(HttpMethod.Post, "/api/artist/upload", form);
                using var resp = await _http.SendAsync(req);
                var text = await resp.Content.ReadAsStringAsync();
                if (!resp.IsSuccessStatusCode) throw new InvalidOperationException(text);
            }
            finally
            {
                coverFs?.Dispose();
            }
        }

        public async Task CreateAlbumAsync(string title, string? coverPath)
        {
            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(title), "Title");
            FileStream? coverFs = null;
            try
            {
                if (!string.IsNullOrEmpty(coverPath) && File.Exists(coverPath))
                {
                    coverFs = File.OpenRead(coverPath);
                    form.Add(new StreamContent(coverFs), "CoverImage", Path.GetFileName(coverPath));
                }
                using var req = CreateRequest(HttpMethod.Post, "/api/artist/album", form);
                using var resp = await _http.SendAsync(req);
                var text = await resp.Content.ReadAsStringAsync();
                if (!resp.IsSuccessStatusCode) throw new InvalidOperationException(text);
            }
            finally
            {
                coverFs?.Dispose();
            }
        }

        public Task<ApiMessageResponse> UpdateSongAsync(int id, string title, int genreId, int? albumId, bool isExclusive, string? lyrics) =>
            SendJsonAsync<ApiMessageResponse>(HttpMethod.Put, $"/api/artist/songs/{id}", new
            {
                title,
                genreId,
                albumId,
                isExclusive,
                lyrics
            });

        public Task<ApiMessageResponse> DeleteSongAsync(int id) =>
            SendJsonAsync<ApiMessageResponse>(HttpMethod.Delete, $"/api/artist/songs/{id}");

        public async Task RefreshAllAsync()
        {
            if (string.IsNullOrEmpty(SessionState.Token)) return;
            SessionState.Profile = await GetProfileAsync();
            var songsTask = GetSongsAsync();
            var genresTask = GetGenresAsync();
            var albumsTask = GetAlbumsAsync();
            var playlistsTask = GetPlaylistsAsync();
            var plansTask = GetSubscriptionsAsync();
            await Task.WhenAll(songsTask, genresTask, albumsTask, playlistsTask, plansTask);

            SessionState.Songs = songsTask.Result;
            SessionState.Genres = genresTask.Result;
            SessionState.Albums = albumsTask.Result;
            SessionState.Playlists = playlistsTask.Result;
            SessionState.Plans = plansTask.Result;
        }
    }
}
