namespace QuickBite.Application.Common;

/// <summary>
/// "Save everything I changed, as one transaction." Repositories only stage changes (Add, or edits to
/// tracked entities); nothing reaches the database until a handler calls this once at the end.
/// </summary>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
