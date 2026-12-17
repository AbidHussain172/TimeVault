using Microsoft.EntityFrameworkCore;
using TimeVault.Web.Data;
using TimeVault.Web.Models;
using TimeVault.Web.ViewModels;

namespace TimeVault.Web.Services;

public interface IReportService
{
    Task<SalesReportViewModel> GetSalesReportAsync(DateTime from, DateTime to);
}

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;
    public ReportService(ApplicationDbContext db) => _db = db;

    /// <summary>Sales report for the inclusive date range. Cancelled orders are excluded from sales figures.</summary>
    public async Task<SalesReportViewModel> GetSalesReportAsync(DateTime from, DateTime to)
    {
        var start = from.Date;
        var endExclusive = to.Date.AddDays(1);

        var inRange = _db.Orders.Where(o => o.CreatedAt >= start && o.CreatedAt < endExclusive);
        var sold = inRange.Where(o => o.Status != OrderStatuses.Cancelled);

        var report = new SalesReportViewModel { From = start, To = to.Date };
        report.OrderCount = await sold.CountAsync();
        report.TotalSales = await sold.SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;

        report.ProductSales = await _db.OrderItems
            .Where(i => i.Order!.CreatedAt >= start && i.Order.CreatedAt < endExclusive && i.Order.Status != OrderStatuses.Cancelled)
            .GroupBy(i => new { i.ProductId, i.Product!.Name, i.Product.SKU })
            .Select(g => new ProductSalesRow
            {
                ProductId = g.Key.ProductId,
                Name = g.Key.Name,
                Sku = g.Key.SKU,
                UnitsSold = g.Sum(i => i.Quantity),
                Revenue = g.Sum(i => i.Quantity * i.UnitPrice)
            })
            .OrderByDescending(r => r.Revenue)
            .ToListAsync();

        var byStatus = await inRange
            .GroupBy(o => o.Status)
            .Select(g => new StatusReportRow { Status = g.Key, Orders = g.Count(), Amount = g.Sum(o => o.TotalAmount) })
            .ToListAsync();
        // Keep the workflow order and show statuses that have no orders as zero rows.
        report.StatusReport = OrderStatuses.All
            .Select(s => byStatus.FirstOrDefault(r => r.Status == s) ?? new StatusReportRow { Status = s })
            .ToList();

        var daily = await sold
            .GroupBy(o => o.CreatedAt.Date)
            .Select(g => new DailySalesRow { Date = g.Key, Orders = g.Count(), Amount = g.Sum(o => o.TotalAmount) })
            .ToListAsync();
        report.DailySales = daily.OrderBy(d => d.Date).ToList();

        return report;
    }
}
