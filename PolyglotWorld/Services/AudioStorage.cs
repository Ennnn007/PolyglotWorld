namespace PolyglotWorld.Services;

/// <summary>Saves and deletes the audio files used by listening questions (wwwroot/uploads/audio).</summary>
public static class AudioStorage
{
    private static readonly string[] AllowedExtensions = { ".mp3", ".wav", ".m4a", ".ogg" };
    public const long MaxBytes = 5 * 1024 * 1024; // 5 MB

    public static bool IsAllowed(IFormFile file) =>
        AllowedExtensions.Contains(Path.GetExtension(file.FileName).ToLowerInvariant());

    public static async Task<string> SaveAsync(IFormFile file, string webRootPath)
    {
        var folder = Path.Combine(webRootPath, "uploads", "audio");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        await using var stream = File.Create(Path.Combine(folder, fileName));
        await file.CopyToAsync(stream);

        return $"/uploads/audio/{fileName}";
    }

    public static void Delete(string? mediaPath, string webRootPath)
    {
        if (string.IsNullOrWhiteSpace(mediaPath)) return;

        var fileName = Path.GetFileName(mediaPath); // only the file name, never a path from the user
        var fullPath = Path.Combine(webRootPath, "uploads", "audio", fileName);
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }
}
