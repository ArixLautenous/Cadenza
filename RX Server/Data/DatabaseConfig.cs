using Npgsql;

namespace RX_Server.Data
{
    public enum DatabaseProviderKind
    {
        Sqlite,
        Postgres
    }

    public sealed record ResolvedDatabaseConfig(
        DatabaseProviderKind Provider,
        string ConnectionString,
        string Reason
    );

    public static class DatabaseConfig
    {
        public static ResolvedDatabaseConfig Resolve(
            IConfiguration configuration,
            string contentRootPath,
            bool isDevelopment)
        {
            var providerRaw = (Environment.GetEnvironmentVariable("DB_PROVIDER")
                ?? configuration["Database:Provider"]
                ?? "Auto").Trim();

            var rawConn = (Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")
                ?? configuration.GetConnectionString("DefaultConnection")
                ?? string.Empty).Trim();

            var sqlitePath = Path.Combine(contentRootPath, "cadenza_dev.db");
            var sqliteConn = $"Data Source={sqlitePath}";

            if (providerRaw.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                var conn = rawConn.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase)
                    ? rawConn
                    : sqliteConn;
                return new ResolvedDatabaseConfig(DatabaseProviderKind.Sqlite, conn, "DB_PROVIDER=Sqlite");
            }

            bool hasUsablePostgres = !string.IsNullOrWhiteSpace(rawConn)
                && !rawConn.Contains("your_host", StringComparison.OrdinalIgnoreCase)
                && !rawConn.Contains("your_db", StringComparison.OrdinalIgnoreCase)
                && !rawConn.Contains("your_password", StringComparison.OrdinalIgnoreCase)
                && !rawConn.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase);

            if (providerRaw.Equals("Postgres", StringComparison.OrdinalIgnoreCase)
                || providerRaw.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase)
                || providerRaw.Equals("Supabase", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(rawConn))
                    throw new InvalidOperationException("DB_PROVIDER=Postgres requires DB_CONNECTION_STRING.");
                var normalized = NormalizePostgresConnectionString(rawConn);
                return new ResolvedDatabaseConfig(DatabaseProviderKind.Postgres, normalized, $"DB_PROVIDER={providerRaw}");
            }

            // Auto mode
            if (!hasUsablePostgres)
            {
                return new ResolvedDatabaseConfig(
                    DatabaseProviderKind.Sqlite,
                    sqliteConn,
                    "Auto fallback to SQLite (no Supabase/PostgreSQL connection configured)");
            }

            var pgConn = NormalizePostgresConnectionString(rawConn);

            if (!CanConnectPostgresQuick(pgConn))
            {
                return new ResolvedDatabaseConfig(
                    DatabaseProviderKind.Sqlite,
                    sqliteConn,
                    "Auto fallback to SQLite (configured PostgreSQL host unreachable)");
            }

            return new ResolvedDatabaseConfig(
                DatabaseProviderKind.Postgres,
                pgConn,
                "Auto detected reachable PostgreSQL/Supabase connection");
        }

        public static string NormalizePostgresConnectionString(string input)
        {
            if (input.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
                || input.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            {
                var uri = new Uri(input);
                var userInfo = uri.UserInfo.Split(':', 2);
                var username = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : string.Empty;
                var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
                var database = uri.AbsolutePath.TrimStart('/');
                if (string.IsNullOrEmpty(database)) database = "postgres";

                var builder = new NpgsqlConnectionStringBuilder
                {
                    Host = uri.Host,
                    Port = uri.Port > 0 ? uri.Port : 5432,
                    Database = database,
                    Username = username,
                    Password = password,
                    SslMode = SslMode.Require
                };

                // Supabase Transaction Pooler (PgBouncer on port 6543)
                if (builder.Port == 6543)
                {
                    builder.MaxAutoPrepare = 0;
                    builder.NoResetOnClose = true;
                }

                return builder.ConnectionString;
            }

            try
            {
                var builder = new NpgsqlConnectionStringBuilder(input);
                if (builder.Port == 6543)
                {
                    builder.MaxAutoPrepare = 0;
                    builder.NoResetOnClose = true;
                }
                return builder.ConnectionString;
            }
            catch
            {
                return input;
            }
        }

        private static bool CanConnectPostgresQuick(string connectionString)
        {
            try
            {
                var csb = new NpgsqlConnectionStringBuilder(connectionString)
                {
                    Timeout = 2,
                    CommandTimeout = 2
                };

                if (string.IsNullOrWhiteSpace(csb.Host))
                    return false;

                // Fast TCP probe so unreachable hosts fail over to SQLite in <= 1.5s
                using (var tcp = new System.Net.Sockets.TcpClient())
                {
                    var connectTask = tcp.ConnectAsync(csb.Host, csb.Port > 0 ? csb.Port : 5432);
                    if (!connectTask.Wait(1500) || !tcp.Connected)
                        return false;
                }

                using var conn = new NpgsqlConnection(csb.ConnectionString);
                conn.Open();
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
