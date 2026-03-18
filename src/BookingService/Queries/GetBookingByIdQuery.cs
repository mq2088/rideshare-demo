using MediatR;

namespace BookingService.Queries;

public record GetBookingByIdQuery(Guid BookingId) : IRequest<BookingDetailsReadModel?>;
