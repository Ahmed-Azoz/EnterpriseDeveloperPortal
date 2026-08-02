using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.Application.Explorer;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;
using EnterpriseDeveloperPortal.SharedKernel.Results;
using Entities = EnterpriseDeveloperPortal.Infrastructure.Persistence.Entities;

namespace EnterpriseDeveloperPortal.Infrastructure.Explorer;

/// <summary>
/// Implements IDynamicQueryService.
/// Persistence entity types are resolved from the internal registry and never exposed to callers.
/// All public methods return plain dictionaries or primitive counts.
/// </summary>
public class DynamicQueryService : IDynamicQueryService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    // ── Internal entity registry ─────────────────────────────────────────────
    // Persistence types are referenced only here; callers interact via string names.
    private static readonly IReadOnlyDictionary<string, Type> EntityRegistry =
        new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
        {
            { "Category",           typeof(Entities.Category)           },
            { "Project",            typeof(Entities.Project)            },
            { "ProjectIntegration", typeof(Entities.ProjectIntegration) },
            { "Setting",            typeof(Entities.SettingRecord)      },
            { "Permission",         typeof(Entities.PermissionRecord)   },
            { "Role",               typeof(Entities.RoleRecord)         },
            { "Audit",              typeof(Entities.AuditRecord)        },
        };

    public DynamicQueryService(ApplicationDbContext dbContext, ICurrentUserService currentUser)
    {
        _dbContext   = dbContext;
        _currentUser = currentUser;
    }

    // ── Public interface ─────────────────────────────────────────────────────

    public async Task<Result<PagedResult<Dictionary<string, object?>>>> QueryAsync(
        ExplorerQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!EntityRegistry.TryGetValue(request.EntityName, out var entityType))
            return Result<PagedResult<Dictionary<string, object?>>>.Failure(
                $"Unknown entity '{request.EntityName}'.");

        var canonicalName = GetCanonicalEntityName(request.EntityName)!;
        if (!HasPermission("Query", canonicalName))
            return Result<PagedResult<Dictionary<string, object?>>>.Failure("Forbidden");

        var query    = GetDbSet(entityType);
        var filtered = ApplyFilter(query, request.Filter, entityType);
        var total    = await CountAsync(filtered, entityType, cancellationToken);
        var sorted   = ApplySorting(filtered, request.Sorts, entityType);
        var paged    = ApplyPaging(sorted, request.Pagination, entityType);
        var items    = await MaterializeToDictionariesAsync(paged, entityType, cancellationToken);

        return Result<PagedResult<Dictionary<string, object?>>>.Success(new PagedResult<Dictionary<string, object?>>
        {
            Items    = items,
            Total    = total,
            Page     = request.Pagination?.Page ?? 1,
            PageSize = request.Pagination?.PageSize ?? 50,
        });
    }

    public async Task<Result<int>> ExecuteUpdateAsync(
        ExplorerQueryRequest request,
        Dictionary<string, object?> updateValues,
        CancellationToken cancellationToken = default)
    {
        if (!EntityRegistry.TryGetValue(request.EntityName, out var entityType))
            return Result<int>.Failure($"Unknown entity '{request.EntityName}'.");

        if (!HasPermission("Update", GetCanonicalEntityName(request.EntityName)!))
            return Result<int>.Failure("Forbidden");

        var query    = GetDbSet(entityType);
        var filtered = ApplyFilter(query, request.Filter, entityType);
        var entities = await MaterializeObjectsAsync(filtered, entityType, cancellationToken);

        foreach (var entity in entities)
        {
            foreach (var kvp in updateValues)
            {
                var prop = entityType.GetProperty(kvp.Key, BindingFlags.Public | BindingFlags.Instance);
                prop?.SetValue(entity, kvp.Value);
            }
        }

        var saved = await _dbContext.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(saved);
    }

    public async Task<Result<int>> ExecuteDeleteAsync(
        ExplorerQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!EntityRegistry.TryGetValue(request.EntityName, out var entityType))
            return Result<int>.Failure($"Unknown entity '{request.EntityName}'.");

        if (!HasPermission("Delete", GetCanonicalEntityName(request.EntityName)!))
            return Result<int>.Failure("Forbidden");

        var query    = GetDbSet(entityType);
        var filtered = ApplyFilter(query, request.Filter, entityType);
        var entities = await MaterializeObjectsAsync(filtered, entityType, cancellationToken);

        _dbContext.RemoveRange(entities);
        var saved = await _dbContext.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(saved);
    }

    // ── Private helpers — EF dispatch via private generic methods ────────────

    private IQueryable GetDbSet(Type entityType)
    {
        var method = typeof(DbContext)
            .GetMethod(nameof(DbContext.Set), Type.EmptyTypes)!
            .MakeGenericMethod(entityType);
        return (IQueryable)method.Invoke(_dbContext, null)!;
    }

    // Dispatch: materialize to List<Dictionary<string,object?>>
    private Task<IReadOnlyList<Dictionary<string, object?>>> MaterializeToDictionariesAsync(
        IQueryable query, Type entityType, CancellationToken ct)
    {
        var method = GetType()
            .GetMethod(nameof(MaterializeToDictionariesTypedAsync), BindingFlags.NonPublic | BindingFlags.Instance)!
            .MakeGenericMethod(entityType);
        return (Task<IReadOnlyList<Dictionary<string, object?>>>)method.Invoke(this, new object[] { query, ct })!;
    }

    private async Task<IReadOnlyList<Dictionary<string, object?>>> MaterializeToDictionariesTypedAsync<TEntity>(
        IQueryable query, CancellationToken ct) where TEntity : class
    {
        var props = typeof(TEntity).GetProperties(BindingFlags.Public | BindingFlags.Instance);
        var list  = await ((IQueryable<TEntity>)query).AsNoTracking().ToListAsync(ct);
        return list
            .Select(e => props.ToDictionary(p => p.Name, p => p.GetValue(e)))
            .ToList()
            .AsReadOnly();
    }

    // Dispatch: materialize to List<object> (for update/delete — tracking required)
    private Task<List<object>> MaterializeObjectsAsync(IQueryable query, Type entityType, CancellationToken ct)
    {
        var method = GetType()
            .GetMethod(nameof(MaterializeObjectsTypedAsync), BindingFlags.NonPublic | BindingFlags.Instance)!
            .MakeGenericMethod(entityType);
        return (Task<List<object>>)method.Invoke(this, new object[] { query, ct })!;
    }

    private async Task<List<object>> MaterializeObjectsTypedAsync<TEntity>(
        IQueryable query, CancellationToken ct) where TEntity : class
    {
        var list = await ((IQueryable<TEntity>)query).ToListAsync(ct);
        return list.Cast<object>().ToList();
    }

    // Dispatch: count
    private Task<int> CountAsync(IQueryable query, Type entityType, CancellationToken ct)
    {
        var method = GetType()
            .GetMethod(nameof(CountTypedAsync), BindingFlags.NonPublic | BindingFlags.Instance)!
            .MakeGenericMethod(entityType);
        return (Task<int>)method.Invoke(this, new object[] { query, ct })!;
    }

    private async Task<int> CountTypedAsync<TEntity>(IQueryable query, CancellationToken ct) where TEntity : class
        => await ((IQueryable<TEntity>)query).CountAsync(ct);

    // Dispatch: sort
    private IQueryable ApplySorting(IQueryable query, List<SortDescriptor>? sorts, Type entityType)
    {
        if (sorts == null || sorts.Count == 0) return query;
        var method = GetType()
            .GetMethod(nameof(ApplySortingTyped), BindingFlags.NonPublic | BindingFlags.Instance)!
            .MakeGenericMethod(entityType);
        return (IQueryable)method.Invoke(this, new object[] { query, sorts })!;
    }

    private IQueryable<TEntity> ApplySortingTyped<TEntity>(IQueryable query, List<SortDescriptor> sorts)
        where TEntity : class
    {
        var typedQuery = (IQueryable<TEntity>)query;
        IOrderedQueryable<TEntity>? ordered = null;
        foreach (var s in sorts)
        {
            if (typeof(TEntity).GetProperty(s.Field) is null) continue;
            if (ordered is null)
                ordered = s.Descending
                    ? typedQuery.OrderByDescending(x => EF.Property<object>(x, s.Field))
                    : typedQuery.OrderBy(x => EF.Property<object>(x, s.Field));
            else
                ordered = s.Descending
                    ? ordered.ThenByDescending(x => EF.Property<object>(x, s.Field))
                    : ordered.ThenBy(x => EF.Property<object>(x, s.Field));
        }
        return ordered ?? typedQuery;
    }

    // Dispatch: paging
    private IQueryable ApplyPaging(IQueryable query, Pagination? pagination, Type entityType)
    {
        if (pagination is null) return query;
        var method = GetType()
            .GetMethod(nameof(ApplyPagingTyped), BindingFlags.NonPublic | BindingFlags.Instance)!
            .MakeGenericMethod(entityType);
        return (IQueryable)method.Invoke(this, new object[] { query, pagination })!;
    }

    private IQueryable<TEntity> ApplyPagingTyped<TEntity>(IQueryable query, Pagination pagination)
        where TEntity : class
    {
        var skip = (pagination.Page - 1) * pagination.PageSize;
        return ((IQueryable<TEntity>)query).Skip(skip).Take(pagination.PageSize);
    }

    // ── Filter ───────────────────────────────────────────────────────────────

    private static IQueryable ApplyFilter(IQueryable query, ConditionGroup? group, Type elementType)
    {
        if (group is null) return query;

        var param = Expression.Parameter(elementType, "x");

        Expression? BuildGroup(ConditionGroup g)
        {
            Expression? body = null;

            foreach (var c in g.Conditions ?? Enumerable.Empty<Condition>())
            {
                var member = Expression.PropertyOrField(param, c.Field);
                Expression expr;

                if (c.Value is null)
                {
                    expr = c.Operator == ConditionOperator.Equal
                        ? Expression.Equal(member, Expression.Constant(null, member.Type))
                        : Expression.NotEqual(member, Expression.Constant(null, member.Type));
                }
                else
                {
                    expr = c.Operator switch
                    {
                        ConditionOperator.Equal =>
                            Expression.Equal(member, Expression.Convert(Expression.Constant(c.Value), member.Type)),

                        ConditionOperator.NotEqual =>
                            Expression.NotEqual(member, Expression.Convert(Expression.Constant(c.Value), member.Type)),

                        ConditionOperator.GreaterThan =>
                            Expression.GreaterThan(member, Expression.Convert(Expression.Constant(c.Value), member.Type)),

                        ConditionOperator.LessThan =>
                            Expression.LessThan(member, Expression.Convert(Expression.Constant(c.Value), member.Type)),

                        ConditionOperator.GreaterOrEqual =>
                            Expression.GreaterThanOrEqual(member, Expression.Convert(Expression.Constant(c.Value), member.Type)),

                        ConditionOperator.LessOrEqual =>
                            Expression.LessThanOrEqual(member, Expression.Convert(Expression.Constant(c.Value), member.Type)),

                        ConditionOperator.Contains when member.Type == typeof(string) =>
                            Expression.Call(member,
                                typeof(string).GetMethod("Contains", new[] { typeof(string) })!,
                                Expression.Constant(c.Value.ToString())),

                        ConditionOperator.StartsWith when member.Type == typeof(string) =>
                            Expression.Call(member,
                                typeof(string).GetMethod("StartsWith", new[] { typeof(string) })!,
                                Expression.Constant(c.Value.ToString())),

                        ConditionOperator.EndsWith when member.Type == typeof(string) =>
                            Expression.Call(member,
                                typeof(string).GetMethod("EndsWith", new[] { typeof(string) })!,
                                Expression.Constant(c.Value.ToString())),

                        ConditionOperator.In =>
                            Expression.Call(typeof(Enumerable), "Contains", new[] { member.Type },
                                Expression.Constant(c.Value), member),

                        _ => throw new NotSupportedException($"Operator '{c.Operator}' is not supported.")
                    };
                }

                body = body is null ? expr
                    : g.Operator == GroupOperator.And
                        ? Expression.AndAlso(body, expr)
                        : Expression.OrElse(body, expr);
            }

            foreach (var sub in g.Groups ?? Enumerable.Empty<ConditionGroup>())
            {
                var subExpr = BuildGroup(sub);
                if (subExpr is null) continue;
                body = body is null ? subExpr
                    : g.Operator == GroupOperator.And
                        ? Expression.AndAlso(body, subExpr)
                        : Expression.OrElse(body, subExpr);
            }

            return body;
        }

        var filterBody = BuildGroup(group);
        if (filterBody is null) return query;

        var lambda = Expression.Lambda(filterBody, param);
        var whereMethod = typeof(Queryable)
            .GetMethods()
            .First(m => m.Name == "Where" && m.GetParameters().Length == 2)
            .MakeGenericMethod(elementType);

        return (IQueryable)(whereMethod.Invoke(null, new object[] { query, lambda }) ?? query);
    }

    // ── Permission check ─────────────────────────────────────────────────────

    /// <summary>Returns the registry's canonical (properly-cased) name for <paramref name="name"/>, or null.</summary>
    private static string? GetCanonicalEntityName(string name)
        => EntityRegistry.Keys.FirstOrDefault(k =>
            string.Equals(k, name, StringComparison.OrdinalIgnoreCase));

    private bool HasPermission(string action, string resource)
    {
        var perms    = _currentUser.Permissions;
        var required = $"{resource}:{action}";
        return perms.Contains(required) || perms.Contains("*:*");
    }
}
