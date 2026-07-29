using Microsoft.AspNetCore.Http;

namespace UserProfilesService.Services;

public interface IAvatarStorageService
{
    string AvatarsDirectory { get; }
    Task<(string RelativeUrl, string? Error)> SaveAsync(Guid userId, IFormFile file, CancellationToken ct = default);
    void TryDeleteByUrl(string? avatarUrl);
}

public class AvatarStorageService : IAvatarStorageService
{
    public const long MaxBytes = 2 * 1024 * 1024; // 2 MB
    public const string PublicPrefix = "/uploads/avatars";

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/jpg",
        "image/png",
        "image/webp",
        "image/gif",
    };

    private static readonly Dictionary<string, string> ExtByContentType = new(StringComparer.OrdinalIgnoreCase)
    {
        ["image/jpeg"] = ".jpg",
        ["image/jpg"] = ".jpg",
        ["image/png"] = ".png",
        ["image/webp"] = ".webp",
        ["image/gif"] = ".gif",
    };

    public string AvatarsDirectory { get; }

    public AvatarStorageService(IWebHostEnvironment env, IConfiguration configuration)
    {
        var configured = configuration["AVATAR_STORAGE_PATH"];
        AvatarsDirectory = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(env.ContentRootPath, "wwwroot", "uploads", "avatars")
            : Path.GetFullPath(configured);
        Directory.CreateDirectory(AvatarsDirectory);
    }

    public async Task<(string RelativeUrl, string? Error)> SaveAsync(
        Guid userId, IFormFile file, CancellationToken ct = default)
    {
        if (file.Length <= 0)
            return ("", "File ảnh trống");
        if (file.Length > MaxBytes)
            return ("", "Ảnh tối đa 2 MB");

        var contentType = file.ContentType?.Trim() ?? "";
        if (!AllowedContentTypes.Contains(contentType))
            return ("", "Chỉ chấp nhận ảnh JPEG, PNG, WebP hoặc GIF");

        var ext = ExtByContentType[contentType];
        var fileName = $"{userId:N}{ext}";
        var fullPath = Path.Combine(AvatarsDirectory, fileName);

        foreach (var old in Directory.EnumerateFiles(AvatarsDirectory, $"{userId:N}.*"))
        {
            try { File.Delete(old); } catch { /* ignore */ }
        }

        await using (var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(stream, ct);
        }

        var stamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return ($"{PublicPrefix}/{fileName}?v={stamp}", null);
    }

    public void TryDeleteByUrl(string? avatarUrl)
    {
        if (string.IsNullOrWhiteSpace(avatarUrl)) return;

        var pathPart = avatarUrl.Split('?', 2)[0].Trim();
        if (!pathPart.StartsWith(PublicPrefix + "/", StringComparison.OrdinalIgnoreCase))
            return;

        var fileName = Path.GetFileName(pathPart);
        if (string.IsNullOrWhiteSpace(fileName) || fileName.Contains(".."))
            return;

        var fullPath = Path.Combine(AvatarsDirectory, fileName);
        if (File.Exists(fullPath))
        {
            try { File.Delete(fullPath); } catch { /* ignore */ }
        }
    }
}
