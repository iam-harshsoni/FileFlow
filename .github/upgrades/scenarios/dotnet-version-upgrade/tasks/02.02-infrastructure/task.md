# 02.02-infrastructure: Retarget Uploads.Infrastructure to .NET 11

## Research Findings
- `Uploads.Infrastructure.csproj` is SDK-style, imports no local targets, and references `Uploads.Core`, which has already been retargeted to `net11.0`.
- Explicit package references are AWSSDK.S3 4.1.2, Azure.Identity 1.21.0, Azure.Storage.Blobs 12.30.1, Hangfire.Core 1.8.25, Hangfire.PostgreSql 1.21.1, Newtonsoft.Json 13.0.4, and Npgsql.EntityFrameworkCore.PostgreSQL 10.0.3. The assessment found all packages compatible with the target; no package changes are planned.
- The assessment reports 18 Infrastructure issues: 1 mandatory TFM issue, 3 source-incompatible findings, and 14 behavioral findings. Relevant source sites are URI construction in `Storage/AzureBlobStorage.cs`, `TimeSpan.FromMinutes` in `Services/JobService.cs` and `Services/DocumentManagementService.cs`, and `TimeSpan.FromHours` in `Services/DocumentUploadService.cs`.
- No `// STUB:` markers were found in `src/Uploads.Infrastructure/**/*.cs`.
- The target framework is directly defined in this project file and will be replaced in place using the existing singular `TargetFramework` property.

## Objective
Retarget `src/Uploads.Infrastructure/Uploads.Infrastructure.csproj` from `net10.0` to `net11.0` after Core is updated, and resolve infrastructure compatibility errors.

## Scope
- Preserve the existing compatible package set.
- Inspect URI and time-span compatibility areas in `Storage/AzureBlobStorage.cs`, `Services/JobService.cs`, and `Services/DocumentUploadService.cs`.
- Do not add stubs.

## Validation
- Restore and build `Uploads.Infrastructure` with its Core dependency successfully, with zero errors and zero warnings.
- Confirm the project target is `net11.0`.
