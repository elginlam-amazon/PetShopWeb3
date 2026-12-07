# Migration Summary: PetShopWeb .NET 6.0 → net10.0

## Status
Build: **SUCCEEDED — 0 errors, 0 warnings**

## Changes Made

### PetShopWeb/PetShopWeb.csproj
- Already targeted `net10.0` with correct SDK-style format and modern packages.
- Added explicit `NuGet.Packaging 6.12.5` and `NuGet.Protocol 6.12.5` pins with `PrivateAssets=all` to clear NU1901 low-severity CVE advisories brought in transitively by `Microsoft.VisualStudio.Web.CodeGeneration.Design`.

### PetShopWeb/Program.cs
- Replaced `builder.Configuration["ConnectionStrings:DefaultConnection"]` (nullable `string?`) with `builder.Configuration.GetConnectionString("DefaultConnection") ?? throw ...` to eliminate CS8600 and guarantee a non-null value at startup.
- Added null-forgiving `!` to `adminRole.Name!` in `AddToRoleAsync` call (CS8604).
- Replaced deprecated `app.UseEndpoints(...)` with top-level `app.MapControllerRoute(...)` to clear ASP0014 analyzer warning.

### PetShopWeb/Controllers/AccountController.cs
- Added `!` null-forgiving operators on `loginmodel.Email!`, `loginmodel.Password!`, and `registermodel.Password!` — these properties are `[Required]` so `ModelState.IsValid` guarantees non-null at that point (CS8604).
- Added `!` on `model.Id!` and `editModel.Id!` passed to `FindByIdAsync` (CS8604).
- Added `!` on all `role.Name!` and `user.UserName!` usages guarded by prior null checks (CS8604).
- Fixed CS8620 on `AddToRolesAsync` by using `.Select(u => u.RoleName!)` to produce `IEnumerable<string>` from `IEnumerable<string?>`.

### PetShopWeb/Attributes/ImageExtensionAttribute.cs
- Changed `string path` local variable to `string? path` to fix CS8600 (`value as string` returns `string?`). The existing `if (path is not null)` guard already handles the null case correctly.

## Next Steps
None — build is clean with zero errors and zero warnings.
