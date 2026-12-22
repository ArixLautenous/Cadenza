using Microsoft.EntityFrameworkCore;
using NAudio.Wave;
using RX_Server.Entities;
using Shared.Enums;

namespace RX_Server.Data
{
    public static class DbInitializer
    {
        public static void Seed(AppDbContext context, string webRootPath)
        {
            // 1. Seed Subscriptions (explicit IDs 1, 2, 3 match PlanType enum)
            if (!context.Subscriptions.Any())
            {
                var subscriptions = new[]
                {
                    new Subscription
                    {
                        Id = 1,
                        Name = "Standard",
                        Price = 0,
                        MaxBitrate = 128,
                        AllowExclusiveContent = false,
                        Description = "Nghe nhạc miễn phí ở chất lượng tiêu chuẩn MP3 128kbps."
                    },
                    new Subscription
                    {
                        Id = 2,
                        Name = "Like a Pro",
                        Price = 29000,
                        MaxBitrate = 256,
                        AllowExclusiveContent = false,
                        Description = "Nghe nhạc chất lượng cao AAC 256kbps không gián đoạn và mở khóa EQ."
                    },
                    new Subscription
                    {
                        Id = 3,
                        Name = "Audiophile",
                        Price = 59000,
                        MaxBitrate = 1411,
                        AllowExclusiveContent = true,
                        Description = "Âm thanh Lossless chuẩn phòng thu và quyền truy cập các bản Demo độc quyền."
                    }
                };
                context.Subscriptions.AddRange(subscriptions);
                context.SaveChanges();
            }

            // 2. Seed Genres (explicit IDs 1..5)
            if (!context.Genres.Any())
            {
                var genres = new[]
                {
                    new Genre { Id = 1, Name = "Pop", Description = "Nhạc Pop hiện đại dễ nghe và giàu giai điệu." },
                    new Genre { Id = 2, Name = "Rock", Description = "Nhạc Rock mạnh mẽ và giàu năng lượng." },
                    new Genre { Id = 3, Name = "Ballad", Description = "Nhạc nhẹ trữ tình sâu lắng." },
                    new Genre { Id = 4, Name = "Indie", Description = "Âm nhạc độc lập mang màu sắc riêng biệt." },
                    new Genre { Id = 5, Name = "Rap", Description = "Rap / Hip-hop cá tính và hiện đại." }
                };
                context.Genres.AddRange(genres);
                context.SaveChanges();
            }

            // 3. Seed Demo Users (password for all demo accounts: 12345678)
            var demoHash = BCrypt.Net.BCrypt.HashPassword("12345678");
            if (!context.Users.Any())
            {
                var avatarFile = ResolveExistingFile(
                    Path.Combine(webRootPath, "Images", "avatars"),
                    "1_639022110293809233.jpg");

                var artist = new User
                {
                    Id = 1,
                    Username = "artist",
                    Email = "artist@cadenza.app",
                    PasswordHash = demoHash,
                    Role = UserRole.Producer,
                    SubscriptionId = 3,
                    SubscriptionExpireDate = DateTime.UtcNow.AddYears(1),
                    ProfileImageUrl = avatarFile
                };

                var pro = new User
                {
                    Id = 2,
                    Username = "pro",
                    Email = "pro@cadenza.app",
                    PasswordHash = demoHash,
                    Role = UserRole.Listener,
                    SubscriptionId = 2,
                    SubscriptionExpireDate = DateTime.UtcNow.AddDays(30)
                };

                var listener = new User
                {
                    Id = 3,
                    Username = "listener",
                    Email = "listener@cadenza.app",
                    PasswordHash = demoHash,
                    Role = UserRole.Listener,
                    SubscriptionId = 1,
                    SubscriptionExpireDate = null
                };

                context.Users.AddRange(artist, pro, listener);
                context.SaveChanges();

                context.ArtistProfiles.Add(new ArtistProfile
                {
                    Id = 1,
                    UserId = artist.Id,
                    Bio = "Nghệ sĩ & Nhà sản xuất âm thanh độ phân giải cao trên Cadenza Studio. Chuyên thực hiện các bản thu Lossless và Karaoke Stem AI.",
                    IsVerified = true,
                    FollowersCount = 12850
                });
                context.SaveChanges();
            }

            var defaultArtist = context.Users.OrderBy(u => u.Id).FirstOrDefault(u => u.Username == "artist")
                ?? context.Users.OrderBy(u => u.Id).First();

            // 4. Seed Albums
            if (!context.Albums.Any())
            {
                var albums = new[]
                {
                    new Album
                    {
                        Id = 1,
                        Title = "Cadenza Audiophile Sessions",
                        ArtistId = defaultArtist.Id,
                        ReleaseDate = new DateTime(2025, 11, 15, 0, 0, 0, DateTimeKind.Utc),
                        CoverImageUrl = "22.jpeg"
                    },
                    new Album
                    {
                        Id = 2,
                        Title = "Midnight Echoes",
                        ArtistId = defaultArtist.Id,
                        ReleaseDate = new DateTime(2025, 9, 20, 0, 0, 0, DateTimeKind.Utc),
                        CoverImageUrl = "20.png"
                    },
                    new Album
                    {
                        Id = 3,
                        Title = "Indie Horizon",
                        ArtistId = defaultArtist.Id,
                        ReleaseDate = new DateTime(2025, 6, 10, 0, 0, 0, DateTimeKind.Utc),
                        CoverImageUrl = "13.png"
                    }
                };
                context.Albums.AddRange(albums);
                context.SaveChanges();
            }

            // 5. Seed the 11 existing audio tracks from wwwroot/Audio with exact matching IDs
            if (!context.Songs.Any())
            {
                var songSpecs = new (
                    int Id,
                    string Title,
                    string ArtistName,
                    int GenreId,
                    int? AlbumId,
                    bool IsExclusive,
                    int ListenCount,
                    string CoverFile,
                    string? InstrumentRel,
                    string? VocalRel,
                    string? LyricsFile,
                    string FallbackLyrics)[]
                {
                    (
                        5, "Ánh Đèn Phố Đêm", "Cadenza Acoustic", 3, 3, false, 4820, "5.jpg",
                        null, null, null,
                        "[00:05.00] Ánh đèn vàng buông nhẹ trên góc phố quen\n[00:12.00] Gió đêm khẽ ru từng nhịp thở dịu êm\n[00:20.00] Lặng nghe tiếng đàn trôi theo làn mây bạc\n[00:28.00] Một khoảng trời riêng giữa phố thị vội vàng"
                    ),
                    (
                        6, "Chiều Mưa Rơi Chậm", "Minh Anh", 3, 3, false, 3650, "6.jpg",
                        null, null, null,
                        "[00:04.00] Giọt mưa rơi chậm bên khung cửa nhỏ\n[00:12.00] Ký ức ùa về qua từng nốt piano\n[00:20.00] Giai điệu cũ vang lên thật dịu dàng\n[00:28.00] Như chưa từng có khoảng cách thời gian"
                    ),
                    (
                        9, "Mùa Thu Trong Mắt", "Hoàng Nam", 1, 3, false, 5910, "9.png",
                        null, null, null,
                        "[00:06.00] Nắng thu vương trên mái hiên nhẹ nhàng\n[00:14.00] Bước chân em qua con đường lá vàng\n[00:22.00] Nghe lòng mình như một bản nhạc vui\n[00:30.00] Gửi theo gió những lời ca mới"
                    ),
                    (
                        13, "Chân Trời Tự Do", "The Horizon Band", 4, 3, false, 7120, "13.png",
                        null, null, null,
                        "[00:05.00] Nhìn về phía chân trời xa xôi\n[00:13.00] Nơi ánh bình minh vừa khẽ lên ngôi\n[00:21.00] Mang theo giấc mơ chưa từng dừng lại\n[00:29.00] Hát vang câu ca của ngày mai"
                    ),
                    (
                        14, "Vũ Điệu Ánh Sáng", "Linh Chi", 1, 2, false, 6430, "14.png",
                        null, null, null,
                        "[00:04.00] Nhịp bass trầm vang giữa không gian đêm\n[00:11.00] Ánh đèn neon vẽ nên muôn sắc màu\n[00:19.00] Đắm chìm trong từng thanh âm thật gần\n[00:27.00] Quên đi hết những âu lo thường ngày"
                    ),
                    (
                        16, "Cơn Gió Phương Nam", "Khải Nguyên", 4, 2, false, 4190, "16.png",
                        null, null, null,
                        "[00:06.00] Cơn gió ngang qua cánh đồng yên bình\n[00:14.00] Mang theo hương nắng của buổi sớm mai\n[00:22.00] Đàn guitar khẽ buông từng hợp âm\n[00:30.00] Kể chuyện hành trình qua những miền xa"
                    ),
                    (
                        17, "Nhịp Đập Thành Phố", "K-Flow", 5, 2, false, 8320, "17.png",
                        null, null, null,
                        "[00:03.00] Thành phố lên đèn, nhịp flow bắt đầu\n[00:10.00] Từng dòng suy nghĩ chảy qua microphone\n[00:18.00] Không ngừng cố gắng vượt qua giới hạn\n[00:26.00] Biến giấc mơ nhỏ thành sân khấu lớn"
                    ),
                    (
                        19, "Bản Giao Hưởng Đêm (Demo)", "Cadenza Lab", 2, 1, true, 9240, "19.png",
                        null, null, null,
                        "[00:05.00] [Độc quyền Audiophile]\n[00:12.00] Tiếng guitar điện xé tan màn đêm tĩnh lặng\n[00:20.00] Trống vang dội theo từng nhịp tim mạnh mẽ\n[00:28.00] Đỉnh cao âm thanh Lossless nguyên bản"
                    ),
                    (
                        20, "Midnight Echoes (Karaoke AI)", "Cadenza Studio", 1, 2, false, 11400, "20.png",
                        "Audio/separated/htdemucs/20/no_vocals.wav",
                        "Audio/separated/htdemucs/20/vocals.wav",
                        "Audio/separated/htdemucs/20/lyrics.txt",
                        "[00:05.00] Đêm nay yên tĩnh trong từng làn sóng âm\n[00:14.00] Kéo thanh trượt Vocal để hát Karaoke ngay"
                    ),
                    (
                        22, "Hồng Trần Mộng (BS-Roformer)", "Cadenza Masters", 3, 1, false, 15780, "22.jpeg",
                        "Audio/separated/bs_roformer/22/no_vocals.wav",
                        "Audio/separated/bs_roformer/22/vocals.wav",
                        "Audio/separated/bs_roformer/22/lyrics.txt",
                        "[00:06.00] Đường cao vời vợi mây trôi ngàn dặm\n[00:15.00] Phố vắng ngân vang khúc ca hồng trần\n[00:24.00] Hãy kéo thanh Vocal / Beat để song ca"
                    ),
                    (
                        27, "From You (Audiophile Master)", "Cadenza Exclusive", 4, 1, true, 18920, "27.jpeg",
                        "Audio/separated/bs_roformer/27/no_vocals.wav",
                        "Audio/separated/bs_roformer/27/vocals.wav",
                        "Audio/separated/bs_roformer/27/lyrics.txt",
                        "[00:04.00] [Bản thu độc quyền Audiophile + Stem AI]\n[00:12.00] From you, every melody begins again\n[00:20.00] Warm analog depth in lossless clarity"
                    )
                };

                var songs = new List<Song>();
                int index = 0;
                foreach (var spec in songSpecs)
                {
                    var mp3Path = Path.Combine(webRootPath, "Audio", "128kbps", $"{spec.Id}.mp3");
                    double duration = ProbeAudioDurationSeconds(mp3Path, 195 + (index * 11));

                    string? instUrl = null;
                    string? vocalUrl = null;
                    if (spec.InstrumentRel != null && spec.VocalRel != null)
                    {
                        var instDisk = Path.Combine(webRootPath, spec.InstrumentRel.Replace("/", Path.DirectorySeparatorChar.ToString()));
                        var vocalDisk = Path.Combine(webRootPath, spec.VocalRel.Replace("/", Path.DirectorySeparatorChar.ToString()));
                        if (File.Exists(instDisk) && File.Exists(vocalDisk))
                        {
                            instUrl = spec.InstrumentRel;
                            vocalUrl = spec.VocalRel;
                        }
                    }

                    string? lyrics = spec.FallbackLyrics;
                    if (!string.IsNullOrEmpty(spec.LyricsFile))
                    {
                        var lyricsDisk = Path.Combine(webRootPath, spec.LyricsFile.Replace("/", Path.DirectorySeparatorChar.ToString()));
                        if (File.Exists(lyricsDisk))
                        {
                            var raw = File.ReadAllText(lyricsDisk).Trim();
                            if (!string.IsNullOrWhiteSpace(raw))
                            {
                                // Keep synced demo lyrics readable when auto-transcription is very short/repetitive
                                lyrics = raw.Length > 20 ? $"{spec.FallbackLyrics}\n\n--- Phụ đề AI tự động ---\n{raw}" : spec.FallbackLyrics;
                            }
                        }
                    }

                    songs.Add(new Song
                    {
                        Id = spec.Id,
                        Title = spec.Title,
                        ArtistName = spec.ArtistName,
                        GenreId = spec.GenreId,
                        AlbumId = spec.AlbumId,
                        IsExclusive = spec.IsExclusive,
                        ListenCount = spec.ListenCount,
                        Duration = duration,
                        CoverImageUrl = spec.CoverFile,
                        InstrumentUrl = instUrl,
                        VocalUrl = vocalUrl,
                        Lyrics = lyrics,
                        UploadedById = defaultArtist.Id,
                        UploadedDate = DateTime.UtcNow.AddDays(-(songSpecs.Length - index) * 3)
                    });
                    index++;
                }

                context.Songs.AddRange(songs);
                context.SaveChanges();
            }

            // 6. Seed Sample Playlists
            if (!context.Playlists.Any())
            {
                var p1 = new Playlist
                {
                    Id = 1,
                    Name = "Tuyển Tập Lossless & Karaoke",
                    UserId = defaultArtist.Id,
                    IsPublic = true,
                    CreatedDate = DateTime.UtcNow.AddDays(-12)
                };
                var p2 = new Playlist
                {
                    Id = 2,
                    Name = "Chill Đêm Muộn",
                    UserId = defaultArtist.Id,
                    IsPublic = true,
                    CreatedDate = DateTime.UtcNow.AddDays(-5)
                };
                context.Playlists.AddRange(p1, p2);
                context.SaveChanges();

                var playlistSongs = new[]
                {
                    new PlaylistSong { PlaylistId = 1, SongId = 22, OrderIndex = 0, AddedDate = DateTime.UtcNow.AddDays(-12) },
                    new PlaylistSong { PlaylistId = 1, SongId = 20, OrderIndex = 1, AddedDate = DateTime.UtcNow.AddDays(-11) },
                    new PlaylistSong { PlaylistId = 1, SongId = 27, OrderIndex = 2, AddedDate = DateTime.UtcNow.AddDays(-10) },
                    new PlaylistSong { PlaylistId = 1, SongId = 19, OrderIndex = 3, AddedDate = DateTime.UtcNow.AddDays(-9) },
                    new PlaylistSong { PlaylistId = 2, SongId = 5, OrderIndex = 0, AddedDate = DateTime.UtcNow.AddDays(-5) },
                    new PlaylistSong { PlaylistId = 2, SongId = 6, OrderIndex = 1, AddedDate = DateTime.UtcNow.AddDays(-4) },
                    new PlaylistSong { PlaylistId = 2, SongId = 13, OrderIndex = 2, AddedDate = DateTime.UtcNow.AddDays(-3) },
                    new PlaylistSong { PlaylistId = 2, SongId = 16, OrderIndex = 3, AddedDate = DateTime.UtcNow.AddDays(-2) }
                };
                context.PlaylistSongs.AddRange(playlistSongs);
                context.SaveChanges();
            }

            // 7. Sync PostgreSQL sequences after explicit-ID seeding so future inserts never collide
            if (context.Database.IsNpgsql())
            {
                SyncPostgresSequences(context);
            }
        }

