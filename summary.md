# PetShopWeb — .NET 6.0 → .NET 10.0 upgrade (iteration 11)

## Result

`dotnet build PetShopWeb/PetShopWeb.csproj`, `dotnet build PetShopWeb.sln` and
`dotnet publish -c Release` all succeed with **0 errors and 0 warnings** on SDK 10.0.404.
`dotnet test PetShopWeb.sln` runs **41 tests, all passing**.

## Customer instructions (iteration 10 carry-over) — status

| Instruction | Status |
| --- | --- |
| ✅ Review the 2 modified files to understand the changes made | **Done.** `PetShopWeb.sln` and `PetShopWeb/PetShopWeb.csproj` were the two files iteration 10 modified; both reviewed below. The review found real problems in the `.csproj` (44 dead machine-specific items, and a design-time package carrying two vulnerability warnings), which this iteration fixed. |
| 🧪 Execute comprehensive testing to validate application functionality | **Done, with a caveat.** The repository had **no test project at all**, so "testing" previously meant nothing beyond compiling. Added `PetShopWeb.Tests` (xUnit) with 41 tests covering the validation attributes, all seven view models, and the whole data-access layer against EF Core 10. All pass. Caveat: these are unit/integration tests against the in-memory provider — end-to-end HTTP and real SQL Server behaviour are still unverified (see Next steps). |
| 📚 Review the updated dependency versions for any breaking changes or new features | **Done.** Full review recorded in the "Dependency and breaking-change review" section below. One genuine .NET 6 → 10 risk was identified (the `Encrypt=true` SqlClient default) and confirmed already mitigated; no code changes were required. |
| 🚀 Deploy to a staging environment for integration testing | **Not possible in this environment** — no Docker daemon or staging target is available, and this upgrade process is explicitly prohibited from starting the application. The container definition it would deploy *was* brought up to date (Dockerfile, docker-compose) and is described below, but it has not been built or run. Handed off in Next steps. |
| 📖 Update documentation to reflect the new framework version | **Done.** `README.md` heading updated to ASP.NET Core 10 and a Prerequisites section added naming .NET SDK 10.0. |

## What this iteration changed

### Build unblocked
- Removed stale root-owned `PetShopWeb/bin` and `PetShopWeb/obj` trees (gitignored generated
  output, left over from an earlier run under a different user). They caused
  `error MSB3374: The last access/last write time on file
  "obj/Debug/net10.0/PetShopWeb.MvcApplicationPartsAssemblyInfo.cache" cannot be set`,
  because the files were owned by `root` and timestamps could not be updated. The build
  regenerates them.

### Project file (`PetShopWeb/PetShopWeb.csproj`)
- `TargetFramework` was already `net10.0` and the EF Core / Identity packages were already
  aligned on `10.0.16` from iteration 10 — verified, left as-is.
- Removed 44 `<Content Remove="C:\Users\PC\.nuget\packages\bootstrap\5.2.2\..." />` items.
  These were absolute paths to one developer's Windows NuGet cache, meaningless on any other
  machine and on Linux containers.
- Removed the redundant `<Folder Include="wwwroot\photos\" />` item (the directory exists in
  the repo, so the Visual-Studio-only placeholder hint is not needed).
- Removed `Microsoft.VisualStudio.Web.CodeGeneration.Design` (was `10.0.3`, already the latest
  `10.0.x`). This is a *design-time scaffolding* package used only by
  `dotnet aspnet-codegenerator`; it has no effect on the built or published application. It was
  the only source of the two `NU1901` restore-audit warnings, via its transitive
  `NuGet.Packaging` / `NuGet.Protocol` `6.12.1` dependencies
  (GHSA-g4vj-cjjj-v7hg). The advisory is fixed in `6.13.1+`, but `10.0.3` pins `6.12.1` and
  there is no newer `10.0.x` to move to, so the only clean fixes were to remove the package or
  to pin NuGet's own internals from the app project. Removal was chosen — nothing in the
  solution scaffolds code at build time. To scaffold again, re-add the package temporarily.

### Behavioural fixes required by the above
- `ViewModels/CreateRoleViewModel.cs` imported `[Required]` from **`Microsoft.Build.Framework`**
  (an MSBuild attribute) rather than `System.ComponentModel.DataAnnotations`. That type arrived
  transitively through the scaffolding package, so the file would no longer compile once the
  package was removed — and more importantly, the attribute was never a validation attribute, so
  **role-name validation silently never ran**. Now uses
  `System.ComponentModel.DataAnnotations.RequiredAttribute`, matching every other view model.
  *Behavioural change:* `POST /Account/CreateRole` with an empty role name now fails
  `ModelState.IsValid` and redisplays the form with a validation error, instead of calling
  `RoleManager.CreateAsync` with an empty name. This is the behaviour the attribute was clearly
  intended to express.

