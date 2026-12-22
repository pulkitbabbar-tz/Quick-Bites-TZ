namespace QuickBite.Domain.Common;

/// <summary>
/// Base for everything that has an identity. Two entities are "the same" when their Id matches,
/// even if other values differ (a restaurant that renamed itself is still the same restaurant).
/// </summary>
public abstract class Entity
{
    public int Id { get; protected set; }
}
