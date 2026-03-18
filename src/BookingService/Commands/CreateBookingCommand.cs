using MediatR;

namespace BookingService.Commands;

public record CreateBookingCommand(
    Guid PassengerId,
    string PickupLocation,
    string DropoffLocation) : IRequest<Guid>;
