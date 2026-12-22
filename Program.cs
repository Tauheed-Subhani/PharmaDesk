using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PharmaDesk.Data;
using PharmaDesk.Hubs;
using PharmaDesk.Models;
using PharmaDesk.Repositories;
using PharmaDesk.Repositories.Interfaces;
using PharmaDesk.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    // Try again if the database does not answer at once (a free Azure database sleeps when nobody uses it)
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity with roles. Customers can log in straight after registering.
// (AddIdentity, not AddDefaultIdentity: the "Default" one also adds Microsoft's own account pages,
// for example "delete my account", which this app does not use.)
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Stores.MaxLengthForKeys = 128; // the key length the database tables were created with
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders(); // needed when the admin sets a new password

// Where our own login pages are
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

// Every minute, check that each logged-in user's login is still valid.
// When the admin changes a role or password, or removes an account, that user is signed out
// within a minute (the default is 30 minutes).
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages(); // the login pages in Areas/Identity are Razor Pages

// Our own services (interface -> class)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ILoginHistoryService, LoginHistoryService>();

// Repositories (data access) and services (business rules)
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IMedicineRepository, MedicineRepository>();
builder.Services.AddScoped<IFileStorage, FileStorage>();
builder.Services.AddScoped<IMedicineService, MedicineService>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddSignalR();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ICatalogBroadcaster, CatalogBroadcaster>();
builder.Services.AddScoped<IPrescriptionReviewRepository, PrescriptionReviewRepository>();
builder.Services.AddScoped<ILoginHistoryRepository, LoginHistoryRepository>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IAddressService, AddressService>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderService, OrderService>();

// Session keeps the cart. It needs a place to store data: here, the server's memory
// (so carts are lost when the app restarts, which is fine for this project).
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".PharmaDesk.Session";
});

var app = builder.Build();

// Create the database, roles and demo accounts on startup
using (var scope = app.Services.CreateScope())
{
    await DbInitializer.InitializeAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// A friendly page for "not found" and other error codes (the code itself is kept, for example 404)
app.UseStatusCodePagesWithReExecute("/Home/StatusCode/{0}");

app.UseHttpsRedirection();
app.UseRouting();

// Serves the pictures the admin uploads while the app is running.
// (MapStaticAssets below only knows the files that existed when the app was published.)
app.UseStaticFiles();

app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// The two live-message hubs
app.MapHub<NotificationHub>("/hubs/notifications");   // logged-in users only
app.MapHub<CatalogHub>("/hubs/catalog");              // open to everyone

app.Run();
