# 02.01-core Progress

## Changes
- Updated `src/Uploads.Core/Uploads.Core.csproj` from `net10.0` to `net11.0`.
- No package references or source changes were required.
- Reviewed the assessed URI findings; Core exposes URI values through its existing contract but contains no URI construction requiring migration.
- No stubs were present or added.

## Validation
- `Uploads.Core.csproj` builds successfully with the .NET 11 SDK.
- Build completed with zero errors and zero warnings.
- Target framework confirmed as `net11.0`.
