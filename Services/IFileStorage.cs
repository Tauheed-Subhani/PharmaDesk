namespace PharmaDesk.Services;

// All reading and writing of uploaded files goes through here
public interface IFileStorage
{
    // ---------- Medicine pictures (public, in wwwroot) ----------

    // Returns an error message if the file is not an allowed image, or null if it is fine
    string? ValidateImage(IFormFile file);

    // Saves a (valid) image under a random name. Returns the relative path, e.g. /images/medicines/abc.jpg
    Task<string> SaveImageAsync(IFormFile file);

    // Deletes a saved image. Does nothing if the path is empty or the file is missing.
    void DeleteImage(string? relativePath);

    // ---------- Prescriptions (private, in App_Data, never public) ----------

    // Returns an error message if the file is not an allowed prescription, or null if it is fine
    string? ValidatePrescription(IFormFile file);

    // Saves a (valid) prescription under a random name. Returns the FILE NAME only (not a URL).
    Task<string> SavePrescriptionAsync(IFormFile file);

    // Deletes a saved prescription file. Does nothing if the name is empty or the file is missing.
    void DeletePrescription(string? fileName);

    // The full path of a saved prescription on disk, or null if it is missing.
    // Only an authorised action may use this to send the file to someone.
    string? GetPrescriptionPath(string? fileName);
}
