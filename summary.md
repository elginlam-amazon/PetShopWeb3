# Migration Summary: .NET 6 → .NET 10

## Status
Build: **SUCCEEDED — 0 errors, 0 warnings**

## Project
`PetShopWeb/PetShopWeb.csproj` — ASP.NET Core MVC web application targeting `net10.0`.

## Changes Made

### PetShopWeb.csproj
- Added direct `PackageReference` entries for `NuGet.Packaging` and `NuGet.Protocol` at version `6.14.3` to override vulnerable transitive versions (`6.12.1`, advisory GHSA-g4vj-cjjj-v7hg) pulled in by `Microsoft.VisualStudio.Web.CodeGeneration.Design`.

### Program.cs
- Replaced `builder.Configuration["ConnectionStrings:DefaultConnection"]` (returns `string?`) with `builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException(...)` — idiomatic ASP.NET Core pattern, eliminates CS8600 nullable warning.
- Added null-forgiving operator `!` to `adminRole.Name!` on `AddToRoleAsync` call (CS8604).
- Replaced `app.UseEndpoints(endpoints => { endpoints.MapControllerRoute(...); })` with top-level `app.MapControllerRoute(...)` — resolves ASP0014 analyzer warning.

### Attributes/ImageExtensionAttribute.cs
- Changed `string path` to `string? path` — the right-hand side of the else branch uses `value as string` which yields `string?`, fixing CS8600.

### Controllers/AccountController.cs
- Added null-forgiving operators (`!`) throughout methods that use `[Required]`-annotated view model properties (`Email`, `Password`, `RoleName`) where non-null is guaranteed by model validation at runtime.
- Added null-forgiving operators for `IdentityRole.Name` and `IdentityUser.UserName` properties (typed as `string?` in Identity but always non-null for persisted entities).
- Added `if (user is null) continue;` guard after `FindByIdAsync` in `EditUsersInRole` POST loop — prevents null dereference and silently skips users not found by ID.
- Fixed CS8620 on `AddToRolesAsync` by using `Select(u => u.RoleName!)`.

## Next Steps
None — all warnings and errors resolved.
