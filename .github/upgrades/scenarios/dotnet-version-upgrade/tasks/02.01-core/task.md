# 02.01-core: Retarget Uploads.Core to .NET 11

## Objective
Retarget `src/Uploads.Core/Uploads.Core.csproj` from `net10.0` to `net11.0` and resolve any Core compatibility errors.

## Research Findings
- `Uploads.Core.csproj` is SDK-style, has no project references, and has no package references or imported local targets.
- The assessment reports 13 Core issues: 1 mandatory target-framework issue and 12 behavioral `System.Uri` findings; no source/binary incompatibilities and no package actions.
- Core URI types are part of the public `IBlobStorage` contract (`UploadSas.Uri` and `DownloadSas.Uri`); there are no `new Uri(...)` calls or other actionable URI construction sites in Core.
- No `// STUB:` markers were found in `src/Uploads.Core/**/*.cs`.
- The target framework is defined directly in `Uploads.Core.csproj` and should be replaced in place, preserving the singular `TargetFramework` property.

## Scope
- Update the project target framework only; the project is already SDK-style and has no package references.
- Inspect and address the assessed `System.Uri` behavioral findings in the Core source if the .NET 11 build identifies actionable changes.
- Do not add stubs.

## Validation
- Restore and build `Uploads.Core` successfully with zero errors and zero warnings.
- Confirm the project target is `net11.0`.
