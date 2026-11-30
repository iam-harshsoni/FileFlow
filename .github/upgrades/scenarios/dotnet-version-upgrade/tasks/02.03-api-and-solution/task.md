# 02.03-api-and-solution: Retarget Uploads.Api and complete the atomic solution upgrade

## Objective
Retarget `src/Uploads.Api/Uploads.Api.csproj` from `net10.0` to `net11.0`, resolve API compatibility findings, and complete solution-wide build validation.

## Scope
- Resolve configuration binder calls in `Extensions/ServiceCollectionExtensions.cs`.
- Review `Middleware/GlobalExceptionHandler.cs` and `Program.cs` exception-handler behavior.
- Apply the assessed `Microsoft.AspNetCore.OpenApi` package recommendation if needed for restore/build compatibility.
- Include `tests/Uploads.Tests` in final restore/build/test validation and update its TFM only if required for project-reference compatibility.
- Do not add stubs.

## Validation
- Build the complete solution with zero errors and zero warnings.
- Run all tests successfully.
- Confirm all affected projects use `net11.0`.
