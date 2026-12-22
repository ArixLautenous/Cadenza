namespace Shared.DTOs
{
    public class SongDto
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string ArtistName { get; set; } = string.Empty;
        public string AlbumName { get; set; } = string.Empty;
        public int? AlbumId { get; set; }
        public int GenreId { get; set; }
        public string GenreName { get; set; } = string.Empty;

        public double Duration { get; set; } // Duration in seconds
        public string ThumbnailUrl { get; set; } = string.Empty;

        public bool IsExclusive { get; set; }
        public bool IsLocked { get; set; } = false;
        public int ListenCount { get; set; }
        public int UploadedById { get; set; }
        public DateTime UploadedDate { get; set; }

        // Karaoke / AI Stem separation
        public string? InstrumentalUrl { get; set; }
        public string? VocalUrl { get; set; }
        public string? Lyrics { get; set; }
        public bool HasStems => !string.IsNullOrEmpty(InstrumentalUrl) && !string.IsNullOrEmpty(VocalUrl);
    }
}
