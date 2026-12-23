using System.Reflection;
using System.Threading.RateLimiting;
using Kage95.Api.Data;
using Kage95.Api.Middleware;
using Kage95.Api.Services;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Read optional root .env for seamless compatibility with local MySQL settings
LoadDotEnvIfExists(Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "..", ".env")));

var connectionString = BuildConnectionString(builder.Configuration);

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<Kage95DbContext>(options =>
        options.UseMySQL(connectionString));
}

builder.Services.AddSingleton<PasswordService>();
builder.Services.AddScoped<PointsService>();
builder.Services.AddScoped<EngagementService>();
builder.Services.AddScoped<ForumService>();
builder.Services.AddScoped<DiscoveryService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "KAGE95 Manga API",
        Version = "v1",
        Description = "ASP.NET Core 10 + EF Core + MySQL API: Auth, Hesabım, Liderlik, Katalog, Okuma Listesi, Bölüm Okuyucu, Arkadaşlık/Engelleme ve Admin/Moderatör Paneli."
    });
    options.OperationFilter<Kage95HeaderOperationFilter>();

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (ctx, ct) =>
    {
        ctx.HttpContext.Response.ContentType = "application/json; charset=utf-8";
        await ctx.HttpContext.Response.WriteAsJsonAsync(
            new { error = "Çok fazla işlem yaptın. Biraz sonra tekrar dene." }, ct);
    };
    options.AddFixedWindowLimiter("auth", limiter =>
    {
        limiter.Window = TimeSpan.FromMinutes(15);
        limiter.PermitLimit = 40;
        limiter.QueueLimit = 0;
    });
    options.AddFixedWindowLimiter("write", limiter =>
    {
        limiter.Window = TimeSpan.FromMinutes(1);
        limiter.PermitLimit = 120;
        limiter.QueueLimit = 0;
    });
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

// Listen on 127.0.0.1:3001 locally (or 0.0.0.0:$PORT in containers) unless ASPNETCORE_URLS or TestServer is used
if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS"))
    && !builder.Environment.IsEnvironment("Testing"))
{
    var inContainer = string.Equals(
        Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"),
        "true",
        StringComparison.OrdinalIgnoreCase);
    var host = Environment.GetEnvironmentVariable("HOST") ?? (inContainer ? "0.0.0.0" : "127.0.0.1");
    var port = Environment.GetEnvironmentVariable("PORT") ?? "3001";
    builder.WebHost.UseUrls($"http://{host}:{port}");
}

var app = builder.Build();

// Ensure uploads directory exists
var uploadsDir = AppPaths.GetUploadsDir(app.Environment.ContentRootPath);
Directory.CreateDirectory(uploadsDir);

// Migrate & seed database on startup (skipped when Testing configures its own DB)
if (!app.Environment.IsEnvironment("Testing"))
{
    const int maxAttempts = 5;
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<Kage95DbContext>();
            await db.Database.MigrateAsync();
            await CatalogSeeder.SeedAsync(db, app.Configuration, app.Environment.ContentRootPath);
            break;
        }
        catch (Exception ex) when (attempt < maxAttempts)
        {
            app.Logger.LogWarning(
                ex,
                "Database startup migration/seed attempt {Attempt}/{MaxAttempts} failed; retrying in 2s...",
                attempt,
                maxAttempts);
            await Task.Delay(TimeSpan.FromSeconds(2));
        }
    }
}

app.UseForwardedHeaders();
app.UseMiddleware<ApiExceptionMiddleware>();

// Swagger UI available at /swagger with X-Kage95: 1 automatically attached for write endpoints
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "KAGE95 Manga API v1");
    options.DocumentTitle = "KAGE95 — Swagger API";
    options.UseRequestInterceptor("(req) => { if (!['GET','HEAD','OPTIONS'].includes((req.method||'GET').toUpperCase())) { req.headers['X-Kage95'] = '1'; } return req; }");
});

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsDir),
    RequestPath = "/uploads"
});

var distDir = AppPaths.ResolveDistDir(app.Environment.ContentRootPath);
if (distDir is not null)
{
    var distProvider = new PhysicalFileProvider(distDir);
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = distProvider });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = distProvider });
}

