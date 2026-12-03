using Microsoft.EntityFrameworkCore;
using Travels.Models;

namespace Travels.Services;

public record SummaryRow(string Name, int Count, decimal Total);

public static class SummaryCalculator
{
    public static async Task<List<SummaryRow>> ByCountryAsync(IQueryable<Trip> query) =>
        await query
            .GroupBy(x => x.Country!.Name)
            .OrderByDescending(g => g.Sum(x => x.TotalCost))
            .Select(g => new SummaryRow(g.Key, g.Count(), g.Sum(x => x.TotalCost)))
            .ToListAsync();

    public static async Task<List<SummaryRow>> ByMonthAsync(IQueryable<Trip> query)
    {
        var raw = await query
            .GroupBy(x => new { x.StartDate.Year, x.StartDate.Month })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                Count = g.Count(),
                Total = g.Sum(x => x.TotalCost)
            })
            .ToListAsync();

        return raw
            .OrderBy(r => r.Year).ThenBy(r => r.Month)
            .Select(r => new SummaryRow($"{r.Month:D2}.{r.Year}", r.Count, r.Total))
            .ToList();
    }

    public static async Task<SummaryRow> TotalAsync(IQueryable<Trip> query) =>
        new SummaryRow(
            "Усього",
            await query.CountAsync(),
            await query.SumAsync(x => x.TotalCost));

            public static async Task<List<SummaryRow>> ExpensesByTripAsync(IQueryable<Expense> expenses)
{
    var rows = await expenses
        .GroupBy(e => new { e.TripId, e.Trip!.Destination })
        .Select(g => new
        {
            Name = g.Key.Destination,
            Count = g.Count(),
            Total = g.Sum(e => (double)e.Amount)
        })
        .OrderByDescending(r => r.Total)
        .ToListAsync();

    return rows.Select(r => new SummaryRow(r.Name, r.Count, (decimal)r.Total)).ToList();
}

public static async Task<SummaryRow> TotalExpensesAsync(IQueryable<Expense> expenses)
{
    var count = await expenses.CountAsync();
    var total = count == 0 ? 0.0 : await expenses.SumAsync(e => (double)e.Amount);
    return new SummaryRow("Усього витрат", count, (decimal)total);
}
}