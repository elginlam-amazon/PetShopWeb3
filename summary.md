# Migration Summary: PetShopWeb .NET 6.0 → .NET 10

## Status
**Build result: SUCCESS — 0 errors, 0 warnings**

## Project
- `./PetShopWeb/PetShopWeb.csproj`
- Target framework: `net10.0`
- SDK: `Microsoft.NET.Sdk.Web`

## Changes Made

### 1. PetShopWeb.csproj — Pin transitive NuGet CVEs
Added explicit `PackageReference` entries for `NuGet.Packaging` and `NuGet.Protocol` at version `6.12.5` with `PrivateAssets="all"` to clear NU1901 low-severity vulnerability advisories (GHSA-g4vj-cjjj-v7hg) that were surfacing from the `Microsoft.VisualStudio.Web.CodeGeneration.Design 10.0.3` transitive dependency chain.

### 2. Program.cs — Nullable & routing modernisation
- **CS8600**: Replaced `builder.Configuration["ConnectionStrings:DefaultConnection"]` (returns `string?`) with `builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException(...)` to give a clear startup error on a missing connection string.
- **CS8604**: Added `!` null-forgiving to `adminRole.Name!` in `AddToRoleAsync` call (the role was just created with a known non-null name).
- **ASP0014**: Replaced the `app.UseEndpoints(endpoints => { endpoints.MapControllerRoute(...); })` pattern with the modern top-level `app.MapControllerRoute(...)` call.

### 3. Attributes/ImageExtensionAttribute.cs — CS8600
Changed the local variable `string path` to `string? path` so the `value as string` conversion (which legitimately may yield null) is correctly typed, eliminating the nullable-to-non-nullable assignment warning.

### 4. Controllers/AccountController.cs — CS8604 / CS8620 nullable fixes
All fixes use the `!` null-forgiving operator in positions guarded by earlier null checks or model validation, preserving existing logic exactly:

| Location | Fix |
|---|---|
| `Login` POST | `loginmodel.Email!`, `loginmodel.Password!` (guarded by `ModelState.IsValid` + `[Required]`) |
| `Register` POST | `registermodel.Password!` (guarded by `ModelState.IsValid` + `[Required]`) |
| `EditUser` POST | `model.Id!` passed to `FindByIdAsync` |
| `EditRole` GET | `role.Name!` in `IsInRoleAsync`, `user.UserName!` in `List.Add` |
| `EditRole` POST | `editModel.Id!` passed to `FindByIdAsync` |
| `EditUsersInRole` GET | `role.Name!` in `IsInRoleAsync` |
| `EditUsersInRole` POST | `model[i].UserId!` for `FindByIdAsync`; added `if (user is null) continue;` guard (defensive — user could be deleted between page load and submit); `role.Name!` in all `IsInRoleAsync`/`AddToRoleAsync`/`RemoveFromRoleAsync` calls |
| `ManageUserRoles` GET | `role.Name!` in `IsInRoleAsync` |
| `ManageUserRoles` POST | **CS8620** — `.Select(u => u.RoleName!)` to pass `IEnumerable<string>` (not `IEnumerable<string?>`) to `AddToRolesAsync` |

## Next Steps
None — the project builds cleanly with 0 errors and 0 warnings.
