namespace Shared.Contracts;

public interface IBookingCancelledEvent
{
    Guid BookingId { get; }
    Guid PassengerId { get; }
    string Reason { get; }
}
