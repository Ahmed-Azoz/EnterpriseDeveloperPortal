---
name: Enterprise Authorization Engine
description: Sprint 1 (implemented after Sprint 2) — Resource entity, RolePermission, PermissionAssignment, AuthorizationEngine evaluation, DatabaseConnectionFactory, Audit extensions.
---

## Resource entity
- `cfg.Resources` table; fields: Id, ProjectId?, EnvironmentId?, ResourceType (int, enum: Table=1/API=2/View=3), ResourceName, Description.
- Unique index on (ProjectId, EnvironmentId, ResourceType, ResourceName).

## Permission changes
- Added to `cfg.Permissions`: ResourceId? (FK to Resources, SetNull on delete), Effect (int: Allow=1/Deny=2, default Allow), Priority (int, default 0).
- Legacy ResourceType + ResourceIdentifier fields kept required for backward compat.
- New permissions that reference a Resource entity still populate all three (ResourceId + the two legacy text fields).

## RolePermission join table
- `cfg.RolePermissions` — composite PK (RoleId, PermissionId). NOT a BaseEntity. Cascade-delete from both sides.

## PermissionAssignment
- `cfg.PermissionAssignments` — direct user → permission grant. Extends BaseEntity<Guid> (soft-delete supported).
- SubjectUserId is Guid (matches ICurrentUserService.UserId); references Identity user ID.

## AuthorizationEngine evaluation order
1. User's Identity role names → cfg.Roles (by Name) → cfg.RolePermissions → cfg.Permissions
2. UserId → cfg.PermissionAssignments → cfg.Permissions
3. Deduplicate by PermissionId; filter matching (action + resource + project + environment scope).
4. Deny wins over Allow at equal priority; higher Priority int overrides lower.
5. Fail-closed: any exception returns Deny, never throws.

## DatabaseConnectionFactory
- Only authorized place to create SqlConnection in the solution.
- Returns `Application.Common.Models.DatabaseConnection` (wraps DbConnection, not SqlConnection, so Application layer stays free of infra package refs).
- Constructor is `public` (not internal) — required because Infrastructure creates the instance.
- ConnectionName format: `{first-8-chars-of-projectId}.{environmentName}` for audit entries.
- The Infrastructure namespace `DatabaseConnection` conflicts with the type name — use `using AppModels = EnterpriseDeveloperPortal.Application.Common.Models;` alias in the factory.

## Audit extensions (AuditRecord)
- Added: ProjectId?, EnvironmentId?, ExecutionDurationTicks? (bigint — TimeSpan stored as ticks), ConnectionName?.
- ExecutionTimeMs kept for backward compat; AuditService now derives it from ExecutionDuration when provided.
- AuditRepository maps ExecutionDurationTicks ↔ TimeSpan.FromTicks().

## Migration
- Migration name: `EnterpriseAuthorizationEngine`. Must specify `--context ApplicationDbContext` (multiple DbContexts in solution).

## What Sprint 2 (SQL Explorer) still uses
- ISqlAuthorizationService (feature-flag only) — NOT replaced yet; spec says "do not modify SQL Explorer."
- IDatabaseConnectionFactory and IAuthorizationEngine are registered in DI and ready for Sprint 2 integration.
