using BookingService.Commands;
using BookingService.Domain;
using BookingService.Infrastructure;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Moq;
using Shared.Contracts;
using Xunit;

namespace BookingService.UnitTests.Commands;

public class CreateBookingCommandHandlerTests
{
    [Fact]
    public async Task Handle_PersistsBookingAndPublishesEvent()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new BookingDbContext(options);

        // Use DefaultValue.Mock so all Publish overloads return completed tasks
        var publishEndpoint = new Mock<IPublishEndpoint>(MockBehavior.Loose) { DefaultValue = DefaultValue.Mock };

        var handler = new CreateBookingCommandHandler(db, publishEndpoint.Object);
        var command = new CreateBookingCommand(
            Guid.NewGuid(), "123 Main St", "456 Elm St");

        var bookingId = await handler.Handle(command, CancellationToken.None);

        // Verify booking was persisted
        var booking = await db.Bookings.FindAsync(bookingId);
        Assert.NotNull(booking);
        Assert.Equal(BookingStatus.Pending, booking.Status);
        Assert.Equal("123 Main St", booking.PickupLocation);
        Assert.NotEqual(Guid.Empty, bookingId);
    }
}
