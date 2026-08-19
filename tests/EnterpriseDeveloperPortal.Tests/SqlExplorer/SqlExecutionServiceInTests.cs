using System.Reflection;
using FluentAssertions;
using Microsoft.Data.SqlClient;
using Xunit;
using EnterpriseDeveloperPortal.Application.SqlExplorer.Models;

namespace EnterpriseDeveloperPortal.Tests.SqlExplorer;

/// <summary>
/// Focused tests for the parameterized <c>IN</c> operator added to
/// <c>SqlExecutionService.BuildWhere</c>. The method is private/static, so it is
/// invoked via reflection to verify SQL text and parameter binding without touching
/// a real database.
/// </summary>
public class SqlExecutionServiceInTests
{
    private static (string sql, List<SqlParameter> parameters) BuildWhere(
        IReadOnlyList<SqlCondition> conditions, string logic = "AND")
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

    // ── A. Single value ─────────────────────────────────────────────

    [Fact]
    public void In_SingleValue_ProducesOneParameter()
    {
        var (sql, parameters) = BuildWhere(new[] { Cond("Id", "IN", "10010") });

        sql.Should().Be(" WHERE [Id] IN (@p0)");
        parameters.Should().HaveCount(1);
        parameters[0].Value.Should().Be(10010);
    }

    // ── B. Multiple values ──────────────────────────────────────────

    [Fact]
    public void In_MultipleValues_ProducesOneParameterPerValue()
    {
        var (sql, parameters) = BuildWhere(new[] { Cond("Id", "IN", "10010,10011,10012") });

        sql.Should().Be(" WHERE [Id] IN (@p0, @p1, @p2)");
        parameters.Should().HaveCount(3);
        parameters.Select(p => p.Value).Should().BeEquivalentTo(new object[] { 10010, 10011, 10012 });
    }

    // ── C. Whitespace ────────────────────────────────────────────────

    [Fact]
    public void In_WithWhitespace_TrimsEachValue()
    {
        var (sql, parameters) = BuildWhere(new[] { Cond("Id", "IN", "10010, 10011, 10012") });

        sql.Should().Be(" WHERE [Id] IN (@p0, @p1, @p2)");
        parameters.Select(p => p.Value).Should().BeEquivalentTo(new object[] { 10010, 10011, 10012 });
    }

    [Fact]
    public void In_WithTrailingCommaAndDuplicates_IgnoresEmptyAndDuplicateEntries()
    {
        var (sql, parameters) = BuildWhere(new[] { Cond("Id", "IN", "10010, 10010, 10011,") });

        sql.Should().Be(" WHERE [Id] IN (@p0, @p1)");
        parameters.Select(p => p.Value).Should().BeEquivalentTo(new object[] { 10010, 10011 });
    }

    // ── D. String column ────────────────────────────────────────────

    [Fact]
    public void In_StringColumn_ParameterizesQuotedValues()
    {
        var (sql, parameters) = BuildWhere(new[] { Cond("Name", "IN", "'Alice','Bob'") });

        sql.Should().Be(" WHERE [Name] IN (@p0, @p1)");
        parameters.Select(p => p.Value).Should().BeEquivalentTo(new object[] { "Alice", "Bob" });
    }

    // ── E. Empty input ───────────────────────────────────────────────

    [Fact]
    public void In_EmptyInput_ProducesAlwaysFalseClauseAndNoParameters()
    {
        var (sql, parameters) = BuildWhere(new[] { Cond("Id", "IN", "") });

        sql.Should().Be(" WHERE 1 = 0");
        parameters.Should().BeEmpty();
    }

    // ── G. SQL injection ─────────────────────────────────────────────

    [Fact]
    public void In_MaliciousInput_IsBoundAsParameterValueNotConcatenated()
    {
        const string malicious = "10010); DROP TABLE Customers;--";
        var (sql, parameters) = BuildWhere(new[] { Cond("Id", "IN", malicious) });

        sql.Should().Be(" WHERE [Id] IN (@p0)");
        sql.Should().NotContain("DROP TABLE");
        parameters.Should().ContainSingle();
        parameters[0].Value.Should().Be(malicious); // treated as an opaque string parameter, never executed as SQL
    }

    // ── Regression: existing operators unaffected ───────────────────

    [Fact]
    public void Equal_SingleCondition_StillProducesSingleParameter()
    {
        var (sql, parameters) = BuildWhere(new[] { Cond("Id", "=", "10010") });

        sql.Should().Be(" WHERE [Id] = @p0");
        parameters.Should().ContainSingle();
        parameters[0].Value.Should().Be(10010);
    }

    [Fact]
    public void MultipleConditionsOnSameColumn_StillGenerateDistinctParameters()
    {
        // Existing (pre-IN) behavior for two separate "=" conditions on the same column.
        var (sql, parameters) = BuildWhere(
            new[] { Cond("Id", "=", "10010"), Cond("Id", "=", "10011") });

        sql.Should().Be(" WHERE [Id] = @p0 AND [Id] = @p1");
        parameters.Should().HaveCount(2);
    }
}
