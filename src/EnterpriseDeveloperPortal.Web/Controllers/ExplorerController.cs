using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Explorer;
using EnterpriseDeveloperPortal.Application.Projects.Queries.GetAllProjects;
using EnterpriseDeveloperPortal.Application.Projects.Interfaces;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Interfaces;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Models;
using EnterpriseDeveloperPortal.Application.Auditing.Services;
using EnterpriseDeveloperPortal.Domain.Entities;
using EnterpriseDeveloperPortal.Web.ViewModels;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// SQL Explorer — connects to external project databases.
/// Project → Environment → Table → Columns → Conditions → Execute → Grid.
/// </summary>
[Authorize]
public class ExplorerController : Controller
{
    private readonly IMediator                    _mediator;
    private readonly IProjectEnvironmentRepository _environments;
    private readonly ISchemaReader                _schemaReader;
    private readonly ISqlExecutionService         _sqlExecution;
    private readonly ISqlAuthorizationService     _sqlAuthorization;
    private readonly IEncryptionService           _encryption;
    private readonly ICurrentUserService          _currentUser;
    private readonly AuditService                 _audit;
    private readonly ILogger<ExplorerController>  _logger;

    public ExplorerController(
        IMediator                    mediator,
        IProjectEnvironmentRepository environments,
        ISchemaReader                schemaReader,
        ISqlExecutionService         sqlExecution,
        ISqlAuthorizationService     sqlAuthorization,
        IEncryptionService           encryption,
        ICurrentUserService          currentUser,
        AuditService                 audit,
        ILogger<ExplorerController>  logger)
    {
        _mediator         = mediator;
        _environments     = environments;
        _schemaReader     = schemaReader;
        _sqlExecution     = sqlExecution;
        _sqlAuthorization = sqlAuthorization;
        _encryption       = encryption;
        _currentUser      = currentUser;
        _audit            = audit;
        _logger           = logger;
    }

    // ── Page ──────────────────────────────────────────────────────────────────

    public async Task<IActionResult> Index()
    {
        var projects = await _mediator.Send(new GetAllProjectsQuery());
        var domainProjects = projects
            .Select(p => new Domain.Entities.Project
            {
                Id          = p.Id,
                Name        = p.Name,
                Description = p.Description,
                CategoryId  = p.CategoryId,
            })
            .ToList();

        return View(new ExplorerIndexViewModel { Projects = domainProjects });
    }

    // ── Step 1: Environments for a project ────────────────────────────────────

    /// <summary>Returns environments where SqlExplorerEnabled = true.</summary>
    [HttpGet]
    public async Task<IActionResult> GetSqlEnvironments(Guid projectId, CancellationToken ct)
    {
        var envs = await _environments.GetByProjectIdAsync(projectId, ct);

        var dto = envs
            .Where(e => e.Features?.SqlExplorerEnabled == true
                     && e.DatabaseConnection?.Server != null)
            .Select(e => new SqlEnvironmentDto
            {
                Id            = e.Id,
                Name          = e.Name,
                Type          = e.EnvironmentType.ToString(),
                UpdateEnabled = e.Features?.UpdateEnabled ?? false,
                DeleteEnabled = e.Features?.DeleteEnabled ?? false,
            })
            .ToList();

        return Json(dto);
    }

    // ── Step 2: Tables from the external database ─────────────────────────────

