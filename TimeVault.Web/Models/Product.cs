using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TimeVault.Web.Models;

public class Product : IValidatableObject
{
    public int Id { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Required, StringLength(100)]
    public string SKU { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    [Range(typeof(decimal), "0.01", "999999999", ErrorMessage = "Price must be greater than zero.")]
    public decimal Price { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    [Range(typeof(decimal), "0.01", "999999999", ErrorMessage = "Discount price must be greater than zero.")]
    public decimal? DiscountPrice { get; set; }

    [Range(0, 100000, ErrorMessage = "Stock cannot be negative.")]
    public int StockQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    [StringLength(500)]
    public string? MainImageUrl { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public int BrandId { get; set; }
    public Brand? Brand { get; set; }

    public ICollection<Review> Reviews { get; set; } = new List<Review>();

    [NotMapped]
    public decimal EffectivePrice => DiscountPrice ?? Price;

    [NotMapped]
    public bool InStock => IsActive && StockQuantity > 0;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DiscountPrice.HasValue && DiscountPrice.Value >= Price)
            yield return new ValidationResult("Discount price must be lower than the regular price.", new[] { nameof(DiscountPrice) });
    }
}