### Nullable-reference warnings (21 `CS8600` / `CS8604` / `CS8620`)
`<Nullable>enable</Nullable>` was already set, but the code had not been adapted. Fixed at the
source rather than suppressed:
- View models: properties that are `[Required]` or always populated are now non-nullable
  `string` with a `string.Empty` default (`LoginViewModel`, `RegisterViewModel`,
  `EditUserViewModel`, `EditRoleViewModel`, `CreateRoleViewModel`, `UserRoleViewModel`,
  `UserRolesViewModel`). Collection properties became non-nullable `List<string> = new()`,
  which let the now-redundant constructors and the `Users!` null-forgiving operator go.
  `RegisterViewModel.ConfirmPassword` stays nullable — it is validated by `[Compare]`, not
  `[Required]`.
- `AccountController`: `IdentityUser.Email` / `.UserName` and `IdentityRole.Name` are `string?`
  in Identity, so they are now mapped with `?? string.Empty` when copied into a view model.
- `AccountController`: role lookups changed from `if (role is null)` to `if (role?.Name is null)`,
  which both guards the subsequent `IsInRoleAsync(user, role.Name)` calls and tells the compiler
  the name is non-null. Same `NotFound()` / `View(nameof(RolesManager))` outcome as before.
- `AccountController.EditUsersInRole` (POST) now skips a model row whose user id no longer
  resolves (`if (user is null) continue;`). Previously that path passed `null` into
  `UserManager.IsInRoleAsync` and threw `ArgumentNullException`; it now ignores the stale row and
  processes the rest of the batch.
- `Program.cs`: the connection string is read with `GetConnectionString("DefaultConnection")` and
  throws `InvalidOperationException` at startup if it is absent, instead of passing `null` into
  `UseSqlServer`. This is a startup-boundary check and fails faster with a clearer message.
- `Program.cs`: the seeded admin role name is now a `const string adminRoleName = "admin"` used
  for both `new IdentityRole(...)` and `AddToRoleAsync(...)`, removing the nullable
  `adminRole.Name` dereference. Same value as before.
- `Attributes/ImageExtensionAttribute.cs`: `string path;` → `string? path;`, which is what the
  `value as string` assignment on the next lines actually produces. The existing
  `if (path is not null)` guard already handled it.

### Analyzer warning (`ASP0014`)
- `Program.cs`: `app.UseEndpoints(endpoints => endpoints.MapControllerRoute(...))` replaced with
  the top-level `app.MapControllerRoute("default", "{controller=Home}/{action=HomePage}/{id?}")`.
  Routing is unchanged; `UseRouting()` / `UseAuthorization()` ordering is preserved.

### Container and docs (carried over from iteration 10)
- `Dockerfile`: SDK base image `sdk:6.0` → `sdk:10.0`, runtime base image `aspnet:6.0` →
  `aspnet:10.0`.
- `Dockerfile`: `EXPOSE 80` / `EXPOSE 433` → `EXPOSE 8080`. Since .NET 8 the `aspnet` images
  default to `ASPNETCORE_HTTP_PORTS=8080` and run as a non-root user, so port 80 is no longer
  listened on. `433` was a typo for `443` and nothing ever served it — the image configures no
  HTTPS endpoint, so the line was dropped rather than corrected.
- `Dockerfile`: `dotnet restore` / `dotnet publish` now name the project explicitly
  (`PetShopWeb/PetShopWeb.csproj`). After `COPY . .` the build context contains both
  `PetShopWeb.sln` and a stray copied `.csproj`, so the argument-less commands were ambiguous.
  The `.csproj` is also now copied into `PetShopWeb/` so the restore layer caches correctly.
- `docker-compose.yml`: host mapping `3000:80` → `3000:8080` to match the new container port, and
  the dead `3001:433` mapping removed. Also dropped the obsolete top-level `version: '3.3'` key,
  which Compose v2 warns about. `localhost:3000` still reaches the app, as the README says.
- `README.md`: "ASP.NET Core 6 MVC" → "ASP.NET Core 10 MVC", plus a Prerequisites line naming
  .NET SDK 10.0.

### Solution file
- `PetShopWeb.sln` carries iteration 10's change of the project type GUID from the legacy C#
  `{FAE04EC0-...}` to the SDK-style C# `{9A19103F-...}`. Verified: `dotnet build PetShopWeb.sln`
  succeeds.

## Dependency and breaking-change review (.NET 6 → .NET 10)

Package versions were already aligned on the `10.0.16` line by iteration 10 and were left
unchanged; `Microsoft.EntityFrameworkCore.InMemory` was added to the new test project on the same
`10.0.16` patch. Per the known-issue guidance, nothing was floated to `11.0.0` — that major
targets `net11.0` only and would break restore on a `net10.0` project.

