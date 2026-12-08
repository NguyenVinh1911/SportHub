namespace SportHub.Domain.Enums;

public enum BookingStatus
{
    PendingConfirmation = 1,
    PendingPayment = 2,
    Confirmed = 3,
    CheckedIn = 4,
    Completed = 5,
    Rejected = 6,
    Expired = 7,
    Cancelled = 8,
    NoShow = 9
}
