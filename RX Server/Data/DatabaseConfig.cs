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
        string Reason,
        bool IsFallback = false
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

            var dbPassword = (Environment.GetEnvironmentVariable("SUPABASE_DB_PASSWORD")
                ?? configuration["Supabase:DbPassword"]
                ?? string.Empty).Trim();

            rawConn = InjectDatabasePassword(rawConn, dbPassword);

            var sqlitePath = Path.Combine(contentRootPath, "cadenza_dev.db");
            var sqliteConn = $"Data Source={sqlitePath}";

            if (providerRaw.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                var conn = rawConn.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase)
                    ? rawConn
                    : sqliteConn;
                return new ResolvedDatabaseConfig(DatabaseProviderKind.Sqlite, conn, "DB_PROVIDER=Sqlite");
            }

            bool hasPlaceholder = rawConn.Contains("your_host", StringComparison.OrdinalIgnoreCase)
                || rawConn.Contains("your_db", StringComparison.OrdinalIgnoreCase)
                || rawConn.Contains("your_password", StringComparison.OrdinalIgnoreCase)
                || rawConn.Contains("YOUR-DATABASE-PASSWORD", StringComparison.OrdinalIgnoreCase)
                || rawConn.Contains("<PASSWORD>", StringComparison.OrdinalIgnoreCase);

            bool hasUsablePostgres = !string.IsNullOrWhiteSpace(rawConn)
                && !hasPlaceholder
                && !rawConn.StartsWith("Data Source=", StringComparison.OrdinalIgnoreCase);

            bool strictFailFast = string.Equals(
                Environment.GetEnvironmentVariable("DB_STRICT_FAILFAST"),
                "true",
                StringComparison.OrdinalIgnoreCase);

            if (providerRaw.Equals("Postgres", StringComparison.OrdinalIgnoreCase)
                || providerRaw.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase)
                || providerRaw.Equals("Supabase", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(rawConn))
                {
                    if (!strictFailFast)
                    {
                        return new ResolvedDatabaseConfig(
                            DatabaseProviderKind.Sqlite,
                            sqliteConn,
                            "Fallback to local SQLite (missing DB_CONNECTION_STRING)",
                            IsFallback: true);
                    }
                    throw new InvalidOperationException("DB_PROVIDER=Postgres requires DB_CONNECTION_STRING.");
                }

                if (hasPlaceholder)
                {
                    if (!strictFailFast)
                    {
                        return new ResolvedDatabaseConfig(
                            DatabaseProviderKind.Sqlite,
                            sqliteConn,
                            "Fallback to local SQLite (SUPABASE_DB_PASSWORD not configured yet)",
                            IsFallback: true);
                    }
                    throw new InvalidOperationException("Vui lòng điền mật khẩu database Supabase vào dòng SUPABASE_DB_PASSWORD= trong file RX Server/.env.");
                }

                var normalized = NormalizePostgresConnectionString(rawConn);
                if (!strictFailFast && !CanConnectPostgresQuick(normalized))
                {
                    return new ResolvedDatabaseConfig(
                        DatabaseProviderKind.Sqlite,
                        sqliteConn,
                        "Fallback to local SQLite (Supabase PostgreSQL unreachable)",
                        IsFallback: true);
                }

                return new ResolvedDatabaseConfig(
                    DatabaseProviderKind.Postgres,
                    normalized,
                    "Connected to Supabase PostgreSQL (Primary)",
                    IsFallback: false);
            }

            // Auto mode: Cloud-first (Supabase PostgreSQL), automatic local SQLite fallback
            if (!hasUsablePostgres)
            {
                return new ResolvedDatabaseConfig(
                    DatabaseProviderKind.Sqlite,
                    sqliteConn,
                    "Auto fallback to local SQLite (no Supabase/PostgreSQL connection configured)",
                    IsFallback: true);
            }

            var pgConn = NormalizePostgresConnectionString(rawConn);

            if (!CanConnectPostgresQuick(pgConn))
            {
                return new ResolvedDatabaseConfig(
                    DatabaseProviderKind.Sqlite,
                    sqliteConn,
                    "Auto fallback to local SQLite (Supabase PostgreSQL unreachable)",
                    IsFallback: true);
            }

            return new ResolvedDatabaseConfig(
                DatabaseProviderKind.Postgres,
                pgConn,
                "Connected to Supabase PostgreSQL (Primary)",
                IsFallback: false);
        }

        public static string InjectDatabasePassword(string rawConn, string? dbPassword)
        {
            if (string.IsNullOrWhiteSpace(rawConn) || string.IsNullOrWhiteSpace(dbPassword))
                return rawConn;

            bool isUri = rawConn.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
                || rawConn.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase);

            var encoded = isUri ? Uri.EscapeDataString(dbPassword) : dbPassword;
            return rawConn
                .Replace("[YOUR-DATABASE-PASSWORD]", encoded, StringComparison.OrdinalIgnoreCase)
                .Replace("<PASSWORD>", encoded, StringComparison.OrdinalIgnoreCase);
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
                    Timeout = 5,
                    CommandTimeout = 5
                };

                if (string.IsNullOrWhiteSpace(csb.Host))
                    return false;

                // Fast TCP probe so unreachable hosts fail over to SQLite in <= 2.5s
                using (var tcp = new System.Net.Sockets.TcpClient())
                {
                    var connectTask = tcp.ConnectAsync(csb.Host, csb.Port > 0 ? csb.Port : 5432);
                    if (!connectTask.Wait(2500) || !tcp.Connected)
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
