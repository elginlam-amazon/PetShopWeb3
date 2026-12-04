# PetShopWeb — .NET 6.0 → .NET 10.0 upgrade summary

**Result: `dotnet build` succeeds with 0 errors and 0 warnings** (Debug and Release, solution and
project, verified from a clean `obj`/`bin`).

## Starting point

`PetShopWeb` was already an SDK-style ASP.NET Core 6 MVC application. A scan for the usual
.NET Framework migration markers found **none**:

- no `System.Web.*`, `System.Web.Http.*`, `System.Data.Entity`
- no `Global.asax`, `Web.config`, `[Index]`, `[AllowHtml]`, `[assembly: PreApplicationStartMethod]`
- no WCF/ASMX, Web Forms, System.Drawing, SignalR 2, Swashbuckle, or legacy test stack

So this was a framework-version upgrade plus package/warning hygiene, not a System.Web port.
Knowledge base files 00, 01, 06, 19 and 27 were the applicable ones.

## Changes

### Project file (`PetShopWeb/PetShopWeb.csproj`)
- `TargetFramework` is `net10.0`; all `Microsoft.AspNetCore.*` / `Microsoft.EntityFrameworkCore.*`
  packages are aligned on the same runtime-major patch, `10.0.15`, matching the installed
  `Microsoft.AspNetCore.App` / `Microsoft.NETCore.App` 10.0.15 runtimes.
  (`Identity.EntityFrameworkCore` and `EntityFrameworkCore.Tools` had been left on `6.0.x` and
  `EntityFrameworkCore.SqlServer`/`.Proxies` on `7.0.x` — a mixed-major EF Core graph causes
  method-missing/provider errors at runtime even when the build is green.)
- `Microsoft.VisualStudio.Web.CodeGeneration.Design` is on `10.0.3`, the newest release on its own
  patch train (it does not follow the EF Core patch numbers).
- Removed 44 dead `<Content Remove="C:\Users\PC\.nuget\packages\bootstrap\5.2.2\..." />` items.
  These were absolute Windows paths from the original author's machine; the project has no
  `bootstrap` `PackageReference` (Bootstrap arrives via `libman.json` into `wwwroot/lib`), so the
  items matched nothing on any platform. No build behaviour change.

### Vulnerability advisories (NU1901) — resolved
Restore reported `NU1901` on `NuGet.Packaging` and `NuGet.Protocol` 6.12.1
(GHSA-g4vj-cjjj-v7hg), pulled in transitively by the scaffolding design package. Following
KB 27 Step 3 ("bump to the lowest non-vulnerable version"), versions were checked against the
nuget.org flat container and tested with `dotnet list package --vulnerable --include-transitive`:

| Version | Result |
| --- | --- |
| 6.12.1 (transitive default) | flagged |
| 6.12.4 | still flagged |
| **6.12.5** | **clean** |

Both are now explicit top-level `PackageReference`s pinned to `6.12.5`, with a comment in the
csproj explaining why packages the app never calls directly are referenced.
`dotnet list package --vulnerable --include-transitive` now reports no vulnerable packages.

### `Program.cs`
- `builder.Configuration["ConnectionStrings:DefaultConnection"]` → `GetConnectionString("DefaultConnection")`
  with a `?? throw new InvalidOperationException(...)`. This clears CS8600 and turns a
  silent null connection string into a clear startup failure (standard ASP.NET Core template
  pattern; validation at a configuration boundary).
- The admin role name is now a `const string adminRoleName = "admin"` used for both
  `new IdentityRole(...)` and `AddToRoleAsync(...)`, instead of reading back the nullable
  `adminRole.Name` (clears CS8604). Same role name, same seeding behaviour.
- Dropped an unused `var result =` assignment on `userManager.CreateAsync`. The result was
  never inspected before or after, so behaviour is unchanged.
- **ASP0014**: `app.UseEndpoints(e => e.MapControllerRoute(...))` → top-level
  `app.MapControllerRoute("default", "{controller=Home}/{action=HomePage}/{id?}")`. This is the
  fix the analyzer recommends. The explicit `app.UseRouting()` is kept in place, so the
  middleware order is unchanged: `WebApplication` reuses the explicit `UseRouting` and appends
  `UseEndpoints` at the end of the pipeline exactly where it was. Route template is identical.

### `Attributes/ImageExtensionAttribute.cs`
`string path;` → `string? path;` so `path = value as string` no longer triggers CS8600. The
existing `if (path is not null)` guard already covered the null case, so validation behaviour
is unchanged.

