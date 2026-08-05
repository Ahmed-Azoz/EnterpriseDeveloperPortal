---
name: Project environment refactoring
description: Replaced ProjectIntegration free-form blob with typed per-environment entities and the patterns used throughout.
---

## What changed
`ProjectIntegration` (single free-form ConfigurationJson blob) was removed and replaced with:
- `ProjectEnvironment` — one row per environment (Production=1, PreProduction=2) per project
- `ProjectDatabaseConnection` — typed DB settings, 1:1 with environment, EnvironmentId is PK+FK
- `ProjectApiConfiguration` — typed API/Swagger settings, same pattern
- `ProjectFeature` — 6 boolean feature flags, same pattern

## Shared-primary-key 1:1 pattern
`ProjectDatabaseConnection`, `ProjectApiConfiguration`, and `ProjectFeature` use `EnvironmentId` as **both PK and FK** to `ProjectEnvironment`. EF configuration:
```csharp
builder.HasKey(x => x.EnvironmentId);
builder.HasOne(x => x.Environment).WithOne(e => e.DatabaseConnection)
    .HasForeignKey<ProjectDatabaseConnection>(d => d.EnvironmentId)
    .OnDelete(DeleteBehavior.Cascade);
```
These three classes do NOT extend `AuditableEntity<Guid>` (no soft-delete filter needed — they cascade-delete from the parent environment).

**Why:** Avoids a surrogate PK on entities that are 1:1 with their parent; keeps the FK relationship explicit and prevents orphaned rows.

## Encrypted credentials
`IEncryptionService` (Application) / `EncryptionService` (Infrastructure) uses `IDataProtectionProvider.CreateProtector("EnterpriseDeveloperPortal.ProjectSecrets.v1")`. DTOs expose `HasPassword: bool` / `HasClientSecret: bool` — never the ciphertext.

**Why:** Secrets must not leave the server; the DTO boundary enforces this. Data Protection keys are already persisted to disk (`.dp-keys/`) and shared between app restarts via `PersistKeysToFileSystem`.

## Namespace alias pattern in Infrastructure
In repository files that reference both domain entities and infrastructure persistence entities with the same class name, use:
```csharp
using EnterpriseDeveloperPortal.Domain.Entities;   // domain types unqualified
using PE = EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;  // infra alias
```
**Do NOT** use `using Domain = EnterpriseDeveloperPortal.Domain.Entities` — the alias name `Domain` conflicts with the `EnterpriseDeveloperPortal.Domain` namespace segment and causes CS0234.

## Environment provisioning
`CreateProjectCommandHandler` creates both environments (with empty sub-entity rows) at project-creation time so the Details page always has something to render. The migration seeds environments for all previously existing projects using raw SQL.

## Migration
`RefactorProjectEnvironments` migration:
- Drops `prj.ProjectIntegrations`
- Creates `prj.ProjectEnvironments`, `prj.ProjectDatabaseConnections`, `prj.ProjectApiConfigurations`, `prj.ProjectFeatures`
- Inserts seeding SQL for pre-existing projects
- Adds unique index on `(ProjectId, EnvironmentType)` to prevent duplicate environment types per project

## Test file update
`tests/EnterpriseDeveloperPortal.Tests/EfCore/EfCoreOptimisationTests.cs` — old `ProjectIntegrationRepository` tests replaced with `ProjectEnvironmentRepository` tests. Uses `InfraEntities = ...Infrastructure.Persistence.Entities` alias to avoid ambiguity with `Domain.Entities.AuditRecord`.
