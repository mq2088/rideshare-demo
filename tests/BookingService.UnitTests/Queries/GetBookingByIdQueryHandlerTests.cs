using BookingService.Infrastructure;
using BookingService.Queries;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookingService.UnitTests.Queries;

public class GetBookingByIdQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReturnsReadModel_WhenExists()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new BookingDbContext(options);
        var bookingId = Guid.NewGuid();
        db.BookingDetails.Add(new BookingDetailsReadModel
        {
            BookingId = bookingId,
            Status = "Confirmed",
            PickupLocation = "A",
            DropoffLocation = "B"
        });
        await db.SaveChangesAsync();

        var handler = new GetBookingByIdQueryHandler(db);
        var result = await handler.Handle(new GetBookingByIdQuery(bookingId), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("Confirmed", result!.Status);
    }

    [Fact]
    public async Task Handle_ReturnsNull_WhenNotFound()
    {
        var options = new DbContextOptionsBuilder<BookingDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new BookingDbContext(options);
        var handler = new GetBookingByIdQueryHandler(db);

        var result = await handler.Handle(
            new GetBookingByIdQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Null(result);
    }
}
