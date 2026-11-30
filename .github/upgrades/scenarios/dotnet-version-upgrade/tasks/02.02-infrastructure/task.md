# 02.02-infrastructure: Retarget Uploads.Infrastructure to .NET 11

## Objective
Retarget `src/Uploads.Infrastructure/Uploads.Infrastructure.csproj` from `net10.0` to `net11.0` after Core is updated, and resolve infrastructure compatibility errors.

## Scope
- Preserve the existing compatible package set.
- Inspect URI and time-span compatibility areas in `Storage/AzureBlobStorage.cs`, `Services/JobService.cs`, and `Services/DocumentUploadService.cs`.
- Do not add stubs.

## Validation
- Restore and build `Uploads.Infrastructure` with its Core dependency successfully, with zero errors and zero warnings.
- Confirm the project target is `net11.0`.
