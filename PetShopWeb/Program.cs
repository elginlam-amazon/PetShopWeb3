using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PetShopWeb.Data;
using PetShopWeb.Repositories.AccountRepository;
using PetShopWeb.Repositories.AnimalRepository;
using PetShopWeb.Repositories.CategoryRepository;
using PetShopWeb.Repositories.CommentRepository;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddScoped<IAnimalRepository, AnimalRepository>();
builder.Services.AddScoped<ICommentRepository, CommentRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();

string connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured. Set it with user-secrets or the ConnectionStrings__DefaultConnection environment variable.");
builder.Services.AddDbContext<PetShopContext>(options => options.UseLazyLoadingProxies().UseSqlServer(connectionString));
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequireNonAlphanumeric = false;
}).AddEntityFrameworkStores<PetShopContext>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var ctx = scope.ServiceProvider.GetRequiredService<PetShopContext>();
    // Recreating the database wipes all data, so only do it in Development.
    if (app.Environment.IsDevelopment())
        ctx.Database.EnsureDeleted();
    ctx.Database.EnsureCreated();

    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

    const string adminRoleName = "admin";
    if (!roleManager.RoleExistsAsync(adminRoleName).GetAwaiter().GetResult())
        roleManager.CreateAsync(new IdentityRole(adminRoleName)).GetAwaiter().GetResult();

    string adminEmail = app.Configuration["AdminUser:Email"] ?? "admin@admin.com";
    string? adminPassword = app.Configuration["AdminUser:Password"];
    if (string.IsNullOrEmpty(adminPassword))
    {
        app.Logger.LogWarning(
            "AdminUser:Password is not configured, so the admin user was not seeded. Set it with user-secrets or the AdminUser__Password environment variable.");
    }
    else if (userManager.FindByEmailAsync(adminEmail).GetAwaiter().GetResult() is null)
    {
        var adminUser = new IdentityUser()
        {
            UserName = adminEmail,
            Email = adminEmail
        };
        var result = userManager.CreateAsync(adminUser, adminPassword).GetAwaiter().GetResult();
        if (result.Succeeded)
            userManager.AddToRoleAsync(adminUser, adminRoleName).GetAwaiter().GetResult();
        else
            app.Logger.LogError("Failed to seed the admin user: {Errors}", string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Error/ErrorPage");

app.UseStaticFiles();

app.UseAuthentication();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute("default", "{controller=Home}/{action=HomePage}/{id?}");

app.Run();

// Exposes the entry point to WebApplicationFactory in the integration tests.
public partial class Program { }
