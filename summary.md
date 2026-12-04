# Migration Summary: .NET 6.0 → .NET 10.0

## Status: COMPLETE — Build succeeds with 0 errors, 0 warnings

## Project migrated
- `PetShopWeb/PetShopWeb.csproj` (already targeting `net10.0` from a prior cycle)

## Changes made

### PetShopWeb.csproj
- Added pinned `NuGet.Packaging` 6.12.5 and `NuGet.Protocol` 6.12.5 as `PrivateAssets=all` references to resolve NU1901 low-severity vulnerability warnings (prior pin was at 6.12.1 which was still vulnerable).

### Program.cs
- Replaced `builder.Configuration["ConnectionStrings:DefaultConnection"]` (returns `string?`) with `GetConnectionString("DefaultConnection") ?? throw ...` to eliminate CS8600 and produce a clear runtime error on misconfiguration.
- Added `!` null-forgiving on `adminRole.Name!` (role was just constructed with `"admin"`, guaranteed non-null).
- Replaced `app.UseEndpoints(endpoints => { endpoints.MapControllerRoute(...); })` with the top-level `app.MapControllerRoute(...)` overload to resolve ASP0014 analyzer warning.

### Attributes/ImageExtensionAttribute.cs
- Changed `string path` to `string? path` to match the nullable path the `as`-cast can produce (CS8600).

### Controllers/AccountController.cs
- Added `!` null-forgiving operators on `[Required]`-decorated ViewModel properties accessed inside `if (ModelState.IsValid)` blocks (`loginmodel.Email!`, `loginmodel.Password!`, `registermodel.Password!`) — these are guaranteed non-null after model validation.
- Added `!` on Identity object properties that are always populated for persisted entities (`role.Name!`, `user.UserName!`).
- Added `!` on form-submitted ID fields (`model.Id!`, `editModel.Id!`, `model[i].UserId!`).
- Added a `if (user is null) continue;` guard in the `EditUsersInRole` POST loop after `FindByIdAsync` to handle the genuine null case safely.
- Changed `.Select(u => u.RoleName)` to `.Select(u => u.RoleName!)` in `ManageUserRoles` POST to fix CS8620 (`IEnumerable<string?>` → `IEnumerable<string>`).

## Build result
```
Build succeeded.
    0 Warning(s)
    0 Error(s)
```

## Next steps
None — the build is clean. No unresolved items.
