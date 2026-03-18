using MassTransit;
using Shared.Contracts;

namespace NotificationService.Consumers;

// Fan-out: reacts independently to the same event as BillingService
public class BookingConfirmedConsumer(ILogger<BookingConfirmedConsumer> logger)
    : IConsumer<IBookingConfirmedEvent>
{
    public Task Consume(ConsumeContext<IBookingConfirmedEvent> context)
    {
        logger.LogInformation(
            "NOTIFICATION — Booking {BookingId}: Driver {DriverName} is on the way! " +
            "Pickup: {Pickup}",
            context.Message.BookingId,
            context.Message.DriverName,
            context.Message.PickupLocation);
        return Task.CompletedTask;
    }
}
