using Microsoft.EntityFrameworkCore;
using TimeVault.Web.Data;
using TimeVault.Web.Models;
using TimeVault.Web.ViewModels;

namespace TimeVault.Web.Services;

public interface ICartService
{
    Task<CartViewModel> GetCartAsync(string userId);
    Task<int> CountItemsAsync(string userId);
    Task<ServiceResult> AddAsync(string userId, int productId, int quantity);
    Task<ServiceResult> UpdateQuantityAsync(string userId, int productId, int quantity);
    Task RemoveAsync(string userId, int productId);
}

public class CartService : ICartService
{
    public const int MaxQuantityPerLine = 10;
    private readonly ApplicationDbContext _db;
    public CartService(ApplicationDbContext db) => _db = db;

    public async Task<CartViewModel> GetCartAsync(string userId)
    {
        var items = await _db.CartItems
            .Where(i => i.Cart!.UserId == userId)
            .Include(i => i.Product)
            .OrderBy(i => i.AddedAt)
            .ToListAsync();

        return new CartViewModel
        {
            Lines = items.Select(i => new CartLineViewModel
            {
                ProductId = i.ProductId,
                Name = i.Product!.Name,
                ImageUrl = i.Product.MainImageUrl,
                UnitPrice = i.Product.EffectivePrice,
                Quantity = i.Quantity,
                AvailableStock = i.Product.StockQuantity,
                IsAvailable = i.Product.IsActive
            }).ToList()
        };
    }

    public Task<int> CountItemsAsync(string userId) =>
        _db.CartItems.Where(i => i.Cart!.UserId == userId).SumAsync(i => i.Quantity);

    public async Task<ServiceResult> AddAsync(string userId, int productId, int quantity)
    {
        if (quantity < 1) return ServiceResult.Fail("Quantity must be at least 1.");

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == productId && p.IsActive);
        if (product is null) return ServiceResult.Fail("This watch is no longer available.");
        if (product.StockQuantity < 1) return ServiceResult.Fail("This watch is currently out of stock.");

        var cart = await GetOrCreateCartAsync(userId);
        var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
        var wanted = (item?.Quantity ?? 0) + quantity;

        if (wanted > product.StockQuantity)
            return ServiceResult.Fail($"Only {product.StockQuantity} unit(s) of {product.Name} are available.");
        if (wanted > MaxQuantityPerLine)
            return ServiceResult.Fail($"You can order at most {MaxQuantityPerLine} units of one watch at a time.");

        if (item is null)
            cart.Items.Add(new CartItem { ProductId = productId, Quantity = wanted });
        else
            item.Quantity = wanted;

        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> UpdateQuantityAsync(string userId, int productId, int quantity)
    {
        var cart = await _db.Carts.Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId);
        var item = cart?.Items.FirstOrDefault(i => i.ProductId == productId);
        if (cart is null || item is null) return ServiceResult.Fail("Item not found in your cart.");

        if (quantity <= 0)
        {
            _db.CartItems.Remove(item);
        }
        else
        {
            if (quantity > item.Product!.StockQuantity)
                return ServiceResult.Fail($"Only {item.Product.StockQuantity} unit(s) of {item.Product.Name} are available.");
            if (quantity > MaxQuantityPerLine)
                return ServiceResult.Fail($"You can order at most {MaxQuantityPerLine} units of one watch at a time.");
            item.Quantity = quantity;
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task RemoveAsync(string userId, int productId)
    {
        var item = await _db.CartItems.FirstOrDefaultAsync(i => i.Cart!.UserId == userId && i.ProductId == productId);
        if (item is null) return;
        _db.CartItems.Remove(item);
        await _db.SaveChangesAsync();
    }

    private async Task<Cart> GetOrCreateCartAsync(string userId)
    {
        var cart = await _db.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == userId);
        if (cart is null)
        {
            cart = new Cart { UserId = userId };
            _db.Carts.Add(cart);
        }
        return cart;
    }
}
