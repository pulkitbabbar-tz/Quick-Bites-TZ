using System.ComponentModel.DataAnnotations;

namespace QuickBite.Application.Common;

/// <summary>Rejects amounts with more decimal places than allowed (money is accurate to 2 places).</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class MaxDecimalPlacesAttribute(int places) : ValidationAttribute($"The field {{0}} can have at most {places} decimal places.")
{
    public override bool IsValid(object? value) =>
        value is not decimal amount || Math.Round(amount, places) == amount;
}
