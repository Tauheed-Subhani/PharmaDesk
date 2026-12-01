using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmaDesk.Models;

namespace PharmaDesk.Data;

// Runs once on startup: creates the database, the 4 roles and the demo accounts.
// Safe to run many times, it only adds what is missing.
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        // Create the database / apply migrations
        await context.Database.MigrateAsync();

        // The 4 roles
        foreach (var roleName in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // Demo accounts: email, password, role
        var demoUsers = new[]
        {
            (Email: "admin@pharmadesk.com", Password: "Admin@123", Role: AppRoles.Admin),
            (Email: "pharmacist@pharmadesk.com", Password: "Pharma@123", Role: AppRoles.Pharmacist),
            (Email: "staff@pharmadesk.com", Password: "Staff@123", Role: AppRoles.PharmacyStaff),
            (Email: "ali@pharmadesk.com", Password: "Customer@123", Role: AppRoles.Customer),
            (Email: "sara@pharmadesk.com", Password: "Customer@123", Role: AppRoles.Customer),
            (Email: "zara@pharmadesk.com", Password: "Customer@123", Role: AppRoles.Customer)
        };

        foreach (var demo in demoUsers)
        {
            if (await userManager.FindByEmailAsync(demo.Email) != null)
            {
                continue;
            }

            var user = new IdentityUser
            {
                UserName = demo.Email,
                Email = demo.Email,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, demo.Password);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(user, demo.Role);
            }
        }
    }
}
