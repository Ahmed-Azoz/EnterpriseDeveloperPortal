using EnterpriseDeveloperPortal.Application.Common.Interfaces;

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
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}
