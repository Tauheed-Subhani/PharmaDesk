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
        await SeedUsersAsync(userManager,
            services.GetRequiredService<IConfiguration>(), services.GetRequiredService<IWebHostEnvironment>());
        await SeedMedicinesAsync(context);
        await SeedDemoPicturesAsync(context);
        await SeedDemoDataAsync(context, userManager, services.GetRequiredService<IWebHostEnvironment>());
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

    // Demo accounts: email, password, role.
    // The passwords below are only for a developer's computer, because everyone can read them on GitHub.
    // On the live site the real ones come from the settings SeedPasswords:Admin, SeedPasswords:Pharmacist
    // and SeedPasswords:PharmacyStaff. The live site gets no demo customers: real customers sign up themselves.
    private static async Task SeedUsersAsync(
        UserManager<IdentityUser> userManager, IConfiguration configuration, IWebHostEnvironment env)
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

        // The demo customers are only added on a developer's computer, and only to a brand new database
        // (one with no users yet), so a customer who was removed does not come back at the next start
        var addDemoCustomers = env.IsDevelopment() && !await userManager.Users.AnyAsync();

        foreach (var demo in demoUsers)
        {
            if (demo.Role == AppRoles.Customer && !addDemoCustomers)
            {
                continue;
            }

            if (await userManager.FindByEmailAsync(demo.Email) != null)
            {
                continue;
            }

            var password = configuration["SeedPasswords:" + demo.Role];
            if (string.IsNullOrEmpty(password))
            {
                if (!env.IsDevelopment())
                {
                    throw new InvalidOperationException($"Add the setting SeedPasswords:{demo.Role} before starting the live site.");
                }
                password = demo.Password;
            }

            var user = new IdentityUser
            {
                UserName = demo.Email,
                Email = demo.Email,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                // For example: the password is too short or has no number
                throw new InvalidOperationException($"Could not create {demo.Email}: "
                    + string.Join(" ", result.Errors.Select(e => e.Description)));
            }

            await userManager.AddToRoleAsync(user, demo.Role);
        }
    }

    // Demo pictures: real product photos (1200 x 900 WebP, committed in wwwroot/images/demo),
    // one for each demo medicine
    private static readonly Dictionary<string, string> DemoPictures = new()
    {
        ["Panadol"] = "/images/demo/panadol.webp",
        ["Brufen"] = "/images/demo/brufen.webp",
        ["Zyrtec"] = "/images/demo/zyrtec.webp",
        ["Augmentin"] = "/images/demo/augmentin.webp",
        ["Vitamin C"] = "/images/demo/vitamin-c.webp",
        ["Gaviscon Liquid"] = "/images/demo/gaviscon-liquid.webp",
        ["Glucophage"] = "/images/demo/glucophage.webp",
        ["Calamine Lotion"] = "/images/demo/calamine-lotion.webp",
        ["Disprin"] = "/images/demo/disprin.webp",
        ["Ponstan Forte"] = "/images/demo/ponstan-forte.webp",
        ["Amoxil"] = "/images/demo/amoxil.webp",
        ["Flagyl"] = "/images/demo/flagyl.webp",
        ["Ciproxin"] = "/images/demo/ciproxin.webp",
        ["Telfast"] = "/images/demo/telfast.webp",
        ["Benadryl Syrup"] = "/images/demo/benadryl-syrup.webp",
        ["ORS Sachet"] = "/images/demo/ors-sachet.webp",
        ["Calcium with Vitamin D3"] = "/images/demo/calcium-vitamin-d3.webp",
        ["Diamicron MR"] = "/images/demo/diamicron-mr.webp",
        ["Fucidin Cream"] = "/images/demo/fucidin-cream.webp"
    };

    // Gives each demo medicine its photo if it has no picture yet, or still has an old drawing.
    // A picture the admin uploaded is never replaced. Runs on every startup, so an
    // existing database also gets the photos.
    private static async Task SeedDemoPicturesAsync(ApplicationDbContext context)
    {
        var medicines = await context.Medicines.ToListAsync();
        foreach (var medicine in medicines)
        {
            if (!DemoPictures.TryGetValue(medicine.Name, out var picture))
            {
                continue; // not a demo medicine
            }

            // The demo pictures used to be drawings (.svg). A medicine that still has one gets the photo.
            // A picture the admin uploaded (in /images/medicines) is never replaced.
            var hasNoPicture = string.IsNullOrEmpty(medicine.ImagePath);
            var hasOldDrawing = medicine.ImagePath != null
                                && medicine.ImagePath.StartsWith("/images/demo/")
                                && medicine.ImagePath.EndsWith(".svg");

            if (hasNoPicture || hasOldDrawing)
            {
                medicine.ImagePath = picture;
            }
        }
        await context.SaveChangesAsync();
    }

    // Demo data so every screen has something to show: two addresses and
    // 8 orders, one or more in EVERY status. It is added ONCE, only while there are no orders at all,
    // so real data is never touched. Drop the database and run again to get it back.
    private static async Task SeedDemoDataAsync(
        ApplicationDbContext context, UserManager<IdentityUser> userManager, IWebHostEnvironment env)
    {
        if (await context.Orders.AnyAsync())
        {
            return;
        }

        var ali = await userManager.FindByEmailAsync("ali@pharmadesk.com");
        var sara = await userManager.FindByEmailAsync("sara@pharmadesk.com");
        var pharmacist = await userManager.FindByEmailAsync("pharmacist@pharmadesk.com");
        if (ali == null || sara == null || pharmacist == null)
        {
            return;
        }

        // The demo medicines by name (the orders below use them)
        var medicines = await context.Medicines.ToDictionaryAsync(m => m.Name);

        // 1. One address each
        var aliAddress = new Address
        {
            UserId = ali.Id, FullName = "Ali Raza", Phone = "0300 1234567",
            Line1 = "House 12, Street 4, Gulshan-e-Iqbal", City = "Karachi", Province = "Sindh", PostalCode = "75300"
        };
        var saraAddress = new Address
        {
            UserId = sara.Id, FullName = "Sara Khan", Phone = "0321 7654321",
            Line1 = "Flat 5, Block B, Model Town", City = "Lahore", Province = "Punjab", PostalCode = "54700"
        };
        context.Addresses.AddRange(aliAddress, saraAddress);

        // 2. The prescription file the demo prescription orders point to
        var prescriptionFile = EnsureDemoPrescriptionFile(env.ContentRootPath);

        // 3. The orders. (user, address, status, how long ago, items, has prescription, decision)
        var now = DateTime.UtcNow;

        void AddOrder(IdentityUser user, Address address, string status, TimeSpan ago,
            (string Name, int Quantity)[] items, bool hasPrescription,
            string? decision = null, TimeSpan? decidedAfter = null, string? reason = null, string? note = null)
        {
            var order = new Order
            {
                UserId = user.Id,
                Status = status,
                PaymentMethod = Order.CashOnDelivery,
                CreatedAt = now - ago,
                ShipFullName = address.FullName,
                ShipPhone = address.Phone,
                ShipLine1 = address.Line1,
                ShipCity = address.City,
                ShipProvince = address.Province,
                ShipPostalCode = address.PostalCode,
                PrescriptionFile = hasPrescription ? prescriptionFile : null
            };

            foreach (var (name, quantity) in items)
            {
                var medicine = medicines[name];
                order.Items.Add(new OrderItem { MedicineId = medicine.Id, Quantity = quantity, UnitPrice = medicine.Price });
                order.Total += medicine.Price * quantity;

                // Stock is taken out when an order is sent, so orders that already left reduced it
                if (status == OrderStatus.OnTheWay || status == OrderStatus.Delivered)
                {
                    medicine.Stock -= quantity;
                }
            }

            context.Orders.Add(order);

            if (decision != null)
            {
                context.PrescriptionReviews.Add(new PrescriptionReview
                {
                    Order = order,
                    PharmacistId = pharmacist.Id,
                    Decision = decision,
                    ReasonCategory = reason,
                    ReasonNote = note,
                    DecidedAt = order.CreatedAt + decidedAfter!.Value
                });
            }
        }

        AddOrder(ali, aliAddress, OrderStatus.Delivered, TimeSpan.FromDays(5),
            new[] { ("Panadol", 2), ("Zyrtec", 1) }, false);

        AddOrder(ali, aliAddress, OrderStatus.Delivered, TimeSpan.FromDays(4),
            new[] { ("Augmentin", 1), ("Panadol", 1) }, true,
            ReviewDecision.Approved, TimeSpan.FromMinutes(25));

        AddOrder(sara, saraAddress, OrderStatus.OnTheWay, TimeSpan.FromHours(20),
            new[] { ("Vitamin C", 1), ("Calcium with Vitamin D3", 1) }, false);

        AddOrder(sara, saraAddress, OrderStatus.Processing, TimeSpan.FromHours(3),
            new[] { ("ORS Sachet", 3), ("Calamine Lotion", 1) }, false);

        AddOrder(ali, aliAddress, OrderStatus.Processing, TimeSpan.FromHours(2),
            new[] { ("Glucophage", 1) }, true,
            ReviewDecision.Approved, TimeSpan.FromMinutes(18));

        AddOrder(sara, saraAddress, OrderStatus.PendingReview, TimeSpan.FromMinutes(30),
            new[] { ("Amoxil", 1), ("Brufen", 1) }, true);

        AddOrder(ali, aliAddress, OrderStatus.Rejected, TimeSpan.FromDays(2),
            new[] { ("Flagyl", 1), ("Panadol", 1) }, true,
            ReviewDecision.Rejected, TimeSpan.FromMinutes(40),
            reason: "Prescription unclear or unreadable");

        AddOrder(sara, saraAddress, OrderStatus.Rejected, TimeSpan.FromDays(3),
            new[] { ("Ciproxin", 1), ("Disprin", 1) }, true,
            ReviewDecision.Rejected, TimeSpan.FromMinutes(55),
            reason: RejectionReasons.Other, note: "The doctor's signature is missing on the prescription.");

        await context.SaveChangesAsync();
    }

    // Writes one small sample prescription (a PDF) into App_Data/prescriptions, if it is not there yet.
    // The file name is fixed, so every demo prescription order can point to it.
    private static string EnsureDemoPrescriptionFile(string contentRoot)
    {
        const string fileName = "0de0000000000000000000000000d001.pdf";

        var folder = Path.Combine(contentRoot, "App_Data", "prescriptions");
        Directory.CreateDirectory(folder);

        var path = Path.Combine(folder, fileName);
        if (!File.Exists(path))
        {
            File.WriteAllText(path, BuildDemoPdf(), System.Text.Encoding.ASCII);
        }

        return fileName;
    }

    // A tiny one-page PDF with the words "DEMO PRESCRIPTION" (plain ASCII, so characters = bytes)
    private static string BuildDemoPdf()
    {
        var pdf = new System.Text.StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();

        void AddObject(string body)
        {
            offsets.Add(pdf.Length);
            pdf.Append(offsets.Count).Append(" 0 obj\n").Append(body).Append("\nendobj\n");
        }

        var text = "BT /F1 20 Tf 40 230 Td (DEMO PRESCRIPTION) Tj /F1 12 Tf 0 -32 Td " +
                   "(Sample file used by the PharmaDesk demo data.) Tj 0 -20 Td (It is not a real prescription.) Tj ET";

        AddObject("<< /Type /Catalog /Pages 2 0 R >>");
        AddObject("<< /Type /Pages /Kids [3 0 R] /Count 1 >>");
        AddObject("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 420 300] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>");
        AddObject("<< /Length " + text.Length + " >>\nstream\n" + text + "\nendstream");
        AddObject("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");

        var xrefStart = pdf.Length;
        pdf.Append("xref\n0 6\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            pdf.Append(offset.ToString("D10")).Append(" 00000 n \n");
        }
        pdf.Append("trailer\n<< /Size 6 /Root 1 0 R >>\nstartxref\n").Append(xrefStart).Append("\n%%EOF");

        return pdf.ToString();
    }

    // Demo categories and medicines (the pictures are added by SeedDemoDataAsync)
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
            ("Calamine Lotion", "120 ml", "Skin Care", 135, 50, false)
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
