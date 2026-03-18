using MassTransit;
using Shared.Contracts;

namespace BillingService.Consumers;

// Billing only consumes confirmed events — no charge was made on cancellation,
// so no reversal is needed.
public class BookingConfirmedConsumer(ILogger<BookingConfirmedConsumer> logger)
    : IConsumer<IBookingConfirmedEvent>
{
    public Task Consume(ConsumeContext<IBookingConfirmedEvent> context)
    {
        logger.LogInformation(
            "BILLING — Booking {BookingId}: Fare charged to passenger {PassengerId}. " +
            "Amount: $12.50 (estimated)",
            context.Message.BookingId,
            context.Message.PassengerId);
        return Task.CompletedTask;
    }
}
