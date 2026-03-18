namespace Shared.Contracts;

public interface IBookingRequested
{
    Guid BookingId { get; }
    Guid PassengerId { get; }
    string PickupLocation { get; }
    string DropoffLocation { get; }
}
