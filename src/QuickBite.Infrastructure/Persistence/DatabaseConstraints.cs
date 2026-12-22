namespace QuickBite.Infrastructure.Persistence;

/// <summary>Names of database constraints the code needs to recognise when they are violated.</summary>
public static class DatabaseConstraints
{
    public const string CustomerEmailUniqueIndex = "IX_Customers_Email";
}
