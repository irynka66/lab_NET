using Microsoft.AspNetCore.Http.HttpResults;
using Scalar.AspNetCore;
using Travels.Api;
using Travels.Services;
using Travels.Components;
using Microsoft.EntityFrameworkCore;
using Travels.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddDbContextFactory<TravelsContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("TravelsContext") ?? throw new InvalidOperationException("Connection string 'TravelsContext' not found."))
           );
builder.Services.AddQuickGridEntityFrameworkAdapter();



builder.Services.AddOpenApi();
var app = builder.Build();
var factory = app.Services.GetRequiredService<IDbContextFactory<TravelsContext>>();
await using (var db = await factory.CreateDbContextAsync())
{
    await db.Database.MigrateAsync();
}
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

var api = app.MapGroup("/api");

api.MapGet("/trips", async Task<Ok<List<TripDto>>> (IDbContextFactory<TravelsContext> f) =>
{
    await using var db = await f.CreateDbContextAsync();
    var data = await db.Trips
        .Select(x => new TripDto(
            x.Id,
            x.Destination,
            x.Country!.Name,
            x.Transport!.Name,
            x.StartDate,
            x.EndDate,
            x.TotalCost))
        .ToListAsync();
    return TypedResults.Ok(data);
});

api.MapGet("/trips/{id:int}", async Task<Results<Ok<TripDto>, NotFound>> (
    int id, IDbContextFactory<TravelsContext> f) =>
{
    await using var db = await f.CreateDbContextAsync();
    var trip = await db.Trips
        .Where(x => x.Id == id)
        .Select(x => new TripDto(
            x.Id,
            x.Destination,
            x.Country!.Name,
            x.Transport!.Name,
            x.StartDate,
            x.EndDate,
            x.TotalCost))
        .FirstOrDefaultAsync();

    return trip is null
        ? TypedResults.NotFound()
        : TypedResults.Ok(trip);
});

api.MapGet("/summary", async Task<Ok<List<SummaryRow>>> (IDbContextFactory<TravelsContext> f) =>
{
    await using var db = await f.CreateDbContextAsync();
    return TypedResults.Ok(await SummaryCalculator.ByCountryAsync(db.Trips));
});


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
