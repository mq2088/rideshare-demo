using BookingService.Infrastructure;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace BookingService.Queries;

public class GetBookingByIdQueryHandler(BookingDbContext db)
    : IRequestHandler<GetBookingByIdQuery, BookingDetailsReadModel?>
{
    public Task<BookingDetailsReadModel?> Handle(
        GetBookingByIdQuery query, CancellationToken ct)
        => db.BookingDetails.FirstOrDefaultAsync(x => x.BookingId == query.BookingId, ct);
}
