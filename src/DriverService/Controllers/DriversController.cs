using Microsoft.AspNetCore.Mvc;
using DriverService.Infrastructure;

namespace DriverService.Controllers;

[ApiController]
[Route("api/drivers")]
public class DriversController(RedisDriverRepository repository) : ControllerBase
{
    [HttpPost("{driverId:guid}/available")]
    public async Task<IActionResult> SetAvailable(Guid driverId, [FromBody] SetAvailableRequest req)
    {
        await repository.SetAvailableAsync(driverId, req.DriverName);
        return Ok();
    }

    [HttpDelete("{driverId:guid}/available")]
    public async Task<IActionResult> SetUnavailable(Guid driverId)
    {
        await repository.SetUnavailableAsync(driverId);
        return Ok();
    }
}

public record SetAvailableRequest(string DriverName);
