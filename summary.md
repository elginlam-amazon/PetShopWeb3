# Migration Summary: PetShopWeb .NET 6.0 → .NET 10.0

## Status
Build: **SUCCEEDED** — 0 errors, 0 warnings

## Changes Made

### PetShopWeb.csproj
- Target framework was already `net10.0` (pre-migrated)
- Added pinned `NuGet.Packaging` 6.12.5 and `NuGet.Protocol` 6.12.5 (PrivateAssets=all) to resolve NU1901 low-severity vulnerability advisories (GHSA-g4vj-cjjj-v7hg)
- Removed the Windows-only `Content Remove` entries for bootstrap package paths (kept as-is; they were already present)

### Attributes/ImageExtensionAttribute.cs
- Changed `string path` to `string? path` to fix CS8600 nullable conversion warning

### Controllers/AccountController.cs
- Added null-forgiving operators (`!`) on `loginmodel.Email!`, `loginmodel.Password!` (guarded by `ModelState.IsValid`)
- Added null-forgiving operator on `registermodel.Password!` (guarded by `ModelState.IsValid`)
- Added null-forgiving operators on `model.Id!` and `editModel.Id!` (form model IDs)
- Added null-forgiving operators on `role.Name!` throughout (role was validated non-null before use)
- Added null-forgiving operators on `user.UserName!` (Identity always sets UserName)
- Added null check `if (user is null) continue;` in `EditUsersInRole` loop for defensively-typed `FindByIdAsync` result
- Added null-forgiving operator on `u.RoleName!` in `AddToRolesAsync` call to fix CS8620

### Program.cs
- Replaced `builder.Configuration["ConnectionStrings:DefaultConnection"]` with `builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException(...)` to fix CS8600 and fail fast on missing config
- Added null-forgiving operator on `adminRole.Name!` in `AddToRoleAsync` call
- Replaced `app.UseEndpoints(endpoints => { ... })` with `app.MapControllerRoute(...)` top-level registration to fix ASP0014 analyzer warning

## Infrastructure
- Cleared stale root-owned build cache files (`obj/Debug/net10.0/`) that caused MSB3374 access-denied errors during build

## Next Steps
- None: build succeeds with zero errors and zero warnings.
