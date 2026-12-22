namespace Shared.DTOs
{
    public class PlaylistDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsPublic { get; set; }
        public DateTime CreatedDate { get; set; }
        public int SongCount { get; set; }
        public string? CoverUrl { get; set; }
    }

    public class PlaylistDetailDto : PlaylistDto
    {
        public List<SongDto> Songs { get; set; } = new List<SongDto>();
    }

    public class CreatePlaylistRequest
    {
        public string Name { get; set; } = string.Empty;
        public bool IsPublic { get; set; } = true;
    }

    public class UpdatePlaylistRequest
    {
        public string Name { get; set; } = string.Empty;
        public bool IsPublic { get; set; } = true;
    }

    public class AddPlaylistSongRequest
    {
        public int SongId { get; set; }
    }
}
