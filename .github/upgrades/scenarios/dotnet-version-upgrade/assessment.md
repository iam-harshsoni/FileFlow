# Projects and dependencies analysis

This document provides a comprehensive overview of the projects and their dependencies in the context of upgrading to .NETCoreApp,Version=v11.0.

## Table of Contents

- [Executive Summary](#executive-Summary)
  - [Highlevel Metrics](#highlevel-metrics)
  - [Projects Compatibility](#projects-compatibility)
  - [Package Compatibility](#package-compatibility)
  - [API Compatibility](#api-compatibility)
  - [Binding Redirect Configuration](#binding-redirect-configuration)
- [Aggregate NuGet packages details](#aggregate-nuget-packages-details)
- [Top API Migration Challenges](#top-api-migration-challenges)
  - [Technologies and Features](#technologies-and-features)
  - [Most Frequent API Issues](#most-frequent-api-issues)
- [Projects Relationship Graph](#projects-relationship-graph)
- [Project Details](#project-details)

  - [D:\Learnings\Dotnet\1.PracticeProjects\FileUploadSystem\src\Uploads.Core\Uploads.Core.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadscoreuploadscorecsproj)
  - [D:\Learnings\Dotnet\1.PracticeProjects\FileUploadSystem\src\Uploads.Infrastructure\Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj)
  - [Uploads.Api.csproj](#uploadsapicsproj)


## Executive Summary

### Highlevel Metrics

| Metric | Count | Status |
| :--- | :---: | :--- |
| Total Projects | 3 | All require upgrade |
| Total NuGet Packages | 39 | All compatible |
| Total Code Files | 68 |  |
| Total Code Files with Incidents | 11 |  |
| Total Lines of Code | 3475 |  |
| Total Number of Issues | 37 |  |
| Estimated LOC to modify | 33+ | at least 0.9% of codebase |

### Projects Compatibility

| Project | Target Framework | Difficulty | Package Issues | API Issues | Binding Issues | Est. LOC Impact | Description |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| [D:\Learnings\Dotnet\1.PracticeProjects\FileUploadSystem\src\Uploads.Core\Uploads.Core.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadscoreuploadscorecsproj) | net10.0 | 🟢 Low | 0 | 12 | 0 | 12+ | ClassLibrary, Sdk Style = True |
| [D:\Learnings\Dotnet\1.PracticeProjects\FileUploadSystem\src\Uploads.Infrastructure\Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | net10.0 | 🟢 Low | 0 | 17 | 0 | 17+ | ClassLibrary, Sdk Style = True |
| [Uploads.Api.csproj](#uploadsapicsproj) | net10.0 | 🟢 Low | 1 | 4 | 0 | 4+ | AspNetCore, Sdk Style = True |

### Package Compatibility

| Status | Count | Percentage |
| :--- | :---: | :---: |
| ✅ Compatible | 39 | 100.0% |
| ⚠️ Incompatible | 0 | 0.0% |
| 🔄 Upgrade Recommended | 0 | 0.0% |
| ***Total NuGet Packages*** | ***39*** | ***100%*** |

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 2 | High - Require code changes |
| 🟡 Source Incompatible | 3 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 28 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 5253 |  |
| ***Total APIs Analyzed*** | ***5286*** |  |

## Aggregate NuGet packages details

| Package | Current Version | Suggested Version | Projects | Description |
| :--- | :---: | :---: | :--- | :--- |
| Apache.Arrow | 22.1.0 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| AWSSDK.Core | 4.1.1.1 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| AWSSDK.Extensions.Numerics | 4.1.0 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| AWSSDK.S3 | 4.1.2 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Azure.Core | 1.60.0 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Azure.Identity | 1.21.0 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Azure.Storage.Blobs | 12.30.1 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Azure.Storage.Common | 12.29.0 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Dapper | 2.0.123 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Dapper.AOT | 1.0.48 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Hangfire.Core | 1.8.25 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Hangfire.PostgreSql | 1.21.1 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Bcl.AsyncInterfaces | 10.0.9 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.EntityFrameworkCore | 10.0.4 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.EntityFrameworkCore.Abstractions | 10.0.4 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.EntityFrameworkCore.Analyzers | 10.0.4 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.EntityFrameworkCore.Relational | 10.0.4 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Extensions.Caching.Abstractions | 10.0.4 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Extensions.Caching.Memory | 10.0.4 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Extensions.Configuration.Abstractions | 10.0.9 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Extensions.DependencyInjection | 10.0.4 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.9 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Extensions.Diagnostics.Abstractions | 10.0.9 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Extensions.FileProviders.Abstractions | 10.0.9 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Extensions.Hosting.Abstractions | 10.0.9 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Extensions.Logging | 10.0.4 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Extensions.Logging.Abstractions | 10.0.9 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Extensions.Options | 10.0.9 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Extensions.Primitives | 10.0.9 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Identity.Client | 4.84.2 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.Identity.Client.Extensions.Msal | 4.84.2 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Microsoft.IdentityModel.Abstractions | 8.14.0 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Newtonsoft.Json | 13.0.4 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Npgsql | 10.0.3 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.3 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| System.ClientModel | 1.14.0 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| System.IO.Hashing | 11.0.0 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| System.Memory.Data | 10.0.9 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |
| System.Security.Cryptography.ProtectedData | 4.5.0 |  | [Uploads.Infrastructure.csproj](#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj) | ✅Compatible |

## Top API Migration Challenges

### Technologies and Features

| Technology | Issues | Percentage | Migration Path |
| :--- | :---: | :---: | :--- |

### Most Frequent API Issues

| API | Count | Percentage | Category |
| :--- | :---: | :---: | :--- |
| T:System.Uri | 24 | 72.7% | Behavioral Change |
| M:Microsoft.Extensions.Configuration.ConfigurationBinder.Get''1(Microsoft.Extensions.Configuration.IConfiguration) | 2 | 6.1% | Binary Incompatible |
| M:System.Uri.#ctor(System.String) | 2 | 6.1% | Behavioral Change |
| M:System.TimeSpan.FromMinutes(System.Int64) | 2 | 6.1% | Source Incompatible |
| T:Microsoft.AspNetCore.Diagnostics.IExceptionHandler | 1 | 3.0% | Behavioral Change |
| M:Microsoft.AspNetCore.Builder.ExceptionHandlerExtensions.UseExceptionHandler(Microsoft.AspNetCore.Builder.IApplicationBuilder) | 1 | 3.0% | Behavioral Change |
| M:System.TimeSpan.FromHours(System.Int32) | 1 | 3.0% | Source Incompatible |

## Projects Relationship Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart LR
    P1["<b>📦&nbsp;Uploads.Api.csproj</b><br/><small>net10.0</small>"]
    P2["<b>📦&nbsp;Uploads.Core.csproj</b><br/><small>net10.0</small>"]
    P3["<b>📦&nbsp;Uploads.Infrastructure.csproj</b><br/><small>net10.0</small>"]
    P1 --> P2
    P1 --> P3
    P3 --> P2
    click P1 "#uploadsapicsproj"
    click P2 "#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadscoreuploadscorecsproj"
    click P3 "#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj"

```

## Project Details

<a id="d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadscoreuploadscorecsproj"></a>
### D:\Learnings\Dotnet\1.PracticeProjects\FileUploadSystem\src\Uploads.Core\Uploads.Core.csproj

#### Project Info

- **Current Target Framework:** net10.0
- **Proposed Target Framework:** net11.0
- **SDK-style**: True
- **Project Kind:** ClassLibrary
- **Dependencies**: 0
- **Dependants**: 2
- **Number of Files**: 30
- **Number of Files with Incidents**: 2
- **Lines of Code**: 479
- **Estimated LOC to modify**: 12+ (at least 2.5% of the project)

#### Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph upstream["Dependants (2)"]
        P1["<b>📦&nbsp;Uploads.Api.csproj</b><br/><small>net10.0</small>"]
        P3["<b>📦&nbsp;Uploads.Infrastructure.csproj</b><br/><small>net10.0</small>"]
        click P1 "#uploadsapicsproj"
        click P3 "#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj"
    end
    subgraph current["Uploads.Core.csproj"]
        MAIN["<b>📦&nbsp;Uploads.Core.csproj</b><br/><small>net10.0</small>"]
        click MAIN "#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadscoreuploadscorecsproj"
    end
    P1 --> MAIN
    P3 --> MAIN

```

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 12 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 997 |  |
| ***Total APIs Analyzed*** | ***1009*** |  |

#### Project Package References

| Package | Type | Current Version | Suggested Version | Description |
| :--- | :---: | :---: | :---: | :--- |

<a id="d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj"></a>
### D:\Learnings\Dotnet\1.PracticeProjects\FileUploadSystem\src\Uploads.Infrastructure\Uploads.Infrastructure.csproj

#### Project Info

- **Current Target Framework:** net10.0
- **Proposed Target Framework:** net11.0
- **SDK-style**: True
- **Project Kind:** ClassLibrary
- **Dependencies**: 1
- **Dependants**: 1
- **Number of Files**: 28
- **Number of Files with Incidents**: 5
- **Lines of Code**: 2587
- **Estimated LOC to modify**: 17+ (at least 0.7% of the project)

#### Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph upstream["Dependants (1)"]
        P1["<b>📦&nbsp;Uploads.Api.csproj</b><br/><small>net10.0</small>"]
        click P1 "#uploadsapicsproj"
    end
    subgraph current["Uploads.Infrastructure.csproj"]
        MAIN["<b>📦&nbsp;Uploads.Infrastructure.csproj</b><br/><small>net10.0</small>"]
        click MAIN "#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj"
    end
    subgraph downstream["Dependencies (1"]
        P2["<b>📦&nbsp;Uploads.Core.csproj</b><br/><small>net10.0</small>"]
        click P2 "#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadscoreuploadscorecsproj"
    end
    P1 --> MAIN
    MAIN --> P2

```

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 0 | High - Require code changes |
| 🟡 Source Incompatible | 3 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 14 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 2990 |  |
| ***Total APIs Analyzed*** | ***3007*** |  |

#### Project Package References

| Package | Type | Current Version | Suggested Version | Description |
| :--- | :---: | :---: | :---: | :--- |
| Apache.Arrow | 🔗*Transitive* | 22.1.0 |  | ✅Compatible |
| AWSSDK.Core | 🔗*Transitive* | 4.1.1.1 |  | ✅Compatible |
| AWSSDK.Extensions.Numerics | 🔗*Transitive* | 4.1.0 |  | ✅Compatible |
| AWSSDK.S3 | Explicit | 4.1.2 |  | ✅Compatible |
| Azure.Core | 🔗*Transitive* | 1.60.0 |  | ✅Compatible |
| Azure.Identity | Explicit | 1.21.0 |  | ✅Compatible |
| Azure.Storage.Blobs | Explicit | 12.30.1 |  | ✅Compatible |
| Azure.Storage.Common | 🔗*Transitive* | 12.29.0 |  | ✅Compatible |
| Dapper | 🔗*Transitive* | 2.0.123 |  | ✅Compatible |
| Dapper.AOT | 🔗*Transitive* | 1.0.48 |  | ✅Compatible |
| Hangfire.Core | Explicit | 1.8.25 |  | ✅Compatible |
| Hangfire.PostgreSql | Explicit | 1.21.1 |  | ✅Compatible |
| Microsoft.Bcl.AsyncInterfaces | 🔗*Transitive* | 10.0.9 |  | ✅Compatible |
| Microsoft.EntityFrameworkCore | 🔗*Transitive* | 10.0.4 |  | ✅Compatible |
| Microsoft.EntityFrameworkCore.Abstractions | 🔗*Transitive* | 10.0.4 |  | ✅Compatible |
| Microsoft.EntityFrameworkCore.Analyzers | 🔗*Transitive* | 10.0.4 |  | ✅Compatible |
| Microsoft.EntityFrameworkCore.Relational | 🔗*Transitive* | 10.0.4 |  | ✅Compatible |
| Microsoft.Extensions.Caching.Abstractions | 🔗*Transitive* | 10.0.4 |  | ✅Compatible |
| Microsoft.Extensions.Caching.Memory | 🔗*Transitive* | 10.0.4 |  | ✅Compatible |
| Microsoft.Extensions.Configuration.Abstractions | 🔗*Transitive* | 10.0.9 |  | ✅Compatible |
| Microsoft.Extensions.DependencyInjection | 🔗*Transitive* | 10.0.4 |  | ✅Compatible |
| Microsoft.Extensions.DependencyInjection.Abstractions | 🔗*Transitive* | 10.0.9 |  | ✅Compatible |
| Microsoft.Extensions.Diagnostics.Abstractions | 🔗*Transitive* | 10.0.9 |  | ✅Compatible |
| Microsoft.Extensions.FileProviders.Abstractions | 🔗*Transitive* | 10.0.9 |  | ✅Compatible |
| Microsoft.Extensions.Hosting.Abstractions | 🔗*Transitive* | 10.0.9 |  | ✅Compatible |
| Microsoft.Extensions.Logging | 🔗*Transitive* | 10.0.4 |  | ✅Compatible |
| Microsoft.Extensions.Logging.Abstractions | 🔗*Transitive* | 10.0.9 |  | ✅Compatible |
| Microsoft.Extensions.Options | 🔗*Transitive* | 10.0.9 |  | ✅Compatible |
| Microsoft.Extensions.Primitives | 🔗*Transitive* | 10.0.9 |  | ✅Compatible |
| Microsoft.Identity.Client | 🔗*Transitive* | 4.84.2 |  | ✅Compatible |
| Microsoft.Identity.Client.Extensions.Msal | 🔗*Transitive* | 4.84.2 |  | ✅Compatible |
| Microsoft.IdentityModel.Abstractions | 🔗*Transitive* | 8.14.0 |  | ✅Compatible |
| Newtonsoft.Json | Explicit | 13.0.4 |  | ✅Compatible |
| Npgsql | 🔗*Transitive* | 10.0.3 |  | ✅Compatible |
| Npgsql.EntityFrameworkCore.PostgreSQL | Explicit | 10.0.3 |  | ✅Compatible |
| System.ClientModel | 🔗*Transitive* | 1.14.0 |  | ✅Compatible |
| System.IO.Hashing | 🔗*Transitive* | 11.0.0 |  | ✅Compatible |
| System.Memory.Data | 🔗*Transitive* | 10.0.9 |  | ✅Compatible |
| System.Security.Cryptography.ProtectedData | 🔗*Transitive* | 4.5.0 |  | ✅Compatible |

<a id="uploadsapicsproj"></a>
### Uploads.Api.csproj

#### Project Info

- **Current Target Framework:** net10.0
- **Proposed Target Framework:** net11.0
- **SDK-style**: True
- **Project Kind:** AspNetCore
- **Dependencies**: 2
- **Dependants**: 0
- **Number of Files**: 12
- **Number of Files with Incidents**: 4
- **Lines of Code**: 409
- **Estimated LOC to modify**: 4+ (at least 1.0% of the project)

#### Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph current["Uploads.Api.csproj"]
        MAIN["<b>📦&nbsp;Uploads.Api.csproj</b><br/><small>net10.0</small>"]
        click MAIN "#uploadsapicsproj"
    end
    subgraph downstream["Dependencies (2"]
        P2["<b>📦&nbsp;Uploads.Core.csproj</b><br/><small>net10.0</small>"]
        P3["<b>📦&nbsp;Uploads.Infrastructure.csproj</b><br/><small>net10.0</small>"]
        click P2 "#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadscoreuploadscorecsproj"
        click P3 "#d:learningsdotnet1practiceprojectsfileuploadsystemsrcuploadsinfrastructureuploadsinfrastructurecsproj"
    end
    MAIN --> P2
    MAIN --> P3

```

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 2 | High - Require code changes |
| 🟡 Source Incompatible | 0 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 2 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 1266 |  |
| ***Total APIs Analyzed*** | ***1270*** |  |

