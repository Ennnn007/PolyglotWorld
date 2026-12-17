namespace PolyglotWorld.Services;

/// <summary>Saves and deletes profile pictures (wwwroot/uploads/avatars).</summary>
public static class ImageStorage
{
    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
    public const long MaxBytes = 2 * 1024 * 1024; // 2 MB

    /// <summary>Returns an error message, or null when the picture is fine.</summary>
    public static async Task<string?> ValidateAsync(IFormFile file)
    {
        if (file.Length == 0) return "The picture is empty.";
        if (file.Length > MaxBytes) return "The picture must be 2 MB or smaller.";
        if (!AllowedExtensions.Contains(Path.GetExtension(file.FileName).ToLowerInvariant()))
            return "Please upload a .jpg, .png, .webp or .gif picture.";

        // check the first bytes so a renamed file is not accepted as a picture
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header, 0, header.Length);
        if (read < 12 || !LooksLikeImage(header)) return "This file is not a valid picture.";
        return null;
    }

    private static bool LooksLikeImage(byte[] h) =>
        (h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF) ||                                   // jpeg
        (h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47) ||                   // png
        (h[0] == 0x47 && h[1] == 0x49 && h[2] == 0x46) ||                                   // gif
        (h[0] == 0x52 && h[1] == 0x49 && h[2] == 0x46 && h[3] == 0x46 &&
         h[8] == 0x57 && h[9] == 0x45 && h[10] == 0x42 && h[11] == 0x50);                   // webp

    public static async Task<string> SaveAvatarAsync(IFormFile file, string webRootPath)
    {
        var folder = Path.Combine(webRootPath, "uploads", "avatars");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
        await using var stream = File.Create(Path.Combine(folder, fileName));
        await file.CopyToAsync(stream);

        return $"/uploads/avatars/{fileName}";
    }

    public static void DeleteAvatar(string? path, string webRootPath)
    {
        if (string.IsNullOrWhiteSpace(path)) return;

        var fileName = Path.GetFileName(path);
        var fullPath = Path.Combine(webRootPath, "uploads", "avatars", fileName);
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }
}
