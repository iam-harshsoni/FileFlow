# .NET Version Upgrade

## Preferences
- **Flow Mode**: Automatic
- **Target Framework**: net11.0 (latest available target for the selected project)

## Source Control
- **Source Branch**: develop
- **Working Branch**: upgrade
- **Pending Changes**: Clean at initialization; pre-existing work was preserved before branching
- **Commit Strategy**: After Each Task
- **Branch Sync**: Auto (Merge)

## User Preferences
### Technical Preferences
- Use the latest available .NET version for this upgrade.
- Use the working branch named `upgrade`.

## Upgrade Options
**Source**: .github/upgrades/scenarios/dotnet-version-upgrade/upgrade-options.md

### Strategy
- Upgrade Strategy: All-at-Once

### Compatibility
- Unsupported API Handling: Fix Inline

## Strategy
**Selected**: All-at-Once
**Rationale**: Three SDK-style projects already targeting modern .NET 10, with a three-level dependency graph, compatible packages, and a bounded set of API changes.

### Execution Constraints
- Upgrade all projects in one atomic operation.
- Update target frameworks and package references before restoring dependencies.
- Build the solution and fix all compilation errors in the bounded upgrade pass.
- Run tests only after the atomic upgrade builds successfully.
- Complete final solution build and test validation with zero errors and no warnings.
