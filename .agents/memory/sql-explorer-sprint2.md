---
name: SQL Explorer Sprint 2
description: Design decisions for the external-database SQL Explorer built in Sprint 2.
---

## What was built
A SQL Explorer that connects to external project databases (not the portal DB). Completely separate from the old `DynamicQueryService` (which queries portal-internal entities).

## Flow
Project → GetSqlEnvironments (only SqlExplorerEnabled=true) → GetSqlTables (SchemaReader) → GetTableSchema → SqlSelect/SqlUpdate/SqlDelete

## Security model
- Column/table names validated against live schema before any SQL is built — never trusted from client
- All values bound as `SqlParameter` — never interpolated
- UPDATE/DELETE blocked if no WHERE conditions provided
- Page size hard-capped at 500 rows
- Authorization via `ISqlAuthorizationService` checks feature flags: `SqlExplorerEnabled`, `UpdateEnabled`, `DeleteEnabled`
- Audit written via `AuditService.RecordAsync` after every mutation

**Why this auth design:** The full permission matrix (per user, per table) was out of scope. Feature flags provide environment-level on/off control. The authorization interface is designed to be replaced with the full model without changing the controller.

## Connection string building
`ExplorerController.ResolveConnectionStringAsync` decrypts the password via `IEncryptionService.TryDecrypt`, then builds `SqlConnectionStringBuilder`. Windows auth uses `IntegratedSecurity = true`. `Encrypt = Mandatory` is only set if `db.EncryptConnection = true` (avoids breaking older SQL Server instances).

## SchemaReader SQL
Uses `INFORMATION_SCHEMA` views — portable and read-only. FK query joins `REFERENTIAL_CONSTRAINTS → KEY_COLUMN_USAGE` twice with `ORDINAL_POSITION` join to match FK columns to their referenced columns correctly.

## ParseValue type coercion
`SqlExecutionService.ParseValue` tries int, long, decimal, bool, Guid, DateTime in order before falling back to string. This ensures numeric comparisons work correctly on the DB side without requiring the user to know the column type.

## Namespace
All new code is under `Application.SqlExplorer.*` and `Infrastructure.SqlExplorer.*` — distinct from the old `Application.Explorer.*` (portal entity browser).
