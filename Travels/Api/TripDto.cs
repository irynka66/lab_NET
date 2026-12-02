namespace Travels.Api;

public record TripDto(
    int Id,
    string Destination,
    string Country,
    string Transport,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal TotalCost);