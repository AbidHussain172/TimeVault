namespace TimeVault.Web.Models;

/// <summary>Order workflow states and the rules for moving between them.</summary>
public static class OrderStatuses
{
    public const string Pending = "Pending";
    public const string Confirmed = "Confirmed";
    public const string Processing = "Processing";
    public const string Shipped = "Shipped";
    public const string Delivered = "Delivered";
    public const string Cancelled = "Cancelled";

    /// <summary>Normal (forward) order of the workflow. Cancelled is handled separately.</summary>
    public static readonly string[] Workflow = { Pending, Confirmed, Processing, Shipped, Delivered };

    public static readonly string[] All = { Pending, Confirmed, Processing, Shipped, Delivered, Cancelled };

    public static bool IsFinal(string status) => status == Delivered || status == Cancelled;

    /// <summary>A customer may cancel only before the order is processed or shipped.</summary>
    public static bool CanCustomerCancel(string status) => status == Pending || status == Confirmed;

    /// <summary>Statuses only move forward; an order can be cancelled until it is delivered.</summary>
    public static bool CanTransition(string from, string to)
    {
        if (!All.Contains(from) || !All.Contains(to) || IsFinal(from) || from == to) return false;
        if (to == Cancelled) return true;
        return Array.IndexOf(Workflow, to) > Array.IndexOf(Workflow, from);
    }

    public static IEnumerable<string> NextStatuses(string from) => All.Where(s => CanTransition(from, s));
}

public static class PaymentMethods
{
    public const string CashOnDelivery = "CashOnDelivery";
}

public static class PaymentStatuses
{
    public const string Pending = "Pending";
    public const string Paid = "Paid";
    public const string Cancelled = "Cancelled";
}
