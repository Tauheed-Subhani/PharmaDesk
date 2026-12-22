namespace PharmaDesk.Models;

// Picks a Bootstrap Icon (category bar) and a picture (home page tiles) for a category name.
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

    // Picture for a category tile on the home page (files in wwwroot/images/categories).
    // A new category the admin adds has no picture (null), so its tile shows the icon instead.
    public static string? PictureFor(string categoryName)
    {
        return categoryName switch
        {
            "Pain Relief" => "/images/categories/pain-relief.webp",
            "Antibiotics" => "/images/categories/antibiotics.webp",
            "Allergy and Cold" => "/images/categories/allergy-and-cold.webp",
            "Digestive Health" => "/images/categories/digestive-health.webp",
            "Vitamins" => "/images/categories/vitamins.webp",
            "Diabetes Care" => "/images/categories/diabetes-care.webp",
            "Skin Care" => "/images/categories/skin-care.webp",
            _ => null
        };
    }
}