Reviewed for behavioural breaks against what this application actually uses:

- **`Encrypt=true` is now the SqlClient default** (Microsoft.Data.SqlClient 4.0+, pulled in by
  EF Core 7+). This is the one change that could have broken the app at runtime without any
  compiler signal: a connection string without `Encrypt`/`TrustServerCertificate` now fails
  against a server with a self-signed certificate. **Already mitigated** — both connection
  strings in `appsettings.json` (the active LocalDB one and the commented-out
  `Server=tcp:db,1433` container one) already specify `TrustServerCertificate=True`. No change
  needed.
- **Lazy-loading proxies** (`UseLazyLoadingProxies`) still behave as before. This was the
  highest-risk item, because `CategoryRepository.GetAnimalsByCategory` and
  `CommentRepository.IsCommentExist` depend entirely on implicit lazy loads of
  `Category.Animals` / `Animal.Comments` — a silent regression there would return wrong data
  rather than fail. Covered by tests now, and confirmed working (EF materialises
  `CategoryProxy` / `AnimalProxy` as expected).
- **`HasData` seeding with `EnsureCreated()`** still applies. EF Core 9 introduced the newer
  `UseSeeding`/`UseAsyncSeeding` hooks, but `HasData` is not deprecated and the existing seed of
  5 categories, 10 animals and their comments still materialises. Covered by a test.
- **`IdentityDbContext` (non-generic) and `AddIdentity<IdentityUser, IdentityRole>`** are
  unchanged and not deprecated. The newer `AddIdentityApiEndpoints` is for token-based APIs and
  is not applicable to this cookie-authenticated MVC app.
- **A `DbContext` constructor taking non-generic `DbContextOptions`** still resolves correctly
  through `AddDbContext`. Exercised directly by the test project.
- **Middleware ordering** in `Program.cs` (`UseStaticFiles` → `UseAuthentication` →
  `UseRouting` → `UseAuthorization`) remains valid. `UseAuthentication` sitting before
  `UseRouting` is unusual but supported, since authentication does not need endpoint metadata
  while `UseAuthorization` does, and it is after `UseRouting`. Left as-is.
- **JSON comments in `appsettings.json`** are still accepted by the JSON configuration
  provider, so the commented-out container connection string does not break startup.

New features considered and deliberately **not** adopted:

- **`MapStaticAssets`** (ASP.NET Core 9+) would replace `UseStaticFiles` and add build-time
  compression and fingerprinting. Not adopted: it serves only assets discovered at build time,
  and the gain here is nil while the regression risk to `wwwroot/photos` image serving is real.
  `UseStaticFiles` is not deprecated.
- **EF Core migrations** instead of `EnsureDeleted`/`EnsureCreated` — see the data-loss item in
  Next steps. This is a correctness problem worth fixing, but it is a product decision about
  deployment, not a retarget concern.

## Tests

The repository previously contained **no test project** — `PetShopWeb` was the only project in
the solution, with no test-framework references anywhere, so the upgrade had no functional
verification beyond compilation. To close the customer's 🧪 instruction, this iteration added
**`PetShopWeb.Tests`** (xUnit 2.9.3, Microsoft.NET.Test.Sdk 18.13.0,
Microsoft.EntityFrameworkCore.InMemory 10.0.16, targeting `net10.0`) and registered it in
`PetShopWeb.sln`. `dotnet test PetShopWeb.sln` → **41 passed, 0 failed, 0 skipped**.

Coverage, chosen to exercise the code this upgrade actually touched plus the riskiest
framework-dependent behaviour:

- `ImageExtensionAttributeTests` (10 tests) — allowed and disallowed extensions, case
  insensitivity, paths with no extension, `IFormFile` input, and the `null` and
  wrong-type inputs that motivated the `string?` change in the attribute.
- `ViewModelValidationTests` (12 tests) — `Validator.TryValidateObject` over every view model.
  Includes a direct regression test for the `Microsoft.Build.Framework` bug described above:
  `CreateRole_EmptyRoleName_IsInvalid` fails if `[Required]` is ever again imported from a
  namespace where it is not a validation attribute.
- `RepositoryTests` (19 tests) — the full data-access layer on EF Core 10: animal create /
  read / update / delete including the `~/photos/` prefixing and the unknown-id no-op paths,
  `GetMostReviewedAnimals` ordering and limiting, `HasData` seeding, comment storage, and the
  two lazy-loading-dependent methods.

No test was deleted, skipped, disabled or weakened — there were none to begin with. One test
(`GetAnimalsByCategory_ReturnsOnlyThatCategorysAnimals`) failed on first run because the test
itself called `EnsureCreated()` and so inherited the 10 seeded animals; the *test setup* was
corrected to control its own data. The production assertion was not relaxed.

