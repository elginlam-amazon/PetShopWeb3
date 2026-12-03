# PetShopWeb: .NET 6.0 → .NET 10.0 upgrade

## Result
`dotnet build PetShopWeb/PetShopWeb.csproj --no-incremental` finishes with **0 errors and 0 warnings**. The solution has no test projects.

## What the app did before the upgrade (from CodeKB)
PetShopWeb is an ASP.NET Core MVC pet catalog. It uses EF Core with SQL Server and lazy-loading proxies (`PetShopContext`, which seeds categories and animals through `HasData`), and ASP.NET Core Identity with admin user and role management (`AccountController`, `AccountRepository`). Startup in `Program.cs` drops and recreates the database, then seeds the `admin` role and the `admin@admin.com` user. Identity is configured with `Password.RequireNonAlphanumeric = false`.

## Changes
- **PetShopWeb.csproj**
  - The project now targets `net10.0`.
  - The EF Core and Identity packages are on 10.0.15. `Microsoft.VisualStudio.Web.CodeGeneration.Design` is on 10.0.3.
  - CodeGeneration.Design is now `PrivateAssets=all`, because it is design-time scaffolding only.
  - `NuGet.Packaging` and `NuGet.Protocol` are pinned to 6.12.5 with `PrivateAssets=all`. This fixes NU1901 (GHSA-g4vj-cjjj-v7hg), which came in transitively at 6.12.1.
- **ViewModels/CreateRoleViewModel.cs**: replaced the stray `using Microsoft.Build.Framework;` with `System.ComponentModel.DataAnnotations`. `[Required]` was resolving to the MSBuild attribute, which MVC validation ignores. MVC now enforces it, so an empty role name is rejected by `ModelState` instead of being passed to `RoleManager`. Identity already rejected empty role names, so this change is small.
- **Program.cs**
  - Replaced `UseEndpoints` with top-level `app.MapControllerRoute`, keeping the same route (fixes ASP0014).
  - Made `connectionString` nullable and added null-forgiving on `adminRole.Name`.
  - The `AddIdentity` options callback (`RequireNonAlphanumeric = false`), the middleware order and the seeding logic are unchanged.
- **Controllers/AccountController.cs, Attributes/ImageExtensionAttribute.cs**: fixed nullable warnings (CS8600, CS8604, CS8620) using `string?` or null-forgiving operators on the same values. Runtime behaviour is the same as on .NET 6.
- **Dockerfile**
  - The SDK and aspnet base images are now `10.0`.
  - Added `ENV ASPNETCORE_HTTP_PORTS=80`, because .NET 8+ images listen on 8080 by default and `docker-compose.yml` maps `3000:80`.

## Next steps
- The startup code still runs `EnsureDeleted()` and then `EnsureCreated()` on every start, in every environment. This is how the app worked before the upgrade, so I kept it. It wipes the production database on restart and should probably be limited to Development. That needs a product decision.
- The seed check looks for `UserName == "Admin"`, but the seeded user's name is `admin@admin.com`. This is a pre-existing bug and I left it unchanged.
- The null-forgiving operators in `AccountController` keep the old behaviour. If a user or role id posted to the `EditUsersInRole` POST action is invalid, it will still throw, as it did on .NET 6. Consider adding explicit null checks.
- `docker-compose.yml` uses prebuilt images (`yarins2000/petshopapp:1.0`), which need to be rebuilt from the updated Dockerfile. The exposed port `433` looks like a typo for 443. Both are unchanged.
- I did not run the app, as instructed. I checked the work with the build only.
