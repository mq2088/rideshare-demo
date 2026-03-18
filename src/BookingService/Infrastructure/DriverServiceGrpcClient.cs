using Grpc.Net.Client;
using Shared.Contracts.Grpc;

namespace BookingService.Infrastructure;

public interface IDriverServiceGrpcClient
{
    // Returns (DriverId, DriverName) or null if none available
    Task<(Guid DriverId, string DriverName)?> FindAvailableDriverAsync(
        string bookingId, string pickupLocation);
}

public class DriverServiceGrpcClient(IConfiguration config) : IDriverServiceGrpcClient
{
    public async Task<(Guid DriverId, string DriverName)?> FindAvailableDriverAsync(
        string bookingId, string pickupLocation)
    {
        using var channel = GrpcChannel.ForAddress(config["DriverService:GrpcUrl"]!);
        var client = new Shared.Contracts.Grpc.DriverService.DriverServiceClient(channel);
        var response = await client.FindAvailableDriverAsync(new FindDriverRequest
        {
            BookingId = bookingId,
            PickupLocation = pickupLocation
        });

        if (!response.DriverFound) return null;
        return (Guid.Parse(response.DriverId), response.DriverName);
    }
}
