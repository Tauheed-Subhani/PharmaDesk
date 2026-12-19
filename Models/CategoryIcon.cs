namespace PharmaDesk.Models;

// Picks a Bootstrap Icon for a category name (used by the category bar and the home page tiles).
// A new category the admin adds just gets the capsule icon.
public static class CategoryIcon
{
    public static string For(string categoryName)
    {
        return categoryName switch
        {
            "Pain Relief" => "bi-bandaid",
            "Antibiotics" => "bi-capsule-pill",
            "Allergy and Cold" => "bi-thermometer-half",
            "Digestive Health" => "bi-cup-hot",
            "Vitamins" => "bi-brightness-high",
            "Diabetes Care" => "bi-droplet-half",
            "Skin Care" => "bi-flower1",
            _ => "bi-capsule"
        };
    }
}
