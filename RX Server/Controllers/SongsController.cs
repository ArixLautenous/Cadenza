using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RX_Server.Data;
using RX_Server.Services;
using Shared.DTOs;
using System.Security.Claims;

namespace RX_Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SongsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IStreamingService _streamingService;

        public SongsController(AppDbContext context, IStreamingService streamingService)
        {
            _context = context;
            _streamingService = streamingService;
        }

        // GET: api/songs?genreId=1&albumId=2&exclusiveOnly=false&hasStems=false
        [HttpGet]
        public async Task<ActionResult<List<SongDto>>> GetAll(
            [FromQuery] int? genreId = null,
            [FromQuery] int? albumId = null,
            [FromQuery] bool? exclusiveOnly = null,
            [FromQuery] bool? hasStems = null)
        {
            var query = _context.Songs
                .Include(s => s.Album)
                .Include(s => s.Genre)
                .AsNoTracking()
                .AsQueryable();

            if (genreId.HasValue && genreId.Value > 0)
                query = query.Where(s => s.GenreId == genreId.Value);

            if (albumId.HasValue && albumId.Value > 0)
                query = query.Where(s => s.AlbumId == albumId.Value);

            if (exclusiveOnly == true)
                query = query.Where(s => s.IsExclusive);

            if (hasStems == true)
                query = query.Where(s => !string.IsNullOrEmpty(s.InstrumentUrl) && !string.IsNullOrEmpty(s.VocalUrl));

            var dbSongs = await query
                .OrderByDescending(s => s.ListenCount)
                .ThenByDescending(s => s.UploadedDate)
                .ToListAsync();

            var userSubId = await GetCurrentUserSubscriptionIdAsync();

            var songs = dbSongs.Select(s =>
            {
                var dto = s.ToSongDto(Request);
                dto.IsLocked = s.IsExclusive && userSubId < 3;
                return dto;
            }).ToList();

            return Ok(songs);
        }

        // GET: api/songs/5
        [HttpGet("{id}")]
        public async Task<ActionResult<SongDto>> GetById(int id)
        {
            var s = await _context.Songs
                .Include(x => x.Album)
                .Include(x => x.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (s == null) return NotFound(new ApiMessageResponse { Message = "Không tìm thấy bài hát." });

            var userSubId = await GetCurrentUserSubscriptionIdAsync();
            var dto = s.ToSongDto(Request);
            dto.IsLocked = s.IsExclusive && userSubId < 3;
            return Ok(dto);
        }

        // GET: api/songs/search?query=...
        [HttpGet("search")]
        public async Task<ActionResult<List<SongDto>>> Search([FromQuery] string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return Ok(new List<SongDto>());

            var term = query.Trim().ToLower();
            var dbSongs = await _context.Songs
                .Include(s => s.Album)
                .Include(s => s.Genre)
                .AsNoTracking()
                .Where(s =>
                    s.Title.ToLower().Contains(term) ||
                    s.ArtistName.ToLower().Contains(term) ||
                    (s.Album != null && s.Album.Title.ToLower().Contains(term)) ||
                    (s.Genre != null && s.Genre.Name.ToLower().Contains(term)))
                .OrderByDescending(s => s.ListenCount)
                .ToListAsync();

            var userSubId = await GetCurrentUserSubscriptionIdAsync();
            var songs = dbSongs.Select(s =>
            {
                var dto = s.ToSongDto(Request);
                dto.IsLocked = s.IsExclusive && userSubId < 3;
                return dto;
            }).ToList();

            return Ok(songs);
        }

        // GET: api/songs/5/stream
        [HttpGet("{id}/stream")]
        [Authorize]
        public async Task<IActionResult> StreamSong(int id)
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr)) return Unauthorized();
            var userId = int.Parse(userIdStr);

            var user = await _context.Users
                .Include(u => u.Subscription)
                .FirstOrDefaultAsync(u => u.Id == userId);

            var song = await _context.Songs.FindAsync(id);
            if (song == null) return NotFound("Bài hát không tồn tại.");
            if (user == null) return Unauthorized("Không tìm thấy thông tin người dùng.");

            if (song.IsExclusive && user.SubscriptionId < 3)
            {
                return StatusCode(403, "Bạn cần nâng cấp lên gói Audiophile để nghe bản độc quyền này.");
            }

            // Increment listen count on initial stream start
            var rangeHeader = Request.Headers.Range.ToString();
            if (string.IsNullOrEmpty(rangeHeader) || rangeHeader.StartsWith("bytes=0-", StringComparison.OrdinalIgnoreCase))
            {
                song.ListenCount += 1;
                await _context.SaveChangesAsync();
            }

            string filePath = await _streamingService.GetAudioFilePathAsync(id, user.SubscriptionId);
            if (!System.IO.File.Exists(filePath))
            {
                var signedUrl = await _streamingService.GetRemoteAudioSignedUrlAsync(id, user.SubscriptionId);
                if (!string.IsNullOrEmpty(signedUrl))
                {
                    return Redirect(signedUrl);
                }

                return NotFound("File nhạc chưa sẵn sàng trên hệ thống.");
            }

            string contentType = Path.GetExtension(filePath).ToLowerInvariant() switch
            {
                ".flac" => "audio/flac",
                ".m4a" => "audio/mp4",
                ".wav" => "audio/wav",
                ".ogg" => "audio/ogg",
                ".opus" => "audio/opus",
                _ => "audio/mpeg"
            };

            var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            return File(fileStream, contentType, enableRangeProcessing: true);
        }

        private async Task<int> GetCurrentUserSubscriptionIdAsync()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
                return 1;

            var subId = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => u.SubscriptionId)
                .FirstOrDefaultAsync();

            return subId > 0 ? subId : 1;
        }
    }
}
