namespace Shared.DTOs
{
    public class GenreDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int SongCount { get; set; }
    }

    public class AlbumDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public int ArtistId { get; set; }
        public string ArtistName { get; set; } = string.Empty;
        public DateTime ReleaseDate { get; set; }
        public string CoverImageUrl { get; set; } = string.Empty;
        public int SongCount { get; set; }
        public List<SongDto> Songs { get; set; } = new List<SongDto>();
    }

    public class SubscriptionPlanDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int MaxBitrate { get; set; }
        public bool AllowExclusiveContent { get; set; }
        public string Description { get; set; } = string.Empty;
    }

    public class UpdateBioRequest
    {
        public string Bio { get; set; } = string.Empty;
    }

    public class UpdateUsernameRequest
    {
        public string NewUsername { get; set; } = string.Empty;
    }

    public class UpdateEmailRequest
    {
        public string Email { get; set; } = string.Empty;
    }

    public class ForgotPasswordDto
    {
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordDto
    {
        public string Email { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    public class ChangePasswordDto
    {
        public string OldPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    public class ApiMessageResponse
    {
        public string Message { get; set; } = string.Empty;
        public int? Id { get; set; }
        public string? Url { get; set; }
        public DateTime? ExpireDate { get; set; }
        public int? TransactionId { get; set; }
    }
}
