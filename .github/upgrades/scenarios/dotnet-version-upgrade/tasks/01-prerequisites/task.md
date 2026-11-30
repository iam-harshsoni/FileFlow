# 01-prerequisites: Verify .NET 11 toolchain

Confirm the .NET 11 SDK is installed and that repository SDK configuration is compatible with the selected target. Establish the baseline build and test commands before modifying project files so failures can be distinguished from pre-existing issues.

## Research Findings

- The selected target is `net11.0`, based on the latest target returned for `Uploads.Api`.
- The solution contains SDK-style projects targeting `net10.0`; no project files were modified during this task.
- Baseline command: `dotnet build .\\FileUploadSystem.slnx --no-restore`.
- Baseline result: build succeeded for `Uploads.Api` and `Uploads.Tests` on `net10.0` with no reported errors or warnings.
- The .NET SDK validation tool reported: `No compatible SDK found, install .NET SDK compatible with 'net11.0'`.
- This is a prerequisite blocker: the upgrade cannot proceed until a compatible .NET 11 SDK is installed and available to the active Visual Studio/toolchain.

**Done when**: The required SDK is available, SDK configuration is compatible with `net11.0`, and baseline validation results are recorded.
