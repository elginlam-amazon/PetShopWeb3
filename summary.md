# PetShopWeb upgrade: .NET 6.0 → .NET 10.0 (iteration 3)

## Result

- `dotnet build PetShopWeb/PetShopWeb.csproj` and `dotnet build PetShopWeb.sln`: 0 errors, 0 warnings (`--no-incremental`).
- `dotnet test PetShopWeb.sln`: 14 passed, 0 failed, 0 skipped.
- `dotnet publish PetShopWeb/PetShopWeb.csproj -c Release` succeeds.

## Changes in this iteration

### Project and packages
- `PetShopWeb.csproj` targets `net10.0`. EF Core, Proxies, SqlServer, Tools and Identity.EntityFrameworkCore are aligned on 10.0.15 (not 11.0.0, which targets net11.0 only). CodeGeneration.Design is on 10.0.3.
- Removed the stale `C:\Users\PC\.nuget\...` `Content Remove` entries.
- Pinned `NuGet.Packaging` and `NuGet.Protocol` to 6.12.5. CodeGeneration.Design pulls in 6.12.1 transitively, which triggers NU1901 for GHSA-g4vj-cjjj-v7hg (fixed in 6.12.5).
- Added `UserSecretsId` so local secrets can be set with `dotnet user-secrets`.
- `PetShopWeb.sln` now contains the new test project.

### Code
- `CreateRoleViewModel`: `[Required]` now comes from `System.ComponentModel.DataAnnotations` instead of `Microsoft.Build.Framework`, so an empty role name now fails validation.
- `Program.cs`:
  - `EnsureDeleted()` runs only in Development. Other environments call only `EnsureCreated()`, so data survives a restart.
  - The connection string is read with `GetConnectionString("DefaultConnection")`. Startup fails with a clear message if it is missing.
  - Admin seeding reads `AdminUser:Email` (default `admin@admin.com`) and `AdminUser:Password` from configuration. The hard-coded `Admin123` is gone. If the password is not set, startup logs a warning and does not create the admin user.
  - The seed now checks for the admin user by email. The old check looked for user name `"Admin"` and never matched. Without the database wipe, that check would have tried to recreate the admin on every start. The role is added only when the user was created.
  - Routing uses top-level `app.MapControllerRoute` instead of `UseEndpoints` (ASP0014). The route is unchanged.
  - Added `public partial class Program { }` for `WebApplicationFactory`.
- `AccountController`: fixed the nullable warnings. `EditUsersInRole` (POST) skips entries whose user does not exist, where it used to throw. A null `Id` in `EditUser` and `EditRole` (POST) now goes through the existing not-found path instead of throwing `ArgumentNullException`. `ManageUserRoles` ignores selected entries with no role name.
- `ImageExtensionAttribute`: `path` is declared `string?` (nullable warning). Behavior is unchanged.

### Configuration and secrets
- `appsettings.json` no longer has connection strings. The commented-out `sa` password string was removed.
- `appsettings.Development.json` holds the LocalDB connection string. It uses Windows authentication and contains no credentials.
- `docker-compose.yml` supplies `ConnectionStrings__DefaultConnection` and `AdminUser__Password` from the host variables `PETSHOP_DB_CONNECTION` and `PETSHOP_ADMIN_PASSWORD`.
- `README.md` documents the new settings and how to run the tests.

### Container
- `Dockerfile`: the images are now `sdk:10.0` and `aspnet:10.0`. It restores and publishes `PetShopWeb/PetShopWeb.csproj` explicitly. The old file copied the `.csproj` and the `.sln` into the same folder, which gives MSB1011. The app runs as the non-root `app` user (`USER app`, as the customer asked) on port 8080 (`ASPNETCORE_HTTP_PORTS=8080`, `EXPOSE 8080`).
- The Dockerfile's restore and publish steps were reproduced outside Docker on a clean copy of the repository (bin and obj excluded, as `.dockerignore` does). Both succeed.
- Added `.dockerignore` (bin, obj, .vs, .git).
- `docker-compose.yml` maps `3000:8080`. I removed the `3001:433` mapping and the `EXPOSE 433` line because the app has no HTTPS endpoint. Port 433 looks like a typo for 443, and a non-root user cannot bind a port below 1024 anyway.

### Tests (new project `PetShopWeb.Tests`, xUnit, net10.0)
- The tests host the real app with `WebApplicationFactory<Program>` in environment `Testing`. The SQL Server context is replaced by the EF Core InMemory provider, and lazy-loading proxies stay on.
- Catalog tests: home page, the full catalog, and filtering by category through the lazy-loaded `Category.Animals`.
- Account tests: admin seeding, login success and failure, registration success and mismatched confirmation, anonymous redirect to login, the admin roles list, role creation, empty role name rejection, and `EditUsersInRole` skipping a missing user.
- A unit test checks `CreateRoleViewModel` validation.

## Next steps

- 🐳 **Docker not verified:** no Docker, Podman or other container tool is installed in this environment, so `docker build` was not run. Build the image and check that the app answers on `localhost:3000`.
- ↔️ **Port 80 vs 8080:** the validation item asks to check port 80 behind `3000:80`, but the hardening item asks for port 8080. A non-root user cannot bind port 80, so I followed the hardening item. The check is now port 8080 behind `3000:8080`.
- 🔁 **Image tag:** `docker-compose.yml` still uses `yarins2000/petshopapp:1.0`, which is the old .NET 6 image listening on port 80. The new `3000:8080` mapping only works after a rebuilt image is published, ideally under a new tag (for example `2.0`) with the compose file updated to match.
- 🗄️ **SQL Server smoke test:** no SQL Server is reachable here (nothing listens on port 1433, and there is no LocalDB or `sqlcmd`), so this was not done. The tests use EF Core InMemory. Run a smoke test against real SQL Server (LocalDB or the `petshopdb` container) with EF Core 10 to confirm Identity table creation and the lazy-loading proxies.
- 🗃️ **Migrations:** outside Development the app still uses `EnsureCreated()`, which cannot evolve an existing schema. Switch to EF Core migrations (`dotnet ef migrations add Initial` plus `Database.Migrate()`) when the schema starts changing.
- 🔑 **Secrets setup:** every environment now needs `AdminUser:Password`, set through user-secrets locally or the `AdminUser__Password` environment variable in containers. Production also needs `ConnectionStrings__DefaultConnection`. The `petshopdb` image probably still has the old `sa` password baked in. Rotate it if that image is used beyond local demos.
- 🔒 **Port 433:** if HTTPS inside the container was intended, configure certificates and `ASPNETCORE_HTTPS_PORTS` (for example 8081), or terminate TLS at a reverse proxy.
- 🧪 **Test coverage:** the new tests cover the main flows. Comment posting (`AnimalDetails`) and the animal admin pages (add, edit, delete with image upload) have no tests yet.
- ℹ️ **Anti-forgery:** the POST actions have no `[ValidateAntiForgeryToken]` and no global `AutoValidateAntiforgeryToken`. This matches the original app and was not changed. Consider adding `AutoValidateAntiforgeryTokenAttribute` as a global filter. The forms already emit tokens through tag helpers.
