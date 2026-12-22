using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RX_Server.Data;
using RX_Server.Entities;
using RX_Server.Services;
using Shared.DTOs;
using System.Security.Claims;

namespace RX_Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PlaylistsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PlaylistsController(AppDbContext context)
        {
            _context = context;
        }

        private int GetUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

        // GET: api/playlists
        [HttpGet]
        public async Task<ActionResult<List<PlaylistDto>>> GetMyPlaylists()
        {
            var userId = GetUserId();
            var dbPlaylists = await _context.Playlists
                .Include(p => p.PlaylistSongs!)
                    .ThenInclude(ps => ps.Song)
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.CreatedDate)
                .ToListAsync();

            var result = dbPlaylists.Select(p =>
            {
                var firstSong = p.PlaylistSongs?.OrderBy(ps => ps.OrderIndex).FirstOrDefault()?.Song;
                return new PlaylistDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    IsPublic = p.IsPublic,
                    CreatedDate = p.CreatedDate,
                    SongCount = p.PlaylistSongs?.Count ?? 0,
                    CoverUrl = firstSong != null && !string.IsNullOrEmpty(firstSong.CoverImageUrl)
                        ? MediaUrlHelper.ResolveAssetUrl(Request, firstSong.CoverImageUrl, "Images/covers")
                        : null
                };
            }).ToList();

            return Ok(result);
        }

        // GET: api/playlists/1
        [HttpGet("{id}")]
        public async Task<ActionResult<PlaylistDetailDto>> GetById(int id)
        {
            var userId = GetUserId();
            var playlist = await _context.Playlists
                .Include(p => p.PlaylistSongs!)
                    .ThenInclude(ps => ps.Song!)
                        .ThenInclude(s => s.Album)
                .Include(p => p.PlaylistSongs!)
                    .ThenInclude(ps => ps.Song!)
                        .ThenInclude(s => s.Genre)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && (p.UserId == userId || p.IsPublic));

            if (playlist == null)
                return NotFound(new ApiMessageResponse { Message = "Không tìm thấy playlist." });

            var userSubId = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => u.SubscriptionId)
                .FirstOrDefaultAsync();

            var songs = (playlist.PlaylistSongs ?? Enumerable.Empty<PlaylistSong>())
                .OrderBy(ps => ps.OrderIndex)
                .Where(ps => ps.Song != null)
                .Select(ps =>
                {
                    var dto = ps.Song!.ToSongDto(Request);
                    dto.IsLocked = ps.Song!.IsExclusive && userSubId < 3;
                    return dto;
                })
                .ToList();

            return Ok(new PlaylistDetailDto
            {
                Id = playlist.Id,
                Name = playlist.Name,
                IsPublic = playlist.IsPublic,
                CreatedDate = playlist.CreatedDate,
                SongCount = songs.Count,
                CoverUrl = songs.FirstOrDefault()?.ThumbnailUrl,
                Songs = songs
            });
        }

        // POST: api/playlists
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreatePlaylistRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                return BadRequest(new ApiMessageResponse { Message = "Tên playlist không được để trống." });

            var playlist = new Playlist
            {
                Name = request.Name.Trim(),
                UserId = GetUserId(),
                IsPublic = request.IsPublic,
                CreatedDate = DateTime.UtcNow
            };

            _context.Playlists.Add(playlist);
            await _context.SaveChangesAsync();

            return Ok(new PlaylistDto
            {
                Id = playlist.Id,
                Name = playlist.Name,
                IsPublic = playlist.IsPublic,
                CreatedDate = playlist.CreatedDate,
                SongCount = 0
            });
        }

        // PUT: api/playlists/1
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdatePlaylistRequest request)
        {
            var userId = GetUserId();
            var playlist = await _context.Playlists.FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);
            if (playlist == null)
                return NotFound(new ApiMessageResponse { Message = "Không tìm thấy playlist hoặc bạn không có quyền chỉnh sửa." });

            if (!string.IsNullOrWhiteSpace(request.Name))
                playlist.Name = request.Name.Trim();
            playlist.IsPublic = request.IsPublic;

            await _context.SaveChangesAsync();
            return Ok(new ApiMessageResponse { Message = "Cập nhật playlist thành công!", Id = playlist.Id });
        }

        // DELETE: api/playlists/1
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = GetUserId();
            var playlist = await _context.Playlists.FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);
            if (playlist == null)
                return NotFound(new ApiMessageResponse { Message = "Không tìm thấy playlist." });

            _context.Playlists.Remove(playlist);
            await _context.SaveChangesAsync();
            return Ok(new ApiMessageResponse { Message = "Đã xóa playlist." });
        }

        // POST: api/playlists/1/songs
        [HttpPost("{id}/songs")]
        public async Task<IActionResult> AddSong(int id, [FromBody] AddPlaylistSongRequest request)
        {
            var userId = GetUserId();
            var playlist = await _context.Playlists
                .Include(p => p.PlaylistSongs)
                .FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);

            if (playlist == null)
                return NotFound(new ApiMessageResponse { Message = "Không tìm thấy playlist." });

            var songExists = await _context.Songs.AnyAsync(s => s.Id == request.SongId);
            if (!songExists)
                return NotFound(new ApiMessageResponse { Message = "Bài hát không tồn tại." });

            var alreadyExists = playlist.PlaylistSongs?.Any(ps => ps.SongId == request.SongId) ?? false;
            if (alreadyExists)
                return Ok(new ApiMessageResponse { Message = "Bài hát đã có trong playlist này." });

            var nextOrder = (playlist.PlaylistSongs?.Any() ?? false)
                ? playlist.PlaylistSongs.Max(ps => ps.OrderIndex) + 1
                : 0;

            _context.PlaylistSongs.Add(new PlaylistSong
            {
                PlaylistId = id,
                SongId = request.SongId,
                OrderIndex = nextOrder,
                AddedDate = DateTime.UtcNow
            });
            await _context.SaveChangesAsync();

            return Ok(new ApiMessageResponse { Message = "Đã thêm bài hát vào playlist!", Id = id });
        }

        // DELETE: api/playlists/1/songs/5
        [HttpDelete("{id}/songs/{songId}")]
        public async Task<IActionResult> RemoveSong(int id, int songId)
        {
            var userId = GetUserId();
            var playlist = await _context.Playlists.FirstOrDefaultAsync(p => p.Id == id && p.UserId == userId);
            if (playlist == null)
                return NotFound(new ApiMessageResponse { Message = "Không tìm thấy playlist." });

            var entry = await _context.PlaylistSongs
                .FirstOrDefaultAsync(ps => ps.PlaylistId == id && ps.SongId == songId);

            if (entry == null)
                return NotFound(new ApiMessageResponse { Message = "Bài hát không có trong playlist." });

            _context.PlaylistSongs.Remove(entry);
            await _context.SaveChangesAsync();

            return Ok(new ApiMessageResponse { Message = "Đã gỡ bài hát khỏi playlist." });
        }
    }
}
