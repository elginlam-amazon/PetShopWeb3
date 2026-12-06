# Migration Summary: .NET 6.0 → .NET 10.0

## Project: PetShopWeb/PetShopWeb.csproj

### Migration Status: COMPLETE ✓

`dotnet build` exits with **0 errors, 0 warnings**.

---

## Changes Made

### 1. Project File (`PetShopWeb.csproj`)
- Already targeted `net10.0` with modern SDK-style format.
- Added pinned `NuGet.Packaging 6.12.5` and `NuGet.Protocol 6.12.5` with `PrivateAssets=all` to resolve NU1901 low-severity vulnerability advisories from the transitive dependency pulled in by `Microsoft.VisualStudio.Web.CodeGeneration.Design`.

### 2. `Program.cs`
- Added null-forgiving operator (`!`) to `builder.Configuration["ConnectionStrings:DefaultConnection"]!` to fix CS8600 (null to non-nullable assignment).
- Added `!` to `adminRole.Name!` in `AddToRoleAsync` call to fix CS8604.
- Replaced `app.UseEndpoints(endpoints => { endpoints.MapControllerRoute(...) })` with top-level `app.MapControllerRoute(...)` to fix ASP0014 analyzer advisory.

### 3. `Attributes/ImageExtensionAttribute.cs`
- Changed `string path` to `string? path` to fix CS8600 (null-forgiving cast via `value as string`).

### 4. `Controllers/AccountController.cs`
- Added `!` null-forgiving operators to `loginmodel.Email!` and `loginmodel.Password!` (guarded by `[Required]` + `ModelState.IsValid`) — CS8604.
- Added `!` to `registermodel.Password!` — CS8604.
- Added `!` to `model.Id!` in `EditUser` POST — CS8604.
- Added `!` to `role.Name!` in `IsInRoleAsync` and `AddToRoleAsync` calls throughout — CS8604.
- Added `!` to `user.UserName!` in `EditRole` — CS8604.
- Added null check (`if (user is null) continue;`) in `EditUsersInRole` POST loop after `FindByIdAsync` returns `null` — CS8604.
- Added `!` to `model[i].UserId!` passed to `FindByIdAsync` — CS8604.
- Added `!` to `u.RoleName!` in `AddToRolesAsync` LINQ projection — CS8620.

---

## Build Cache Issue (non-code)
The `obj/Debug/net10.0/` directory contained root-owned read-only cache files (`PetShopWeb.MvcApplicationPartsAssemblyInfo.cache`, `PetShopWeb.csproj.Up2Date`) that caused MSB3374 errors on first build. These were deleted to allow the build to proceed; they are regenerated automatically by subsequent builds.

---

## Next Steps

None. The solution builds with zero errors and zero warnings.
