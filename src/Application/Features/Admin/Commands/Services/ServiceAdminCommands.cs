using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;

namespace SportHub.Application.Features.Admin.Commands.Services;

[Authorize(Roles = "Admin")]
public sealed record GetAdminServicesQuery : IQuery<Result<IReadOnlyList<AdminAddOnServiceDto>>>;

[Authorize(Roles = "Admin")]
public sealed record CreateAddOnServiceCommand(
    string Name,
    string UnitLabel,
    decimal UnitPrice,
    string? Description = null) : ICommand<Result<Guid>>;

[Authorize(Roles = "Admin")]
public sealed record UpdateAddOnServiceCommand(
    Guid ServiceId,
    string Name,
    string UnitLabel,
    decimal UnitPrice,
    string? Description,
    bool IsActive) : ICommand<Result>;

[Authorize(Roles = "Admin")]
public sealed record DeleteAddOnServiceCommand(Guid ServiceId) : ICommand<Result>;

public sealed class CreateAddOnServiceCommandValidator : AbstractValidator<CreateAddOnServiceCommand>
{
    public CreateAddOnServiceCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.UnitLabel).NotEmpty().MaximumLength(40);
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0m);
    }
}

public sealed class ServiceAdminHandler(
    IAdminCatalogRepository repository,
    IApplicationDbContext dbContext)
    : IRequestHandler<GetAdminServicesQuery, Result<IReadOnlyList<AdminAddOnServiceDto>>>,
      IRequestHandler<CreateAddOnServiceCommand, Result<Guid>>,
      IRequestHandler<UpdateAddOnServiceCommand, Result>,
      IRequestHandler<DeleteAddOnServiceCommand, Result>
{
    public async Task<Result<IReadOnlyList<AdminAddOnServiceDto>>> Handle(
        GetAdminServicesQuery request,
        CancellationToken cancellationToken)
    {
        return Result.Success(await repository.GetAllAddOnServicesAsync(cancellationToken));
    }

    public async Task<Result<Guid>> Handle(CreateAddOnServiceCommand request, CancellationToken cancellationToken)
    {
        Result<AddOnService> result = AddOnService.Create(
            request.Name,
            request.UnitLabel,
            request.UnitPrice,
            request.Description);

        if (result.IsFailure)
        {
            return Result.Failure<Guid>(result.Error);
        }

        await repository.AddAddOnServiceAsync(result.Value, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success(result.Value.Id);
    }

    public async Task<Result> Handle(UpdateAddOnServiceCommand request, CancellationToken cancellationToken)
    {
        AddOnService? service = await repository.GetAddOnServiceByIdAsync(request.ServiceId, cancellationToken);
        if (service is null)
        {
            return Result.Failure(Error.NotFound("addon_service.not_found", "Không tìm thấy dịch vụ."));
        }

        Result updateResult = service.Update(
            request.Name,
            request.UnitLabel,
            request.UnitPrice,
            request.Description,
            request.IsActive);

        if (updateResult.IsFailure)
        {
            return updateResult;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(DeleteAddOnServiceCommand request, CancellationToken cancellationToken)
    {
        AddOnService? service = await repository.GetAddOnServiceByIdAsync(request.ServiceId, cancellationToken);
        if (service is null)
        {
            return Result.Failure(Error.NotFound("addon_service.not_found", "Không tìm thấy dịch vụ."));
        }

        repository.RemoveAddOnService(service);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
