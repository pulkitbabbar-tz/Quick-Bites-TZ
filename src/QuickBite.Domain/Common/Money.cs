namespace QuickBite.Domain.Common;

/// <summary>
/// Money rules in one place. All amounts are INR, accurate to 2 decimal places.
/// We use <see cref="decimal"/> (never double) because decimal stores 0.10 exactly; double does not.
/// </summary>
public static class Money
{
    /// <summary>Rounds to paise. AwayFromZero is how people round money by hand (0.005 becomes 0.01).</summary>
    public static decimal Round(decimal amount) => Math.Round(amount, 2, MidpointRounding.AwayFromZero);

    /// <summary>True when the amount has no more than 2 decimal places (12.50 yes, 12.505 no).</summary>
    public static bool HasAtMostTwoDecimals(decimal amount) => amount == Round(amount);
}
