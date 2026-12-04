using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PetShopWeb.Data
{
    /// <summary>
    /// Design-time factory used by EF Core CLI tools (dotnet ef migrations add, etc.)
    /// so they can create a PetShopContext without running the full application host.
    /// </summary>
    public class PetShopContextFactory : IDesignTimeDbContextFactory<PetShopContext>
    {
        public PetShopContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<PetShopContext>();
            optionsBuilder.UseSqlServer(
                "Server=(localdb)\\AspNetCoreCourse;Database=PetShop;Trusted_Connection=True;TrustServerCertificate=True");
            return new PetShopContext(optionsBuilder.Options);
        }
    }
}
