using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RX_Server.Data
{
    /// <summary>
    /// Always targets PostgreSQL / Supabase at design time so EF Core migrations
    /// remain pure PostgreSQL DDL regardless of local SQLite dev fallback.
    /// </summary>
    public class PostgresDesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=cadenza;Username=postgres;Password=postgres");
            return new AppDbContext(optionsBuilder.Options);
        }
    }
}
