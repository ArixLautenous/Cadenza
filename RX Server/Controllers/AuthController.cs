using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RX_Server.Data;
using RX_Server.Entities;
using RX_Server.Services;
using Shared.DTOs;
using Shared.DTOs.Auth;
using Shared.Enums;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace RX_Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;

        public AuthController(AppDbContext context, IConfiguration configuration, IEmailService emailService)
        {
            _context = context;
            _configuration = configuration;
            _emailService = emailService;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest1 request)
        {
            var username = request.Username.Trim();
            var email = request.Email.Trim();

            if (await _context.Users.AnyAsync(u => u.Username == username))
                return BadRequest(new ApiMessageResponse { Message = "Tên tài khoản đã tồn tại." });

            if (!string.IsNullOrEmpty(email) && await _context.Users.AnyAsync(u => u.Email == email))
                return BadRequest(new ApiMessageResponse { Message = "Email đã được sử dụng bởi tài khoản khác." });

            var user = new User
            {
                Username = username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
                Role = request.Role,
                SubscriptionId = 1,
                SubscriptionExpireDate = null,
                Email = email
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            if (request.Role != UserRole.Listener)
            {
                var artistProfile = new ArtistProfile
                {
                    UserId = user.Id,
                    Bio = "Nghệ sĩ mới trên Cadenza Studio.",
                    IsVerified = false
                };
                _context.ArtistProfiles.Add(artistProfile);
                await _context.SaveChangesAsync();
            }

            return Ok(new ApiMessageResponse { Message = "Đăng ký thành công!", Id = user.Id });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest1 request)
        {
            var user = await _context.Users
                .Include(u => u.Subscription)
                .FirstOrDefaultAsync(u => u.Username == request.Username.Trim());

            if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
                return Unauthorized(new ApiMessageResponse { Message = "Sai tài khoản hoặc mật khẩu." });

            // Check expired subscription
            if (user.SubscriptionId > 1 && user.SubscriptionExpireDate.HasValue && user.SubscriptionExpireDate < DateTime.UtcNow)
            {
                user.SubscriptionId = 1;
                user.SubscriptionExpireDate = null;
                await _context.SaveChangesAsync();
                await _context.Entry(user).Reference(u => u.Subscription).LoadAsync();
            }

            var jwtKey = Environment.GetEnvironmentVariable("JWT_KEY")
                ?? _configuration["Jwt:Key"]
                ?? "super-secret-key-1234567890-min-length-32-chars";

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, user.Role.ToString())
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddDays(7),
                SigningCredentials = creds
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var securityToken = tokenHandler.CreateToken(tokenDescriptor);
            string token = tokenHandler.WriteToken(securityToken);

            return Ok(new LoginResponse
            {
                Token = token,
                UserId = user.Id,
                Username = user.Username,
                Role = user.Role,
                PlanId = user.SubscriptionId,
                PlanName = user.Subscription?.Name ?? "Standard",
                SubscriptionExpireDate = user.SubscriptionExpireDate
            });
        }

        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] JsonElement payload)
        {
            string? email = payload.ValueKind switch
            {
                JsonValueKind.String => payload.GetString(),
                JsonValueKind.Object when payload.TryGetProperty("email", out var prop) => prop.GetString(),
                JsonValueKind.Object when payload.TryGetProperty("Email", out var prop) => prop.GetString(),
                _ => null
            };

            if (string.IsNullOrWhiteSpace(email))
                return BadRequest(new ApiMessageResponse { Message = "Vui lòng nhập email." });

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email.Trim());
            if (user == null)
                return BadRequest(new ApiMessageResponse { Message = "Email không tồn tại trong hệ thống." });

            var code = Random.Shared.Next(100000, 999999).ToString();
            user.ResetToken = code;
            user.ResetTokenExpiry = DateTime.UtcNow.AddMinutes(15);
            await _context.SaveChangesAsync();

            try
            {
                await _emailService.SendEmailAsync(
                    email.Trim(),
                    "Mã xác nhận quên mật khẩu - Cadenza",
                    $"<h1>Mã xác nhận của bạn là: <b style='color:#F59E0B; font-size: 24px'>{code}</b></h1><p>Mã có hiệu lực trong 15 phút. Vui lòng không chia sẻ cho bất kỳ ai.</p>");
                return Ok(new ApiMessageResponse { Message = "Mã xác nhận đã được gửi vào email của bạn." });
            }
            catch (Exception ex)
            {
                // In Development without SMTP configured, return helpful message with code hint
                return StatusCode(500, new ApiMessageResponse { Message = "Chưa cấu hình SMTP gửi email: " + ex.Message });
            }
        }

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email.Trim());
            if (user == null)
                return BadRequest(new ApiMessageResponse { Message = "Email không tồn tại." });

            if (user.ResetToken != request.Code || !user.ResetTokenExpiry.HasValue || user.ResetTokenExpiry < DateTime.UtcNow)
            {
                return BadRequest(new ApiMessageResponse { Message = "Mã xác nhận không đúng hoặc đã hết hạn." });
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            user.ResetToken = null;
            user.ResetTokenExpiry = null;
            await _context.SaveChangesAsync();

            return Ok(new ApiMessageResponse { Message = "Đổi mật khẩu thành công! Vui lòng đăng nhập lại." });
        }
    }
}
