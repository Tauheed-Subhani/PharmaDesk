using System.ComponentModel.DataAnnotations;

namespace PharmaDesk.ViewModels;

// Data typed into the Add / Edit address form
public class AddressFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Enter the full name of the person receiving the order.")]
    [StringLength(100)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    // A phone number is required so the pharmacy can reach the customer
    [Required(ErrorMessage = "Enter a phone number.")]
    [RegularExpression(@"^[0-9+\-\s()]{7,20}$", ErrorMessage = "Enter a valid phone number, for example 0300 1234567.")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the street address.")]
    [StringLength(200)]
    [Display(Name = "Address line 1")]
    public string Line1 { get; set; } = string.Empty;

    [StringLength(200)]
    [Display(Name = "Address line 2 (optional)")]
    public string? Line2 { get; set; }

    [Required(ErrorMessage = "Enter the city.")]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choose a province.")]
    public string Province { get; set; } = string.Empty;

    [Required(ErrorMessage = "Enter the postal code.")]
    [StringLength(10)]
    [Display(Name = "Postal code")]
    public string PostalCode { get; set; } = string.Empty;

    // Where to go after saving (for example back to checkout)
    public string? ReturnUrl { get; set; }

    // The provinces shown in the drop-down
    public static readonly string[] Provinces =
    {
        "Punjab", "Sindh", "Khyber Pakhtunkhwa", "Balochistan",
        "Islamabad Capital Territory", "Gilgit-Baltistan", "Azad Kashmir"
    };
}
