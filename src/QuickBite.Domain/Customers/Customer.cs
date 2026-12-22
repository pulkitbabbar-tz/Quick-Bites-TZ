using System.Text.RegularExpressions;
using QuickBite.Domain.Common;

namespace QuickBite.Domain.Customers;

/// <summary>A person who orders food. One email address can belong to only one customer.</summary>
public sealed partial class Customer : Entity
{
    public const int FullNameMaxLength = 100;
    public const int EmailMaxLength = 254;
    public const string PhonePattern = @"^\d{10}$";

    private Customer()
    {
        // For EF Core only.
        FullName = null!;
        Email = null!;
        Phone = null!;
    }

    private Customer(string fullName, string email, string phone, DateTimeOffset joinedAt)
    {
        FullName = fullName;
        Email = email;
        Phone = phone;
        JoinedAt = joinedAt;
    }

    public string FullName { get; private set; }

    /// <summary>Always stored trimmed and lower-case, so "Asha@X.com" and "asha@x.com" are the same customer.</summary>
    public string Email { get; private set; }

    public string Phone { get; private set; }
    public DateTimeOffset JoinedAt { get; private set; }

    /// <summary>US-09: sign up. The uniqueness check needs the database, so the handler does it.</summary>
    public static Customer Register(string fullName, string email, string phone, DateTimeOffset now)
    {
        string normalizedEmail = NormalizeEmail(email);
        if (normalizedEmail.Length > EmailMaxLength || !SimpleEmail().IsMatch(normalizedEmail))
        {
            throw new DomainValidationException("Email must be a valid email address.");
        }

        string trimmedPhone = (phone ?? string.Empty).Trim();
        if (!TenDigits().IsMatch(trimmedPhone))
        {
            throw new DomainValidationException("Phone number must be exactly 10 digits.");
        }

        return new Customer(
            Guard.RequiredText(fullName, "Full name", FullNameMaxLength),
            normalizedEmail,
            trimmedPhone,
            now);
    }

    /// <summary>The one place that decides what "the same email" means (US-09 AC2: case does not matter).</summary>
    public static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex SimpleEmail();

    [GeneratedRegex(PhonePattern)]
    private static partial Regex TenDigits();
}
