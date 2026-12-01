using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmaDesk.Models;

namespace PharmaDesk.Data;

// Runs once on startup: creates the database, the 4 roles, the demo accounts
// and the demo medicines. Safe to run many times, it only adds what is missing.
public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

        // Create the database / apply migrations
        await context.Database.MigrateAsync();

        await SeedRolesAsync(roleManager);
        await SeedUsersAsync(userManager);
        await SeedMedicinesAsync(context);
    }

    // The 4 roles
    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        foreach (var roleName in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }
    }

    // Demo accounts: email, password, role
    private static async Task SeedUsersAsync(UserManager<IdentityUser> userManager)
    {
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

    // Demo categories and medicines. No images: the admin adds them later.
    private static async Task SeedMedicinesAsync(ApplicationDbContext context)
    {
        // Only seed an empty catalog, so the admin's changes are never overwritten
        if (await context.Medicines.AnyAsync())
        {
            return;
        }

        var names = new[]
        {
            "Pain Relief", "Antibiotics", "Allergy and Cold",
            "Digestive Health", "Vitamins", "Diabetes Care", "Skin Care"
        };

        foreach (var name in names)
        {
            if (!await context.Categories.AnyAsync(c => c.Name == name))
            {
                context.Categories.Add(new Category { Name = name });
            }
        }
        await context.SaveChangesAsync();

        var categoryIds = await context.Categories.ToDictionaryAsync(c => c.Name, c => c.Id);

        // Name, strength, category, price (Rs.), stock, needs prescription
        var medicines = new (string Name, string Strength, string Category, decimal Price, int Stock, bool Rx)[]
        {
            ("Panadol", "500 mg, 20 tablets", "Pain Relief", 85, 120, false),
            ("Brufen", "400 mg, 20 tablets", "Pain Relief", 160, 80, false),
            ("Disprin", "300 mg, 32 tablets", "Pain Relief", 105, 60, false),
            ("Ponstan Forte", "500 mg, 20 tablets", "Pain Relief", 245, 45, false),

            ("Augmentin", "625 mg, 14 tablets", "Antibiotics", 780, 40, true),
            ("Amoxil", "500 mg, 12 capsules", "Antibiotics", 310, 50, true),
            ("Flagyl", "400 mg, 20 tablets", "Antibiotics", 190, 35, true),
            ("Ciproxin", "500 mg, 10 tablets", "Antibiotics", 520, 25, true),

            ("Zyrtec", "10 mg, 10 tablets", "Allergy and Cold", 215, 70, false),
            ("Telfast", "120 mg, 10 tablets", "Allergy and Cold", 380, 40, false),
            ("Benadryl Syrup", "120 ml", "Allergy and Cold", 165, 55, false),

            ("Gaviscon Liquid", "150 ml", "Digestive Health", 450, 30, false),
            ("ORS Sachet", "Pack of 10", "Digestive Health", 120, 100, false),

            ("Vitamin C", "500 mg, 30 tablets", "Vitamins", 340, 90, false),
            ("Calcium with Vitamin D3", "30 tablets", "Vitamins", 590, 65, false),

            ("Glucophage", "500 mg, 60 tablets", "Diabetes Care", 260, 45, true),
            ("Diamicron MR", "60 mg, 30 tablets", "Diabetes Care", 680, 30, true),

            ("Fucidin Cream", "2%, 15 g", "Skin Care", 620, 28, true),
            ("Calamine Lotion", "100 ml", "Skin Care", 135, 50, false)
        };

        foreach (var m in medicines)
        {
            context.Medicines.Add(new Medicine
            {
                Name = m.Name,
                Strength = m.Strength,
                CategoryId = categoryIds[m.Category],
                Price = m.Price,
                Stock = m.Stock,
                RequiresPrescription = m.Rx,
                ImagePath = null,
                IsActive = true
            });
        }
        await context.SaveChangesAsync();
    }
}