### `Controllers/AccountController.cs` (14 nullability warnings cleared)
Most warnings came from `IdentityUser.UserName`/`.Email` and `IdentityRole.Name` being `string?`
while `UserManager`/`RoleManager` methods take non-nullable `string`.

- Where a `[Required]` view-model property is used inside `if (ModelState.IsValid)`
  (`loginmodel.Email`/`.Password`, `registermodel.Password`), the null-forgiving `!` operator is
  used — validation already guarantees non-null.
- Where a role or user was just loaded from the store and null-checked, the name is captured once
  into a local (`var roleName = role.Name!;`) and reused, rather than repeating `!` at each call.
- `Select(u => u.RoleName)` → `Select(u => u.RoleName!)` clears CS8620 on `AddToRolesAsync`.

Two of these were genuine latent crashes rather than pure annotation noise — see
"Behavioural changes" below.

### `ViewModels/CreateRoleViewModel.cs` — latent validation bug fixed
The file imported `Microsoft.Build.Framework`, so `[Required]` resolved to **MSBuild's**
`RequiredAttribute` (which marks required MSBuild *task* properties) rather than
`System.ComponentModel.DataAnnotations.RequiredAttribute`. MVC only honours `ValidationAttribute`
subclasses, so the attribute was inert and `RoleName` was never validated — even though
`Views/Account/CreateRole.cshtml` renders `asp-validation-for="RoleName"` and a validation
summary, showing validation was clearly intended. Switched to
`System.ComponentModel.DataAnnotations` and matched the wording/`[Display]` of the sibling
`EditRoleViewModel`.

This also mattered for the upgrade: the only reason `Microsoft.Build.Framework` was resolvable at
all is that the scaffolding design package leaks MSBuild assemblies into the compile closure.

### Unused usings removed
`System.Data` (AccountController), `System.Security` (EditRoleViewModel) and
`System.Security.Claims` (AccountRepository, IAccountRepository) — all in files already being
edited. No functional effect.

### `Dockerfile` (KB 19)
- Base images `sdk:6.0` / `aspnet:6.0` → `sdk:10.0` / `aspnet:10.0`. Without this the image keeps
  building against the .NET 6 runtime and would fail to run a `net10.0` assembly.
- `dotnet restore` / `dotnet publish` now name the project explicitly
  (`PetShopWeb/PetShopWeb.csproj`) and the csproj is copied to `PetShopWeb/` rather than the build
  root. Previously, after `COPY . .` the build root held a stray `PetShopWeb.csproj`, the real
  `PetShopWeb/PetShopWeb.csproj` and `PetShopWeb.sln`; the bare `dotnet publish` silently resolved
  the solution. I reproduced that layout locally to confirm it did work on the old SDK — this is a
  clarity/robustness change, not a bug fix — but naming the project removes the ambiguity and the
  wasted restore layer.
- `EXPOSE 80` → `EXPOSE 8080`: from .NET 8 onward the official `aspnet` images default to
  `ASPNETCORE_HTTP_PORTS=8080`. The host-facing port is unchanged (see compose below), so the
  README's `localhost:3000` instruction still holds.

### `docker-compose.yml`
- `"3000:80"` → `"3000:8080"` to match the new container port. Host port 3000 is unchanged.
- Removed the `"3001:433"` mapping — see "Pre-existing issues" below.

### `README.md`
"ASP.NET Core 6 MVC web app" → "ASP.NET Core 10".

### `PetShopWeb.sln`
Project type GUID updated from the legacy C# GUID (`FAE04EC0-…`) to the SDK-style C# GUID
(`9A19103F-16F7-4668-BE54-9A1E7A4F7556`), which is correct for this SDK-style project.

## Behavioural changes worth reviewing

1. **`CreateRoleViewModel.RoleName` is now actually validated.** Previously an empty role name
   passed model validation and reached `RoleManager.CreateAsync`. This is the behaviour the view
   markup already implied, but it is a real change: the Create-role form will now reject a blank
   name client- and server-side.
2. **`AccountController.EditUsersInRole` (POST) now skips unknown user ids** instead of throwing.
   The old loop passed a possibly-null `FindByIdAsync` result straight into `IsInRoleAsync`, so a
   posted `UserId` that no longer existed produced an `ArgumentNullException` (HTTP 500). It now
   `continue`s past that entry and processes the rest of the list.
3. **`EditUser` / `EditRole` (POST) with a missing `Id` now return 404** instead of throwing
   `ArgumentNullException`. The lookup is skipped when `Id` is null, which routes into the
   handlers' existing "not found" branch.
