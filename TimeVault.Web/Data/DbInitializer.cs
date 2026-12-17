using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TimeVault.Web.Models;

namespace TimeVault.Web.Data;

public static class DbInitializer
{
    /// <summary>Applies pending EF Core migrations, retrying while the SQL Server container is still starting.</summary>
    public static async Task MigrateAsync(IServiceProvider services, ILogger logger)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        const int maxAttempts = 10;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.Database.MigrateAsync();
                logger.LogInformation("Database migrations applied.");
                return;
            }
            catch (Exception ex) when (attempt < maxAttempts)
            {
                logger.LogWarning(ex, "Database not ready (attempt {Attempt}/{Max}). Retrying in 5 seconds...", attempt, maxAttempts);
                await Task.Delay(TimeSpan.FromSeconds(5));
            }
        }
    }

    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        // The schema comes from EF Core migrations (see Database:MigrateOnStartup); it is never created implicitly here.
        if (!await db.Database.CanConnectAsync()) return;

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { "SuperAdmin", "Admin", "Customer" })
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));

        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];
        if (!string.IsNullOrWhiteSpace(email) && !string.IsNullOrWhiteSpace(password))
        {
            var admin = await userManager.FindByEmailAsync(email);
            if (admin is null)
            {
                admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "TimeVault Administrator" };
                var result = await userManager.CreateAsync(admin, password);
                if (result.Succeeded) await userManager.AddToRoleAsync(admin, "SuperAdmin");
            }
            else if (!await userManager.IsInRoleAsync(admin, "SuperAdmin"))
            {
                await userManager.AddToRoleAsync(admin, "SuperAdmin");
            }
        }

        var categoryNames = new[] { "Men's Watches", "Women's Watches", "Sports Watches", "Luxury Watches", "Smart Watches" };
        foreach (var name in categoryNames)
            if (!await db.Categories.AnyAsync(c => c.Name == name))
                db.Categories.Add(new Category { Name = name, Description = $"TimeVault {name.ToLowerInvariant()} collection." });

        var brandNames = new[] { "Rolex", "Seiko", "Tissot", "Casio", "Citizen", "Fossil", "TimeVault Select" };
        foreach (var name in brandNames)
            if (!await db.Brands.AnyAsync(b => b.Name == name))
                db.Brands.Add(new Brand { Name = name, Description = "Sample catalogue brand entry. Verify authenticity and warranty before sale." });

        await db.SaveChangesAsync();

        // Demo products and locally bundled product photos. Existing admin-created products are preserved.
        if (!await db.Products.AnyAsync())
        {
            var men = await db.Categories.SingleAsync(c => c.Name == "Men's Watches");
            var women = await db.Categories.SingleAsync(c => c.Name == "Women's Watches");
            var sport = await db.Categories.SingleAsync(c => c.Name == "Sports Watches");
            var luxury = await db.Categories.SingleAsync(c => c.Name == "Luxury Watches");
            var smart = await db.Categories.SingleAsync(c => c.Name == "Smart Watches");
            var brands = await db.Brands.ToDictionaryAsync(b => b.Name, b => b.Id);

            db.Products.AddRange(
                new Product { Name = "Datejust Classic", SKU = "TV-ROL-001", Description = "Elegant green-dial stainless-steel dress watch for formal and everyday styling. Demo catalogue item; verify brand authenticity before sale.", Price = 850000m, DiscountPrice = 799000m, StockQuantity = 8, CategoryId = luxury.Id, BrandId = brands["Rolex"], MainImageUrl = "/images/products/rolex-datejust.jpg" },
                new Product { Name = "Prospex Diver", SKU = "TV-SEI-002", Description = "Sport-inspired diver style with a bold dial and stainless-steel bracelet. Demo catalogue item.", Price = 180000m, DiscountPrice = 169000m, StockQuantity = 14, CategoryId = sport.Id, BrandId = brands["Seiko"], MainImageUrl = "/images/products/seiko-prospex.jpg" },
                new Product { Name = "PRX Blue Dial", SKU = "TV-TIS-003", Description = "Modern integrated-bracelet design with a refined blue dial, ideal for smart casual wear. Demo catalogue item.", Price = 220000m, DiscountPrice = 205000m, StockQuantity = 10, CategoryId = men.Id, BrandId = brands["Tissot"], MainImageUrl = "/images/products/tissot-prx.jpg" },
                new Product { Name = "G-Shock Digital Sport", SKU = "TV-CAS-004", Description = "Rugged digital sports watch style designed for an active lifestyle. Demo catalogue item.", Price = 45000m, DiscountPrice = 39900m, StockQuantity = 20, CategoryId = sport.Id, BrandId = brands["Casio"], MainImageUrl = "/images/products/casio-gshock.jpg" },
                new Product { Name = "Eco-Drive Blue", SKU = "TV-CIT-005", Description = "Clean blue-dial everyday watch with a polished steel look. Demo catalogue item.", Price = 120000m, DiscountPrice = 112000m, StockQuantity = 12, CategoryId = men.Id, BrandId = brands["Citizen"], MainImageUrl = "/images/products/citizen-eco-drive.jpg" },
                new Product { Name = "Grant Chronograph", SKU = "TV-FOS-006", Description = "Warm gold-tone chronograph styling with a classic leather-strap look. Demo catalogue item.", Price = 95000m, DiscountPrice = 89000m, StockQuantity = 9, CategoryId = men.Id, BrandId = brands["Fossil"], MainImageUrl = "/images/products/fossil-grant.jpg" },
                new Product { Name = "Automatic Steel", SKU = "TV-TVS-007", Description = "Automatic-inspired black dial watch with stainless-steel bracelet and date display. Demo catalogue item.", Price = 65000m, DiscountPrice = 59900m, StockQuantity = 15, CategoryId = women.Id, BrandId = brands["TimeVault Select"], MainImageUrl = "/images/products/seiko-automatic.jpg" },
                new Product { Name = "Smart Active Watch", SKU = "TV-CAS-008", Description = "Digital smart-style watch for everyday activity and casual outfits. Demo catalogue item.", Price = 28000m, DiscountPrice = 24900m, StockQuantity = 18, CategoryId = smart.Id, BrandId = brands["Casio"], MainImageUrl = "/images/products/casio-gshock.jpg" }
            );
            await db.SaveChangesAsync();
        }
    }
}
