using DotNetEnv;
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
            var envPath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
            if (File.Exists(envPath))
            {
                Env.Load(envPath);
            }

            var rawConn = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")?.Trim();
            var connectionString = !string.IsNullOrWhiteSpace(rawConn)
                && !rawConn.Contains("your_", StringComparison.OrdinalIgnoreCase)
                && !rawConn.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase)
                ? DatabaseConfig.NormalizePostgresConnectionString(rawConn)
                : "Host=localhost;Port=5432;Database=cadenza_design_time";

            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            optionsBuilder.UseNpgsql(connectionString);
            return new AppDbContext(optionsBuilder.Options);
        }
    }
}
