using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Travels.Data;
using Travels.Models;
using Travels.Services;

namespace Travels.Tests;

public class SummaryCalculatorTests : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly TravelsContext db;

    public SummaryCalculatorTests()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<TravelsContext>()
            .UseSqlite(connection)
            .Options;

        db = new TravelsContext(options);
        db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        db.Dispose();
        connection.Dispose();
    }

    [Fact]
    public async Task ByCountryForEmptySetReturnsNoRows()
    {
        var result = await SummaryCalculator.ByCountryAsync(db.Trips);

        Assert.Empty(result);
    }

    [Fact]
    public async Task TripsOfOneCountryMergeIntoSingleRow()
    {
        var country = new Country { Name = "Україна" };
        var transport = new Transport { Name = "Поїзд" };
        db.Countries.Add(country);
        db.Transports.Add(transport);

        db.Trips.AddRange(
            new Trip
            {
                Destination = "Львів",
                DestinationSearch = "львів",
                StartDate = new DateOnly(2026, 3, 14),
                EndDate = new DateOnly(2026, 3, 16),
                TotalCost = 3500m,
                Status = TripStatus.Completed,
                Country = country,
                Transport = transport
            },
            new Trip
            {
                Destination = "Київ",
                DestinationSearch = "київ",
                StartDate = new DateOnly(2026, 4, 6),
                EndDate = new DateOnly(2026, 4, 8),
                TotalCost = 4200m,
                Status = TripStatus.Completed,
                Country = country,
                Transport = transport
            });
        await db.SaveChangesAsync();

        var result = await SummaryCalculator.ByCountryAsync(db.Trips);

        var row = Assert.Single(result);
        Assert.Equal("Україна", row.Name);
        Assert.Equal(2, row.Count);
        Assert.Equal(7700m, row.Total, 2);
    }

    [Fact]
    public async Task TotalCalculatesCountAndSumOfAllTrips()
    {
        var ua = new Country { Name = "Україна" };
        var pl = new Country { Name = "Польща" };
        var bus = new Transport { Name = "Автобус" };
        db.Countries.AddRange(ua, pl);
        db.Transports.Add(bus);

        db.Trips.AddRange(
            new Trip
            {
                Destination = "Вінниця",
                DestinationSearch = "вінниця",
                StartDate = new DateOnly(2026, 5, 10),
                EndDate = new DateOnly(2026, 5, 11),
                TotalCost = 2100m,
                Status = TripStatus.Completed,
                Country = ua,
                Transport = bus
            },
            new Trip
            {
                Destination = "Краків",
                DestinationSearch = "краків",
                StartDate = new DateOnly(2026, 6, 12),
                EndDate = new DateOnly(2026, 6, 16),
                TotalCost = 12500m,
                Status = TripStatus.Completed,
                Country = pl,
                Transport = bus
            });
        await db.SaveChangesAsync();

        var total = await SummaryCalculator.TotalAsync(db.Trips);

        Assert.Equal("Усього", total.Name);
        Assert.Equal(2, total.Count);
        Assert.Equal(14600m, total.Total, 2);
    }

    [Fact]
    public async Task ByMonthSplitsTripsFromDifferentMonthsIntoSeparateRows()
    {
        var country = new Country { Name = "Німеччина" };
        var plane = new Transport { Name = "Літак" };
        db.Countries.Add(country);
        db.Transports.Add(plane);

        db.Trips.AddRange(
            new Trip
            {
                Destination = "Ганновер",
                DestinationSearch = "ганновер",
                StartDate = new DateOnly(2026, 7, 5),
                EndDate = new DateOnly(2026, 7, 19),
                TotalCost = 28400m,
                Status = TripStatus.Completed,
                Country = country,
                Transport = plane
            },
            new Trip
            {
                Destination = "Берлін",
                DestinationSearch = "берлін",
                StartDate = new DateOnly(2026, 8, 10),
                EndDate = new DateOnly(2026, 8, 14),
                TotalCost = 15000m,
                Status = TripStatus.Planned,
                Country = country,
                Transport = plane
            });
        await db.SaveChangesAsync();

        var result = await SummaryCalculator.ByMonthAsync(db.Trips);

        Assert.Equal(2, result.Count);
        Assert.Equal("07.2026", result[0].Name);
        Assert.Equal(28400m, result[0].Total, 2);
        Assert.Equal("08.2026", result[1].Name);
        Assert.Equal(15000m, result[1].Total, 2);
    }

    [Fact]
    public async Task SingleTripReturnsSingleRowWithCountOne()
    {
        var country = new Country { Name = "Чехія" };
        var train = new Transport { Name = "Поїзд" };
        db.Countries.Add(country);
        db.Transports.Add(train);

        db.Trips.Add(new Trip
        {
            Destination = "Прага",
            DestinationSearch = "прага",
            StartDate = new DateOnly(2026, 12, 18),
            EndDate = new DateOnly(2026, 12, 23),
            TotalCost = 18900m,
            Status = TripStatus.Planned,
            Country = country,
            Transport = train
        });
        await db.SaveChangesAsync();

        var result = await SummaryCalculator.ByCountryAsync(db.Trips);

        var row = Assert.Single(result);
        Assert.Equal("Чехія", row.Name);
        Assert.Equal(1, row.Count);
        Assert.Equal(18900m, row.Total, 2);
    }
}