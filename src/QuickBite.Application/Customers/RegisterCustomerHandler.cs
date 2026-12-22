using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;

namespace QuickBite.Application.Customers;

/// <summary>US-09: sign up as a customer.</summary>
public sealed class RegisterCustomerHandler(ICustomerRepository customers, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<CustomerResponse> HandleAsync(RegisterCustomerRequest request, CancellationToken cancellationToken)
    {
        // AC2: one email, one customer, whatever the upper/lower case. The friendly check below gives a
        // clear 409; the unique index in the database is the real guarantee if two sign-ups race.
        string normalizedEmail = Customer.NormalizeEmail(request.Email);
        if (await customers.EmailExistsAsync(normalizedEmail, cancellationToken))
        {
            throw new ConflictException("A customer with this email address already exists.");
        }

        Customer customer = Customer.Register(request.FullName, request.Email, request.Phone, clock.GetUtcNow());
        customers.Add(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new CustomerResponse(customer.Id, customer.FullName, customer.Email, customer.Phone, customer.JoinedAt);
    }
}