4. **A missing `DefaultConnection` now fails fast at startup** with
   `InvalidOperationException` instead of being passed to `UseSqlServer` as null.

Items 2–4 only trigger on inputs that previously produced an unhandled 500, so no working path
changes.

## Verification performed

- `dotnet build PetShopWeb/PetShopWeb.csproj` — 0 errors, 0 warnings
- `dotnet build PetShopWeb/PetShopWeb.csproj -c Release` — 0 errors, 0 warnings (from clean `obj`/`bin`)
- `dotnet build PetShopWeb.sln` — 0 errors, 0 warnings
- `dotnet publish -c Release` — succeeds, 0 warnings
- `dotnet list package --vulnerable --include-transitive` — no vulnerable packages
- Repo-wide grep for `net6.0` / `net7.0` / `6.0.x` / `7.0.x` / `dotnet/*:6.0` — no stale references

No tests were run: the solution contains exactly one project (`PetShopWeb.csproj`) and no test
project. **No test was deleted, skipped, disabled or weakened** — there were none to begin with.

## Next steps / notes for the next cycle

These are non-blocking; none of them affect the build.

1. **`Program.cs` drops and recreates the database on every startup.** Lines 30–31 call
   `ctx.Database.EnsureDeleted()` then `EnsureCreated()` unconditionally, so every process start
   destroys all data — including in Production. This is pre-existing demo-seeding behaviour and
   changing it is a product decision, so it was left alone. Recommended: guard it with
   `app.Environment.IsDevelopment()`, or move to EF Core migrations (`ctx.Database.Migrate()`)
   with the seed data kept in `OnModelCreating`. The project already references
   `Microsoft.EntityFrameworkCore.Tools`, so migrations are a short step.
2. **The default connection string targets Windows LocalDB.** `appsettings.json` has
   `Server=(localdb)\AspNetCoreCourse`, with the container connection string sitting commented out
   directly above it. LocalDB does not exist on Linux, so the Docker/Linux path needs the other
   value. Recommended: move the LocalDB string to `appsettings.Development.json` and supply the
   container value via `ConnectionStrings__DefaultConnection` in `docker-compose.yml`, rather than
   keeping a commented-out alternative. Not changed here to avoid breaking the author's local
   workflow.
3. **`docker-compose.yml` references prebuilt Docker Hub images** (`yarins2000/petshopapp:1.0`,
   `yarins2000/petshopdb:1.0`), not a local build. Those published images still contain the .NET 6
   application, so `docker-compose up` will keep running the old app until the image is rebuilt
   from the updated Dockerfile and republished. The new `3000:8080` mapping only matches a
   rebuilt image. Consider replacing `image:` with `build: .` for the `app` service.
4. **Pre-existing issue — `EXPOSE 433` / `"3001:433"` was a typo for 443.** The app configures no
   HTTPS (no certificate, no `UseHttpsRedirection`/`UseHsts`), so nothing ever listened on 433 or
   443 and the mapping was dead in both the old and new setup. Rather than silently "correcting"
   433 to 443 and implying TLS works, the mapping was removed and is reported here. If HTTPS in
   the container is wanted, it needs a certificate mounted plus
   `ASPNETCORE_Kestrel__Certificates__Default__*` configuration (KB 19).
5. **The scaffolding package may not be needed at all.** The only reason
   `NuGet.Packaging`/`NuGet.Protocol` are pinned is that
   `Microsoft.VisualStudio.Web.CodeGeneration.Design` drags them in. It is a design-time-only
   scaffolding helper that no application code references, and it also ships MSBuild/NuGet
   assemblies into the publish output. Dropping it (developers can use the
   `dotnet-aspnet-codegenerator` global tool) would remove both pins and shrink the image. Left in
   place because removing a developer tool is a team decision.
6. **Middleware order is non-canonical but correct.** `app.UseAuthentication()` runs before
   `app.UseRouting()`. The documented order is `UseRouting` → `UseAuthentication` →
   `UseAuthorization`. The current order works (authentication does not need route data, and
   `UseAuthorization` does follow `UseRouting`, which is what matters for endpoint auth metadata),
   so it was left untouched to avoid an unnecessary pipeline change. Worth tidying in a
   dedicated change.
7. **Identity password policy is relaxed.** `options.Password.RequireNonAlphanumeric = false`,
   and the README documents a default admin account (`admin@admin.com` / `Admin123`) that
   `Program.cs` seeds. Fine for a demo; it should not reach a real deployment.
8. **`launchSettings.json` still carries an `IIS Express` profile.** Harmless and ignored on
   Linux, but meaningless for a containerised .NET 10 app and can be removed.