    [HttpGet]
    public async Task<IActionResult> GetSqlTables(Guid environmentId, CancellationToken ct)
    {
        var connStr = await ResolveConnectionStringAsync(environmentId, ct);
        if (connStr is null)
            return BadRequest(new { error = "Database connection is not configured for this environment." });

        try
        {
            var tables = await _schemaReader.GetTablesAsync(connStr, ct);
            return Json(tables.Select(t => new { t.Schema, t.Name, t.FullName }));
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "GetSqlTables: cannot connect to environment {Id}.", environmentId);
            return BadRequest(new { error = $"Cannot connect to database: {ex.Message}" });
        }
    }

    // ── Step 3: Schema for a single table ────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> GetTableSchema(
        Guid   environmentId,
        string tableSchema,
        string tableName,
        CancellationToken ct)
    {
        var connStr = await ResolveConnectionStringAsync(environmentId, ct);
        if (connStr is null)
            return BadRequest(new { error = "Database connection not configured." });

        try
        {
            var schema = await _schemaReader.GetTableSchemaAsync(connStr, tableSchema, tableName, ct);
            if (schema is null) return NotFound(new { error = "Table not found." });

            return Json(new
            {
                table = new { schema.Table.Schema, schema.Table.Name },
                columns = schema.Columns.Select(c => new
                {
                    c.Name, c.DataType, c.IsNullable, c.MaxLength,
                    c.IsPrimaryKey, c.IsForeignKey, c.IsTextual, c.IsNumeric,
                    c.OrdinalPosition,
                }),
                primaryKeys = schema.PrimaryKeys,
                foreignKeys = schema.ForeignKeys.Select(fk => new
                {
                    fk.ColumnName, fk.ReferencedSchema, fk.ReferencedTable, fk.ReferencedColumn,
                }),
            });
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "GetTableSchema: error reading schema for [{Schema}].[{Table}].",
                             tableSchema, tableName);
            return BadRequest(new { error = ex.Message });
        }
    }

    // ── Execute: SELECT ───────────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> SqlSelect([FromBody] SqlExplorerRequest request, CancellationToken ct)
    {
        var auth = await _sqlAuthorization.AuthorizeAsync(request.EnvironmentId, SqlOperation.Select, ct);
        if (!auth.Succeeded)
            return StatusCode(403, new { error = auth.Errors.FirstOrDefault() });

        var (connStr, schema) = await ResolveConnAndSchemaAsync(request, ct);
        if (connStr is null || schema is null)
            return BadRequest(new { error = "Database or table schema could not be loaded." });

        var query  = MapToQuery(request);
        var result = await _sqlExecution.ExecuteSelectAsync(connStr, query, schema, ct);

        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        await RecordAuditAsync(AuditEventType.Select, request, result.Value!.AffectedRowCount(), ct);

        return Json(new
        {
            columns    = result.Value!.Columns,
            rows       = result.Value.Rows,
            totalCount = result.Value.TotalCount,
            page       = result.Value.Page,
            pageSize   = result.Value.PageSize,
            sql        = result.Value.ExecutedSql,
        });
    }

    // ── Execute: UPDATE ───────────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> SqlUpdate([FromBody] SqlExplorerRequest request, CancellationToken ct)
    {
        var auth = await _sqlAuthorization.AuthorizeAsync(request.EnvironmentId, SqlOperation.Update, ct);
        if (!auth.Succeeded)
            return StatusCode(403, new { error = auth.Errors.FirstOrDefault() });

        var (connStr, schema) = await ResolveConnAndSchemaAsync(request, ct);
        if (connStr is null || schema is null)
            return BadRequest(new { error = "Database or table schema could not be loaded." });

        var query  = MapToQuery(request);
        var result = await _sqlExecution.ExecuteUpdateAsync(connStr, query, schema, ct);

        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        await RecordAuditAsync(AuditEventType.Update, request, result.Value!.AffectedRows, ct);

        return Json(new
        {
            affectedRows = result.Value!.AffectedRows,
            sql          = result.Value.ExecutedSql,
        });
    }

    // ── Execute: DELETE ───────────────────────────────────────────────────────

    [HttpPost]
    public async Task<IActionResult> SqlDelete([FromBody] SqlExplorerRequest request, CancellationToken ct)
    {
        var auth = await _sqlAuthorization.AuthorizeAsync(request.EnvironmentId, SqlOperation.Delete, ct);
        if (!auth.Succeeded)
            return StatusCode(403, new { error = auth.Errors.FirstOrDefault() });

        var (connStr, schema) = await ResolveConnAndSchemaAsync(request, ct);
        if (connStr is null || schema is null)
            return BadRequest(new { error = "Database or table schema could not be loaded." });

        var query  = MapToQuery(request);
        var result = await _sqlExecution.ExecuteDeleteAsync(connStr, query, schema, ct);

        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        await RecordAuditAsync(AuditEventType.Delete, request, result.Value!.AffectedRows, ct);

        return Json(new
        {
            affectedRows = result.Value!.AffectedRows,
            sql          = result.Value.ExecutedSql,
        });
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Loads the environment, decrypts the password, and builds a SQL Server connection string.
    /// Returns null if the environment or its DB connection is not configured.
    /// </summary>
    private async Task<string?> ResolveConnectionStringAsync(Guid environmentId, CancellationToken ct)
    {
        var env = await _environments.GetByIdAsync(environmentId, ct);
        var db  = env?.DatabaseConnection;

        if (db?.Server is null || db.DatabaseName is null)
            return null;

        var password = _encryption.TryDecrypt(db.EncryptedPassword);

        var csb = new SqlConnectionStringBuilder
        {
            DataSource              = db.Server,
            InitialCatalog          = db.DatabaseName,
            ConnectTimeout          = db.ConnectionTimeout > 0 ? db.ConnectionTimeout : 30,
            TrustServerCertificate  = db.TrustServerCertificate,
        };

        if (db.AuthenticationType == "Windows")
        {
            csb.IntegratedSecurity = true;
        }
        else
        {
            csb.UserID   = db.Username ?? string.Empty;
            csb.Password = password ?? string.Empty;
        }

        // Only set Encrypt when the caller explicitly requested it to avoid
        // breaking older SQL Server instances that don't support forced encryption.
        if (db.EncryptConnection)
            csb.Encrypt = SqlConnectionEncryptOption.Mandatory;

        return csb.ConnectionString;
    }

    private async Task<(string? connStr, TableSchema? schema)> ResolveConnAndSchemaAsync(
        SqlExplorerRequest request, CancellationToken ct)
    {
        var connStr = await ResolveConnectionStringAsync(request.EnvironmentId, ct);
        if (connStr is null) return (null, null);

        try
        {
            var schema = await _schemaReader.GetTableSchemaAsync(
                connStr, request.TableSchema, request.TableName, ct);
            return (connStr, schema);
        }
        catch (SqlException ex)
        {
            _logger.LogError(ex, "Cannot read schema for [{S}].[{T}].",
                             request.TableSchema, request.TableName);
            return (null, null);
        }
    }

    private static SqlExplorerQuery MapToQuery(SqlExplorerRequest r) => new()
    {
        EnvironmentId   = r.EnvironmentId,
        TableSchema     = r.TableSchema,
        TableName       = r.TableName,
        SelectedColumns = r.SelectedColumns.AsReadOnly(),
        Conditions      = r.Conditions
            .Select(c => new SqlCondition { Column = c.Column, Operator = c.Operator, Value = c.Value })
            .ToList()
            .AsReadOnly(),
        ConditionLogic  = r.ConditionLogic,
        Sorts           = r.Sorts
            .Select(s => new SqlSortDescriptor { Column = s.Column, Descending = s.Descending })
            .ToList()
            .AsReadOnly(),
        Page            = r.Page,
        PageSize        = r.PageSize,
        UpdateValues    = r.UpdateValues,
    };

    private async Task RecordAuditAsync(
        AuditEventType     eventType,
        SqlExplorerRequest request,
        int                affectedRows,
        CancellationToken  ct)
    {
        try
        {
            await _audit.RecordAsync(
                eventType:    eventType,
                userId:       _currentUser.UserId,
                userName:     _currentUser.UserName,
                resourceType: "Table",
                resourceId:   $"{request.TableSchema}.{request.TableName}",
                action:       eventType.ToString().ToUpperInvariant(),
                oldValue:     null,
                newValue:     new
                {
                    EnvironmentId = request.EnvironmentId,
                    AffectedRows  = affectedRows,
                    Conditions    = request.Conditions.Count,
                });
        }
        catch (Exception ex)
        {
            // Audit failure must never abort the user-facing response.
            _logger.LogError(ex, "SQL Explorer: audit recording failed.");
        }
    }
}

/// <summary>Extension to avoid referencing SqlQueryResult internals from the action.</summary>
file static class SqlQueryResultExtensions
{
    public static int AffectedRowCount(this SqlQueryResult r) => r.Rows.Count;
}
