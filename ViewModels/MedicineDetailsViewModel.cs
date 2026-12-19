using PharmaDesk.Models;

namespace PharmaDesk.ViewModels;

// The medicine details page: the medicine itself and a few others from the same category
public class MedicineDetailsViewModel
{
    public Medicine Medicine { get; set; } = null!;
    public List<Medicine> Related { get; set; } = new();
}
