using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TimeVault.Web.Models;

/// <summary>Payment record for an order. No card data is ever stored; only the method and status.</summary>
public class Payment
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }

    [Required, StringLength(30)]
    public string Method { get; set; } = PaymentMethods.CashOnDelivery;

    [Required, StringLength(30)]
    public string Status { get; set; } = PaymentStatuses.Pending;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }
}
