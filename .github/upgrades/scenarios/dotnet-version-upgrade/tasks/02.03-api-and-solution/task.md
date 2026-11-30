# 02.03-api-and-solution: Retarget Uploads.Api and complete the atomic solution upgrade

## Research Findings
- `Uploads.Api.csproj` is SDK-style and references already-retargeted `Uploads.Core` and `Uploads.Infrastructure`.
- The assessment reports 6 API-project issues: 3 mandatory and 3 potential. Mandatory findings are the TFM change and two binary-incompatible `ConfigurationBinder.Get<T>` calls in `Extensions/ServiceCollectionExtensions.cs` (lines 14 and 61). Potential findings are `IExceptionHandler` and `UseExceptionHandler()` behavior changes in `Middleware/GlobalExceptionHandler.cs` and `Program.cs`.
- `Microsoft.AspNetCore.OpenApi` 10.0.13 is the only package with a recommendation; assessment recommends 10.0.15. Other explicit packages are Hangfire.AspNetCore 1.8.25, List 1.1.0, Microsoft.EntityFrameworkCore.Design 10.0.15, Newtonsoft.Json 13.0.4, Scalar.AspNetCore 3.1.0, and Serilog.AspNetCore 10.0.0.
- `tests/Uploads.Tests/Uploads.Tests.csproj` references all three production projects and remains at `net10.0`; it must be retargeted to `net11.0` to avoid an incompatible project-reference graph during final validation. Its package set includes EF Core Sqlite 10.0.15 and Microsoft.Data.Sqlite.Core 11.0.0 and should be preserved unless restore/build identifies a compatibility issue.
- No `// STUB:` markers were found in `src/Uploads.Api/**/*.cs`.

## Implementation Plan
1. Retarget `Uploads.Api` and `Uploads.Tests` to `net11.0`.
2. Restore/build the API and test graph to identify actual .NET 11 compiler or package errors.
3. Fix only confirmed configuration-binding, exception-handler, URI, or related compatibility issues; do not introduce stubs.
4. Build the complete solution with zero errors and zero warnings, then run all tests.

## Objective
Retarget `src/Uploads.Api/Uploads.Api.csproj` from `net10.0` to `net11.0`, resolve API compatibility findings, and complete solution-wide build validation.

## Scope
- Resolve configuration binder calls in `Extensions/ServiceCollectionExtensions.cs`.
- Review `Middleware/GlobalExceptionHandler.cs` and `Program.cs` exception-handler behavior.
- Apply the assessed `Microsoft.AspNetCore.OpenApi` package recommendation if needed for restore/build compatibility.
- Include `tests/Uploads.Tests` in final restore/build/test validation and update its TFM to `net11.0` for project-reference compatibility.
- Do not add stubs.

## Validation
- Build the complete solution with zero errors and zero warnings.
- Run all tests successfully.
- Confirm all affected projects use `net11.0`.
