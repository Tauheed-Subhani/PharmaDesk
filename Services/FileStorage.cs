namespace PharmaDesk.Services;

// Stores uploaded files.
//  - Medicine pictures go in wwwroot/images/medicines (public). The relative path is saved in the database.
//  - Prescriptions go in App_Data/prescriptions (private, outside wwwroot). Only the file name is saved.
public class FileStorage : IFileStorage
{
    private const string ImageFolder = "images/medicines";
    private const long MaxImageBytes = 2 * 1024 * 1024;        // 2 MB
    private const long MaxPrescriptionBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
    private static readonly string[] PrescriptionExtensions = { ".jpg", ".jpeg", ".png", ".pdf" };

    private readonly IWebHostEnvironment _env;

    public FileStorage(IWebHostEnvironment env)
    {
        _env = env;
    }

    // The private folder. It is under the content root, NOT under wwwroot,
    // so the web server never serves it directly.
    private string PrescriptionFolder => Path.Combine(_env.ContentRootPath, "App_Data", "prescriptions");

    // ==================== Medicine pictures ====================

    public string? ValidateImage(IFormFile file)
    {
        if (file.Length == 0)
            return "The image file is empty.";
        if (file.Length > MaxImageBytes)
            return "The image is too large. The maximum size is 2 MB.";

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!ImageExtensions.Contains(extension))
            return "Only JPG, PNG or WebP images are allowed.";

        // Real content must match the extension (catches a .txt renamed to .jpg)
        if (!ContentMatchesExtension(file, extension))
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
        var fileName = await SaveWithRandomNameAsync(file, folder);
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

    // ==================== Prescriptions ====================

    public string? ValidatePrescription(IFormFile file)
    {
        if (file.Length == 0)
            return "The prescription file is empty.";
        if (file.Length > MaxPrescriptionBytes)
            return "The prescription is too large. The maximum size is 5 MB.";

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!PrescriptionExtensions.Contains(extension))
            return "The prescription must be a JPG, PNG or PDF file.";

        if (!ContentMatchesExtension(file, extension))
            return "This file is not a valid JPG, PNG or PDF.";

        return null;
    }

    public async Task<string> SavePrescriptionAsync(IFormFile file)
    {
        var error = ValidatePrescription(file);
        if (error != null)
            throw new InvalidOperationException(error);

        return await SaveWithRandomNameAsync(file, PrescriptionFolder);
    }

    public void DeletePrescription(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return;

        // Use only the name part, so a "../" can never escape the folder
        var safeName = Path.GetFileName(fileName);
        var fullPath = Path.Combine(PrescriptionFolder, safeName);

        if (File.Exists(fullPath))
            File.Delete(fullPath);
    }

    public string? GetPrescriptionPath(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return null;

        // Use only the name part, so a "../" can never escape the folder
        var fullPath = Path.Combine(PrescriptionFolder, Path.GetFileName(fileName));
        return File.Exists(fullPath) ? fullPath : null;
    }

    // ==================== Shared helpers ====================

    // Copies the upload into the folder under a random name. Returns the file name.
    private static async Task<string> SaveWithRandomNameAsync(IFormFile file, string folder)
    {
        Directory.CreateDirectory(folder);

        // Random name, so nobody can guess it and names never clash
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = Guid.NewGuid().ToString("N") + extension;

        using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        return fileName;
    }

    // Checks the first bytes of the file ("magic numbers") against the extension
    private static bool ContentMatchesExtension(IFormFile file, string extension)
    {
        var header = new byte[12];
        using (var stream = file.OpenReadStream())
        {
            var read = stream.Read(header, 0, header.Length);
            if (read < 12) return false;
        }

        var isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
        var isPdf = header[0] == '%' && header[1] == 'P' && header[2] == 'D' && header[3] == 'F';
        var isWebp = header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F'
                     && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P';

        return extension switch
        {
            ".jpg" or ".jpeg" => isJpeg,
            ".png" => isPng,
            ".webp" => isWebp,
            ".pdf" => isPdf,
            _ => false
        };
    }
}
