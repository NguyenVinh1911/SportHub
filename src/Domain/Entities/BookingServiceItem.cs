using SportHub.Domain.Common;

namespace SportHub.Domain.Entities;

/// <summary>
/// Snapshot of an add-on service attached to a booking at checkout time.
/// </summary>
public sealed class BookingServiceItem : BaseEntity
{
    private BookingServiceItem()
    {
    }

    internal BookingServiceItem(
        Guid bookingId,
        Guid addOnServiceId,
        string serviceNameSnapshot,
        string unitLabelSnapshot,
        decimal unitPriceSnapshot,
        int quantity)
    {
        BookingId = bookingId;
        AddOnServiceId = addOnServiceId;
        ServiceNameSnapshot = serviceNameSnapshot;
        UnitLabelSnapshot = unitLabelSnapshot;
        UnitPriceSnapshot = decimal.Round(unitPriceSnapshot, 2, MidpointRounding.AwayFromZero);
        Quantity = quantity;
    }

    public Guid BookingId { get; private set; }

    public Guid AddOnServiceId { get; private set; }

    public string ServiceNameSnapshot { get; private set; } = string.Empty;

    public string UnitLabelSnapshot { get; private set; } = string.Empty;

    public decimal UnitPriceSnapshot { get; private set; }

    public int Quantity { get; private set; }
}
