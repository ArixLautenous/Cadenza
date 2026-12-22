using Microsoft.EntityFrameworkCore;
using RX_Server.Entities;

namespace RX_Server.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Subscription> Subscriptions { get; set; }
        public DbSet<ArtistProfile> ArtistProfiles { get; set; }
        public DbSet<Transaction1> Transactions { get; set; }
        public DbSet<Song> Songs { get; set; }
        public DbSet<Album> Albums { get; set; }
        public DbSet<Playlist> Playlists { get; set; }
        public DbSet<PlaylistSong> PlaylistSongs { get; set; }
        public DbSet<Genre> Genres { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Users
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasIndex(u => u.Username).IsUnique();
                entity.HasIndex(u => u.Email);
                entity.Property(u => u.SubscriptionId).HasDefaultValue(1);
                entity.HasOne(u => u.Subscription)
                    .WithMany()
                    .HasForeignKey(u => u.SubscriptionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // User - ArtistProfile: 1-1
            modelBuilder.Entity<ArtistProfile>()
                .HasOne(ap => ap.User)
                .WithOne(u => u.ArtistProfile)
                .HasForeignKey<ArtistProfile>(ap => ap.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Album - Artist (User): 1-N (explicit navigation to prevent shadow UserId column)
            modelBuilder.Entity<Album>()
                .HasOne(a => a.Artist)
                .WithMany(u => u.Albums)
                .HasForeignKey(a => a.ArtistId)
                .OnDelete(DeleteBehavior.Restrict);

            // Song configuration (explicit UploadedById FK to prevent shadow UploaderId column)
            modelBuilder.Entity<Song>(entity =>
            {
                entity.HasOne(s => s.Uploader)
                    .WithMany()
                    .HasForeignKey(s => s.UploadedById)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(s => s.Genre)
                    .WithMany(g => g.Songs)
                    .HasForeignKey(s => s.GenreId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(s => s.Album)
                    .WithMany(a => a.Songs)
                    .HasForeignKey(s => s.AlbumId)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(s => s.UploadedDate);
                entity.HasIndex(s => s.IsExclusive);
                entity.HasIndex(s => s.GenreId);
                entity.HasIndex(s => s.AlbumId);
            });

            // Playlist - User
            modelBuilder.Entity<Playlist>()
                .HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Playlist - Song: N-N via PlaylistSong
            modelBuilder.Entity<PlaylistSong>(entity =>
            {
                entity.HasOne(ps => ps.Playlist)
                    .WithMany(p => p.PlaylistSongs)
                    .HasForeignKey(ps => ps.PlaylistId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(ps => ps.Song)
                    .WithMany(s => s.InPlaylists)
                    .HasForeignKey(ps => ps.SongId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(ps => new { ps.PlaylistId, ps.SongId }).IsUnique();
                entity.HasIndex(ps => ps.OrderIndex);
            });

            // Subscription precision
            modelBuilder.Entity<Subscription>(entity =>
            {
                entity.Property(s => s.Price).HasPrecision(18, 2);
            });

            // Transactions table & relations
            modelBuilder.Entity<Transaction1>(entity =>
            {
                entity.ToTable("Transactions");
                entity.Property(t => t.Amount).HasPrecision(18, 2);
                entity.HasOne(t => t.User)
                    .WithMany()
                    .HasForeignKey(t => t.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(t => t.Plan)
                    .WithMany()
                    .HasForeignKey(t => t.PlanId)
                    .OnDelete(DeleteBehavior.Restrict);
                entity.HasIndex(t => t.UserId);
            });
        }
    }
}
