using System.Data.Common;
using System.Diagnostics;
using System.Security.Claims;
using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using EnterpriseDeveloperPortal.Application.Authorization;
using EnterpriseDeveloperPortal.Application.Authorization.Interfaces;
using AppAuthResult = EnterpriseDeveloperPortal.Application.Authorization.AuthorizationResult;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Common.Models;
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
/// <para>
/// Execution flow per operation:
/// Feature Flag → AuthorizationEngine → DatabaseConnectionFactory → SchemaReader → SqlExecutionService → AuditService.
/// </para>
/// </summary>
[Authorize(AuthenticationSchemes =
    Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme + "," +
    JwtBearerDefaults.AuthenticationScheme)]
public class ExplorerController : Controller
{
    private readonly IMediator                       _mediator;
    private readonly IProjectEnvironmentRepository   _environments;
    private readonly ISchemaReader                   _schemaReader;
    private readonly ISqlExecutionService            _sqlExecution;
    private readonly IAuthorizationEngine            _authEngine;
    private readonly IDatabaseConnectionFactory      _connectionFactory;
    private readonly ICurrentUserService             _currentUser;
    private readonly AuditService                    _audit;
    private readonly ILogger<ExplorerController>     _logger;

    public ExplorerController(
        IMediator                    mediator,
        IProjectEnvironmentRepository environments,
        ISchemaReader                schemaReader,
        ISqlExecutionService         sqlExecution,
        IAuthorizationEngine         authEngine,
        IDatabaseConnectionFactory   connectionFactory,
        ICurrentUserService          currentUser,
        AuditService                 audit,
        ILogger<ExplorerController>  logger)
    {
        _mediator          = mediator;
        _environments      = environments;
        _schemaReader      = schemaReader;
        _sqlExecution      = sqlExecution;
        _authEngine        = authEngine;
        _connectionFactory = connectionFactory;
        _currentUser       = currentUser;
        _audit             = audit;
        _logger            = logger;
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

    /// <summary>
    /// Returns environments where SqlExplorerEnabled = true.
    /// Feature flags control which environments appear (module on/off switch — not authorization).
    /// </summary>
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
        await using var dbConn = await _connectionFactory.CreateAsync(environmentId, ct);
        if (dbConn is null)
            return BadRequest(new { error = "Database connection is not configured for this environment." });

        try
        {
            await dbConn.OpenAsync(ct);
            var tables = await _schemaReader.GetTablesAsync(dbConn.Connection, ct);
            return Json(tables.Select(t => new { t.Schema, t.Name, t.FullName }));
        }
        catch (DbException ex)
        {
            _logger.LogError(ex, "GetSqlTables: cannot connect to environment {Id}.", environmentId);
            return BadRequest(new { error = $"Cannot connect to database: {ex.Message}" });
        }
    }

    // ── Step 3: Schema for a single table ─────────────────────────────────────

