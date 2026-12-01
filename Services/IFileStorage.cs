namespace PharmaDesk.Services;

// All reading and writing of uploaded picture files goes through here
public interface IFileStorage
{
    // Returns an error message if the file is not an allowed image, or null if it is fine
    string? ValidateImage(IFormFile file);

    // Saves a (valid) image under a random name. Returns the relative path, e.g. /images/medicines/abc.jpg
    Task<string> SaveImageAsync(IFormFile file);

    // Deletes a saved image. Does nothing if the path is empty or the file is missing.
    void DeleteImage(string? relativePath);
}
