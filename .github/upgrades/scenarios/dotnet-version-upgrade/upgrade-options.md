# Upgrade Options — FileUploadSystem

Assessment: 3 SDK-style projects on net10.0, upgrading to net11.0; 37 issues including 2 binary-incompatible, 3 source-incompatible, and 28 behavioral API changes.

## Strategy

### Upgrade Strategy
A small modern-to-modern upgrade with three projects, a three-level dependency graph, compatible packages, and limited API remediation is best handled atomically.

| Value | Description |
|-------|-------------|
| **All-at-Once** (selected) | Upgrade all projects simultaneously in a single atomic pass; fastest for a small modern solution. |
| Top-Down | Upgrade entry-point applications first and temporarily multi-target shared libraries to preserve buildability. |

## Compatibility

### Unsupported API Handling
The assessment identified binary and source-incompatible framework API changes, so API fixes must be addressed during the upgrade.

| Value | Description |
|-------|-------------|
| **Fix Inline** (selected) | Resolve every API change in the upgrade tasks, including complex changes, leaving no deferred stubs. |
| Defer Complex Changes | Apply simple replacements inline, create compilable stubs for complex changes, and resolve them in follow-up subtasks. |
