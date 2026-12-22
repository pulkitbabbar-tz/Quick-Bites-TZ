using Microsoft.EntityFrameworkCore;
using QuickBite.Application.Customers;
using QuickBite.Domain.Common;
using QuickBite.Infrastructure.Persistence;

namespace QuickBite.Infrastructure.Queries;

internal sealed class CustomerQueries(QuickBiteDbContext db) : ICustomerQueries
{
    public async Task<CustomerResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        CustomerResponse? customer = await db.Customers
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CustomerResponse(c.Id, c.FullName, c.Email, c.Phone, c.JoinedAt))
            .FirstOrDefaultAsync(cancellationToken);

        return customer ?? throw new NotFoundException("Customer", id);
    }
}
