using System.Text;
using Microsoft.EntityFrameworkCore;
using EnterpriseDeveloperPortal.Application.Explorer;
using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Results;
using EnterpriseDeveloperPortal.Infrastructure.Persistence;

namespace EnterpriseDeveloperPortal.Infrastructure.Explorer;

public class DynamicQueryService : IDynamicQueryService
{
    private readonly EnterpriseDeveloperPortal.Infrastructure.Persistence.ApplicationDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    public DynamicQueryService(ApplicationDbContext dbContext, ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    // Map DTO type to EF DbSet and entity type via a simple convention or attribute. For now require TDto == persistence entity type
    private IQueryable<object> GetQueryableFor<TDto>() where TDto : class
    {
        // Use DbContext.Set<T>() directly to get the queryable for the entity/persistence type
        return _dbContext.Set<TDto>().AsQueryable();
    }

    public async Task<Result<PagedResult<TDto>>> QueryAsync<TDto>(QueryRequest<TDto> request, CancellationToken cancellationToken = default) where TDto : class
    {
        if (!HasPermission("Query", typeof(TDto).Name)) return Result<PagedResult<TDto>>.Failure("Forbidden");

        var query = GetQueryableFor<TDto>();

        // Build expression using EF parameterized queries to avoid SQL injection
        // We'll translate the condition groups to LINQ expressions dynamically

        var filtered = ApplyFilter(query, request.Filter);
        var total = await ((IQueryable<object>)filtered).CountAsync<object>(cancellationToken);

        var sorted = ApplySorting((IQueryable<TDto>)filtered, request.Sorts);
        var paged = ApplyPaging(sorted, request.Pagination);

        var items = await ((IQueryable<TDto>)paged).ToListAsync(cancellationToken);

        var result = new PagedResult<TDto> { Items = items, Total = total, Page = request.Pagination?.Page ?? 1, PageSize = request.Pagination?.PageSize ?? 50 };
        return Result<PagedResult<TDto>>.Success(result);
    }

    public async Task<Result<int>> ExecuteUpdateAsync<TDto>(QueryRequest<TDto> request, Dictionary<string, object?> updateValues, CancellationToken cancellationToken = default) where TDto : class
    {
        if (!HasPermission("Update", typeof(TDto).Name)) return Result<int>.Failure("Forbidden");

        var query = (IQueryable<TDto>)ApplyFilter(GetQueryableFor<TDto>().Cast<TDto>(), request.Filter);
        var list = await query.ToListAsync(cancellationToken);
        foreach (var entity in list)
        {
            foreach (var kvp in updateValues)
            {
                var prop = entity.GetType().GetProperty(kvp.Key);
                if (prop == null) continue;
                prop.SetValue(entity, kvp.Value);
            }
        }

        var saved = await _dbContext.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(saved);
    }

    public async Task<Result<int>> ExecuteDeleteAsync<TDto>(QueryRequest<TDto> request, CancellationToken cancellationToken = default) where TDto : class
    {
        if (!HasPermission("Delete", typeof(TDto).Name)) return Result<int>.Failure("Forbidden");

        var query = (IQueryable<TDto>)ApplyFilter(GetQueryableFor<TDto>().Cast<TDto>(), request.Filter);
        var list = await query.ToListAsync(cancellationToken);
        _dbContext.RemoveRange(list);
        var saved = await _dbContext.SaveChangesAsync(cancellationToken);
        return Result<int>.Success(saved);
    }

    private IQueryable ApplyFilter(IQueryable query, ConditionGroup? group)
    {
        if (group == null) return query;

        var elementType = query.ElementType;
        var param = System.Linq.Expressions.Expression.Parameter(elementType, "x");

        System.Linq.Expressions.Expression? BuildGroup(ConditionGroup g)
        {
            System.Linq.Expressions.Expression? groupBody = null;

            // conditions
            foreach (var c in g.Conditions ?? Enumerable.Empty<Condition>())
            {
                var member = System.Linq.Expressions.Expression.PropertyOrField(param, c.Field);

                System.Linq.Expressions.Expression expr;
                // null handling
                if (c.Value == null)
                {
                    expr = c.Operator == ConditionOperator.Equal
                        ? System.Linq.Expressions.Expression.Equal(member, System.Linq.Expressions.Expression.Constant(null, member.Type))
                        : System.Linq.Expressions.Expression.NotEqual(member, System.Linq.Expressions.Expression.Constant(null, member.Type));
                }
                else
                {
                    switch (c.Operator)
                    {
                        case ConditionOperator.Equal:
                            expr = System.Linq.Expressions.Expression.Equal(member, System.Linq.Expressions.Expression.Convert(System.Linq.Expressions.Expression.Constant(c.Value), member.Type));
                            break;
                        case ConditionOperator.NotEqual:
                            expr = System.Linq.Expressions.Expression.NotEqual(member, System.Linq.Expressions.Expression.Convert(System.Linq.Expressions.Expression.Constant(c.Value), member.Type));
                            break;
                        case ConditionOperator.GreaterThan:
                            expr = System.Linq.Expressions.Expression.GreaterThan(member, System.Linq.Expressions.Expression.Convert(System.Linq.Expressions.Expression.Constant(c.Value), member.Type));
                            break;
                        case ConditionOperator.LessThan:
                            expr = System.Linq.Expressions.Expression.LessThan(member, System.Linq.Expressions.Expression.Convert(System.Linq.Expressions.Expression.Constant(c.Value), member.Type));
                            break;
                        case ConditionOperator.GreaterOrEqual:
                            expr = System.Linq.Expressions.Expression.GreaterThanOrEqual(member, System.Linq.Expressions.Expression.Convert(System.Linq.Expressions.Expression.Constant(c.Value), member.Type));
                            break;
                        case ConditionOperator.LessOrEqual:
                            expr = System.Linq.Expressions.Expression.LessThanOrEqual(member, System.Linq.Expressions.Expression.Convert(System.Linq.Expressions.Expression.Constant(c.Value), member.Type));
                            break;
                        case ConditionOperator.Contains:
                            // string contains
                            if (member.Type == typeof(string))
                            {
                                var method = typeof(string).GetMethod("Contains", new[] { typeof(string) })!;
                                expr = System.Linq.Expressions.Expression.Call(member, method, System.Linq.Expressions.Expression.Constant(c.Value.ToString()));
                            }
                            else
                            {
                                throw new NotSupportedException("Contains is only supported on string fields in this implementation.");
                            }
                            break;
                        case ConditionOperator.StartsWith:
                            if (member.Type == typeof(string))
                            {
                                var method = typeof(string).GetMethod("StartsWith", new[] { typeof(string) })!;
                                expr = System.Linq.Expressions.Expression.Call(member, method, System.Linq.Expressions.Expression.Constant(c.Value.ToString()));
                            }
                            else throw new NotSupportedException("StartsWith supported only on string fields");
                            break;
                        case ConditionOperator.EndsWith:
                            if (member.Type == typeof(string))
                            {
                                var method = typeof(string).GetMethod("EndsWith", new[] { typeof(string) })!;
                                expr = System.Linq.Expressions.Expression.Call(member, method, System.Linq.Expressions.Expression.Constant(c.Value.ToString()));
                            }
                            else throw new NotSupportedException("EndsWith supported only on string fields");
                            break;
                        case ConditionOperator.In:
                            // Expect c.Value to be IEnumerable of member.Type
                            var enumerableConst = System.Linq.Expressions.Expression.Constant(c.Value);
                            expr = System.Linq.Expressions.Expression.Call(typeof(Enumerable), "Contains", new[] { member.Type }, enumerableConst, member);
                            break;
                        default:
                            throw new NotSupportedException($"Operator {c.Operator} not supported");
                    }
                }

                groupBody = groupBody == null ? expr : (g.Operator == GroupOperator.And ? System.Linq.Expressions.Expression.AndAlso(groupBody, expr) : System.Linq.Expressions.Expression.OrElse(groupBody, expr));
            }

            // nested groups
            foreach (var sub in g.Groups ?? Enumerable.Empty<ConditionGroup>())
            {
                var subExpr = BuildGroup(sub);
                if (subExpr == null) continue;
                groupBody = groupBody == null ? subExpr : (g.Operator == GroupOperator.And ? System.Linq.Expressions.Expression.AndAlso(groupBody, subExpr) : System.Linq.Expressions.Expression.OrElse(groupBody, subExpr));
            }

            return groupBody;
        }

        var body = BuildGroup(group);
        if (body == null) return query;

        var lambda = System.Linq.Expressions.Expression.Lambda(body, param);
        var whereMethod = typeof(Queryable).GetMethods().First(m => m.Name == "Where" && m.GetParameters().Length == 2).MakeGenericMethod(elementType);
        var newQuery = whereMethod.Invoke(null, new object[] { query, lambda }) as IQueryable;
        return newQuery ?? query;
    }

    private IQueryable<TDto> ApplySorting<TDto>(IQueryable<TDto> query, List<SortDescriptor>? sorts)
    {
        if (sorts == null || sorts.Count == 0) return query;
        IOrderedQueryable<TDto>? ordered = null;
        foreach (var s in sorts)
        {
            var prop = typeof(TDto).GetProperty(s.Field);
            if (prop == null) continue;
            if (ordered == null)
            {
                ordered = s.Descending ? query.OrderByDescending(x => EF.Property<object>(x, s.Field)) : query.OrderBy(x => EF.Property<object>(x, s.Field));
            }
            else
            {
                ordered = s.Descending ? ordered.ThenByDescending(x => EF.Property<object>(x, s.Field)) : ordered.ThenBy(x => EF.Property<object>(x, s.Field));
            }
        }
        return ordered ?? query;
    }

    private IQueryable<TDto> ApplyPaging<TDto>(IQueryable<TDto> query, Pagination? pagination)
    {
        if (pagination == null) return query;
        var skip = (pagination.Page - 1) * pagination.PageSize;
        return query.Skip(skip).Take(pagination.PageSize);
    }

    private bool HasPermission(string action, string resource)
    {
        // Validate using CurrentUserService permissions
        var perms = _currentUser.Permissions;
        // Example permission format: "Resource:Action" e.g., "Permission:Query" or "Table:Delete"
        var required = $"{resource}:{action}";
        return perms.Contains(required) || perms.Contains("*:*");
    }
}
