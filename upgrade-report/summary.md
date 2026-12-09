# 🚀 .NET 6.0 → .NET 10.0 Upgrade — Executive Report  
  
**Project:** PetShopWeb (ASP.NET Core MVC)  •  **Iteration:** 11  •  **Date:** 9 December 2026  
**Outcome:** ✅ **Success — 0 errors, 0 warnings, 41/41 tests passing**  
  
---  
  
## 1. 📋 Executive Summary  
  
- 🎯 The **PetShopWeb** ASP.NET Core MVC application — a pet shop catalogue with SQL Server, EF Core, ASP.NET Identity, Bootstrap and Docker — was successfully retargeted from the **end-of-life .NET 6.0** runtime to **.NET 10.0**, in place, with no change to application architecture or behaviour.  
- 📦 Scope was a single web project (1 `.csproj`, 1 `.sln`, ~30 C# files, 16 Razor views) carrying **mixed package majors** — ASP.NET Identity and EF Core Tools on 6.0.x alongside EF Core SqlServer and Proxies on 7.0.x — all now aligned on a single **10.0.16** patch line.  
- ⚙️ Automation handled the mechanical retarget (target framework, package graph, solution metadata) and then an AI agent worked the result to a **completely clean build**, resolving all **23 residual warnings** including 2 security advisories.  
- 🔍 The pass also surfaced and fixed a **latent production bug unrelated to the framework version**: role-name validation had never actually run, because `[Required]` was being imported from `Microsoft.Build.Framework` (an MSBuild attribute) instead of `System.ComponentModel.DataAnnotations`.  
- 🧪 The repository had **no tests whatsoever**. A new **41-test xUnit suite** was added, covering the validation attributes, all seven view models and the entire data-access layer against EF Core 10 — converting "it compiles" into genuine functional evidence.  
- 🐳 Container and documentation drift was closed in the same pass: Dockerfile base images, the .NET 8+ port change (80 → 8080), Compose mappings and the README.  
- ⚠️ **Two items remain open and need a human:** staging deployment could not be performed in this environment, and a **pre-existing data-loss hazard** was found in startup code (see §6).  
  
---  
  
## 2. 🔧 Application Changes  
  
### Framework & project structure  
- 🎯 `TargetFramework`: `net6.0` → **`net10.0`** (in-place upgrade, no multi-targeting).  
- 🧩 Solution project type GUID modernised from legacy C# `{FAE04EC0-…}` to SDK-style `{9A19103F-…}`.  
- 🧹 Removed **44 dead `<Content Remove>` entries** pointing at one developer's Windows NuGet cache (`C:\Users\PC\.nuget\…`) — meaningless on any other machine or Linux container.  
- 🗑️ Removed a redundant `wwwroot\photos\` folder placeholder item.  
  
### Dependencies  
- 📦 **5 packages upgraded** to a single aligned patch line:  
  
| Package | Before | After |  
| --- | --- | --- |  
| Microsoft.AspNetCore.Identity.EntityFrameworkCore | 6.0.11 | **10.0.16** |  
| Microsoft.EntityFrameworkCore.SqlServer | 7.0.0 | **10.0.16** |  
| Microsoft.EntityFrameworkCore.Proxies | 7.0.0 | **10.0.16** |  
| Microsoft.EntityFrameworkCore.Tools | 6.0.11 | **10.0.16** |  
| Microsoft.VisualStudio.Web.CodeGeneration.Design | 6.0.10 | *removed* (see below) |  
  
- 🔒 **Security:** `Microsoft.VisualStudio.Web.CodeGeneration.Design` was removed entirely. It is a *design-time scaffolding* package with no effect on the shipped application, and was the sole source of **2 `NU1901` vulnerability warnings** via transitive `NuGet.Packaging` / `NuGet.Protocol` 6.12.1 (GHSA-g4vj-cjjj-v7hg). The advisory is fixed in 6.13.1+, but the latest available `10.0.x` still pins 6.12.1 — so removal was the only clean resolution.  
- 🚫 Deliberately **not** floated to `11.0.0`: that major targets `net11.0` only and would break restore on a `net10.0` project.  
  
### Containers & documentation  
- 🐳 Dockerfile SDK image `sdk:6.0` → **`sdk:10.0`**; runtime image `aspnet:6.0` → **`aspnet:10.0`**.  
- 🔌 `EXPOSE 80` / `EXPOSE 433` → **`EXPOSE 8080`** — since .NET 8 the ASP.NET images default to `ASPNETCORE_HTTP_PORTS=8080` and run as a non-root user, so port 80 is no longer listened on. (`433` was a typo for 443 that nothing ever served.)  
- 🛠️ Dockerfile `restore`/`publish` now name the project explicitly — after `COPY . .` the build context held both a `.sln` and a stray `.csproj`, making the argument-less commands ambiguous.  
- 🧾 `docker-compose.yml`: mapping `3000:80` → **`3000:8080`**; dead `3001:433` mapping and the obsolete `version: '3.3'` key removed.  
- 📖 `README.md`: "ASP.NET Core 6 MVC" → "ASP.NET Core 10 MVC", plus a new **Prerequisites** section naming .NET SDK 10.0.  
  
---  
  
## 3. 🛠️ Tools Used  
  
| Tool | Version | Role |  
| --- | --- | --- |  
| 🟣 **.NET SDK** | **10.0.404** | Build, restore, publish and test host |  
| 🔧 **Microsoft .NET Upgrade Assistant** | **1.0.518.26217** | Automated in-place retarget: `TargetFramework`, package graph, solution metadata |  
| 🤖 **Claude CLI (Claude Code)** | **2.1.335** | Autonomous build-fix, warning remediation, test authoring and reporting |  
| 🧠 **Model** | **Claude Opus 5** (`global.anthropic.claude-opus-5`, 1M context, via Bedrock) | Reasoning engine driving the agent |  
| 🗂️ **CodeKB MCP server** | 8 tools, connected | Semantic index of the **pre-upgrade** codebase for mapping components, call graphs and dependencies before editing |  
| 📚 **Migration knowledge base** | 35 domain guides | Reference patterns for project files, packages, EF Core, Identity, hosting and containerisation |  
| 🧪 **xUnit + EF Core InMemory** | 2.9.3 / 10.0.16 | New automated test suite |  
  
- ⚡ **Upgrade Assistant results:** 1 project, 1 run, **7 operations succeeded, 0 failed**, 349 skipped (static `.scss`/`.json` assets needing no change).  
- 🧵 **Agent effort:** 22 turns, ~13.5 minutes wall clock, ~$4.95 in model cost.  
- 💡 **8 prior-run learnings** were applied automatically — notably "align every EF Core / ASP.NET Core package to one patch of the target major" and "update Dockerfile base images together with the TargetFramework", both of which proved directly relevant.  
  
---  
  
## 4. 💻 Code Changes  
  
**15 files modified, 4 added** (1 test project + 3 test files), 0 files deleted.  
  
### Build-blocking fix  
- 🔨 Cleared a stale root-owned `bin`/`obj` tree that caused `MSB3374` ("last access/last write time cannot be set"), left behind by an earlier run under a different user.  
  
### Correctness fix (latent bug, pre-dating the upgrade)  
- 🐛 `ViewModels/CreateRoleViewModel.cs` — `[Required]` was imported from **`Microsoft.Build.Framework`**, which is *not* a validation attribute, so **empty role names silently passed validation**. Now uses `System.ComponentModel.DataAnnotations`. ⚠️ *Behaviour change:* `POST /Account/CreateRole` with an empty name now fails `ModelState.IsValid` and redisplays the form, instead of creating a nameless role.  
  
### Nullable-reference warnings — 21 resolved at source, none suppressed  
`<Nullable>enable</Nullable>` was already set but the code had never been adapted.  
- 📝 **7 view models** — `[Required]`/always-populated properties became non-nullable `string` with `string.Empty` defaults; collections became non-nullable `List<string> = new()`, letting redundant constructors and a `!` null-forgiving operator go.  
- 🔐 **`AccountController`** — Identity's nullable `Email` / `UserName` / `Role.Name` now mapped with `?? string.Empty`; role lookups tightened from `if (role is null)` to `if (role?.Name is null)`, which guards the subsequent `IsInRoleAsync` calls with the same outcome as before.  
- 🛡️ **`AccountController.EditUsersInRole`** (POST) now skips a model row whose user id no longer resolves, instead of throwing `ArgumentNullException` and abandoning the batch.  
- ⚙️ **`Program.cs`** — connection string read via `GetConnectionString(...)` and **fails fast** with a clear `InvalidOperationException` if absent, rather than passing `null` into `UseSqlServer`; seeded admin role name extracted to a `const`.  
- 🖼️ **`ImageExtensionAttribute`** — `string path` → `string? path`, matching what `value as string` actually produces.  
  
### Analyzer warning  
- 🧭 **`ASP0014`** — `app.UseEndpoints(...)` replaced with top-level `app.MapControllerRoute(...)`. Routing and middleware ordering unchanged.  
  
### New test project — `PetShopWeb.Tests` (41 tests)  
- 🎨 `ImageExtensionAttributeTests` (10) — allowed/disallowed extensions, case insensitivity, extension-less paths, `IFormFile` input, and the `null`/wrong-type inputs behind the `string?` change.  
- ✅ `ViewModelValidationTests` (12) — `Validator.TryValidateObject` across every view model, **including a regression test that fails if the `Microsoft.Build.Framework` bug ever returns**.  
- 🗄️ `RepositoryTests` (19) — full data-access layer on EF Core 10: CRUD with `~/photos/` prefixing, unknown-id no-op paths, `GetMostReviewedAnimals` ordering/limiting, `HasData` seeding, comment storage, and the two methods that depend entirely on **lazy-loading proxies**.  
  
### 📚 Dependency breaking-change review  
- ⚠️ **`Encrypt=true` is now the SqlClient default** (via EF Core 7+) — the one change that could have broken the app at runtime with **no compiler signal**. **Already mitigated:** both connection strings specify `TrustServerCertificate=True`. No change needed.  
- ✅ **Lazy-loading proxies**, **`HasData` + `EnsureCreated`**, **non-generic `IdentityDbContext`** and **`AddIdentity`** all verified unchanged — the first two now covered by tests.  
- 🙅 **`MapStaticAssets`** (ASP.NET Core 9+) considered and **deliberately rejected**: it serves only build-time-discovered assets, so it risks `wwwroot/photos` image serving for no functional gain. `UseStaticFiles` is not deprecated.  
  
### ✅ Verification  
| Check | Result |  
| --- | --- |  
| `dotnet build PetShopWeb/PetShopWeb.csproj` | ✅ 0 errors, 0 warnings |  
| `dotnet build PetShopWeb.sln` | ✅ 0 errors, 0 warnings |  
| `dotnet publish -c Release` | ✅ Clean |  
| `dotnet test PetShopWeb.sln` | ✅ **41 passed, 0 failed, 0 skipped** |  
  
- 📉 Warning count: **23 → 0**. Baseline also carried 3 × `NETSDK1138` end-of-life warnings, now gone with the retarget.  
- 🔒 **No test was deleted, skipped, disabled or weakened.** One new test failed on first run due to its own setup inheriting seed data; the *setup* was corrected, not the assertion.  
  
---  
  
## 5. ⏱️ Time Savings Estimate  
  
**Automated elapsed time: ~13.5 minutes** (Upgrade Assistant + AI agent, 22 turns, ~$4.95).  
  
Comparable manual effort for an engineer new to this codebase:  
  
| Task | Manual estimate |  
| --- | --- |  
| 🎯 Retarget + align 5 packages across 3 major versions, resolve restore conflicts | 2–4 h |  
| 🔨 Triage 23 warnings, incl. 21 nullable fixes across 9 files | 4–6 h |  
| 🐛 Diagnose the `Microsoft.Build.Framework` `[Required]` bug | 1–2 h *(easily never found)* |  
| 🔒 Analyse the `NU1901` transitive advisory, check nuspecs, decide remediation | 1–2 h |  
| 📚 Research .NET 6→10 / EF Core breaking changes (incl. the `Encrypt` default) | 3–4 h |  
| 🐳 Container, Compose and documentation updates | 1–2 h |  
| 🧪 Author 41 tests from zero, incl. the InMemory + lazy-loading harness | 6–10 h |  
| **Total** | **≈ 18–30 hours (2.5–4 engineer-days)** |  
  
- 📊 **Estimated saving: ~2.5–4 engineer-days reduced to ~15 minutes — roughly a 95%+ reduction in hands-on effort.**  
- 💎 **Beyond raw hours**, two outcomes are hard to price: a **silent validation bug** that had shipped to production, and a codebase that went from **zero to 41 automated tests** — the latter now de-risking every future upgrade, not just this one.  
- 🧮 *Caveat:* these are estimates based on scope and complexity, not measured against a parallel manual run. They exclude the human review, staging validation and sign-off still required (§6). Figures cover this iteration only.  
  
---  
  
## 6. 🎯 Next Steps  
  
### 🚦 Validation required before release  
- 🧪 **Run the new suite in CI** — `dotnet test PetShopWeb.sln` should be wired into the pipeline so the 41 tests act as a regression gate.  
- 🚀 **Deploy to staging** *(carried over — not possible in this environment: no Docker daemon, and the process is prohibited from starting the application)*.  
- ⚠️ **Rebuild and republish the container image before using Compose.** `docker-compose.yml` consumes the prebuilt tag `yarins2000/petshopapp:1.0` and has **no `build:` section**, so it will keep running the old .NET 6 image. Because the Compose mapping is now `3000:8080`, pointing it at the **old** image (which listens on 80) **will fail**. These two changes must ship together — or add `build: .` to the `app` service.  
- 🔍 **Exercise the 3 behavioural changes end-to-end** (the app was never started): the `CreateRole` validation message renders; `EditUsersInRole` skips rather than throws on a stale user id; startup fails clearly when the connection string is missing.  
- 🗄️ **Verify against a real SQL Server instance** — tests used the in-memory provider, which does not validate SQL translation, migrations or the `Encrypt`/TLS handshake.  
  
### 🔴 High priority — pre-existing risks found during the upgrade  
- 💥 **Data loss on every startup.** `Program.cs` calls `ctx.Database.EnsureDeleted(); ctx.Database.EnsureCreated();` **unconditionally, outside any environment check** — so **all data is destroyed each time the app starts, including in production**. Pre-existing and deliberately left untouched as out of scope for a retarget. **Gate this to Development and move to EF Core migrations (`Database.Migrate()`) before any real deployment.** This is the single highest-risk item in the codebase.  
- 🔑 **Credential in source control.** `appsettings.json` contains the `sa` password `Qwe12345!` in a comment, hard-codes a Windows LocalDB connection string, and keeps the container one commented out — so running under Compose requires editing a committed file. Move to `ConnectionStrings__DefaultConnection` as an environment variable, keep LocalDB in `appsettings.Development.json`, and purge the credential.  
  
### 🟡 Recommended improvements  
- 🧪 **Extend tests to `AccountController`** — the Identity flows (login, register, role create/edit, `EditUsersInRole`, `ManageUserRoles`) are the most intricate code in the project and where this iteration's null-handling changes landed. They need `UserManager`/`SignInManager`/`RoleManager` test doubles or an Identity store on the in-memory provider. Ideally pair with `WebApplicationFactory` integration tests to cover routing and Razor views.  
- 🧹 **Drop the unused `_webHostEnvironment` field** in `AdministratorController` — injected but never used (the controller never writes to disk; "adding an animal" only stores the path string the admin typed).  
- 📦 **Refresh front-end dependencies** — `bootstrap ^5.2.2` and `jquery-validation ^1.19.5` are roughly three years stale. Unrelated to the retarget; worth a separate pass.  
- 🏗️ **Re-add scaffolding on demand** — if the team uses `dotnet aspnet-codegenerator`, re-add `Microsoft.VisualStudio.Web.CodeGeneration.Design` temporarily rather than permanently. Revisit if a `10.0.4+` release updates its `NuGet.*` dependency past 6.13.1.  
- 🔭 **Reconsider `MapStaticAssets`** once image serving is covered by integration tests, to pick up build-time compression and fingerprinting.  
  
---  
  
*📄 Full technical detail — including per-file rationale and the complete breaking-change review — is in `/data/code/summary.md`.*  

## Claude CLI usage

💳 Estimated Claude CLI usage (USD): 7.301631  

## Codebase index refresh

- Outcome: Index current
- Reason: Index current at ec964657e68e48b475e530e91f5e5d5c8addb61e.
- Previously indexed commit: ec964657e68e48b475e530e91f5e5d5c8addb61e
- Source commit at transformation start: ec964657e68e48b475e530e91f5e5d5c8addb61e
- Duration: 0.0s
