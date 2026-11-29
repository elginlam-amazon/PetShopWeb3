# PetShopWeb: .NET 6.0 → .NET 10.0 upgrade

## Before the upgrade (from CodeKB)
PetShopWeb is an ASP.NET Core MVC app (minimal-hosting `Program.cs`). It uses EF Core with SQL Server and lazy-loading proxies (`PetShopContext`, which seeds categories and animals through `HasData`). It also uses ASP.NET Core Identity (`AddIdentity<IdentityUser, IdentityRole>` with `RequireNonAlphanumeric = false`). Repositories cover animals, categories, comments and accounts, and `AccountController` handles login, registration and user/role management. At startup the app recreates the database (`EnsureDeleted`/`EnsureCreated`) and seeds the `admin` role and the `admin@admin.com` user.

## Changes
- **PetShopWeb.csproj**: `net6.0` → `net10.0`. Identity.EntityFrameworkCore, EF Core Proxies, SqlServer and Tools are now 10.0.15. CodeGeneration.Design is now 10.0.3.
- **Security pins**: CodeGeneration.Design brings in NuGet.Packaging and NuGet.Protocol 6.12.1, which have low-severity advisory GHSA-g4vj-cjjj-v7hg (NU1901). Both are now pinned to 6.12.5 with `PrivateAssets=all`.
- **Program.cs**: `app.UseEndpoints(...)` became the top-level `app.MapControllerRoute(...)` (ASP0014), with the same route pattern and the same middleware order. All service registrations and option lambdas are unchanged. Two nullable annotations were adjusted.
- **AccountController.cs, ImageExtensionAttribute.cs**: the Identity 10 APIs have stricter nullability annotations. I fixed the resulting CS8600/CS8604/CS8620 warnings with null-forgiving operators on values that are model-validated (`[Required]`) or come from persisted roles and users. Runtime behavior is unchanged.
- **Dockerfile**: the SDK and aspnet images moved from 6.0 to 10.0. I added `ENV ASPNETCORE_HTTP_PORTS=80`, because .NET 8+ images listen on 8080 by default and docker-compose maps `3000:80`.
- **README.md**: the heading now says ASP.NET Core 10 instead of 6.
- **PetShopWeb.sln**: the project-type GUID was updated to the SDK-style C# GUID (done earlier by the upgrade tooling).

## Result
`dotnet build PetShopWeb/PetShopWeb.csproj` and `dotnet build PetShopWeb.sln` both finish with 0 errors and 0 warnings. The repository has no test projects, so `dotnet test PetShopWeb.sln` runs nothing. `dotnet list package --vulnerable --include-transitive` reports no vulnerable packages.

## Next steps
- `Program.cs` still calls `EnsureDeleted()` on every startup, which wipes the database in every environment. This behavior is unchanged from the original. Consider gating it on `app.Environment.IsDevelopment()`, which needs a product decision.
- The admin seed checks `u.UserName == "Admin"` but creates `admin@admin.com`, so the check never matches. This is pre-existing behavior and was left unchanged.
- The Dockerfile `EXPOSE 433` (likely meant to be 443) was left as it was. HTTPS inside the container is not configured.
- The csproj contains `Content Remove` entries with Windows-specific NuGet cache paths (`C:\Users\PC\...`). They do nothing on Linux and could be removed.
- The `yarins2000/petshopapp:1.0` image in docker-compose needs to be rebuilt from the updated Dockerfile.
- Staging and integration testing still need to happen outside this run. The useful checks are login and registration (Identity 10 password and cookie defaults), the lazy-loaded animal, category and comment pages, and a database created through `EnsureCreated` with the EF Core 10 SQL Server provider.
- No automated tests exist. Adding an xUnit project that uses `WebApplicationFactory` would allow regression checks in later upgrades.
