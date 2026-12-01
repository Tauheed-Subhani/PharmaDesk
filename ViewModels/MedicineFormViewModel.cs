using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PharmaDesk.ViewModels;

// Data typed into the admin Add / Edit medicine form
public class MedicineFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter the medicine name.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the strength, for example 500 mg.")]
    [StringLength(50)]
    public string Strength { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a category.")]
    [Display(Name = "Category")]
    public int? CategoryId { get; set; }

    [Range(0.01, 1000000, ErrorMessage = "Enter a price greater than zero.")]
    public decimal Price { get; set; }

    [Range(0, 1000000, ErrorMessage = "Stock cannot be negative.")]
    public int Stock { get; set; }

    [Display(Name = "Prescription required")]
    public bool RequiresPrescription { get; set; }

    // The picture the medicine has now (shown on the Edit page)
    public string? ExistingImagePath { get; set; }

    // A new picture chosen in the form (optional)
    [Display(Name = "Image")]
    public IFormFile? ImageFile { get; set; }

    // Filled by the controller for the category drop-down
    public List<SelectListItem> Categories { get; set; } = new();
}
