using PharmaDesk.Models;

namespace PharmaDesk.ViewModels;

// Everything the catalog page needs (the CategoryMenu view component fills Categories for its tiles)
public class CatalogViewModel
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public List<Category> Categories { get; set; } = new();
    public List<Medicine> Medicines { get; set; } = new();
}
