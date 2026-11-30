# 02-upgrade-projects: Upgrade all projects and resolve API changes

## Objective
Update `Uploads.Core`, `Uploads.Infrastructure`, and `Uploads.Api` together from `net10.0` to `net11.0`, restore dependencies, and resolve the assessed framework compatibility issues inline without stubs.

## Research Findings

### Scope inventory
- **Projects affected**: `src/Uploads.Core/Uploads.Core.csproj`, `src/Uploads.Infrastructure/Uploads.Infrastructure.csproj`, and `src/Uploads.Api/Uploads.Api.csproj`; the test project depends on all three and must be included in final solution validation.
- **Dependency order**: `Uploads.Core` (leaf) -> `Uploads.Infrastructure` -> `Uploads.Api` -> `tests/Uploads.Tests`.
- **Project format**: all projects are already SDK-style; no conversion is required.
- **Assessment totals**: 37 issues across 3 production projects; 5 mandatory, 3 source-incompatible, 2 binary-incompatible, and 28 behavioral findings. All 39 assessed packages are compatible; no package replacement or stubs are required.

### Project findings
- `Uploads.Core`: net10.0 -> net11.0; 13 assessment issues, including 12 behavioral `System.Uri` findings; no package changes.
- `Uploads.Infrastructure`: net10.0 -> net11.0; 18 assessment issues, including 3 source-incompatible and 14 behavioral findings. Explicit packages are AWSSDK.S3 4.1.2, Azure.Identity 1.21.0, Azure.Storage.Blobs 12.30.1, Hangfire.Core 1.8.25, Hangfire.PostgreSql 1.21.1, Newtonsoft.Json 13.0.4, and Npgsql.EntityFrameworkCore.PostgreSQL 10.0.3. No incompatible packages.
- `Uploads.Api`: net10.0 -> net11.0; 6 issues including the mandatory framework change, two binary-incompatible configuration binder calls, and exception-handler behavior findings. `Microsoft.AspNetCore.OpenApi` 10.0.13 is the only package with an assessment upgrade recommendation (10.0.15); preserve the assessed recommendation unless restore/build requires a net11-compatible version.

### Known source locations
- `src/Uploads.Api/Extensions/ServiceCollectionExtensions.cs`: `ConfigurationBinder.Get<T>` at lines 14 and 61.
- `src/Uploads.Api/Middleware/GlobalExceptionHandler.cs`: `IExceptionHandler` implementation.
- `src/Uploads.Api/Program.cs`: `app.UseExceptionHandler()` at line 63.
- URI and time-span compatibility areas: `src/Uploads.Infrastructure/Storage/AzureBlobStorage.cs`, `src/Uploads.Infrastructure/Services/JobService.cs`, and `src/Uploads.Infrastructure/Services/DocumentUploadService.cs`; also inspect all `System.Uri`, `TimeSpan.FromMinutes`, and `TimeSpan.FromHours` usages after the first build.
- No `// STUB:` markers were found under `src/**/*.cs`.

## Execution Steps
1. Replace `TargetFramework` with `net11.0` in the three production project files.
2. Apply the assessed package adjustment if required by restore/build.
3. Restore and build in dependency order, then resolve all compiler errors and warnings.
4. Build the complete solution and run tests only after the atomic upgrade builds successfully.

## Done when
- All three production projects target `net11.0`.
- Dependencies restore successfully.
- All API compatibility issues are resolved without stubs.
- The complete solution builds with zero errors and zero warnings.
