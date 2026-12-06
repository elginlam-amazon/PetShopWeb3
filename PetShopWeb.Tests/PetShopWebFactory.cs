using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using PetShopWeb.Data;

namespace PetShopWeb.Tests
{
    /// <summary>
    /// Hosts the real application in memory, with the SQL Server context swapped for an
    /// EF Core in-memory database (lazy-loading proxies kept) so the tests need no database server.
    /// </summary>
    public class PetShopWebFactory : WebApplicationFactory<Program>
    {
        public const string AdminEmail = "admin@admin.com";
        public const string AdminPassword = "TestAdmin123";

        private readonly string _databaseName = $"PetShopTests-{Guid.NewGuid()}";

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "unused-by-in-memory-provider");
            builder.UseSetting("AdminUser:Email", AdminEmail);
            builder.UseSetting("AdminUser:Password", AdminPassword);

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<DbContextOptions<PetShopContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<PetShopContext>>();
                services.AddDbContext<PetShopContext>(options =>
                    options.UseLazyLoadingProxies().UseInMemoryDatabase(_databaseName));
            });
        }

        public HttpClient CreateClientWithoutRedirects() =>
            CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
    }
}
