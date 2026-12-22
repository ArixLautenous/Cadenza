using Shared.Enums;

namespace Shared.DTOs
{
    public class UserProfileDto
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? ProfileImageUrl { get; set; }
        public UserRole Role { get; set; }

        // Subscription tier info
        public int PlanId { get; set; } = 1;
        public string PlanName { get; set; } = "Standard";
        public int MaxBitrate { get; set; } = 128;
        public DateTime? SubscriptionExpireDate { get; set; }

        // Artist profile info
        public bool IsArtist { get; set; } = false;
        public string Bio { get; set; } = string.Empty;
        public int FollowersCount { get; set; } = 0;
        public bool IsVerified { get; set; } = false;
        public int TotalListens { get; set; } = 0;

        // Uploaded content
        public List<SongDto> UploadedSongs { get; set; } = new List<SongDto>();
        public List<AlbumDto> Albums { get; set; } = new List<AlbumDto>();
    }
}
