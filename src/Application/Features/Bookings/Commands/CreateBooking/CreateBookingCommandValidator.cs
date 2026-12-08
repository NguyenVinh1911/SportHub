using FluentValidation;

namespace SportHub.Application.Features.Bookings.Commands.CreateBooking;

public sealed class CreateBookingCommandValidator : AbstractValidator<CreateBookingCommand>
{
    public CreateBookingCommandValidator()
    {
        RuleFor(x => x.CourtId)
            .NotEmpty()
            .WithErrorCode("booking.court.required")
            .WithMessage("Vui lòng chọn sân thể thao.");

        RuleFor(x => x.SlotDate)
            .NotEqual(default(DateOnly))
            .WithErrorCode("booking.date.required")
            .WithMessage("Vui lòng chọn ngày đặt sân.");

        RuleFor(x => x.StartTime)
            .Must(t => t.Second == 0 && t.Millisecond == 0 && t.Minute % 30 == 0)
            .WithErrorCode("booking.start_time.invalid")
            .WithMessage("Giờ bắt đầu phải chia hết cho 30 phút.");

        RuleFor(x => x.DurationMinutes)
            .InclusiveBetween(60, 480)
            .Must(d => d % 30 == 0)
            .WithErrorCode("booking.duration.invalid")
            .WithMessage("Thời lượng đặt sân phải tối thiểu 60 phút và chia hết cho 30 phút.");

        RuleFor(x => x.PaymentMethod)
            .IsInEnum()
            .WithErrorCode("booking.payment_method.invalid")
            .WithMessage("Phương thức thanh toán không hợp lệ.");

        RuleFor(x => x.Note)
            .MaximumLength(500);

        RuleForEach(x => x.Services)
            .ChildRules(service =>
            {
                service.RuleFor(s => s.AddOnServiceId).NotEmpty();
                service.RuleFor(s => s.Quantity).InclusiveBetween(1, 50);
            });
    }
}
