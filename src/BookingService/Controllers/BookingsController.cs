using BookingService.Commands;
using BookingService.Queries;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BookingService.Controllers;

[ApiController]
[Route("api/bookings")]
public class BookingsController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateBookingRequest req)
    {
        var bookingId = await mediator.Send(
            new CreateBookingCommand(req.PassengerId, req.PickupLocation, req.DropoffLocation));
        return Accepted(new { bookingId });
    }

    [HttpGet("{bookingId:guid}")]
    public async Task<IActionResult> GetById(Guid bookingId)
    {
        var result = await mediator.Send(new GetBookingByIdQuery(bookingId));
        return result is null ? NotFound() : Ok(result);
    }
}

public record CreateBookingRequest(Guid PassengerId, string PickupLocation, string DropoffLocation);
