using MassTransit;
using Shared.Contracts;

namespace NotificationService.Consumers;

public class BookingCancelledConsumer(ILogger<BookingCancelledConsumer> logger)
    : IConsumer<IBookingCancelledEvent>
{
    public Task Consume(ConsumeContext<IBookingCancelledEvent> context)
    {
        logger.LogInformation(
            "NOTIFICATION — Booking {BookingId}: {Reason}. We're sorry for the inconvenience.",
            context.Message.BookingId,
            context.Message.Reason);
        return Task.CompletedTask;
    }
}
