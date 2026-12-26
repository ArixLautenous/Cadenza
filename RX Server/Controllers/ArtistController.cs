using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RX_Server.Data;
using RX_Server.Entities;
using RX_Server.Services;
using Shared.DTOs;
using Shared.Enums;
using System.Security.Claims;

namespace RX_Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ArtistController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IStreamingService _streamingService;
        private readonly IAudioProcessingService _audioProcessingService;
        private readonly ISupabaseStorageService _storage;
        private readonly IWebHostEnvironment _env;

        public ArtistController(
            AppDbContext context,
            IStreamingService streamingService,
            IAudioProcessingService audioProcessingService,
            ISupabaseStorageService storage,
            IWebHostEnvironment env)
        {
            _context = context;
            _streamingService = streamingService;
            _audioProcessingService = audioProcessingService;
            _storage = storage;
            _env = env;
        }

        [HttpPost("upload")]
        public async Task<IActionResult> UploadSong([FromForm] SongUploadModel request)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var user = await _context.Users.FindAsync(userId);

            if (user == null || user.Role == UserRole.Listener)
                return StatusCode(403, new ApiMessageResponse { Message = "Bạn không có quyền đăng tải nhạc." });

            if (request.AudioFile == null || request.AudioFile.Length == 0)
                return BadRequest(new ApiMessageResponse { Message = "Vui lòng chọn file nhạc (.mp3, .m4a, .wav, .flac, .aac, .wma, .ogg, .opus)" });

            var song = new Song
            {
                Title = request.Title.Trim(),
                ArtistName = user.Username,
                UploadedById = userId,
                GenreId = request.GenreId > 0 ? request.GenreId : 1,
                AlbumId = request.AlbumId > 0 ? request.AlbumId : null,
                IsExclusive = request.IsExclusive,
                Lyrics = request.Lyrics,
                Duration = 0,
                UploadedDate = DateTime.UtcNow
            };

            _context.Songs.Add(song);
            await _context.SaveChangesAsync();

            double duration = await _streamingService.ProcessUploadedFileAsync(request.AudioFile, song.Id);
            if (duration <= 0)
            {
                _context.Songs.Remove(song);
                await _context.SaveChangesAsync();
                return BadRequest(new ApiMessageResponse { Message = "Lỗi khi xử lý file nhạc. Vui lòng thử lại." });
            }

            song.Duration = Math.Round(duration, 2);

            var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");

            // Save cover image if provided, otherwise inherit album cover if any
            if (request.ImageFile != null && request.ImageFile.Length > 0)
            {
                try
                {
                    string coverFolder = Path.Combine(webRoot, "Images", "covers");
                    Directory.CreateDirectory(coverFolder);

                    string imageExt = Path.GetExtension(request.ImageFile.FileName);
                    string fileName = $"{song.Id}{imageExt}";
                    string imagePath = Path.Combine(coverFolder, fileName);

                    using (var stream = new FileStream(imagePath, FileMode.Create))
                    {
                        await request.ImageFile.CopyToAsync(stream);
                    }

                    string? remoteCoverUrl = null;
                    if (_storage.IsConfigured)
                    {
                        var mime = string.IsNullOrWhiteSpace(request.ImageFile.ContentType) ? "image/jpeg" : request.ImageFile.ContentType;
                        remoteCoverUrl = await _storage.UploadPublicFileAsync(_storage.CoversBucket, $"covers/{fileName}", imagePath, mime);
                    }

                    song.CoverImageUrl = remoteCoverUrl ?? fileName;
                }
                catch { }
            }
            else if (song.AlbumId.HasValue)
            {
                var album = await _context.Albums.FindAsync(song.AlbumId.Value);
                if (!string.IsNullOrEmpty(album?.CoverImageUrl))
                    song.CoverImageUrl = album.CoverImageUrl;
            }

            await _context.SaveChangesAsync();

            // Background AI stem separation (optional Python engine)
            string storagePath = Path.Combine(webRoot, "audio", "lossless");
            string ext = Path.GetExtension(request.AudioFile.FileName).ToLowerInvariant();
            string inputFilePath = Path.Combine(storagePath, $"{song.Id}{ext}");
            _ = Task.Run(() => _audioProcessingService.SeparateAudioAsync(song.Id, inputFilePath));

            return Ok(new { Message = "Upload thành công!", SongId = song.Id });
        }

        // Create Album with optional cover image (multipart/form-data)
        [HttpPost("album")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> CreateAlbumForm([FromForm] CreateAlbumFormRequest request)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var user = await _context.Users.FindAsync(userId);
            if (user == null || user.Role == UserRole.Listener)
                return StatusCode(403, new ApiMessageResponse { Message = "Chỉ nghệ sĩ mới được tạo Album." });

            if (string.IsNullOrWhiteSpace(request.Title))
                return BadRequest(new ApiMessageResponse { Message = "Tên album không được để trống." });

            var album = new Album
            {
                Title = request.Title.Trim(),
                ArtistId = userId,
                ReleaseDate = DateTime.UtcNow,
                CoverImageUrl = "22.jpeg"
            };

            _context.Albums.Add(album);
            await _context.SaveChangesAsync();

            if (request.CoverImage != null && request.CoverImage.Length > 0)
            {
                var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
                string coverFolder = Path.Combine(webRoot, "Images", "covers");
                Directory.CreateDirectory(coverFolder);

                string ext = Path.GetExtension(request.CoverImage.FileName);
                string fileName = $"album_{album.Id}{ext}";
                string fullPath = Path.Combine(coverFolder, fileName);

                using (var stream = new FileStream(fullPath, FileMode.Create))
                {
                    await request.CoverImage.CopyToAsync(stream);
                }

                string? remoteCoverUrl = null;
                if (_storage.IsConfigured)
                {
                    var mime = string.IsNullOrWhiteSpace(request.CoverImage.ContentType) ? "image/jpeg" : request.CoverImage.ContentType;
                    remoteCoverUrl = await _storage.UploadPublicFileAsync(_storage.CoversBucket, $"covers/{fileName}", fullPath, mime);
                }

                album.CoverImageUrl = remoteCoverUrl ?? fileName;
                await _context.SaveChangesAsync();
            }

            return Ok(new { Message = "Tạo Album thành công!", AlbumId = album.Id });
        }

        // JSON fallback for simple album creation
        [HttpPost("album")]
        [Consumes("application/json")]
        public async Task<IActionResult> CreateAlbumJson([FromBody] CreateAlbumRequest request)
        {
            return await CreateAlbumForm(new CreateAlbumFormRequest { Title = request.Title });
        }

        [HttpPut("songs/{id}")]
        public async Task<IActionResult> UpdateSong(int id, [FromBody] SongUpdateModel request)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var song = await _context.Songs.FindAsync(id);

            if (song == null) return NotFound(new ApiMessageResponse { Message = "Bài hát không tồn tại." });
            if (song.UploadedById != userId) return StatusCode(403, new ApiMessageResponse { Message = "Bạn không có quyền chỉnh sửa bài hát này." });

            if (!string.IsNullOrWhiteSpace(request.Title))
                song.Title = request.Title.Trim();
            if (request.GenreId > 0)
                song.GenreId = request.GenreId;
            song.AlbumId = request.AlbumId > 0 ? request.AlbumId : null;
            song.IsExclusive = request.IsExclusive;
            if (request.Lyrics != null)
                song.Lyrics = request.Lyrics;

            await _context.SaveChangesAsync();
            return Ok(new ApiMessageResponse { Message = "Cập nhật bài hát thành công!", Id = song.Id });
        }

        [HttpDelete("songs/{id}")]
        public async Task<IActionResult> DeleteSong(int id)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var song = await _context.Songs.FindAsync(id);

            if (song == null) return NotFound(new ApiMessageResponse { Message = "Bài hát không tồn tại." });
            if (song.UploadedById != userId) return StatusCode(403, new ApiMessageResponse { Message = "Bạn không có quyền xóa bài hát này." });

            await _streamingService.DeleteSongFilesAsync(id);
            _context.Songs.Remove(song);
            await _context.SaveChangesAsync();

            return Ok(new ApiMessageResponse { Message = "Xóa bài hát thành công!" });
        }

        [HttpPost("sync-storage")]
        public async Task<IActionResult> SyncStorage()
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");
            var user = await _context.Users.FindAsync(userId);
            if (user == null || user.Role == UserRole.Listener)
                return StatusCode(403, new ApiMessageResponse { Message = "Chỉ nghệ sĩ/producer mới có quyền đồng bộ Storage." });

            if (!_storage.IsConfigured)
                return BadRequest(new ApiMessageResponse { Message = "Chưa cấu hình SUPABASE_URL và SUPABASE_SECRET_KEY trong RX Server/.env." });

            var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            var synced = await _storage.SyncLocalAssetsAsync(_context, webRoot);
            return Ok(new { Message = $"Đã đồng bộ {synced} tệp ảnh lên Supabase Storage!", SyncedCount = synced });
        }
    }

    public class SongUploadModel
    {
        public string Title { get; set; } = string.Empty;
        public int GenreId { get; set; }
        public int? AlbumId { get; set; }
        public bool IsExclusive { get; set; } = false;
        public string? Lyrics { get; set; }
        public IFormFile AudioFile { get; set; } = null!;
        public IFormFile? ImageFile { get; set; }
    }

    public class CreateAlbumFormRequest
    {
        public string Title { get; set; } = string.Empty;
        public IFormFile? CoverImage { get; set; }
    }

    public class CreateAlbumRequest
    {
        public string Title { get; set; } = string.Empty;
    }

    public class SongUpdateModel
    {
        public string Title { get; set; } = string.Empty;
        public int GenreId { get; set; }
        public int? AlbumId { get; set; }
        public bool IsExclusive { get; set; }
        public string? Lyrics { get; set; }
    }
}
