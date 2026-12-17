using System.ComponentModel.DataAnnotations;

namespace TimeVault.Web.Models;

/// <summary>A saved delivery address belonging to a customer.</summary>
public class Address
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, StringLength(50)]
    [Display(Name = "Label (Home, Office...)")]
    public string Label { get; set; } = "Home";

    [Required, StringLength(100)]
    [Display(Name = "Recipient name")]
    public string RecipientName { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required, StringLength(300)]
    [Display(Name = "Address")]
    public string AddressLine { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string City { get; set; } = string.Empty;

    [StringLength(20)]
    [Display(Name = "Postal code")]
    public string? PostalCode { get; set; }

    [Display(Name = "Default address")]
    public bool IsDefault { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string ToSingleLine() =>
        string.Join(", ", new[] { AddressLine, City, PostalCode }.Where(x => !string.IsNullOrWhiteSpace(x)));
}
