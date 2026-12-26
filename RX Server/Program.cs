using DotNetEnv;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using RX_Server.Data;
using RX_Server.Services;

var builder = WebApplication.CreateBuilder(args);

// Load .env from ContentRootPath reliably
var envPath = Path.Combine(builder.Environment.ContentRootPath, ".env");
if (File.Exists(envPath))
{
    Env.Load(envPath);
}

// Resolve DB Provider: Supabase/PostgreSQL when configured & reachable, otherwise SQLite dev fallback
var dbConfig = DatabaseConfig.Resolve(
    builder.Configuration,
    builder.Environment.ContentRootPath,
    builder.Environment.IsDevelopment());

builder.Services.AddSingleton(dbConfig);
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (dbConfig.Provider == DatabaseProviderKind.Postgres)
    {
        options.UseNpgsql(dbConfig.ConnectionString);
    }
    else
    {
        options.UseSqlite(dbConfig.ConnectionString);
    }
});

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

// CORS (must allow Web Audio API / cross-origin media & expose range headers)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? new[] { "*" };
bool allowAllCors = allowedOrigins.Contains("*")
    || allowedOrigins.Any(o => o.Contains("your-production-domain.com", StringComparison.OrdinalIgnoreCase));

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowSpecificOrigins", policy =>
    {
        if (allowAllCors)
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .WithExposedHeaders("Content-Range", "Accept-Ranges", "Content-Length");
        }
        else
        {
            policy.SetIsOriginAllowed(origin =>
                  {
                      if (allowedOrigins.Contains(origin, StringComparer.OrdinalIgnoreCase))
                          return true;
                      if (Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                          return uri.Host is "localhost" or "127.0.0.1";
                      return false;
                  })
                  .AllowAnyMethod()
                  .AllowAnyHeader()
                  .AllowCredentials()
                  .WithExposedHeaders("Content-Range", "Accept-Ranges", "Content-Length");
        }
    });
});

// Application Services
builder.Services.AddHttpClient<ISupabaseStorageService, SupabaseStorageService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IStreamingService, StreamingService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IAudioProcessingService, AudioProcessingService>();

// JWT Authentication (loaded from JWT_KEY env / .env, never hardcoded)
var jwtProvider = JwtSecretProvider.Create(builder.Configuration, builder.Environment);
builder.Services.AddSingleton(jwtProvider);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = jwtProvider.SigningKey
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/api/songs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

var app = builder.Build();

var resolvedWebRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
MediaUrlHelper.Configure(resolvedWebRoot, () =>
    !dbConfig.IsFallback && app.Services.GetRequiredService<ISupabaseStorageService>().IsOnline);

// Initialize DB & Seed Data
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    if (jwtProvider.IsEphemeralDevelopmentKey)
    {
        logger.LogWarning("JWT_KEY is not configured in .env; using an ephemeral Development signing key. Tokens will reset on server restart.");
    }
    if (dbConfig.IsFallback)
    {
        logger.LogWarning("Đang chạy ở chế độ DỰ PHÒNG LOCAL ({Reason}) — sử dụng SQLite (cadenza_dev.db) và tài nguyên wwwroot.", dbConfig.Reason);
    }
    try
    {
        logger.LogInformation("Database provider selected: {Provider} ({Reason})", dbConfig.Provider, dbConfig.Reason);
        var context = services.GetRequiredService<AppDbContext>();

        if (context.Database.IsSqlite())
        {
            context.Database.EnsureCreated();
        }
        else
        {
            context.Database.Migrate();
        }

        var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
        DbInitializer.Seed(context, webRoot);
        logger.LogInformation("Database initialized and seeded successfully.");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error initializing database.");
    }
}

// Swagger & OpenAPI
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapOpenApi();
}
else
{
    app.UseHttpsRedirection();
}

// CORS MUST run BEFORE StaticFiles so Web Audio API can decode stem WAV files & covers
app.UseCors("AllowSpecificOrigins");

var provider = new FileExtensionContentTypeProvider();
provider.Mappings[".wav"] = "audio/wav";
provider.Mappings[".flac"] = "audio/flac";
provider.Mappings[".m4a"] = "audio/mp4";
provider.Mappings[".mp3"] = "audio/mpeg";
provider.Mappings[".aac"] = "audio/aac";
provider.Mappings[".wma"] = "audio/x-ms-wma";
provider.Mappings[".ogg"] = "audio/ogg";
provider.Mappings[".opus"] = "audio/opus";
provider.Mappings[".webp"] = "image/webp";
provider.Mappings[".lrc"] = "text/plain; charset=utf-8";

app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = provider,
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers["Access-Control-Allow-Origin"] = "*";
        ctx.Context.Response.Headers["Access-Control-Expose-Headers"] = "Content-Range, Accept-Ranges, Content-Length";
    }
});

// Serve built RX_Client_Web/dist directly from http://localhost:5158/ when available
var webDistPath = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "RX_Client_Web", "dist"));
if (Directory.Exists(webDistPath))
{
    var webFileProvider = new PhysicalFileProvider(webDistPath);
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = webFileProvider });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = webFileProvider });
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (Directory.Exists(webDistPath))
{
    var spaIndexPath = Path.Combine(webDistPath, "index.html");
    app.MapFallback(async context =>
    {
        var path = context.Request.Path.Value ?? string.Empty;
        if (path.StartsWith("/api", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/Audio", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/Images", StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        if (File.Exists(spaIndexPath))
        {
            context.Response.ContentType = "text/html; charset=utf-8";
            await context.Response.SendFileAsync(spaIndexPath);
        }
        else
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
        }
    });
}

app.Run();
