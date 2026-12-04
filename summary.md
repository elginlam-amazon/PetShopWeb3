# PetShopWeb: .NET 6.0 → .NET 10 migration summary

## State found at the start of this cycle
The earlier AWS Transform run (commit `3c79676`) had already:
- Retargeted `PetShopWeb/PetShopWeb.csproj` (SDK-style) to `net10.0`.
- Aligned `Microsoft.AspNetCore.Identity.EntityFrameworkCore` and every `Microsoft.EntityFrameworkCore.*` package (Proxies, SqlServer, Tools) to `10.0.15`. Moved `Microsoft.VisualStudio.Web.CodeGeneration.Design` to `10.0.3`.
- Pinned `NuGet.Packaging` / `NuGet.Protocol` to `6.12.5` (PrivateAssets=all) to override vulnerable transitive versions pulled in by the scaffolding package (NU1901).
- Replaced `UseEndpoints` with `MapControllerRoute`, limited `EnsureDeleted()` to Development, fixed the `[Required]` namespace in `CreateRoleViewModel`.
- Updated Dockerfile base images to `sdk:10.0` / `aspnet:10.0` and set `ASPNETCORE_HTTP_PORTS=80` so the existing `EXPOSE 80` and the compose mapping `3000:80` still work.

No System.Web, EF6, packages.config, Global.asax or Web.config artifacts exist in the project.

The build had 0 errors and 16 nullable-reference warnings (CS8600/CS8604/CS8620).

## Changes made in this cycle
- `Controllers/AccountController.cs`: resolved all nullable warnings.
  - Used `!` where the value is guaranteed: `[Required]` view-model fields after `ModelState.IsValid`, and `IdentityRole.Name` / `IdentityUser.UserName` of persisted entities.
  - Added null guards before `FindByIdAsync` for `EditUserViewModel.Id` and `EditRoleViewModel.Id`. A null id now goes down the existing "not found" path.
  - `ManageUserRoles` (POST): selected role names are filtered with `.OfType<string>()` before `AddToRolesAsync`.
  - **Behavioral change:** in `EditUsersInRole` (POST), entries whose user id is null or unknown are now skipped. Before, they reached `IsInRoleAsync(null, ...)`, which throws `ArgumentNullException`.
- `Attributes/ImageExtensionAttribute.cs`: declared `path` as `string?`. It was already null-checked, so behavior is unchanged.
- `README.md`: the description now says .NET 10 instead of ASP.NET Core 6.
- `Program.cs` (admin seed): the existence check now compares against the seeded user name `admin@admin.com`, not `"Admin"`. Before, the check never matched. Now that `EnsureDeleted` runs only in Development, every restart against a persistent database would have tried to create the admin again. The role is now assigned only when user creation succeeds.

## Carry-over items from iteration 2
- `EnsureDeleted()` on every startup: already fixed by commit `3c79676` (Development only).
- Windows-only `Content Remove` entries in the csproj: already removed by commit `3c79676`.
- Admin seed check mismatch: fixed in this cycle (see above).
- `dotnet list package --vulnerable --include-transitive`: ran locally, and it reports no vulnerable packages. It still needs to be added to CI.

## Build result
`dotnet build PetShopWeb/PetShopWeb.csproj --no-incremental` → **0 errors, 0 warnings**.

No test projects exist in the solution, so no tests were run.

## Next steps
- `docker-compose.yml` references the prebuilt images `yarins2000/petshopapp:1.0` and `petshopdb:1.0`. Rebuild and republish the app image from the updated Dockerfile, or the compose stack keeps running the .NET 6 build.
- The `aspnet:10.0` image runs as a non-root user. Binding port 80 works on current Docker (it sets `net.ipv4.ip_unprivileged_port_start=0`), but older runtimes or Kubernetes setups may need port 8080 or a capability change. Consider moving to 8080 and updating the compose mapping.
- The Dockerfile has `EXPOSE 433` and the compose file maps `3001:433`. This is probably a pre-existing typo for 443. HTTPS is not configured in the container either way. Left unchanged.
- `Program.cs` seeds a hard-coded admin account (`admin@admin.com` / `Admin123`) in every environment. Consider moving the credentials to configuration or user secrets.
- Run a manual smoke test: login, register, catalog browse and filter, comments, and the admin pages for animals, users and roles. Not done here because this cycle does not run the app.
- Check that EF Core 10 works against the `petshopdb` SQL Server image, including lazy-loading proxies and the Identity schema.
- Consider switching from `EnsureCreated` to EF Core migrations so schema changes can be applied to production without data loss.
- Add a test project (xUnit with `WebApplicationFactory`) so future upgrades have automated checks. Not added in this cycle because tests were not explicitly requested.
- `Microsoft.VisualStudio.Web.CodeGeneration.Design` is a design-time-only package. Consider marking it `PrivateAssets="all"` or removing it so it isn't shipped at runtime.
