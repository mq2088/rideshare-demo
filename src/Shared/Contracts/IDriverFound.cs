namespace Shared.Contracts;

public interface IDriverFound
{
    Guid BookingId { get; }
    Guid DriverId { get; }
    string DriverName { get; }
}
