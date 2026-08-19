using EnterpriseDeveloperPortal.Application.Common.Interfaces;
using EnterpriseDeveloperPortal.SharedKernel.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseDeveloperPortal.Infrastructure.Persistence.UnitOfWork;

/// <summary>
/// EF Core implementation of <see cref="IUnitOfWork"/>.
/// Delegates <see cref="SaveChangesAsync"/> to the ambient <see cref="ApplicationDbContext"/>
/// so that command handlers do not need to hold a direct reference to the context.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    /// <summary>Initialises the unit of work with the scoped <see cref="ApplicationDbContext"/>.</summary>
    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <inheritdoc />
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            // Translate the provider-specific unique-constraint violation into a
            // technology-agnostic exception the Application layer can catch.
            throw new DuplicateException(
                "A record with the same unique key already exists.", ex);
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        // SQL Server unique index/constraint violation error numbers: 2601 (duplicate key on index) and 2627 (violation of unique constraint).
        var inner = ex.InnerException;
        var message = inner?.Message ?? ex.Message;
        return message.Contains("2601", StringComparison.Ordinal)
            || message.Contains("2627", StringComparison.Ordinal)
            || message.Contains("unique", StringComparison.OrdinalIgnoreCase)
            || message.Contains("duplicate", StringComparison.OrdinalIgnoreCase);
    }
}