        private static string? ResolveExistingFile(string folder, string fileName)
        {
            var full = Path.Combine(folder, fileName);
            return File.Exists(full) ? fileName : null;
        }

        private static double ProbeAudioDurationSeconds(string filePath, double fallbackSeconds)
        {
            try
            {
                if (!File.Exists(filePath)) return fallbackSeconds;
                using var reader = new MediaFoundationReader(filePath);
                var secs = reader.TotalTime.TotalSeconds;
                return secs > 0 ? Math.Round(secs, 2) : fallbackSeconds;
            }
            catch
            {
                return fallbackSeconds;
            }
        }

        private static void SyncPostgresSequences(AppDbContext context)
        {
            var tables = new[] { "Subscriptions", "Genres", "Users", "ArtistProfiles", "Albums", "Songs", "Playlists", "PlaylistSongs", "Transactions" };
            foreach (var table in tables)
            {
                try
                {
                    var sql = $@"
                        SELECT setval(
                            pg_get_serial_sequence('""{table}""', 'Id'),
                            COALESCE((SELECT MAX(""Id"") FROM ""{table}""), 0) + 1,
                            false
                        );";
                    context.Database.ExecuteSqlRaw(sql);
                }
                catch
                {
                    // Ignore if table/sequence is empty or does not exist
                }
            }
        }
    }
}
