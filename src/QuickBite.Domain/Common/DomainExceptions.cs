namespace QuickBite.Domain.Common;

/// <summary>
/// Base type for every "expected" failure the business rules can raise.
/// The API layer turns each subtype into one HTTP status code in a single place
/// (QuickBiteExceptionHandler), so controllers never need try/catch.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message)
    {
    }
}

/// <summary>The thing asked for does not exist. Mapped to 404.</summary>
public sealed class NotFoundException : DomainException
{
    public NotFoundException(string entityName, object id)
        : base($"{entityName} with id '{id}' was not found.")
    {
        EntityName = entityName;
        EntityId = id;
    }

    public string EntityName { get; }
    public object EntityId { get; }
}

/// <summary>
/// The request clashes with the current state of the data: a duplicate email, or a status change
/// that is not allowed from the order's current status. Mapped to 409.
/// </summary>
public sealed class ConflictException : DomainException
{
    public ConflictException(string message) : base(message)
    {
    }
}

/// <summary>
/// The request is well formed, but a business rule blocks it once we look at the data:
/// the restaurant is closed, or a dish is unavailable / belongs to another restaurant. Mapped to 422.
/// </summary>
public sealed class BusinessRuleException : DomainException
{
    public BusinessRuleException(string message, IReadOnlyList<DishProblem>? problemDishes = null) : base(message)
    {
        ProblemDishes = problemDishes ?? [];
    }

    /// <summary>Which dishes caused the problem (US-10 AC6: "the response names the problem dishes").</summary>
    public IReadOnlyList<DishProblem> ProblemDishes { get; }
}

/// <summary>One dish that blocked an order, and why.</summary>
public sealed record DishProblem(int DishId, string? DishName, string Reason);

/// <summary>
/// A value broke a basic rule (empty name, price out of range...). Request DTO validation normally
/// catches these first with a 400; this is the safety net inside the entity so an invalid object can
/// never exist, whoever calls it. Mapped to 400.
/// </summary>
public sealed class DomainValidationException : DomainException
{
    public DomainValidationException(string message) : base(message)
    {
    }
}
