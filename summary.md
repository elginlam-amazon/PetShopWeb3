# Migration Summary: PetShopWeb .NET 6.0 → .NET 10.0

## Status
Build: **SUCCEEDED — 0 errors, 0 warnings**

## Changes Made

### PetShopWeb/PetShopWeb.csproj
- Project was already targeting `net10.0` and using SDK-style format.
- Removed stale `<Content Remove="...">` entries that pointed to absolute Windows paths in the user's NuGet cache (bootstrap 5.2.2 CSS/JS content files). These had no effect on Linux CI but were noise left over from the original development machine.
- Pinned transitive packages `NuGet.Packaging` and `NuGet.Protocol` to `6.12.5` (PrivateAssets=all) to clear NU1901 low-severity CVE advisory warnings introduced via `Microsoft.VisualStudio.Web.CodeGeneration.Design 10.0.3`.

### PetShopWeb/Program.cs
- Changed `string connectionString` → `string? connectionString` (CS8600: `IConfiguration[]` returns `string?`).
- Added null-forgiving `!` to `adminRole.Name!` in `AddToRoleAsync` call (CS8604: `IdentityRole.Name` is `string?`).
- Replaced `app.UseEndpoints(endpoints => { endpoints.MapControllerRoute(...); })` with the top-level `app.MapControllerRoute(...)` overload to fix ASP0014 analyzer warning.

### PetShopWeb/Attributes/ImageExtensionAttribute.cs
- Changed `string path` → `string? path` (CS8600: `value as string` produces `string?`). The subsequent null-check `if (path is not null)` already handled the null case correctly.

### PetShopWeb/Controllers/AccountController.cs
- Added null-forgiving `!` to `loginmodel.Email!` and `loginmodel.Password!` passed to `PasswordSignInAsync` — these properties carry `[Required]` and are accessed inside `if (ModelState.IsValid)`, guaranteeing non-null at the call site (CS8604).
- Added `!` to `registermodel.Password!` in `CreateAsync` for the same reason.
- Changed `EditUser(string id)` route parameter to `string? id` and used `FindByIdAsync(id!)` — ASP.NET Core route parameters are nullable by default under NRTs (CS8604).
- Changed `FindByIdAsync(model.Id!)` in the POST `EditUser` overload (`EditUserViewModel.Id` is `string?`, but always populated from an existing entity) (CS8604).
- Added `!` to all `role.Name!` and `user.UserName!` usages in `EditRole`, `EditUsersInRole`, and `ManageUserRoles` — ASP.NET Core Identity declares these as `string?` in its NRT-annotated API, but they are always set for persisted entities (CS8604).
- Changed `model[i].UserId` → `model[i].UserId!` in the POST `EditUsersInRole` loop.
- Changed `.Select(u => u.RoleName)` → `.Select(u => u.RoleName!)` in `AddToRolesAsync` call to match `IEnumerable<string>` parameter (CS8620).

## Next Steps
_No unresolved items._
