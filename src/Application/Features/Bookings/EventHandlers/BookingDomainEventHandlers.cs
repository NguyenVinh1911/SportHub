using MediatR;
using SportHub.Application.Common.Events;
using SportHub.Application.Common.Interfaces;
using SportHub.Application.Features.Auth.Queries.GetCurrentUser;
using SportHub.Domain.Common;
using SportHub.Domain.Enums;
using SportHub.Domain.Events;

namespace SportHub.Application.Features.Bookings.EventHandlers;

public sealed class BookingDomainEventHandlers(
    IIdentityService identityService,
    IEmailSender emailSender)
    : INotificationHandler<DomainEventNotification<BookingCreatedDomainEvent>>,
      INotificationHandler<DomainEventNotification<BookingConfirmedDomainEvent>>,
      INotificationHandler<DomainEventNotification<BookingCancelledDomainEvent>>,
      INotificationHandler<DomainEventNotification<BookingRescheduledDomainEvent>>
{
    public async Task Handle(
        DomainEventNotification<BookingCreatedDomainEvent> wrapper,
        CancellationToken cancellationToken)
    {
        BookingCreatedDomainEvent notification = wrapper.DomainEvent;
        Result<CurrentUserDto> userResult = await identityService.GetUserByIdAsync(notification.CustomerId, cancellationToken);
        if (userResult.IsFailure)
        {
            return;
        }

        string subject = $"[SportHub] Tiếp nhận đơn đặt sân {notification.BookingCode}";
        string body = notification.PaymentMethod == PaymentMethod.Online
            ? $"<p>Xin chào {userResult.Value.FullName}, đơn <strong>{notification.BookingCode}</strong> đang giữ chỗ trong 15 phút chờ thanh toán online.</p>"
            : $"<p>Xin chào {userResult.Value.FullName}, đơn COD <strong>{notification.BookingCode}</strong> đã được tiếp nhận và đang chờ nhân viên xác nhận.</p>";

        await emailSender.SendEmailAsync(userResult.Value.Email, subject, body, cancellationToken);
    }

    public async Task Handle(
        DomainEventNotification<BookingConfirmedDomainEvent> wrapper,
        CancellationToken cancellationToken)
    {
        BookingConfirmedDomainEvent notification = wrapper.DomainEvent;
        Result<CurrentUserDto> userResult = await identityService.GetUserByIdAsync(notification.CustomerId, cancellationToken);
        if (userResult.IsFailure)
        {
            return;
        }

        await emailSender.SendEmailAsync(
            userResult.Value.Email,
            $"[SportHub] Xác nhận đặt sân {notification.BookingCode}",
            $"<p>Xin chào {userResult.Value.FullName}, đơn <strong>{notification.BookingCode}</strong> đã được xác nhận thành công.</p>",
            cancellationToken);
    }

    public async Task Handle(
        DomainEventNotification<BookingCancelledDomainEvent> wrapper,
        CancellationToken cancellationToken)
    {
        BookingCancelledDomainEvent notification = wrapper.DomainEvent;
        Result<CurrentUserDto> userResult = await identityService.GetUserByIdAsync(notification.CustomerId, cancellationToken);
        if (userResult.IsFailure)
        {
            return;
        }

        await emailSender.SendEmailAsync(
            userResult.Value.Email,
            $"[SportHub] Thông báo hủy đơn {notification.BookingCode}",
            $"<p>Đơn <strong>{notification.BookingCode}</strong> đã được hủy. Mức hoàn tiền: {notification.RefundPercent:0}%.</p>",
            cancellationToken);
    }

    public async Task Handle(
        DomainEventNotification<BookingRescheduledDomainEvent> wrapper,
        CancellationToken cancellationToken)
    {
        BookingRescheduledDomainEvent notification = wrapper.DomainEvent;
        Result<CurrentUserDto> userResult = await identityService.GetUserByIdAsync(notification.CustomerId, cancellationToken);
        if (userResult.IsFailure)
        {
            return;
        }

        await emailSender.SendEmailAsync(
            userResult.Value.Email,
            $"[SportHub] Đổi lịch thành công đơn {notification.BookingCode}",
            $"<p>Đơn <strong>{notification.BookingCode}</strong> đã được đổi sang ngày {notification.NewDate:dd/MM/yyyy} ({notification.NewStartTime:HH:mm}–{notification.NewEndTime:HH:mm}).</p>",
            cancellationToken);
    }
}
