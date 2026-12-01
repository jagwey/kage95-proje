namespace Kage95.Api.Services;

public static class AppPaths
{
    /// <summary>
    /// Resolves the directory where uploaded avatars, covers, and chapter pages are stored.
    /// Respects UPLOADS_DIR for persistent volume mounts (e.g. /data/uploads).
    /// </summary>
    public static string GetUploadsDir(string contentRoot)
    {
        var configured = Environment.GetEnvironmentVariable("UPLOADS_DIR");
        if (!string.IsNullOrWhiteSpace(configured))
            return Path.GetFullPath(configured.Trim());

        return Path.Combine(contentRoot, "uploads");
    }

    /// <summary>
    /// Resolves the built frontend dist directory for both container and local repo layouts.
    /// </summary>
    public static string? ResolveDistDir(string contentRoot)
    {
        var candidates = new[]
        {
            Environment.GetEnvironmentVariable("DIST_DIR")?.Trim(),
            Path.Combine(contentRoot, "dist"),
            Path.GetFullPath(Path.Combine(contentRoot, "..", "..", "dist"))
        };

        return candidates.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && Directory.Exists(p));
    }

    /// <summary>
    /// Resolves the initial manga catalog seed file for both container and local repo layouts.
    /// </summary>
    public static string? ResolveSeedMangasPath(string contentRoot)
    {
        var candidates = new[]
        {
            Environment.GetEnvironmentVariable("SEED_MANGAS_PATH")?.Trim(),
            Path.Combine(contentRoot, "shared", "mangas.json"),
            Path.GetFullPath(Path.Combine(contentRoot, "..", "..", "shared", "mangas.json"))
        };

        return candidates.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p) && File.Exists(p));
    }
}
