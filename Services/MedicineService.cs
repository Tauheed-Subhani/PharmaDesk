using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;
using PharmaDesk.ViewModels;

namespace PharmaDesk.Services;

// Business rules for medicines and their pictures
public class MedicineService : IMedicineService
{
    private readonly IMedicineRepository _medicines;
    private readonly IRepository<Category> _categories;
    private readonly IFileStorage _fileStorage;
    private readonly ICatalogBroadcaster _catalogBroadcaster;

    public MedicineService(
        IMedicineRepository medicines,
        IRepository<Category> categories,
        IFileStorage fileStorage,
        ICatalogBroadcaster catalogBroadcaster)
    {
        _medicines = medicines;
        _categories = categories;
        _fileStorage = fileStorage;
        _catalogBroadcaster = catalogBroadcaster;
    }

    // ---------- Public catalog ----------

    public Task<List<Medicine>> GetCatalogAsync(string? search, int? categoryId)
    {
        return _medicines.GetActiveAsync(search, categoryId);
    }

    public Task<Medicine?> GetActiveByIdAsync(int id)
    {
        return _medicines.GetActiveWithCategoryAsync(id);
    }

    public async Task<List<Category>> GetCategoriesAsync()
    {
        var all = await _categories.GetAllAsync();
        return all.OrderBy(c => c.Name).ToList();
    }

    // ---------- Admin ----------

    public Task<List<Medicine>> GetForAdminAsync()
    {
        return _medicines.GetActiveForAdminAsync();
    }

    public async Task<MedicineFormViewModel?> GetFormForEditAsync(int id)
    {
        var medicine = await _medicines.GetActiveWithCategoryAsync(id);
        if (medicine == null) return null;

        return new MedicineFormViewModel
        {
            Id = medicine.Id,
            Name = medicine.Name,
            Strength = medicine.Strength,
            CategoryId = medicine.CategoryId,
            Price = medicine.Price,
            Stock = medicine.Stock,
            RequiresPrescription = medicine.RequiresPrescription,
            ExistingImagePath = medicine.ImagePath
        };
    }

    public async Task<ServiceResult> CreateAsync(MedicineFormViewModel form)
    {
        // Check the category and the picture BEFORE saving anything
        var check = await CheckFormAsync(form);
        if (!check.Success) return check;

        var medicine = new Medicine
        {
            Name = form.Name.Trim(),
            Strength = form.Strength.Trim(),
            CategoryId = form.CategoryId!.Value,
            Price = form.Price,
            Stock = form.Stock,
            RequiresPrescription = form.RequiresPrescription,
            IsActive = true
        };

        string? savedImage = null;
        if (form.ImageFile != null)
        {
            savedImage = await _fileStorage.SaveImageAsync(form.ImageFile);
            medicine.ImagePath = savedImage;
        }

        try
        {
            await _medicines.AddAsync(medicine);
            await _medicines.SaveAsync();
        }
        catch
        {
            // The row was not saved, so do not leave the picture behind
            _fileStorage.DeleteImage(savedImage);
            throw;
        }

        // Tell everyone looking at the catalog (guests too)
        await _catalogBroadcaster.MedicineChangedAsync(medicine.Id, "added", medicine.Price, medicine.Stock);

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateAsync(MedicineFormViewModel form)
    {
        var check = await CheckFormAsync(form);
        if (!check.Success) return check;

        var medicine = await _medicines.GetByIdAsync(form.Id);
        if (medicine == null || !medicine.IsActive)
            return ServiceResult.Fail("This medicine no longer exists.");

        medicine.Name = form.Name.Trim();
        medicine.Strength = form.Strength.Trim();
        medicine.CategoryId = form.CategoryId!.Value;
        medicine.Price = form.Price;
        medicine.Stock = form.Stock;
        medicine.RequiresPrescription = form.RequiresPrescription;

        var oldImage = medicine.ImagePath;
        string? newImage = null;
        if (form.ImageFile != null)
        {
            newImage = await _fileStorage.SaveImageAsync(form.ImageFile);
            medicine.ImagePath = newImage;
        }

        try
        {
            _medicines.Update(medicine);
            await _medicines.SaveAsync();
        }
        catch
        {
            _fileStorage.DeleteImage(newImage);
            throw;
        }

        // The new picture is saved, so the old file can go
        if (newImage != null)
        {
            _fileStorage.DeleteImage(oldImage);
        }

        await _catalogBroadcaster.MedicineChangedAsync(medicine.Id, "updated", medicine.Price, medicine.Stock);

        return ServiceResult.Ok();
    }

    // "Remove" hides the medicine. The row stays because old orders use it.
    public async Task<bool> RemoveAsync(int id)
    {
        var medicine = await _medicines.GetByIdAsync(id);
        if (medicine == null || !medicine.IsActive) return false;

        var oldImage = medicine.ImagePath;

        medicine.IsActive = false;
        medicine.ImagePath = null;
        _medicines.Update(medicine);
        await _medicines.SaveAsync();

        _fileStorage.DeleteImage(oldImage);

        await _catalogBroadcaster.MedicineChangedAsync(medicine.Id, "removed");
        return true;
    }

    // ---------- Helpers ----------

    // Rules shared by Create and Update
    private async Task<ServiceResult> CheckFormAsync(MedicineFormViewModel form)
    {
        // The category must be a real one (never trust the browser)
        var category = form.CategoryId.HasValue
            ? await _categories.GetByIdAsync(form.CategoryId.Value)
            : null;
        if (category == null)
            return ServiceResult.Fail("Choose a valid category.", nameof(form.CategoryId));

        // The picture is optional, but if there is one it must be valid
        if (form.ImageFile != null)
        {
            var imageError = _fileStorage.ValidateImage(form.ImageFile);
            if (imageError != null)
                return ServiceResult.Fail(imageError, nameof(form.ImageFile));
        }

        return ServiceResult.Ok();
    }
}
