using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RX_Server.Data;
using RX_Server.Entities;
using Shared.DTOs;
using Shared.DTOs.Subscription;
using Shared.Enums;
using System.Security.Claims;

namespace RX_Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PaymentController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PaymentController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost("upgrade")]
        public async Task<IActionResult> UpgradePlan([FromBody] UpgradeRequest1 request)
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdStr, out var userId)) return Unauthorized();

            var user = await _context.Users.FindAsync(userId);
            var plan = await _context.Subscriptions.FindAsync(request.PlanId);

            if (user == null || plan == null)
                return BadRequest(new ApiMessageResponse { Message = "Người dùng hoặc gói đăng ký không hợp lệ." });

            user.SubscriptionId = plan.Id;
            user.SubscriptionExpireDate = plan.Id == 1 ? null : DateTime.UtcNow.AddMonths(1);

            var transaction = new Transaction1
            {
                UserId = user.Id,
                PlanId = plan.Id,
                Amount = plan.Price,
                TransactionDate = DateTime.UtcNow,
                PaymentMethod = string.IsNullOrWhiteSpace(request.PaymentMethod) ? "Card" : request.PaymentMethod,
                Status = TransactionStatus1.Success.ToString(),
                Description = $"Nâng cấp gói {plan.Name}"
            };

            _context.Transactions.Add(transaction);
            await _context.SaveChangesAsync();

            return Ok(new ApiMessageResponse
            {
                Message = $"Nâng cấp lên gói {plan.Name} thành công!",
                Id = plan.Id,
                ExpireDate = user.SubscriptionExpireDate,
                TransactionId = transaction.Id
            });
        }
    }
}
