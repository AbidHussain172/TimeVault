using Microsoft.EntityFrameworkCore;
using TimeVault.Web.Data;
using TimeVault.Web.Models;

namespace TimeVault.Web.Services;

public interface IReviewService
{
    Task<bool> HasPurchasedAsync(string userId, int productId);
    Task<ServiceResult> SubmitAsync(string userId, int productId, int rating, string? comment);
}

public class ReviewService : IReviewService
{
    private readonly ApplicationDbContext _db;
    public ReviewService(ApplicationDbContext db) => _db = db;

    /// <summary>Only customers who received the product (order Delivered) may review it.</summary>
    public Task<bool> HasPurchasedAsync(string userId, int productId) =>
        _db.OrderItems.AnyAsync(i => i.ProductId == productId
                                     && i.Order!.UserId == userId
                                     && i.Order.Status == OrderStatuses.Delivered);

    public async Task<ServiceResult> SubmitAsync(string userId, int productId, int rating, string? comment)
    {
        if (rating < 1 || rating > 5) return ServiceResult.Fail("Rating must be between 1 and 5.");
        if (!await HasPurchasedAsync(userId, productId))
            return ServiceResult.Fail("You can review a watch only after your order has been delivered.");

        var review = await _db.Reviews.FirstOrDefaultAsync(r => r.ProductId == productId && r.UserId == userId);
        var text = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
        if (review is null)
        {
            _db.Reviews.Add(new Review { ProductId = productId, UserId = userId, Rating = rating, Comment = text });
        }
        else
        {
            review.Rating = rating;
            review.Comment = text;
            review.CreatedAt = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }
}
