namespace SportHub.Application.Features.AddOnServices.Queries.GetAddOnServices;

public sealed record AddOnServiceDto(
    Guid Id,
    string Name,
    string? Description,
    string UnitLabel,
    decimal UnitPrice);
