using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeVault.Web.Services;

namespace TimeVault.Web.Controllers;

public class CartController : Controller
{
    private readonly ICartService _cart;
    public CartController(ICartService cart) => _cart = cart;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [Authorize]
    public async Task<IActionResult> Index() => View(await _cart.GetCartAsync(UserId));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Add(int productId, int quantity = 1)
    {
        // Guests are sent to login and come back to the product page afterwards.
        if (User.Identity?.IsAuthenticated != true)
        {
            TempData["Error"] = "Please log in or register to add watches to your cart.";
            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action("Details", "Products", new { id = productId }) });
        }

        var result = await _cart.AddAsync(UserId, productId, quantity);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction("Details", "Products", new { id = productId });
        }
        TempData["Success"] = "Watch added to your cart.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int productId, int quantity)
    {
        var result = await _cart.UpdateQuantityAsync(UserId, productId, quantity);
        if (!result.Succeeded) TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Index));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(int productId)
    {
        await _cart.RemoveAsync(UserId, productId);
        return RedirectToAction(nameof(Index));
    }
}
