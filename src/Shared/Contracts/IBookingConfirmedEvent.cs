namespace Shared.Contracts;

public interface IBookingConfirmedEvent
{
    Guid BookingId { get; }
    Guid PassengerId { get; }
    Guid DriverId { get; }
    string DriverName { get; }
    string PickupLocation { get; }
    string DropoffLocation { get; }
}
