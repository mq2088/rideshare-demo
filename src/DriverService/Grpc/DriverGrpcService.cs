using Grpc.Core;
using Shared.Contracts.Grpc;
using DriverService.Infrastructure;

namespace DriverService.Grpc;

// gRPC here because driver lookup is synchronous and time-sensitive.
// Async messaging would add latency the passenger would feel.
public class DriverGrpcService(RedisDriverRepository repository, ILogger<DriverGrpcService> logger)
    : Shared.Contracts.Grpc.DriverService.DriverServiceBase
{
    public override async Task<FindDriverResponse> FindAvailableDriver(
        FindDriverRequest request, ServerCallContext context)
    {
        var driver = await repository.FindAvailableAsync();
        if (driver is null)
        {
            logger.LogInformation("No drivers available for booking {BookingId}", request.BookingId);
            return new FindDriverResponse { DriverFound = false };
        }

        logger.LogInformation("Driver {DriverId} assigned to booking {BookingId}",
            driver.Value.DriverId, request.BookingId);
        return new FindDriverResponse
        {
            DriverFound = true,
            DriverId = driver.Value.DriverId.ToString(),
            DriverName = driver.Value.DriverName
        };
    }
}
