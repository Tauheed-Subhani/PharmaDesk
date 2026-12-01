namespace PharmaDesk.Services;

// Stores medicine pictures in wwwroot/images/medicines (public files).
// Only the relative path is saved in the database.
public class FileStorage : IFileStorage
{
    private const string ImageFolder = "images/medicines";
    private const long MaxImageBytes = 2 * 1024 * 1024; // 2 MB

    private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly IWebHostEnvironment _env;

    public FileStorage(IWebHostEnvironment env)
    {
        _env = env;
    }

    public string? ValidateImage(IFormFile file)
    {
        // 1. Size
        if (file.Length == 0)
            return "The image file is empty.";
        if (file.Length > MaxImageBytes)
            return "The image is too large. The maximum size is 2 MB.";

        // 2. File name extension
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
            return "Only JPG, PNG or WebP images are allowed.";

        // 3. Real content: the first bytes must match an image type
        //    (this catches a .txt file that was renamed to .jpg)
        if (!LooksLikeImage(file, extension))
            return "This file is not a valid JPG, PNG or WebP image.";

        return null;
    }

    public async Task<string> SaveImageAsync(IFormFile file)
    {
        // Never trust the caller: check again before saving
        var error = ValidateImage(file);
        if (error != null)
            throw new InvalidOperationException(error);

        var folder = Path.Combine(_env.WebRootPath, ImageFolder);
        Directory.CreateDirectory(folder);

        // Random name, so nobody can guess it and names never clash
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = Guid.NewGuid().ToString("N") + extension;

        using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        return "/" + ImageFolder + "/" + fileName;
    }

    public void DeleteImage(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return;

        // Only ever delete inside the medicines folder
        var folder = Path.GetFullPath(Path.Combine(_env.WebRootPath, ImageFolder));
        var fullPath = Path.GetFullPath(Path.Combine(_env.WebRootPath, relativePath.TrimStart('/')));
        if (!fullPath.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return;

        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }

    // Checks the first bytes of the file ("magic numbers")
    private static bool LooksLikeImage(IFormFile file, string extension)
    {
        var header = new byte[12];
        using (var stream = file.OpenReadStream())
        {
            var read = stream.Read(header, 0, header.Length);
            if (read < 12) return false;
        }

        var isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
        var isWebp = header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                     && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P';

        // The content type must also match the extension
        return extension switch
        {
            ".jpg" or ".jpeg" => isJpeg,
            ".png" => isPng,
            ".webp" => isWebp,
            _ => false
        };
    }
}
