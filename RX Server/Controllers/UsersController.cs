using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RX_Server.Data;
using RX_Server.Entities;
using RX_Server.Services;
using Shared.DTOs;
using Shared.Enums;
using System.Security.Claims;
using System.Text.Json;

namespace RX_Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ISupabaseStorageService _storage;
        private readonly IWebHostEnvironment _env;

        public UsersController(AppDbContext context, ISupabaseStorageService storage, IWebHostEnvironment env)
        {
            _context = context;
            _storage = storage;
            _env = env;
        }

        private int GetUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "0");

        [HttpGet("profile")]
        public async Task<ActionResult<UserProfileDto>> GetProfile()
        {
            var userId = GetUserId();

            var user = await _context.Users
                .Include(u => u.Subscription)
                .Include(u => u.ArtistProfile)
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null) return NotFound();

            var dbSongs = await _context.Songs
                .Include(s => s.Album)
                .Include(s => s.Genre)
                .Where(s => s.UploadedById == userId)
                .OrderByDescending(s => s.UploadedDate)
                .ToListAsync();

            var songs = dbSongs.Select(s => s.ToSongDto(Request)).ToList();

            var dbAlbums = await _context.Albums
                .Include(a => a.Songs)
                .Where(a => a.ArtistId == userId)
                .OrderByDescending(a => a.ReleaseDate)
                .ToListAsync();

            var albums = dbAlbums.Select(a => new AlbumDto
            {
                Id = a.Id,
                Title = a.Title,
                ArtistId = a.ArtistId,
                ArtistName = user.Username,
                ReleaseDate = a.ReleaseDate,
                CoverImageUrl = MediaUrlHelper.ResolveAssetUrl(Request, a.CoverImageUrl, "Images/covers"),
                SongCount = a.Songs?.Count ?? 0
            }).ToList();

            var dto = new UserProfileDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                ProfileImageUrl = !string.IsNullOrEmpty(user.ProfileImageUrl)
                    ? MediaUrlHelper.ResolveAssetUrl(Request, user.ProfileImageUrl, "Images/avatars")
                    : null,
                Role = user.Role,
                PlanId = user.SubscriptionId,
                PlanName = user.Subscription?.Name ?? "Standard",
                MaxBitrate = user.Subscription?.MaxBitrate ?? 128,
                SubscriptionExpireDate = user.SubscriptionExpireDate,
                IsArtist = user.ArtistProfile != null || user.Role != UserRole.Listener,
                Bio = user.ArtistProfile?.Bio ?? string.Empty,
                FollowersCount = user.ArtistProfile?.FollowersCount ?? 0,
                IsVerified = user.ArtistProfile?.IsVerified ?? false,
                TotalListens = songs.Sum(s => s.ListenCount),
                UploadedSongs = songs,
                Albums = albums
            };

            return Ok(dto);
        }

        [HttpPost("avatar")]
        public async Task<IActionResult> UploadAvatar(IFormFile image)
        {
            var userId = GetUserId();
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            if (image == null || image.Length == 0)
                return BadRequest(new ApiMessageResponse { Message = "Vui lòng chọn ảnh." });

            var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            string folder = Path.Combine(webRoot, "Images", "avatars");
            Directory.CreateDirectory(folder);

            string ext = Path.GetExtension(image.FileName);
            string fileName = $"{userId}_{DateTime.UtcNow.Ticks}{ext}";
            string fullPath = Path.Combine(folder, fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await image.CopyToAsync(stream);
            }

            string? remoteAvatarUrl = null;
            if (_storage.IsConfigured)
            {
                var mime = string.IsNullOrWhiteSpace(image.ContentType) ? "image/jpeg" : image.ContentType;
                remoteAvatarUrl = await _storage.UploadPublicFileAsync(_storage.CoversBucket, $"avatars/{fileName}", fullPath, mime);
            }

            user.ProfileImageUrl = remoteAvatarUrl ?? fileName;
            await _context.SaveChangesAsync();

            var url = MediaUrlHelper.ResolveAssetUrl(Request, user.ProfileImageUrl, "Images/avatars");
            return Ok(new ApiMessageResponse { Message = "Cập nhật avatar thành công!", Url = url });
        }

        [HttpPut("bio")]
        public async Task<IActionResult> UpdateBio([FromBody] UpdateBioRequest request)
        {
            var userId = GetUserId();
            var user = await _context.Users.Include(u => u.ArtistProfile).FirstOrDefaultAsync(u => u.Id == userId);
            if (user == null) return NotFound();

            if (user.ArtistProfile == null)
            {
                if (user.Role == UserRole.Listener)
                    return StatusCode(403, new ApiMessageResponse { Message = "Chỉ nghệ sĩ mới có thể cập nhật tiểu sử." });

                user.ArtistProfile = new ArtistProfile { UserId = user.Id, Bio = request.Bio.Trim() };
                _context.ArtistProfiles.Add(user.ArtistProfile);
            }
            else
            {
                user.ArtistProfile.Bio = request.Bio.Trim();
            }

            await _context.SaveChangesAsync();
            return Ok(new ApiMessageResponse { Message = "Đã cập nhật tiểu sử nghệ sĩ!" });
        }

        // Backward-compatible playlist endpoints
        [HttpGet("playlists")]
        public async Task<IActionResult> GetMyPlaylists()
        {
            var userId = GetUserId();
            var playlists = await _context.Playlists
                .Include(p => p.PlaylistSongs!)
                    .ThenInclude(ps => ps.Song)
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .OrderByDescending(p => p.CreatedDate)
                .ToListAsync();

            var result = playlists.Select(p =>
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

        [HttpPost("playlists")]
        public async Task<IActionResult> CreatePlaylist([FromBody] JsonElement payload)
        {
            string? name = payload.ValueKind switch
            {
                JsonValueKind.String => payload.GetString(),
                JsonValueKind.Object when payload.TryGetProperty("name", out var prop) => prop.GetString(),
                JsonValueKind.Object when payload.TryGetProperty("Name", out var prop) => prop.GetString(),
                _ => null
            };

            if (string.IsNullOrWhiteSpace(name))
                return BadRequest(new ApiMessageResponse { Message = "Tên playlist không được để trống." });

            var playlist = new Playlist
            {
                Name = name.Trim(),
                UserId = GetUserId(),
                IsPublic = true,
                CreatedDate = DateTime.UtcNow
            };

            _context.Playlists.Add(playlist);
            await _context.SaveChangesAsync();

            return Ok(new ApiMessageResponse { Message = "Tạo playlist thành công!", Id = playlist.Id });
        }

        [HttpPut("change-password")]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto request)
        {
            var userId = GetUserId();
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            if (!BCrypt.Net.BCrypt.Verify(request.OldPassword, user.PasswordHash))
                return BadRequest(new ApiMessageResponse { Message = "Mật khẩu cũ không chính xác." });

            if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
                return BadRequest(new ApiMessageResponse { Message = "Mật khẩu mới phải có ít nhất 6 ký tự." });

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            await _context.SaveChangesAsync();

            return Ok(new ApiMessageResponse { Message = "Đổi mật khẩu thành công!" });
        }

        [HttpPut("change-username")]
        public async Task<IActionResult> ChangeUsername([FromBody] JsonElement payload)
        {
            string? newUsername = payload.ValueKind switch
            {
                JsonValueKind.String => payload.GetString(),
                JsonValueKind.Object when payload.TryGetProperty("newUsername", out var prop) => prop.GetString(),
                JsonValueKind.Object when payload.TryGetProperty("NewUsername", out var prop) => prop.GetString(),
                _ => null
            };

            if (string.IsNullOrWhiteSpace(newUsername))
                return BadRequest(new ApiMessageResponse { Message = "Tên đăng nhập không được để trống." });

            newUsername = newUsername.Trim();
            var userId = GetUserId();
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            if (await _context.Users.AnyAsync(u => u.Username == newUsername && u.Id != userId))
                return BadRequest(new ApiMessageResponse { Message = "Tên đăng nhập đã tồn tại." });

            user.Username = newUsername;
            await _context.SaveChangesAsync();

            return Ok(new ApiMessageResponse { Message = "Đổi tên đăng nhập thành công!" });
        }

        [HttpPut("update-email")]
        public async Task<IActionResult> UpdateEmail([FromBody] JsonElement payload)
        {
            string? email = payload.ValueKind switch
            {
                JsonValueKind.String => payload.GetString(),
                JsonValueKind.Object when payload.TryGetProperty("email", out var prop) => prop.GetString(),
                JsonValueKind.Object when payload.TryGetProperty("Email", out var prop) => prop.GetString(),
                _ => null
            };

            if (string.IsNullOrWhiteSpace(email))
                return BadRequest(new ApiMessageResponse { Message = "Email không được để trống." });

            email = email.Trim();
            var userId = GetUserId();
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return NotFound();

            if (await _context.Users.AnyAsync(u => u.Email == email && u.Id != userId))
                return BadRequest(new ApiMessageResponse { Message = "Email đã được sử dụng bởi tài khoản khác." });

            user.Email = email;
            await _context.SaveChangesAsync();

            return Ok(new ApiMessageResponse { Message = "Cập nhật Email thành công!" });
        }
    }
}
