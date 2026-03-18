using BookingService.Domain;
using BookingService.Infrastructure;
using MassTransit;
using MediatR;
using Shared.Contracts;

namespace BookingService.Commands;

public class CreateBookingCommandHandler(
    BookingDbContext db,
    IPublishEndpoint publishEndpoint) : IRequestHandler<CreateBookingCommand, Guid>
{
    public async Task<Guid> Handle(CreateBookingCommand cmd, CancellationToken ct)
    {
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            PassengerId = cmd.PassengerId,
            PickupLocation = cmd.PickupLocation,
            DropoffLocation = cmd.DropoffLocation,
            Status = BookingStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        db.Bookings.Add(booking);
        await db.SaveChangesAsync(ct);

        await publishEndpoint.Publish<IBookingRequested>(new
        {
            BookingId = booking.Id,
            booking.PassengerId,
            booking.PickupLocation,
            booking.DropoffLocation
        }, ct);

        return booking.Id;
    }
}