    [HttpGet]
    public async Task<IActionResult> GetTableSchema(
        Guid   environmentId,
        string tableSchema,
        string tableName,
        CancellationToken ct)
    {
        await using var dbConn = await _connectionFactory.CreateAsync(environmentId, ct);
        if (dbConn is null)
            return BadRequest(new { error = "Database connection not configured." });

        try
        {
            await dbConn.OpenAsync(ct);
            var schema = await _schemaReader.GetTableSchemaAsync(dbConn.Connection, tableSchema, tableName, ct);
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
        catch (DbException ex)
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
        // 1. Feature flag (module enable/disable — not authorization)
        var (env, flagError) = await LoadEnvAndCheckFlagAsync(request.EnvironmentId, "SELECT", ct);
        if (flagError is not null) return flagError;

        // 2. Authorization engine (identity → roles → permissions → resource → operation)
        var authResult = await EvaluateAuthorizationAsync(
            request.EnvironmentId, env!.ProjectId,
            request.TableSchema, request.TableName, "SELECT", ct);
        if (!authResult.IsAllowed)
            return StatusCode(403, new { error = authResult.Reason });

        // 3. Connection + schema + execution
        await using var dbConn = await _connectionFactory.CreateAsync(request.EnvironmentId, ct);
        if (dbConn is null)
            return BadRequest(new { error = "Database connection is not configured for this environment." });

        await dbConn.OpenAsync(ct);

        TableSchema? schema;
        try   { schema = await _schemaReader.GetTableSchemaAsync(dbConn.Connection, request.TableSchema, request.TableName, ct); }
        catch (DbException ex)
        {
            _logger.LogError(ex, "SqlSelect: cannot read schema [{S}].[{T}].", request.TableSchema, request.TableName);
            return BadRequest(new { error = $"Cannot connect to database: {ex.Message}" });
        }

        if (schema is null) return BadRequest(new { error = "Table not found." });

        var query = MapToQuery(request);
        var sw    = Stopwatch.StartNew();
        var result = await _sqlExecution.ExecuteSelectAsync(dbConn.Connection, query, schema, ct);
        sw.Stop();

        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        await RecordAuditAsync(AuditEventType.Select, request, result.Value!.AffectedRowCount(), dbConn, sw.Elapsed, ct);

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
        var (env, flagError) = await LoadEnvAndCheckFlagAsync(request.EnvironmentId, "UPDATE", ct);
        if (flagError is not null) return flagError;

        var authResult = await EvaluateAuthorizationAsync(
            request.EnvironmentId, env!.ProjectId,
            request.TableSchema, request.TableName, "UPDATE", ct);
        if (!authResult.IsAllowed)
            return StatusCode(403, new { error = authResult.Reason });

        await using var dbConn = await _connectionFactory.CreateAsync(request.EnvironmentId, ct);
        if (dbConn is null)
            return BadRequest(new { error = "Database connection is not configured for this environment." });

        await dbConn.OpenAsync(ct);

        TableSchema? schema;
        try   { schema = await _schemaReader.GetTableSchemaAsync(dbConn.Connection, request.TableSchema, request.TableName, ct); }
        catch (DbException ex)
        {
            _logger.LogError(ex, "SqlUpdate: cannot read schema [{S}].[{T}].", request.TableSchema, request.TableName);
            return BadRequest(new { error = $"Cannot connect to database: {ex.Message}" });
        }

        if (schema is null) return BadRequest(new { error = "Table not found." });

        var query  = MapToQuery(request);
        var sw     = Stopwatch.StartNew();
        var result = await _sqlExecution.ExecuteUpdateAsync(dbConn.Connection, query, schema, ct);
        sw.Stop();

        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        await RecordAuditAsync(AuditEventType.Update, request, result.Value!.AffectedRows, dbConn, sw.Elapsed, ct);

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
        var (env, flagError) = await LoadEnvAndCheckFlagAsync(request.EnvironmentId, "DELETE", ct);
        if (flagError is not null) return flagError;

        var authResult = await EvaluateAuthorizationAsync(
            request.EnvironmentId, env!.ProjectId,
            request.TableSchema, request.TableName, "DELETE", ct);
        if (!authResult.IsAllowed)
            return StatusCode(403, new { error = authResult.Reason });

        await using var dbConn = await _connectionFactory.CreateAsync(request.EnvironmentId, ct);
        if (dbConn is null)
            return BadRequest(new { error = "Database connection is not configured for this environment." });

        await dbConn.OpenAsync(ct);

        TableSchema? schema;
        try   { schema = await _schemaReader.GetTableSchemaAsync(dbConn.Connection, request.TableSchema, request.TableName, ct); }
        catch (DbException ex)
        {
            _logger.LogError(ex, "SqlDelete: cannot read schema [{S}].[{T}].", request.TableSchema, request.TableName);
            return BadRequest(new { error = $"Cannot connect to database: {ex.Message}" });
        }

        if (schema is null) return BadRequest(new { error = "Table not found." });

        var query  = MapToQuery(request);
        var sw     = Stopwatch.StartNew();
        var result = await _sqlExecution.ExecuteDeleteAsync(dbConn.Connection, query, schema, ct);
        sw.Stop();

        if (!result.Succeeded)
            return BadRequest(new { error = string.Join("; ", result.Errors) });

        await RecordAuditAsync(AuditEventType.Delete, request, result.Value!.AffectedRows, dbConn, sw.Elapsed, ct);

        return Json(new
        {
            affectedRows = result.Value!.AffectedRows,
            sql          = result.Value.ExecutedSql,
        });
    }

    // ── Private helpers ───────────────────────────────────────────────────────

    /// <summary>
    /// Loads the environment and checks the relevant feature flag.
    /// Feature flags are module on/off switches — they are NOT authorization.
    /// Returns (env, null) on success or (null, errorResult) when the flag is off.
    /// </summary>
    private async Task<(Domain.Entities.ProjectEnvironment? env, IActionResult? error)> LoadEnvAndCheckFlagAsync(
        Guid environmentId, string operation, CancellationToken ct)
    {
        var env = await _environments.GetByIdAsync(environmentId, ct);

        if (env?.Features is null)
            return (null, BadRequest(new { error = "Environment not found." }));

        if (!env.Features.SqlExplorerEnabled)
            return (null, StatusCode(403, new { error = "SQL Explorer is not enabled for this environment." }));

        if (operation == "UPDATE" && !env.Features.UpdateEnabled)
            return (null, StatusCode(403, new { error = "Update operations are not permitted for this environment." }));

        if (operation == "DELETE" && !env.Features.DeleteEnabled)
            return (null, StatusCode(403, new { error = "Delete operations are not permitted for this environment." }));

        return (env, null);
    }

    /// <summary>
    /// Asks the AuthorizationEngine to evaluate whether the current user may perform
    /// <paramref name="operation"/> on the specified table within the given project/environment.
    /// </summary>
    private async Task<AppAuthResult> EvaluateAuthorizationAsync(
        Guid   environmentId,
        Guid   projectId,
        string tableSchema,
        string tableName,
        string operation,
        CancellationToken ct)
    {
        var identityRoles = User.Claims
            .Where(c => c.Type == ClaimTypes.Role)
            .Select(c => c.Value)
            .ToList();

        var authRequest = new AuthorizationRequest
        {
            UserId        = _currentUser.UserId,
            UserName      = _currentUser.UserName,
            IdentityRoles = identityRoles,
            Operation     = operation,
            ResourceType  = "Table",
            ResourceName  = $"{tableSchema}.{tableName}",
            ProjectId     = projectId,
            EnvironmentId = environmentId,
        };

        return await _authEngine.EvaluateAsync(authRequest, ct);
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
        DatabaseConnection dbConn,
        TimeSpan           duration,
        CancellationToken  ct)
    {
        try
        {
            await _audit.RecordAsync(
                eventType:         eventType,
                userId:            _currentUser.UserId,
                userName:          _currentUser.UserName,
                resourceType:      "Table",
                resourceId:        $"{request.TableSchema}.{request.TableName}",
                action:            eventType.ToString().ToUpperInvariant(),
                oldValue:          null,
                newValue:          new
                {
                    EnvironmentId = request.EnvironmentId,
                    AffectedRows  = affectedRows,
                    Conditions    = request.Conditions.Count,
                },
                projectId:         dbConn.ProjectId,
                environmentId:     dbConn.EnvironmentId,
                executionDuration: duration,
                connectionName:    dbConn.ConnectionName);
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
