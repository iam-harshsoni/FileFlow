# .NET Version Upgrade Plan

## Overview

**Target**: Upgrade `Uploads.Api` and its dependent projects to .NET 11 (`net11.0`), including required framework API fixes.
**Scope**: 3 SDK-style projects and approximately 3,475 lines of code: `Uploads.Core`, `Uploads.Infrastructure`, and `Uploads.Api`.

### Selected Strategy
**All-at-Once** — All projects upgraded simultaneously in a single operation.
**Rationale**: Three projects are already on modern .NET 10, the dependency graph is three tiers deep, all 39 assessed packages are compatible, and the upgrade has a bounded API remediation scope.

### 01-prerequisites: Verify .NET 11 toolchain

Confirm the .NET 11 SDK is installed and that repository SDK configuration is compatible with the selected target. Establish the baseline build and test commands before modifying project files so failures can be distinguished from pre-existing issues.

**Done when**: The required SDK is available, SDK configuration is compatible with `net11.0`, and baseline validation results are recorded.

---

### 02-upgrade-projects: Upgrade all projects and resolve API changes

Update `Uploads.Core`, `Uploads.Infrastructure`, and `Uploads.Api` together from `net10.0` to `net11.0`. Restore the compatible dependency set and address the assessment's binary-, source-, and behavior-sensitive framework API findings inline, including the configuration binding, time-span conversion, URI, and exception-handler usage areas identified in the report.

The projects are already SDK-style and the assessment found no incompatible packages, so no project conversion or package replacement phase is required. Validate the complete solution after the atomic changes and treat compiler warnings as errors for this task.

**Done when**: All three projects target `net11.0`, dependencies restore successfully, all API compatibility issues are resolved without stubs, and the solution builds with zero errors and zero warnings.

---

### 03-final-validation: Run solution tests and final checks

Run the complete available test suite after the atomic upgrade succeeds, then perform a final solution build and review the changed project and source files. Confirm that no deferred API work, dependency conflicts, or security findings remain.

**Done when**: All available tests pass, the final solution build is warning-free, and the upgrade changes are documented in task progress details.
