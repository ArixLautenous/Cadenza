using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RX_Server.Data;
using RX_Server.Services;
using Shared.DTOs;
using System.Security.Claims;

namespace RX_Server.Controllers
{
    [Route("api")]
    [ApiController]
    public class CatalogController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ISupabaseStorageService _storage;
        private readonly ResolvedDatabaseConfig _dbConfig;

        public CatalogController(
            AppDbContext context,
            ISupabaseStorageService storage,
            ResolvedDatabaseConfig dbConfig)
        {
            _context = context;
            _storage = storage;
            _dbConfig = dbConfig;
        }

        // GET: api/health
        [HttpGet("health")]
        public async Task<IActionResult> Health()
        {
            var songCount = await _context.Songs.CountAsync();
            var dbName = _context.Database.IsSqlite()
                ? "SQLite (Dự phòng Offline)"
                : "PostgreSQL (Supabase Cloud)";

            return Ok(new
            {
                status = "ok",
                service = "Cadenza RX Server",
                database = dbName,
                isFallback = _dbConfig.IsFallback,
                fallbackReason = _dbConfig.Reason,
                songs = songCount,
                supabaseUrlConfigured = _storage.HasSupabaseUrl,
                supabaseStorageConfigured = _storage.IsConfigured,
                supabaseStorageOnline = _storage.IsOnline,
                realtimeTables = new[] { "Songs", "Albums", "Playlists", "PlaylistSongs" },
                timestamp = DateTime.UtcNow
            });
        }

        // GET: api/genres
        [HttpGet("genres")]
        public async Task<ActionResult<List<GenreDto>>> GetGenres()
        {
            var genres = await _context.Genres
                .AsNoTracking()
                .OrderBy(g => g.Id)
                .Select(g => new GenreDto
                {
                    Id = g.Id,
                    Name = g.Name,
                    Description = g.Description,
                    SongCount = g.Songs != null ? g.Songs.Count : 0
                })
                .ToListAsync();

            return Ok(genres);
        }

        // GET: api/albums
        [HttpGet("albums")]
        public async Task<ActionResult<List<AlbumDto>>> GetAlbums()
        {
            var userSubId = await GetCurrentUserSubscriptionIdAsync();
            var dbAlbums = await _context.Albums
                .Include(a => a.Artist)
                .Include(a => a.Songs!)
                    .ThenInclude(s => s.Genre)
                .AsNoTracking()
                .OrderByDescending(a => a.ReleaseDate)
                .ToListAsync();

            var result = dbAlbums.Select(a => new AlbumDto
            {
                Id = a.Id,
                Title = a.Title,
                ArtistId = a.ArtistId,
                ArtistName = a.Artist?.Username ?? "Cadenza Artist",
                ReleaseDate = a.ReleaseDate,
                CoverImageUrl = MediaUrlHelper.ResolveAssetUrl(Request, a.CoverImageUrl, "Images/covers"),
                SongCount = a.Songs?.Count ?? 0,
                Songs = (a.Songs ?? Enumerable.Empty<Entities.Song>())
                    .Select(s =>
                    {
                        var dto = s.ToSongDto(Request);
                        dto.IsLocked = s.IsExclusive && userSubId < 3;
                        return dto;
                    })
                    .ToList()
            }).ToList();

            return Ok(result);
        }

        // GET: api/albums/1
        [HttpGet("albums/{id}")]
        public async Task<ActionResult<AlbumDto>> GetAlbumById(int id)
        {
            var userSubId = await GetCurrentUserSubscriptionIdAsync();
            var album = await _context.Albums
                .Include(a => a.Artist)
                .Include(a => a.Songs!)
                    .ThenInclude(s => s.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == id);

            if (album == null)
                return NotFound(new ApiMessageResponse { Message = "Không tìm thấy album." });

            return Ok(new AlbumDto
            {
                Id = album.Id,
                Title = album.Title,
                ArtistId = album.ArtistId,
                ArtistName = album.Artist?.Username ?? "Cadenza Artist",
                ReleaseDate = album.ReleaseDate,
                CoverImageUrl = MediaUrlHelper.ResolveAssetUrl(Request, album.CoverImageUrl, "Images/covers"),
                SongCount = album.Songs?.Count ?? 0,
                Songs = (album.Songs ?? Enumerable.Empty<Entities.Song>())
                    .Select(s =>
                    {
                        var dto = s.ToSongDto(Request);
                        dto.IsLocked = s.IsExclusive && userSubId < 3;
                        return dto;
                    })
                    .ToList()
            });
        }

        // GET: api/subscriptions
        [HttpGet("subscriptions")]
        public async Task<ActionResult<List<SubscriptionPlanDto>>> GetSubscriptions()
        {
            var plans = await _context.Subscriptions
                .AsNoTracking()
                .OrderBy(s => s.Price)
                .Select(s => new SubscriptionPlanDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    Price = s.Price,
                    MaxBitrate = s.MaxBitrate,
                    AllowExclusiveContent = s.AllowExclusiveContent,
                    Description = s.Description
                })
                .ToListAsync();

            return Ok(plans);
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
