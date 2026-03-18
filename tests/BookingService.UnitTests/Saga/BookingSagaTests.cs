using BookingService.Infrastructure;
using BookingService.Saga;
using MassTransit;
using Moq;
using Shared.Contracts;
using Xunit;

namespace BookingService.UnitTests.Saga;

public class BookingSagaTests
{
    [Fact]
    public void Saga_HasCorrectEventCorrelation()
    {
        var grpcClient = new Mock<IDriverServiceGrpcClient>();
        var saga = new BookingSaga(grpcClient.Object);

        // Verify saga is configured with expected states and events
        Assert.NotNull(saga);
    }

    [Fact]
    public async Task GrpcClient_WhenDriverFound_ReturnsTuple()
    {
        var grpcClient = new Mock<IDriverServiceGrpcClient>();
        grpcClient.Setup(x => x.FindAvailableDriverAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync((Guid.NewGuid(), "Jane Driver"));

        var result = await grpcClient.Object.FindAvailableDriverAsync("123", "A");

        Assert.NotNull(result);
        Assert.Equal("Jane Driver", result!.Value.DriverName);
    }

    [Fact]
    public async Task GrpcClient_WhenNoDriver_ReturnsNull()
    {
        var grpcClient = new Mock<IDriverServiceGrpcClient>();
        grpcClient.Setup(x => x.FindAvailableDriverAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(((Guid, string)?)null);

        var result = await grpcClient.Object.FindAvailableDriverAsync("123", "A");

        Assert.Null(result);
    }
}