## Next steps

- **Staging deployment is still outstanding** (customer instruction 🚀). It could not be done
  here: there is no Docker daemon or staging target in this environment, and this process is
  prohibited from starting the application. Everything needed is in place and building — the
  handoff is to build the image and bring the stack up, per the container item below.
- **`AccountController` still has no test coverage.** The 41 new tests cover the validation
  attributes, view models and data access, but not the Identity flows (login, register, role
  create/edit, `EditUsersInRole`, `ManageUserRoles`) — which is the most intricate code in the
  project and where this iteration's null-handling changes landed. It was left out because
  testing it properly needs `UserManager`/`SignInManager`/`RoleManager` test doubles or an
  Identity store on the in-memory provider, which is a meaningful piece of work rather than a
  quick addition. Recommended as the next testing increment, ideally alongside
  `WebApplicationFactory`-based integration tests that would also cover routing and the Razor
  views.
- **Verify the three behavioural changes against the running app.** The first is now covered by
  a unit test, but none have been exercised end-to-end, since the application was not started:
  1. `CreateRole` now rejects an empty role name via `ModelState` (unit-tested) — confirm the
     `Views/Account/CreateRole.cshtml` validation summary renders the message as expected.
  2. `EditUsersInRole` (POST) now skips rather than throws on an unresolvable user id.
  3. Startup now throws if `ConnectionStrings:DefaultConnection` is missing — confirm every
     environment (dev/test/prod) supplies it. `appsettings.json` currently ships a
     `(localdb)\AspNetCoreCourse` connection string, with the containerised
     `Server=tcp:db,1433` one commented out; see the next item.
- **Connection string configuration is environment-hostile.** `appsettings.json` hard-codes a
  Windows LocalDB connection string and keeps the Docker/SQL Server one commented out, so running
  under `docker-compose` requires editing the committed file. It also contains the `sa` password
  `Qwe12345!` in a comment. Recommend moving the containerised value to an environment variable
  (`ConnectionStrings__DefaultConnection`) in `docker-compose.yml`, keeping LocalDB in
  `appsettings.Development.json`, and removing the credential from source. Not done here: it
  changes deployment configuration and needs a human decision about where secrets live.
- **`Program.cs` deletes and recreates the database on every startup.** `ctx.Database
  .EnsureDeleted(); ctx.Database.EnsureCreated();` runs unconditionally, outside any environment
  check, so **all data is destroyed each time the app starts** — including in production. This is
  pre-existing behaviour and out of scope for a framework retarget, so it was deliberately left
  alone, but it should be gated to Development and replaced with EF Core migrations
  (`ctx.Database.Migrate()`) before any real deployment. Flagging as the highest-risk item in the
  codebase.
- **Scaffolding package removed.** If the team uses `dotnet aspnet-codegenerator`, re-add
  `Microsoft.VisualStudio.Web.CodeGeneration.Design` locally when scaffolding and remove it
  again, or accept the two `NU1901` warnings. Revisit if a `10.0.4+` release updates its
  `NuGet.Packaging` / `NuGet.Protocol` dependency past `6.13.1`.
- **Front-end dependencies were not touched.** `package.json` still pins `bootstrap ^5.2.2` and
  `jquery-validation ^1.19.5`; `libman.json` and `wwwroot/lib` hold the vendored copies. These are
  unrelated to the framework retarget, but are three years stale and worth a separate refresh.
- **Container images were not built or run** in this environment (no Docker available, and the
  instructions prohibit starting the application). The `Dockerfile` and `docker-compose.yml`
  changes are reviewed but unverified — build the image and bring the stack up in staging to
  confirm the 8080 port change and the non-root runtime user work end to end. Note that the
  non-root default is *not* expected to cause a problem here: despite injecting
  `IWebHostEnvironment`, `AdministratorController` never writes to disk — "adding an animal"
  only stores the `~/photos/<name>` string the admin typed, and the images are pre-existing
  static files under `wwwroot/photos`. The injected `_webHostEnvironment` field is unused and
  could be dropped.
- **The updated `Dockerfile` will not reach `docker-compose` until the image is republished.**
  `docker-compose.yml` consumes the prebuilt tag `yarins2000/petshopapp:1.0` and has no `build:`
  section, so `docker-compose up` keeps running the old .NET 6 image regardless of the Dockerfile
  changes — and because the compose port mapping is now `3000:8080`, pointing it at the *old*
  image would break (that image listens on 80). These two must ship together: rebuild and push
  the app image from the new Dockerfile, or add a `build: .` section to the `app` service so the
  stack builds locally. Not changed here because it alters how the project is distributed, and
  the README tells users to `docker pull` the published tags — a human decision.