app.UseRateLimiter();
app.UseMiddleware<SecurityAndSessionMiddleware>();
app.MapControllers();

app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));
app.Map("/api/{**catchall}", () => Results.Json(new { error = "API yolu bulunamadı." }, statusCode: 404));

app.Run();

static void LoadDotEnvIfExists(string path)
{
    if (!File.Exists(path)) return;
    foreach (var raw in File.ReadAllLines(path))
    {
        var line = raw.Trim();
        if (line.Length == 0 || line.StartsWith('#')) continue;
        var eq = line.IndexOf('=');
        if (eq <= 0) continue;
        var key = line[..eq].Trim();
        var value = line[(eq + 1)..].Trim();
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            Environment.SetEnvironmentVariable(key, value);
    }
}

static string BuildConnectionString(IConfiguration config)
{
    var host = Environment.GetEnvironmentVariable("DB_HOST");
    var dbName = Environment.GetEnvironmentVariable("DB_NAME");
    var user = Environment.GetEnvironmentVariable("DB_USER");
    if (!string.IsNullOrWhiteSpace(host) || !string.IsNullOrWhiteSpace(dbName) || !string.IsNullOrWhiteSpace(user))
    {
        var port = Environment.GetEnvironmentVariable("DB_PORT") ?? "3306";
        var pass = Environment.GetEnvironmentVariable("DB_PASSWORD") ?? "";
        return $"Server={host ?? "127.0.0.1"};Port={port};Database={dbName ?? "kage95"};User={user ?? "kage95"};Password={pass};CharSet=utf8mb4;";
    }

    foreach (var urlVar in new[] { "MYSQL_PRIVATE_URL", "MYSQL_URL", "DATABASE_URL" })
    {
        var rawUrl = Environment.GetEnvironmentVariable(urlVar)?.Trim();
        if (!string.IsNullOrWhiteSpace(rawUrl)
            && rawUrl.StartsWith("mysql://", StringComparison.OrdinalIgnoreCase)
            && Uri.TryCreate(rawUrl, UriKind.Absolute, out var uri))
        {
            var userInfo = uri.UserInfo;
            var colonIndex = userInfo.IndexOf(':');
            var urlUser = colonIndex >= 0 ? Uri.UnescapeDataString(userInfo[..colonIndex]) : Uri.UnescapeDataString(userInfo);
            var urlPass = colonIndex >= 0 ? Uri.UnescapeDataString(userInfo[(colonIndex + 1)..]) : "";
            var urlPort = uri.Port > 0 ? uri.Port : 3306;
            var urlDb = uri.AbsolutePath.TrimStart('/');
            if (string.IsNullOrWhiteSpace(urlDb)) urlDb = "kage95";
            return $"Server={uri.Host};Port={urlPort};Database={urlDb};User={urlUser};Password={urlPass};CharSet=utf8mb4;";
        }
    }

    var railwayHost = Environment.GetEnvironmentVariable("MYSQLHOST");
    var railwayDb = Environment.GetEnvironmentVariable("MYSQLDATABASE");
    var railwayUser = Environment.GetEnvironmentVariable("MYSQLUSER");
    if (!string.IsNullOrWhiteSpace(railwayHost) || !string.IsNullOrWhiteSpace(railwayDb) || !string.IsNullOrWhiteSpace(railwayUser))
    {
        var railwayPort = Environment.GetEnvironmentVariable("MYSQLPORT") ?? "3306";
        var railwayPass = Environment.GetEnvironmentVariable("MYSQLPASSWORD") ?? "";
        return $"Server={railwayHost ?? "127.0.0.1"};Port={railwayPort};Database={railwayDb ?? "kage95"};User={railwayUser ?? "kage95"};Password={railwayPass};CharSet=utf8mb4;";
    }

    return config.GetConnectionString("Default")
        ?? "Server=127.0.0.1;Port=3306;Database=kage95;User=kage95;Password=;CharSet=utf8mb4;";
}

public partial class Program { }
