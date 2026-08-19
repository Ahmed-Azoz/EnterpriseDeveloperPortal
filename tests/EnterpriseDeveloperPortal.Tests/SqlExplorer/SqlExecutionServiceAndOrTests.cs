using System.Reflection;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Xunit;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

namespace EnterpriseDeveloperPortal.Tests.SqlExplorer;

/// <summary>
/// Priority 7 — focused tests verifying AND / OR condition-logic behavior in
/// <c>SqlExecutionService.BuildWhere</c>, including interaction with the Priority 6
/// <c>IN</c> operator. The method is private/static, so it is invoked via reflection
/// to verify generated SQL text and parameter binding without touching a real database.
/// </summary>
public class SqlExecutionServiceAndOrTests
{
    private static (string sql, List<SqlParameter> parameters) BuildWhere(
        IReadOnlyList<SqlCondition> conditions, string logic)
    {
        var type = Type.GetType(
            "EnterpriseDeveloperPortal.Infrastructure.SqlExplorer.SqlExecutionService, EnterpriseDeveloperPortal.Infrastructure")!;
        var method = type.GetMethod("BuildWhere", BindingFlags.NonPublic | BindingFlags.Static)!;

        var parameters = new List<SqlParameter>();
        var args = new object?[] { conditions, logic, parameters, "p" };
        var sql = (string)method.Invoke(null, args)!;
        return (sql, parameters);
    }

    private static SqlCondition Cond(string column, string op, string? value) =>
        new() { Column = column, Operator = op, Value = value };

    // ── 1. Single condition ─────────────────────────────────────────────

    [Fact]
    public void SingleCondition_ProducesSimpleWhere()
    {
        var (sql, parameters) = BuildWhere(new[] { Cond("Id", "=", "10010") }, "AND");

        sql.Should().Be(" WHERE [Id] = @p0");
        parameters.Should().ContainSingle(p => p.ParameterName == "@p0" && (int)p.Value! == 10010);
    }

    // ── 2. Two conditions AND ───────────────────────────────────────────

    [Fact]
    public void TwoConditions_SameColumn_And()
    {
        var conds = new[] { Cond("Id", "=", "10010"), Cond("Id", "=", "10011") };
        var (sql, parameters) = BuildWhere(conds, "AND");

        sql.Should().Be(" WHERE [Id] = @p0 AND [Id] = @p1");
        parameters.Should().HaveCount(2);
        ((int)parameters[0].Value!).Should().Be(10010);
        ((int)parameters[1].Value!).Should().Be(10011);
    }

    // ── 3. Two conditions OR ────────────────────────────────────────────

    [Fact]
    public void TwoConditions_SameColumn_Or()
    {
        var conds = new[] { Cond("Id", "=", "10010"), Cond("Id", "=", "10011") };
        var (sql, parameters) = BuildWhere(conds, "OR");

        sql.Should().Be(" WHERE [Id] = @p0 OR [Id] = @p1");
        parameters.Should().HaveCount(2);
    }

    // ── 4. Different columns AND ────────────────────────────────────────

    [Fact]
    public void DifferentColumns_And()
    {
        var conds = new[] { Cond("Status", "=", "Active"), Cond("CustomerId", "=", "10010") };
        var (sql, parameters) = BuildWhere(conds, "AND");

        sql.Should().Be(" WHERE [Status] = @p0 AND [CustomerId] = @p1");
        parameters[0].Value.Should().Be("Active");
        ((int)parameters[1].Value!).Should().Be(10010);
    }

    // ── 5. Different columns OR ─────────────────────────────────────────

    [Fact]
    public void DifferentColumns_Or()
    {
        var conds = new[] { Cond("Status", "=", "Active"), Cond("Status", "=", "Pending") };
        var (sql, _) = BuildWhere(conds, "OR");

        sql.Should().Be(" WHERE [Status] = @p0 OR [Status] = @p1");
    }

    // ── 6. Three conditions AND ─────────────────────────────────────────

    [Fact]
    public void ThreeConditions_And()
    {
        var conds = new[]
        {
            Cond("A", "=", "1"), Cond("B", "=", "2"), Cond("C", "=", "3"),
        };
        var (sql, parameters) = BuildWhere(conds, "AND");

        sql.Should().Be(" WHERE [A] = @p0 AND [B] = @p1 AND [C] = @p2");
        parameters.Should().HaveCount(3);
    }

    // ── 7. Three conditions OR ───────────────────────────────────────────

