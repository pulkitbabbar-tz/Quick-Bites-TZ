using System.ComponentModel.DataAnnotations;
using QuickBite.Domain.Customers;

namespace QuickBite.Application.Customers;

/// <summary>US-09 request.</summary>
public sealed record RegisterCustomerRequest
{
    [Required, StringLength(Customer.FullNameMaxLength)]
    public string FullName { get; init; } = string.Empty;

    [Required, EmailAddress, StringLength(Customer.EmailMaxLength)]
    public string Email { get; init; } = string.Empty;

    /// <summary>Exactly 10 digits.</summary>
    [Required, RegularExpression(Customer.PhonePattern, ErrorMessage = "Phone number must be exactly 10 digits.")]
    public string Phone { get; init; } = string.Empty;
}

public sealed record CustomerResponse(
    int Id,
    string FullName,
    string Email,
    string Phone,
    DateTimeOffset JoinedAt);

public interface ICustomerQueries
{
    /// <summary>Throws NotFoundException when the customer does not exist.</summary>
    Task<CustomerResponse> GetAsync(int id, CancellationToken cancellationToken);
}
