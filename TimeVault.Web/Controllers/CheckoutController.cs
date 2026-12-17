using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TimeVault.Web.Data;
using TimeVault.Web.Models;
using TimeVault.Web.Services;
using TimeVault.Web.ViewModels;

namespace TimeVault.Web.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ICartService _cart;
    private readonly IOrderService _orders;
    private readonly UserManager<ApplicationUser> _users;

    public CheckoutController(ApplicationDbContext db, ICartService cart, IOrderService orders, UserManager<ApplicationUser> users)
    {
        _db = db;
        _cart = cart;
        _orders = orders;
        _users = users;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = new CheckoutViewModel();
        if (!await LoadAsync(model)) return RedirectToAction("Index", "Cart");

        var def = model.SavedAddresses.FirstOrDefault(a => a.IsDefault) ?? model.SavedAddresses.FirstOrDefault();
        model.SelectedAddressId = def?.Id;
        var user = await _users.GetUserAsync(User);
        model.CustomerName = user?.FullName;
        model.Phone = user?.PhoneNumber;
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutViewModel model)
    {
        if (!await LoadAsync(model)) return RedirectToAction("Index", "Cart");

        ShippingDetails? shipping = null;
        Address? newAddress = null;

        if (model.SelectedAddressId.HasValue)
        {
            // Address must belong to the signed-in customer.
            var saved = model.SavedAddresses.FirstOrDefault(a => a.Id == model.SelectedAddressId.Value);
            if (saved is null) ModelState.AddModelError(nameof(model.SelectedAddressId), "Please choose a valid delivery address.");
            else shipping = new ShippingDetails(saved.RecipientName, saved.Phone, saved.ToSingleLine());
        }
        else
        {
            if (string.IsNullOrWhiteSpace(model.CustomerName)) ModelState.AddModelError(nameof(model.CustomerName), "Full name is required.");
            if (string.IsNullOrWhiteSpace(model.Phone)) ModelState.AddModelError(nameof(model.Phone), "Phone number is required.");
            if (string.IsNullOrWhiteSpace(model.AddressLine)) ModelState.AddModelError(nameof(model.AddressLine), "Address is required.");
            if (string.IsNullOrWhiteSpace(model.City)) ModelState.AddModelError(nameof(model.City), "City is required.");

            if (ModelState.IsValid)
            {
                newAddress = new Address
                {
                    UserId = UserId,
                    Label = "Home",
                    RecipientName = model.CustomerName!.Trim(),
                    Phone = model.Phone!.Trim(),
                    AddressLine = model.AddressLine!.Trim(),
                    City = model.City!.Trim(),
                    PostalCode = model.PostalCode?.Trim()
                };
                shipping = new ShippingDetails(newAddress.RecipientName, newAddress.Phone, newAddress.ToSingleLine());
            }
        }

        if (!ModelState.IsValid || shipping is null) return View(model);

        if (model.Cart.HasStockIssue)
        {
            ModelState.AddModelError(string.Empty, "Some items are unavailable or exceed the available stock. Please review your cart.");
            return View(model);
        }

        var result = await _orders.PlaceOrderAsync(UserId, shipping);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Your order could not be placed.");
            return View(model);
        }

        if (newAddress is not null && model.SaveAddress)
        {
            newAddress.IsDefault = !model.SavedAddresses.Any();
            _db.Addresses.Add(newAddress);
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Confirmation), new { id = result.Value!.Id });
    }

    public async Task<IActionResult> Confirmation(int id)
    {
        var order = await _db.Orders.Include(o => o.Payment).Include(o => o.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(o => o.Id == id && o.UserId == UserId);
        return order is null ? NotFound() : View(order);
    }

    /// <summary>Loads the cart and saved addresses. Returns false when the cart is empty.</summary>
    private async Task<bool> LoadAsync(CheckoutViewModel model)
    {
        model.Cart = await _cart.GetCartAsync(UserId);
        model.SavedAddresses = await _db.Addresses.Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.IsDefault).ThenBy(a => a.Label).ToListAsync();
        return !model.Cart.IsEmpty;
    }
}
