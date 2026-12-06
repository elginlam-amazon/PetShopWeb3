# PetShopWeb: .NET 6.0 → .NET 10.0 upgrade

## Result
`dotnet build PetShopWeb/PetShopWeb.csproj --no-incremental` succeeds with 0 errors and 0 warnings (SDK 10.0.404). The repository has no test projects.

## What the application did before (from CodeKB, old code)
An ASP.NET Core 6 MVC pet shop. `Program.cs` registers the repositories (Animal, Comment, Category, Account), an EF Core `PetShopContext` (SQL Server with lazy-loading proxies) and ASP.NET Core Identity. On startup it recreates the database (`EnsureDeleted`/`EnsureCreated`), and `PetShopContext.OnModelCreating` seeds categories and animals. It also creates an `admin` role and a default admin user. `AccountController` handles login, registration, and user/role management. None of this behaviour was changed.

## Changes
- **PetShopWeb.csproj**: `net6.0` → `net10.0`. All EF Core and Identity packages are aligned to 10.0.15. The old set mixed 6.0.11 and 7.0.0. They are pinned to 10.0.x because 11.0.0 targets only net11.0. `Microsoft.VisualStudio.Web.CodeGeneration.Design` moved from 6.0.10 to 10.0.3.
- **NuGet.Packaging / NuGet.Protocol 6.12.5** are pinned explicitly. `CodeGeneration.Design` pulled in 6.12.1 transitively, which triggered the NU1901 advisory GHSA-g4vj-cjjj-v7hg.
- **PetShopWeb.sln**: the project type GUID is updated to the SDK-style C# GUID. This change came from the earlier conversion step.
- **Program.cs**:
  - `UseEndpoints` is replaced with top-level `app.MapControllerRoute` (ASP0014). The route is unchanged.
  - Two nullable annotations were fixed: `string?` for the connection string and `adminRole.Name!`.
- **AccountController.cs / ImageExtensionAttribute.cs**: these fix nullable warnings that newer Identity APIs raise, because their parameters are annotated in .NET 7+. The fixes use null-forgiving operators where `[Required]` model validation or Identity guarantees a value, and `string?` for a local. Runtime behaviour is unchanged.
- **Dockerfile**: the base images moved from `sdk:6.0`/`aspnet:6.0` to `10.0`. Since .NET 8, the aspnet image listens on port 8080 by default, so the Dockerfile now sets `ASPNETCORE_HTTP_PORTS=80`. That keeps the existing `EXPOSE 80` and the docker-compose mapping `3000:80` working.

## Next steps
- The Dockerfile and docker-compose expose port `433`. This is probably a typo for `443`, and no HTTPS endpoint is configured. It was left as is.
- The Dockerfile copies `PetShopWeb/*.csproj` into `/app` and then copies the whole repo, including `PetShopWeb.sln`, so `dotnet publish` in `/app` may see more than one project or solution file. This was not verified, because no container build was run.
- docker-compose uses prebuilt `1.0` images (`yarins2000/petshopapp:1.0`). Those images must be rebuilt from this Dockerfile to pick up .NET 10.
- `appsettings.json` contains a commented-out connection string with an `sa` password. Move secrets to environment variables or user-secrets.
- `Program.cs` calls `EnsureDeleted()` on every startup, which wipes the database in every environment. This is pre-existing behaviour and was kept. Review it before any production use.
- README still says "ASP.NET Core 6".
