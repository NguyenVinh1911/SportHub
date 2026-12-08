using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;

namespace SportHub.Application.Features.Admin.Commands.Venues;

[Authorize(Roles = "Admin")]
public sealed record CreateVenueCommand(
    string Name,
    string Address,
    string District,
    string? Description = null,
    string? PhoneNumber = null) : ICommand<Result<Guid>>;

[Authorize(Roles = "Admin")]
public sealed record UpdateVenueCommand(
    Guid VenueId,
    string Name,
    string Address,
    string District,
    string? Description,
    string? PhoneNumber,
    bool IsActive) : ICommand<Result>;

[Authorize(Roles = "Admin")]
public sealed record DeleteVenueCommand(Guid VenueId) : ICommand<Result>;

public sealed class CreateVenueCommandValidator : AbstractValidator<CreateVenueCommand>
{
    public CreateVenueCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(250);
        RuleFor(x => x.District).NotEmpty().MaximumLength(80);
    }
}

public sealed class VenueAdminCommandHandler(
    IAdminCatalogRepository repository,
    IApplicationDbContext dbContext)
    : IRequestHandler<CreateVenueCommand, Result<Guid>>,
      IRequestHandler<UpdateVenueCommand, Result>,
      IRequestHandler<DeleteVenueCommand, Result>
{
    public async Task<Result<Guid>> Handle(CreateVenueCommand request, CancellationToken cancellationToken)
    {
        Result<Venue> createResult = Venue.Create(
            request.Name,
            request.Address,
            request.District,
            request.Description,
            request.PhoneNumber);

        if (createResult.IsFailure)
        {
            return Result.Failure<Guid>(createResult.Error);
        }

        await repository.AddVenueAsync(createResult.Value, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success(createResult.Value.Id);
    }

    public async Task<Result> Handle(UpdateVenueCommand request, CancellationToken cancellationToken)
    {
        Venue? venue = await repository.GetVenueByIdAsync(request.VenueId, cancellationToken);
        if (venue is null)
        {
            return Result.Failure(Error.NotFound("venue.not_found", "Không tìm thấy cụm sân."));
        }

        Result updateResult = venue.Update(
            request.Name,
            request.Address,
            request.District,
            request.Description,
            request.PhoneNumber,
            request.IsActive);

        if (updateResult.IsFailure)
        {
            return updateResult;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(DeleteVenueCommand request, CancellationToken cancellationToken)
    {
        Venue? venue = await repository.GetVenueByIdAsync(request.VenueId, cancellationToken);
        if (venue is null)
        {
            return Result.Failure(Error.NotFound("venue.not_found", "Không tìm thấy cụm sân."));
        }

        repository.RemoveVenue(venue);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
