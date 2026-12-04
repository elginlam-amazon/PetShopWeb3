# PetShopWeb: .NET 6.0 → .NET 10.0 upgrade

## Result
`dotnet build PetShopWeb/PetShopWeb.csproj --no-incremental` succeeds with 0 errors and 0 warnings. The solution has no test projects, so there were no unit tests to run.

## Changes
- **PetShopWeb.csproj**: already targeted `net10.0`. All EF Core and Identity packages are on 10.0.15 (Identity.EntityFrameworkCore, EntityFrameworkCore.Proxies, .SqlServer, .Tools), and CodeGeneration.Design is on 10.0.3.
  - Added explicit `NuGet.Packaging` and `NuGet.Protocol` 6.12.5 references (`PrivateAssets="all"`). These packages come in transitively through `Microsoft.VisualStudio.Web.CodeGeneration.Design`. Version 6.12.1 raised NU1901 (GHSA-g4vj-cjjj-v7hg), and the app never calls them directly.
- **Program.cs**
  - The connection string is now read with `GetConnectionString("DefaultConnection")` and throws a clear `InvalidOperationException` if it is missing. Before, a missing value failed later inside `EnsureDeleted`.
  - Replaced `UseEndpoints` with a top-level `app.MapControllerRoute` (ASP0014). The route template is unchanged.
- **AccountController.cs**: added null-forgiving operators where ASP.NET Core Identity's newer nullable annotations raised CS8604/CS8620. The values involved are `[Required]` view-model fields checked by `ModelState.IsValid`, or Identity role/user names.
  - Behavior change: in `EditUsersInRole` (POST), a user id that no longer exists is now skipped. Before, it threw `ArgumentNullException` from `IsInRoleAsync`.
- **ImageExtensionAttribute.cs**: the `path` local is now `string?` (CS8600).
- **Dockerfile**: the base images changed from `sdk:6.0`/`aspnet:6.0` to `sdk:10.0`/`aspnet:10.0`. Added `ENV ASPNETCORE_HTTP_PORTS=80`, because .NET 8+ images listen on 8080 by default. This keeps the existing `EXPOSE 80` and the compose `3000:80` mapping working.
- **README.md**: the stated framework version is now "ASP.NET Core 10".

## Next steps
- `docker-compose.yml` uses the prebuilt images `yarins2000/petshopapp:1.0` and `yarins2000/petshopdb:1.0`. The app image has to be rebuilt from the updated Dockerfile and republished (for example with a new tag) before compose runs the .NET 10 build.
- Pre-existing issue, left unchanged: the Dockerfile `EXPOSE 433` and the compose mapping `3001:433` look like a typo for 443. HTTPS is not configured in the container either way.
- Pre-existing behavior, left unchanged: `Program.cs` calls `EnsureDeleted()` and then `EnsureCreated()` on every startup, which wipes the database in every environment, including prod. Consider limiting this to Development or moving to EF Core migrations.
- Pre-existing behavior: the seed checks `UserName == "Admin"` but creates the user as `admin@admin.com`, so the check never matches. It only works because the database is recreated on each start.
- The `Content Remove="C:\Users\PC\.nuget\..."` entries in the csproj are leftover Windows-specific paths. They are harmless, but they could be removed.
- There are no unit tests in the solution. Consider adding a test project.
