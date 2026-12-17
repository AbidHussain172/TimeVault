using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TimeVault.Web.Data;
using TimeVault.Web.Models;

namespace TimeVault.Web.Services;

public record ShippingDetails(string CustomerName, string Phone, string Address);

public interface IOrderService
{
    Task<ServiceResult<Order>> PlaceOrderAsync(string userId, ShippingDetails shipping);
    Task<ServiceResult> UpdateStatusAsync(int orderId, string newStatus);
    Task<ServiceResult> CancelByCustomerAsync(int orderId, string userId);
}

public class OrderService : IOrderService
{
    private const string OrderNumberAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no look-alike characters
    private readonly ApplicationDbContext _db;
    public OrderService(ApplicationDbContext db) => _db = db;

    /// <summary>Generates a unique-looking order number such as TV-20261214-8K2QX7MD.</summary>
    public static string GenerateOrderNumber(DateTime utcNow)
    {
        var chars = new char[8];
        for (var i = 0; i < chars.Length; i++)
            chars[i] = OrderNumberAlphabet[RandomNumberGenerator.GetInt32(OrderNumberAlphabet.Length)];
        return $"TV-{utcNow:yyyyMMdd}-{new string(chars)}";
    }

    public async Task<ServiceResult<Order>> PlaceOrderAsync(string userId, ShippingDetails shipping)
    {
        var cart = await _db.Carts
            .Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == userId);

        if (cart is null || cart.Items.Count == 0)
            return ServiceResult<Order>.Fail("Your cart is empty.");

        // Validate stock for every line before touching anything.
        foreach (var item in cart.Items)
        {
            var product = item.Product!;
            if (!product.IsActive)
                return ServiceResult<Order>.Fail($"{product.Name} is no longer available. Please remove it from your cart.");
            if (item.Quantity > product.StockQuantity)
                return ServiceResult<Order>.Fail($"Only {product.StockQuantity} unit(s) of {product.Name} are in stock. Please update your cart.");
        }

        var now = DateTime.UtcNow;
        var order = new Order
        {
            OrderNumber = GenerateOrderNumber(now),
            UserId = userId,
            CustomerName = shipping.CustomerName,
            Phone = shipping.Phone,
            ShippingAddress = shipping.Address,
            Status = OrderStatuses.Pending,
            CreatedAt = now
        };

        foreach (var item in cart.Items)
        {
            var price = item.Product!.EffectivePrice;
            order.Items.Add(new OrderItem { ProductId = item.ProductId, Quantity = item.Quantity, UnitPrice = price });
            order.TotalAmount += price * item.Quantity;
            item.Product.StockQuantity -= item.Quantity; // inventory reduced on placement
        }

        order.Payment = new Payment
        {
            Method = PaymentMethods.CashOnDelivery,
            Status = PaymentStatuses.Pending,
            Amount = order.TotalAmount,
            CreatedAt = now
        };

        _db.Orders.Add(order);
        _db.CartItems.RemoveRange(cart.Items);

        try
        {
            await _db.SaveChangesAsync(); // single SaveChanges = one database transaction
        }
        catch (DbUpdateException)
        {
            // The DB check constraint (StockQuantity >= 0) rejects overselling if another customer bought the last units first.
            return ServiceResult<Order>.Fail("Stock changed while placing your order. Please review your cart and try again.");
        }

        return ServiceResult<Order>.Ok(order);
    }

    public async Task<ServiceResult> UpdateStatusAsync(int orderId, string newStatus)
    {
        if (!OrderStatuses.All.Contains(newStatus)) return ServiceResult.Fail("Unknown order status.");

        var order = await _db.Orders.Include(o => o.Items).ThenInclude(i => i.Product).Include(o => o.Payment)
            .FirstOrDefaultAsync(o => o.Id == orderId);
        if (order is null) return ServiceResult.Fail("Order not found.");
        if (order.Status == newStatus) return ServiceResult.Ok();

        if (!OrderStatuses.CanTransition(order.Status, newStatus))
            return ServiceResult.Fail($"An order that is {order.Status} cannot be changed to {newStatus}.");

        var now = DateTime.UtcNow;
        if (newStatus == OrderStatuses.Cancelled)
        {
            foreach (var item in order.Items) item.Product!.StockQuantity += item.Quantity; // return stock
            if (order.Payment is not null) order.Payment.Status = PaymentStatuses.Cancelled;
        }
        else if (newStatus == OrderStatuses.Delivered && order.Payment is not null)
        {
            order.Payment.Status = PaymentStatuses.Paid; // cash collected on delivery
            order.Payment.PaidAt = now;
        }

        order.Status = newStatus;
        order.UpdatedAt = now;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult> CancelByCustomerAsync(int orderId, string userId)
    {
        var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);
        if (order is null) return ServiceResult.Fail("Order not found.");
        if (!OrderStatuses.CanCustomerCancel(order.Status))
            return ServiceResult.Fail("This order can no longer be cancelled online. Please contact the store.");
        return await UpdateStatusAsync(orderId, OrderStatuses.Cancelled);
    }
}
