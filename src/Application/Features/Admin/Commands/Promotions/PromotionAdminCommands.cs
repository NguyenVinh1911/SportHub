using FluentValidation;
using MediatR;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Common.Messaging;
using SportHub.Application.Common.Models;
using SportHub.Application.Common.Security;
using SportHub.Domain.Common;
using SportHub.Domain.Entities;
using SportHub.Domain.Enums;

namespace SportHub.Application.Features.Admin.Commands.Promotions;

[Authorize(Roles = "Admin")]
public sealed record GetAdminPromotionsQuery(int Page = 1, int PageSize = 20)
    : IQuery<Result<PagedResult<PromotionDto>>>;

[Authorize(Roles = "Admin")]
public sealed record CreatePromotionCommand(
    string Code,
    DiscountType DiscountType,
    decimal DiscountValue,
    int MaxUses,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    decimal MinOrderAmount = 0m,
    SportType? ApplicableSportType = null,
    string? Description = null) : ICommand<Result<Guid>>;

[Authorize(Roles = "Admin")]
public sealed record UpdatePromotionCommand(
    Guid PromotionId,
    string? Description,
    DiscountType DiscountType,
    decimal DiscountValue,
    int MaxUses,
    DateTimeOffset StartAtUtc,
    DateTimeOffset EndAtUtc,
    decimal MinOrderAmount,
    SportType? ApplicableSportType,
    bool IsActive) : ICommand<Result>;

[Authorize(Roles = "Admin")]
public sealed record DeletePromotionCommand(Guid PromotionId) : ICommand<Result>;

public sealed class CreatePromotionCommandValidator : AbstractValidator<CreatePromotionCommand>
{
    public CreatePromotionCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.DiscountType).IsInEnum();
        RuleFor(x => x.DiscountValue).GreaterThan(0m);
        RuleFor(x => x.MaxUses).GreaterThan(0);
        RuleFor(x => x.StartAtUtc).LessThan(x => x.EndAtUtc);
    }
}

public sealed class PromotionAdminHandler(
    IAdminCatalogRepository repository,
    IApplicationDbContext dbContext)
    : IRequestHandler<GetAdminPromotionsQuery, Result<PagedResult<PromotionDto>>>,
      IRequestHandler<CreatePromotionCommand, Result<Guid>>,
      IRequestHandler<UpdatePromotionCommand, Result>,
      IRequestHandler<DeletePromotionCommand, Result>
{
    public async Task<Result<PagedResult<PromotionDto>>> Handle(
        GetAdminPromotionsQuery request,
        CancellationToken cancellationToken)
    {
        return Result.Success(await repository.GetPromotionsAsync(request.Page, request.PageSize, cancellationToken));
    }

    public async Task<Result<Guid>> Handle(CreatePromotionCommand request, CancellationToken cancellationToken)
    {
        string normalizedCode = request.Code.Trim().ToUpperInvariant();
        if (await repository.PromotionCodeExistsAsync(normalizedCode, null, cancellationToken))
        {
            return Result.Failure<Guid>(
                Error.Conflict("promotion.code.duplicate", "Mã khuyến mãi đã tồn tại."));
        }

        Result<Promotion> createResult = Promotion.Create(
            normalizedCode,
            request.DiscountType,
            request.DiscountValue,
            request.MaxUses,
            request.StartAtUtc,
            request.EndAtUtc,
            request.MinOrderAmount,
            request.ApplicableSportType,
            request.Description);

        if (createResult.IsFailure)
        {
            return Result.Failure<Guid>(createResult.Error);
        }

        await repository.AddPromotionAsync(createResult.Value, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success(createResult.Value.Id);
    }

    public async Task<Result> Handle(UpdatePromotionCommand request, CancellationToken cancellationToken)
    {
        Promotion? promo = await repository.GetPromotionByIdAsync(request.PromotionId, cancellationToken);
        if (promo is null)
        {
            return Result.Failure(Error.NotFound("promotion.not_found", "Không tìm thấy mã khuyến mãi."));
        }

        Result result = promo.Update(
            request.Description,
            request.DiscountType,
            request.DiscountValue,
            request.MaxUses,
            request.StartAtUtc,
            request.EndAtUtc,
            request.MinOrderAmount,
            request.ApplicableSportType,
            request.IsActive);

        if (result.IsFailure)
        {
            return result;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(DeletePromotionCommand request, CancellationToken cancellationToken)
    {
        Promotion? promo = await repository.GetPromotionByIdAsync(request.PromotionId, cancellationToken);
        if (promo is null)
        {
            return Result.Failure(Error.NotFound("promotion.not_found", "Không tìm thấy mã khuyến mãi."));
        }

        repository.RemovePromotion(promo);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
