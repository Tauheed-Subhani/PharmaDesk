namespace PharmaDesk.Models;

// The only place the role names are typed. Use these everywhere else.
public static class AppRoles
{
    public const string Customer = "Customer";
    public const string Pharmacist = "Pharmacist";
    public const string PharmacyStaff = "PharmacyStaff";
    public const string Admin = "Admin";

    public static readonly string[] All = { Customer, Pharmacist, PharmacyStaff, Admin };

    // Guests and customers can shop. Pharmacist, staff and admin only do their own work.
    public static bool CanShop(System.Security.Claims.ClaimsPrincipal user)
    {
        return !(user.IsInRole(Pharmacist) || user.IsInRole(PharmacyStaff) || user.IsInRole(Admin));
    }
}