    [Fact]
    public void ThreeConditions_Or()
    {
        var conds = new[]
        {
            Cond("A", "=", "1"), Cond("B", "=", "2"), Cond("C", "=", "3"),
        };
        var (sql, parameters) = BuildWhere(conds, "OR");

        sql.Should().Be(" WHERE [A] = @p0 OR [B] = @p1 OR [C] = @p2");
        parameters.Should().HaveCount(3);
    }

    // ── 8/9. Mixed — current architecture applies ConditionLogic uniformly ──
    // The UI exposes a single global AND/OR toggle (no per-pair grouping), so
    // BuildWhere joins the entire condition list with one operator. This test
    // documents/locks in that deterministic, left-to-right semantics.

    [Fact]
    public void MixedRequest_UsesSingleGlobalLogic_And()
    {
        var conds = new[] { Cond("A", "=", "1"), Cond("B", "=", "2"), Cond("C", "=", "3") };
        var (sql, _) = BuildWhere(conds, "AND");

        sql.Should().Be(" WHERE [A] = @p0 AND [B] = @p1 AND [C] = @p2");
    }

    [Fact]
    public void MixedRequest_UsesSingleGlobalLogic_Or()
    {
        var conds = new[] { Cond("A", "=", "1"), Cond("B", "=", "2"), Cond("C", "=", "3") };
        var (sql, _) = BuildWhere(conds, "OR");

        sql.Should().Be(" WHERE [A] = @p0 OR [B] = @p1 OR [C] = @p2");
    }

    // ── 10. IN regression ────────────────────────────────────────────────

    [Fact]
    public void In_Regression_StillWorks()
    {
        var (sql, parameters) = BuildWhere(new[] { Cond("Id", "IN", "10010,10011") }, "AND");

        sql.Should().StartWith(" WHERE [Id] IN (");
        sql.Should().Contain("@p0").And.Contain("@p1");
        parameters.Should().HaveCount(2);
    }

    // ── 11. IN combined with AND ─────────────────────────────────────────

    [Fact]
    public void In_CombinedWithAnd()
    {
        var conds = new[] { Cond("Id", "IN", "10010,10011"), Cond("Status", "=", "Active") };
        var (sql, parameters) = BuildWhere(conds, "AND");

        sql.Should().Contain(" AND [Status] = @p2");
        sql.Should().Contain("[Id] IN (@p0");
        parameters.Should().HaveCount(3);
        parameters[2].Value.Should().Be("Active");
    }

    // ── 12. IN combined with OR ──────────────────────────────────────────

    [Fact]
    public void In_CombinedWithOr()
    {
        var conds = new[] { Cond("Id", "IN", "10010,10011"), Cond("Status", "=", "Active") };
        var (sql, parameters) = BuildWhere(conds, "OR");

        sql.Should().Contain(" OR [Status] = @p2");
        sql.Should().Contain("[Id] IN (@p0");
        parameters.Should().HaveCount(3);
    }

    // ── 13. Parameterization / security ──────────────────────────────────

    [Fact]
    public void MaliciousValue_IsAlwaysParameterized_NotConcatenated()
    {
        const string malicious = "1'; DROP TABLE Customers; --";
        var conds = new[] { Cond("Id", "=", malicious), Cond("Name", "=", "x") };

        var (sqlAnd, paramsAnd) = BuildWhere(conds, "AND");
        var (sqlOr, paramsOr)   = BuildWhere(conds, "OR");

        sqlAnd.Should().NotContain("DROP TABLE");
        sqlOr.Should().NotContain("DROP TABLE");
        sqlAnd.Should().Be(" WHERE [Id] = @p0 AND [Name] = @p1");
        sqlOr.Should().Be(" WHERE [Id] = @p0 OR [Name] = @p1");
        paramsAnd[0].Value.Should().Be(malicious);
        paramsOr[0].Value.Should().Be(malicious);
    }

    [Fact]
    public void LogicKeyword_CaseInsensitive_DoesNotAffectParameterization()
    {
        var conds = new[] { Cond("Id", "=", "1"), Cond("Id", "=", "2") };
        var (sql, parameters) = BuildWhere(conds, "or");

        sql.Should().Be(" WHERE [Id] = @p0 OR [Id] = @p1");
        parameters.Should().HaveCount(2);
    }

    [Fact]
    public void UnknownLogic_DefaultsTo_And()
    {
        var conds = new[] { Cond("Id", "=", "1"), Cond("Id", "=", "2") };
        var (sql, _) = BuildWhere(conds, "SOMETHING_ELSE");

        sql.Should().Be(" WHERE [Id] = @p0 AND [Id] = @p1");
    }
}
